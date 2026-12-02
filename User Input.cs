using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LMS
{
    public partial class Form1 : Form
    {

        string connectionString = Db.ConnectionString;
        SqlConnection con;
        SqlCommand cmd;

        // stops the TextUpdate handler from re-triggering itself while it rebuilds the list
        private bool _filteringUsers = false;
        private readonly int _bookId;

        private DateTime CalculateDueDate(DateTime startDate, int businessDaysToAdd)
        {
            DateTime dueDate = startDate;
            int daysAdded = 0;

            while (daysAdded < businessDaysToAdd)
            {
                dueDate = dueDate.AddDays(1);
                if (dueDate.DayOfWeek != DayOfWeek.Saturday && dueDate.DayOfWeek != DayOfWeek.Sunday)
                {
                    daysAdded++;
                }
            }
            return dueDate;
        }

        private void loadUsers()
        {
            try
            {
                con.Open();
                cmd.CommandText = "SELECT User_ID, ISNULL(LastName, '') + ', ' + ISNULL(FirstName, '') AS [FullName] FROM TBL_Users ORDER BY LastName ASC";
                SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                DataTable dt = new DataTable();
                adapter.Fill(dt);

                cmbUserName.DataSource = dt.DefaultView;
                cmbUserName.DisplayMember = "FullName";
                cmbUserName.ValueMember = "User_ID";
                cmbUserName.SelectedIndex = -1;
            }
            finally
            {
                if (con.State != ConnectionState.Closed) con.Close();
            }
        }
        public Form1(int bookId, string bookTitle)
        {
            InitializeComponent();
            Theme.Apply(this);
            con = new SqlConnection(connectionString);
            cmd = new SqlCommand();
            cmd.Connection = con;

            _bookId = bookId;
            tbxBookSelect.Text = bookTitle;
            tbxBookSelect.ReadOnly = true;

            // Type-to-search: we filter the list ourselves (matches ANYWHERE in the name).
            // The built-in autocomplete must stay OFF - it fights with our filtering and
            // crashes with "AccessViolationException" when the list changes while it is on.
            cmbUserName.DropDownStyle = ComboBoxStyle.DropDown;
            cmbUserName.AutoCompleteMode = AutoCompleteMode.None;
            cmbUserName.AutoCompleteSource = AutoCompleteSource.None;
            cmbUserName.TextUpdate += cmbUserName_TextUpdate;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            RoundButton.roundbutton(this);
            loadUsers();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void btnSubmit_Click(object sender, EventArgs e)
        {
            DateTime borrowDate = DateTime.Now;
            DateTime dueDate = CalculateDueDate(borrowDate, 3);

            if (cmbUserName.SelectedIndex == -1 || cmbUserName.SelectedValue == null)
            {
                MessageBox.Show("Please select a valid borrower name from the list.", "Missing Selection");
                return;
            }

            int currentUserId = Convert.ToInt32(cmbUserName.SelectedValue);
            bool saved = false;

            try
            {
                con.Open();

                // How many books does this user still have? (not returned, not lost)
                cmd.CommandText = @"SELECT COUNT(*) FROM TBL_Records
                                    WHERE User_ID = @UID AND Return_Date IS NULL AND Is_Lost = 0";
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@UID", currentUserId);
                int borrowedCount = Convert.ToInt32(cmd.ExecuteScalar());

                if (borrowedCount >= 3)
                {
                    MessageBox.Show("This user has already borrowed the maximum number of books allowed (3).", "Borrowing Limit Reached");
                    return;
                }

                // Save the record and mark the copy as borrowed together (both or neither).
                // Return_Date is left empty on purpose: it is filled in when the book comes back.
                using (SqlTransaction tran = con.BeginTransaction())
                {
                    // Has this user already got a copy of this book and not returned it yet?
                    using (SqlCommand checkDupCmd = new SqlCommand(@"SELECT COUNT(*)
                                        FROM TBL_Records r
                                        INNER JOIN TBL_Book_Copies cp ON r.Copy_ID = cp.Copy_ID
                                        WHERE r.User_ID = @UserID
                                          AND cp.Book_ID = @BookID
                                          AND r.Return_Date IS NULL
                                          AND r.Is_Lost = 0", con, tran))
                    {
                        checkDupCmd.Parameters.AddWithValue("@UserID", currentUserId);
                        checkDupCmd.Parameters.AddWithValue("@BookID", _bookId);
                        int alreadyBorrowedCount = Convert.ToInt32(checkDupCmd.ExecuteScalar());

                        if (alreadyBorrowedCount > 0)
                        {
                            tran.Rollback();
                            MessageBox.Show("This student has already borrowed a copy of this book and hasn't returned it yet.\n\n" +
                                            "Students are only allowed to borrow 1 copy of the same book at a time.",
                                            "Borrow Limit Reached", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    // Lock and pick an available copy atomically
                    object copyObj;
                    using (SqlCommand availCmd = new SqlCommand(
                        "SELECT TOP 1 Copy_ID FROM TBL_Book_Copies WITH (UPDLOCK, ROWLOCK) WHERE Book_ID = @BookID AND Status = 'Available'",
                        con, tran))
                    {
                        availCmd.Parameters.AddWithValue("@BookID", _bookId);
                        copyObj = availCmd.ExecuteScalar();
                    }

                    if (copyObj == null)
                    {
                        tran.Rollback();
                        MessageBox.Show("No available copies of this book left to borrow!", "Out of Stock");
                        return;
                    }

                    int copyId = Convert.ToInt32(copyObj);

                    using (SqlCommand insertCmd = new SqlCommand(
                        "INSERT INTO TBL_Records (User_ID, Copy_ID, Borrow_Date, Due_Date) VALUES (@UID, @CID, @BDate, @DDate)",
                        con, tran))
                    {
                        insertCmd.Parameters.AddWithValue("@UID", currentUserId);
                        insertCmd.Parameters.AddWithValue("@CID", copyId);
                        insertCmd.Parameters.AddWithValue("@BDate", borrowDate.Date);
                        insertCmd.Parameters.AddWithValue("@DDate", dueDate.Date);
                        insertCmd.ExecuteNonQuery();
                    }

                    using (SqlCommand copyCmd = new SqlCommand(
                        "UPDATE TBL_Book_Copies SET Status = 'Borrowed' WHERE Copy_ID = @CID", con, tran))
                    {
                        copyCmd.Parameters.AddWithValue("@CID", copyId);
                        copyCmd.ExecuteNonQuery();
                    }

                    tran.Commit();
                }

                saved = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not save the borrow record:\n" + ex.Message, "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (con.State != ConnectionState.Closed) con.Close();
            }

            if (saved)
            {
                MessageBox.Show("Book borrowed successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        // Type part of a name (e.g. "Juan") and the list shrinks to every name that CONTAINS it.
        private void cmbUserName_TextUpdate(object sender, EventArgs e)
        {
            if (_filteringUsers) return;

            DataView view = cmbUserName.DataSource as DataView;
            if (view == null) return;

            _filteringUsers = true;
            try
            {
                string text = cmbUserName.Text;
                int pos = cmbUserName.SelectionStart;

                // escape characters that have a special meaning inside a RowFilter LIKE
                string safe = text.Replace("'", "''")
                                  .Replace("[", "[[]")
                                  .Replace("%", "[%]")
                                  .Replace("*", "[*]");

                view.RowFilter = "FullName LIKE '%" + safe + "%'";

                // Changing the filter makes the combo box quietly select the first match.
                // Clear that, so a borrower is only chosen when the user actually clicks one.
                cmbUserName.SelectedIndex = -1;

                cmbUserName.DroppedDown = view.Count > 0;
                Cursor.Current = Cursors.Default;   // the mouse pointer disappears otherwise

                cmbUserName.Text = text;
                cmbUserName.SelectionStart = pos;
                cmbUserName.SelectionLength = 0;
            }
            finally
            {
                _filteringUsers = false;
            }
        }

        private void cmbUserName_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

    }
}
