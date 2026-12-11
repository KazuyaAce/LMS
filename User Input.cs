using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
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

        private sealed class UserOption
        {
            public int UserId { get; set; }
            public string StudentId { get; set; }
            public string FullName { get; set; }
            public override string ToString() { return FullName; }
        }

        public sealed class BorrowBookItem
        {
            public int BookId { get; }
            public string Title { get; }

            public BorrowBookItem(int bookId, string title)
            {
                BookId = bookId;
                Title = title;
            }
        }

        // stops the TextUpdate handler from re-triggering itself while it rebuilds the list
        private bool _filteringUsers = false;
        private readonly List<BorrowBookItem> _selectedBooks = new List<BorrowBookItem>();
        private readonly List<UserOption> _allUsers = new List<UserOption>();

        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct COMBOBOXINFO
        {
            public int cbSize;
            public RECT rcItem;
            public RECT rcButton;
            public int stateButton;
            public IntPtr hwndCombo;
            public IntPtr hwndEdit;
            public IntPtr hwndList;
        }

        [DllImport("user32.dll")]
        private static extern bool GetComboBoxInfo(IntPtr hwndCombo, ref COMBOBOXINFO info);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        private void ResizeDropDownList(int itemCount)
        {
            if (itemCount <= 0 || !cmbUserName.IsHandleCreated) return;

            COMBOBOXINFO info = new COMBOBOXINFO();
            info.cbSize = Marshal.SizeOf(typeof(COMBOBOXINFO));
            if (!GetComboBoxInfo(cmbUserName.Handle, ref info) || info.hwndList == IntPtr.Zero) return;

            RECT rc;
            if (!GetWindowRect(info.hwndList, out rc)) return;

            int visibleRows = Math.Min(itemCount, cmbUserName.MaxDropDownItems);
            int listHeight = visibleRows * cmbUserName.ItemHeight + 2;
            SetWindowPos(info.hwndList, IntPtr.Zero, 0, 0, rc.Right - rc.Left, listHeight,
                SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE);
        }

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
                cmd.CommandText = "SELECT User_ID, ISNULL(Student_ID, '') AS [Student_ID], ISNULL(LastName, '') + ', ' + ISNULL(FirstName, '') AS [FullName] FROM TBL_Users ORDER BY LastName ASC";
                _allUsers.Clear();
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        _allUsers.Add(new UserOption
                        {
                            UserId = Convert.ToInt32(reader["User_ID"]),
                            StudentId = Convert.ToString(reader["Student_ID"]),
                            FullName = Convert.ToString(reader["FullName"])
                        });
                    }
                }

                cmbUserName.BeginUpdate();
                try
                {
                    cmbUserName.Items.Clear();
                    cmbUserName.Items.AddRange(_allUsers.ToArray());
                    cmbUserName.SelectedIndex = -1;
                }
                finally
                {
                    cmbUserName.EndUpdate();
                }
                tbxBorrowerID.Clear();
            }
            finally
            {
                if (con.State != ConnectionState.Closed) con.Close();
            }
        }
        public Form1(int bookId, string bookTitle)
            : this(new[] { new BorrowBookItem(bookId, bookTitle) })
        {
        }

        public Form1(IEnumerable<BorrowBookItem> selectedBooks)
        {
            InitializeComponent();
            Theme.Apply(this);
            con = new SqlConnection(connectionString);
            cmd = new SqlCommand();
            cmd.Connection = con;

            if (selectedBooks != null)
            {
                foreach (BorrowBookItem item in selectedBooks)
                {
                    if (item != null) _selectedBooks.Add(item);
                }
            }

            tbxBookSelect.Enabled = true;
            tbxBookSelect.ReadOnly = true;
            tbxBookSelect.TabStop = false;
            tbxBorrowerID.ReadOnly = true;

            if (_selectedBooks.Count <= 1)
            {
                tbxBookSelect.Text = _selectedBooks.Count == 1 ? _selectedBooks[0].Title : string.Empty;
            }
            else
            {
                lblBookSelect.Text = "Books Selected:";
                tbxBookSelect.Multiline = true;
                tbxBookSelect.ScrollBars = ScrollBars.Vertical;
                tbxBookSelect.Text = string.Join(Environment.NewLine,
                    _selectedBooks.Select((b, i) => (i + 1) + ". " + b.Title));

                int targetHeight = Math.Min(90, 12 + _selectedBooks.Count * 20);
                int extra = Math.Max(0, targetHeight - tbxBookSelect.Height);
                if (extra > 0)
                {
                    tbxBookSelect.Height += extra;
                    lblFirstName.Top += extra;
                    cmbUserName.Top += extra;
                    lblBorrowerID.Top += extra;
                    tbxBorrowerID.Top += extra;
                    btnCancel.Top += extra;
                    btnSubmit.Top += extra;
                    ClientSize = new Size(ClientSize.Width, ClientSize.Height + extra);
                }
            }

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
            if (_selectedBooks.Count == 0)
            {
                MessageBox.Show("No books were selected to borrow.", "Missing Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_selectedBooks.Count > 3)
            {
                MessageBox.Show("You can only borrow up to 3 books at a time.", "Selection Limit Reached", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DateTime borrowDate = DateTime.Now;
            DateTime dueDate = CalculateDueDate(borrowDate, 3);

            UserOption selectedUser = cmbUserName.SelectedItem as UserOption;
            if (selectedUser == null || !string.Equals(cmbUserName.Text, selectedUser.FullName, StringComparison.Ordinal))
            {
                MessageBox.Show("Please select a valid borrower name from the list.", "Missing Selection");
                return;
            }

            int currentUserId = selectedUser.UserId;
            bool saved = false;

            try
            {
                con.Open();

                // Save all selected borrow records and mark their copies as borrowed together.
                // Return_Date is left empty on purpose: it is filled in when the book comes back.
                using (SqlTransaction tran = con.BeginTransaction())
                {
                    // Check if the user has already borrowed any of the selected books and not returned it yet
                    List<string> alreadyBorrowed = new List<string>();
                    foreach (BorrowBookItem book in _selectedBooks)
                    {
                        using (SqlCommand checkDupCmd = new SqlCommand(@"SELECT COUNT(*)
                                            FROM TBL_Records r
                                            INNER JOIN TBL_Book_Copies cp ON r.Copy_ID = cp.Copy_ID
                                            WHERE r.User_ID = @UserID
                                              AND cp.Book_ID = @BookID
                                              AND r.Return_Date IS NULL
                                              AND r.Is_Lost = 0", con, tran))
                        {
                            checkDupCmd.Parameters.AddWithValue("@UserID", currentUserId);
                            checkDupCmd.Parameters.AddWithValue("@BookID", book.BookId);
                            if (Convert.ToInt32(checkDupCmd.ExecuteScalar()) > 0)
                            {
                                alreadyBorrowed.Add(book.Title);
                            }
                        }
                    }

                    if (alreadyBorrowed.Count > 0)
                    {
                        tran.Rollback();
                        string dupMessage = alreadyBorrowed.Count == 1
                            ? "This user has already borrowed \"" + alreadyBorrowed[0] + "\" and hasn't returned it yet.\n\n" +
                              "Borrowers are only allowed to borrow 1 copy of the same book at a time."
                            : "This user has already borrowed these books and hasn't returned them yet:\n- " +
                              string.Join("\n- ", alreadyBorrowed) +
                              "\n\nBorrowers are only allowed to borrow 1 copy of the same book at a time.";
                        MessageBox.Show(dupMessage, "Already Borrowed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // How many books does this user still have? (not returned, not lost)
                    int borrowedCount;
                    using (SqlCommand countCmd = new SqlCommand(
                        @"SELECT COUNT(*) FROM TBL_Records
                          WHERE User_ID = @UID AND Return_Date IS NULL AND Is_Lost = 0", con, tran))
                    {
                        countCmd.Parameters.AddWithValue("@UID", currentUserId);
                        borrowedCount = Convert.ToInt32(countCmd.ExecuteScalar());
                    }

                    if (borrowedCount >= 3)
                    {
                        tran.Rollback();
                        MessageBox.Show("This user has already borrowed the maximum number of books allowed (3).",
                                        "Borrowing Limit Reached", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    if (borrowedCount + _selectedBooks.Count > 3)
                    {
                        tran.Rollback();
                        int remaining = 3 - borrowedCount;
                        MessageBox.Show("This user already has " + borrowedCount + " borrowed book(s) and can only borrow " +
                                        remaining + " more (maximum of 3 total).\n\nYou selected " + _selectedBooks.Count + " book(s).",
                                        "Borrowing Limit Reached", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    foreach (BorrowBookItem book in _selectedBooks)
                    {
                        // Lock and pick an available copy atomically
                        object copyObj;
                        using (SqlCommand availCmd = new SqlCommand(
                            "SELECT TOP 1 Copy_ID FROM TBL_Book_Copies WITH (UPDLOCK, ROWLOCK) WHERE Book_ID = @BookID AND Status = 'Available'",
                            con, tran))
                        {
                            availCmd.Parameters.AddWithValue("@BookID", book.BookId);
                            copyObj = availCmd.ExecuteScalar();
                        }

                        if (copyObj == null)
                        {
                            tran.Rollback();
                            MessageBox.Show("No available copies of \"" + book.Title + "\" left to borrow!", "Out of Stock");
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
                string successMsg = _selectedBooks.Count == 1
                    ? "Book borrowed successfully."
                    : _selectedBooks.Count + " books borrowed successfully.";
                MessageBox.Show(successMsg, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        // Type part of a name (e.g. "Juan") and the list shrinks to every name that CONTAINS it.
        private void cmbUserName_TextUpdate(object sender, EventArgs e)
        {
            if (_filteringUsers) return;

            _filteringUsers = true;
            try
            {
                string text = cmbUserName.Text;
                int pos = cmbUserName.SelectionStart;

                List<UserOption> matches = new List<UserOption>();
                foreach (UserOption user in _allUsers)
                {
                    if (string.IsNullOrEmpty(text) ||
                        user.FullName.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        matches.Add(user);
                    }
                }

                // Close before clearing items so WinForms doesn't close an open empty ComboLBox.
                if (matches.Count == 0 && cmbUserName.DroppedDown)
                    cmbUserName.DroppedDown = false;

                cmbUserName.BeginUpdate();
                try
                {
                    cmbUserName.Items.Clear();
                    if (matches.Count > 0)
                        cmbUserName.Items.AddRange(matches.ToArray());
                }
                finally
                {
                    cmbUserName.EndUpdate();
                }

                if (matches.Count > 0)
                {
                    if (!cmbUserName.DroppedDown)
                        cmbUserName.DroppedDown = true;

                    ResizeDropDownList(matches.Count);
                }

                Cursor.Current = Cursors.Default;   // the mouse pointer disappears otherwise

                if (cmbUserName.Text != text)
                    cmbUserName.Text = text;
                cmbUserName.SelectionStart = Math.Min(pos, text.Length);
                cmbUserName.SelectionLength = 0;

                UserOption selected = cmbUserName.SelectedItem as UserOption;
                if (selected != null && string.Equals(text, selected.FullName, StringComparison.Ordinal))
                    tbxBorrowerID.Text = selected.StudentId;
                else
                    tbxBorrowerID.Clear();
            }
            finally
            {
                _filteringUsers = false;
            }
        }

        private void cmbUserName_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_filteringUsers) return;

            UserOption selected = cmbUserName.SelectedItem as UserOption;
            tbxBorrowerID.Text = selected != null ? selected.StudentId : string.Empty;
        }

    }
}
