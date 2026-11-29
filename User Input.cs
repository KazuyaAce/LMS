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
            con.Open();
            cmd.CommandText = "SELECT User_ID, LastName + ', ' + FirstName AS [FullName] FROM TBL_Users ORDER BY LastName ASC";
            SqlDataAdapter adapter = new SqlDataAdapter(cmd);
            DataTable dt = new DataTable();
            adapter.Fill(dt);

            cmbUserName.DataSource = dt;
            cmbUserName.DisplayMember = "FullName";
            cmbUserName.ValueMember = "User_ID";
            cmbUserName.SelectedIndex = -1;

            con.Close();
        }
        public Form1(string bookTitle)
        {
            InitializeComponent();
            Theme.Apply(this);
            con = new SqlConnection(connectionString);
            cmd = new SqlCommand();
            cmd.Connection = con;

            tbxBookSelect.Text = bookTitle;
            tbxBookSelect.ReadOnly = true;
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
            DateTime returnDate = CalculateDueDate(borrowDate, 3);

            if (cmbUserName.SelectedIndex == -1 || cmbUserName.SelectedValue == null)
            {
                MessageBox.Show("Please select a valid borrower name from the list.", "Missing Selection");
                return;
            }

            con.Open();

            // Check how many books the user has currently borrowed
            int currentUserId = Convert.ToInt32(cmbUserName.SelectedValue);

            cmd.CommandText = @"Select COUNT(*) FROM TBL_Records r INNER JOIN TBL_Book_Copies c ON r.Copy_ID = c.Copy_ID WHERE User_ID = @UID AND c.Status = 'Borrowed'";
            cmd.Parameters.AddWithValue("@UID", currentUserId);
            int borrowedCount = Convert.ToInt32(cmd.ExecuteScalar());

            if (borrowedCount >= 3)
            {
                MessageBox.Show("This user has already borrowed the maximum number of books allowed (3).", "Borrowing Limit Reached");
                con.Close();
                return;
            }
            // Get the Book_ID based on the selected book title
            cmd.CommandText = "SELECT Book_ID FROM TBL_Books WHERE Title = @BookTitle";
            cmd.Parameters.Clear();
            cmd.Parameters.AddWithValue("@BookTitle", tbxBookSelect.Text);
            int bookId = Convert.ToInt32(cmd.ExecuteScalar());
            // Check if there are available copies of the book
            cmd.CommandText = "SELECT TOP 1 Copy_ID FROM TBL_Book_Copies WHERE Book_ID = @BookID AND Status = 'Available'";
            cmd.Parameters.Clear();
            cmd.Parameters.AddWithValue("@BookID", bookId);
            object copyObj = cmd.ExecuteScalar();
            // If no available copies, show message and exit
            if (copyObj == null)
            {
                MessageBox.Show("No available copies of this book left to borrow!", "Out of Stock");
                con.Close();
                return;
            }
            // Check if the user has already borrowed a copy of this book and hasn't returned it yet
            string checkQuery = @"SELECT COUNT(*) 
                              FROM TBL_Records r
                              INNER JOIN TBL_Book_Copies cp ON r.Copy_ID = cp.Copy_ID
                              WHERE r.User_ID = @UserID 
                                AND cp.Book_ID = @BookID 
                                AND Status = 'Borrowed'";

            cmd = new SqlCommand(checkQuery, con);
            cmd.Parameters.AddWithValue("@UserID", currentUserId);
            cmd.Parameters.AddWithValue("@BookID", bookId);
            int alreadyBorrowedCount = Convert.ToInt32(cmd.ExecuteScalar());

            if (alreadyBorrowedCount > 0)
            {
                MessageBox.Show("This student has already borrowed a copy of this book and hasn't returned it yet.\n\n" +
                                "Students are only allowed to borrow 1 copy of the same book at a time.",
                                "Borrow Limit Reached", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                con.Close();
                return;
            }
            string insertRecordQuery = "INSERT INTO TBL_Records (User_ID, Copy_ID, Borrow_Date, Return_Date, Status) ...";

            int copyId = Convert.ToInt32(copyObj);

            cmd.CommandText = "INSERT INTO TBL_Records (User_ID, Copy_ID, Borrow_Date, Return_Date) VALUES (@UID, @CID, @BDate, @RDate)";
            cmd.Parameters.Clear();
            cmd.Parameters.AddWithValue("@UID", currentUserId);
            cmd.Parameters.AddWithValue("@CID", copyId);
            cmd.Parameters.AddWithValue("@BDate", borrowDate);
            cmd.Parameters.AddWithValue("@RDate", returnDate);
            cmd.ExecuteNonQuery();

            cmd.CommandText = "UPDATE TBL_Book_Copies SET Status = 'Borrowed' WHERE Copy_ID = @CID";
            cmd.Parameters.Clear();
            cmd.Parameters.AddWithValue("@CID", copyId);
            cmd.ExecuteNonQuery();


            MessageBox.Show("Book borrowed successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
            con.Close();


        }

        private void cmbUserName_SelectedIndexChanged(object sender, EventArgs e)
        {

        }
    }
}
