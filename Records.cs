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
   
    public partial class formRecords : Form
    {
        string connectionString = Db.ConnectionString;
        SqlConnection con;
        SqlCommand cmd;

        private void resetButtons()
        {
            btnReturned.Enabled = false;
            btnLostBook.Enabled = false;
        }
        private void LoadTransactionRecords()
        {
           
                con.Open();

                
                string query = @"UPDATE c
                                SET c.Status = 'Overdue'
                                FROM TBL_Book_Copies c
                                INNER JOIN TBL_Records r ON c.Copy_ID = r.Copy_ID
                                WHERE c.Status = 'Borrowed'
                                AND r.Return_Date < CAST(GETDATE() AS DATE);
                            
                            SELECT 
                            u.Student_ID, 
                            (u.LastName + ', ' + u.FirstName) AS [Borrower Name], 
                            r.Record_ID,
                            b.Title AS [Book Title], 
                            r.Borrow_Date AS [Borrow Date], 
                            r.Return_Date AS [Due Date], 
                            CASE 
                            WHEN c.Status = 'Borrowed' AND r.Return_Date < CAST(GETDATE() AS DATE) THEN 'Overdue'
                            ELSE c.Status
                         END AS [Status]
                         FROM TBL_Records r
                         INNER JOIN TBL_Users u ON r.User_ID = u.User_ID
                         INNER JOIN TBL_Book_Copies c ON r.Copy_ID = c.Copy_ID
                         INNER JOIN TBL_Books b ON c.Book_ID = b.Book_ID 
                         WHERE c.Status IN ('Borrowed', 'Overdue', 'Lost')
                         ORDER BY r.Borrow_Date DESC";

                cmd.CommandText = query;

                SqlDataAdapter da = new SqlDataAdapter(cmd);
                DataTable dt = new DataTable();
                da.Fill(dt);


                dgvRecords.DataSource = dt;

            if (dgvRecords.Columns["Borrow Date"] != null)
            {
                dgvRecords.Columns["Borrow Date"].DefaultCellStyle.Format = "dd/MM/yy";
            }

            if (dgvRecords.Columns["Due Date"] != null)
            {
                dgvRecords.Columns["Due Date"].DefaultCellStyle.Format = "dd/MM/yy";
            }

                dgvRecords.Columns["Record_ID"].Visible = false;
            dgvRecords.Columns["Student_ID"].HeaderText = "School_ID";
            dgvRecords.Columns["Borrower Name"].FillWeight = 180;
                dgvRecords.Columns["Book Title"].FillWeight = 220;
                dgvRecords.Columns["Borrow Date"].FillWeight = 110;
                dgvRecords.Columns["Due Date"].FillWeight = 110;
                dgvRecords.Columns["Status"].FillWeight = 90;

            con.Close();
        
        }
        private formMainLibary _mainForm;

        public formRecords(formMainLibary mainForm)
        {
            InitializeComponent();
            Theme.Apply(this);

            dgvRecords.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            this.Resize += (s, e) => LayoutFill();

            con = new SqlConnection(connectionString);
            cmd = new SqlCommand();
            cmd.Connection = con;
            _mainForm = mainForm;
        }

        // Positions every control from the page's CURRENT size, so the page fills the window
        private void LayoutFill()
        {
            int W = ClientSize.Width, H = ClientSize.Height;
            if (W <= 0 || H <= 0) return;
            const int pad = 24, gap = 16, bw = 135, bh = 48;

            // buttons in one row along the bottom: Returned, Lost Book on the left, Back on the right
            int btnTop = H - pad - bh;
            btnReturned.SetBounds(pad, btnTop, bw, bh);
            btnLostBook.SetBounds(pad + bw + gap, btnTop, bw, bh);
            btnBack.SetBounds(W - pad - bw, btnTop, bw, bh);

            // grid takes everything above them
            dgvRecords.SetBounds(pad, pad, W - 2 * pad, Math.Max(80, btnTop - 12 - pad));
        }

        private void formRecords_Load(object sender, EventArgs e)
        {
            RoundButton.roundbutton(this);
            LayoutFill();
            LoadTransactionRecords();
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void dgvRecords_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
        }

        private void btnReturned_Click(object sender, EventArgs e)
        {
            
            DataGridViewRow row = dgvRecords.SelectedRows[0];
            string studentID = row.Cells["Student_ID"].Value.ToString();
            string bookTitle = row.Cells["Book Title"].Value.ToString();

           
                con.Open();

            int recordId = Convert.ToInt32(dgvRecords.CurrentRow.Cells["Record_ID"].Value);

            string getCopyQuery = "SELECT Copy_ID FROM TBL_Records WHERE Record_ID = @RID";
            cmd = new SqlCommand(getCopyQuery, con);
            cmd.Parameters.AddWithValue("@RID", recordId);
            int copyId = Convert.ToInt32(cmd.ExecuteScalar());

            string updateCopyQuery = "UPDATE TBL_Book_Copies SET Status = 'Available' WHERE Copy_ID = @CID";
            cmd = new SqlCommand(updateCopyQuery, con);
            cmd.Parameters.AddWithValue("@CID", copyId);
            cmd.ExecuteNonQuery();

            cmd.CommandText = @"DELETE FROM TBL_Records 
                             WHERE  Record_ID = @RID";
            cmd.Parameters.AddWithValue("@RID", recordId);
            cmd.ExecuteNonQuery();

            MessageBox.Show("Book returned successfully! Record cleared.", "Success");
            con.Close();

            /* 
                cmd.CommandText = @"UPDATE TBL_Book_Copies 
                             SET Status = 'Available' 
                             WHERE Copy_ID = (
                                 SELECT TOP 1 r.Copy_ID 
                                 FROM TBL_Records r
                                 INNER JOIN TBL_Users u ON r.User_ID = u.User_ID
                                 INNER JOIN TBL_Book_Copies c ON r.Copy_ID = c.Copy_ID
                                 INNER JOIN TBL_Books b ON c.Book_ID = b.Book_ID
                                 WHERE u.student_id = @StudentID AND b.Title = @BookTitle)";
                 cmd.Parameters.Clear();
                 cmd.Parameters.AddWithValue("@StudentID", studentID);
                 cmd.Parameters.AddWithValue("@BookTitle", bookTitle);
                 cmd.ExecuteNonQuery();


                 cmd.CommandText = @"DELETE FROM TBL_Records 
                             WHERE  Record_ID = @RID";
            cmd.Parameters.AddWithValue("@RID", recordId);
            cmd.ExecuteNonQuery();

                 MessageBox.Show("Book returned successfully! Record cleared.", "Success");

                 con.Close();
            */
            LoadTransactionRecords();
                resetButtons();

        }

        private void btnLostBook_Click(object sender, EventArgs e)
        {
            if (dgvRecords.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a record from the list first.", "Selection Required");
                return;
            }
            DataGridViewRow row = dgvRecords.SelectedRows[0];
            string studentID = row.Cells["Student_ID"].Value.ToString();
            string bookTitle = row.Cells["Book Title"].Value.ToString();

            
                con.Open();

                
                cmd.CommandText = @"UPDATE TBL_Book_Copies 
                            SET Status = 'Lost' 
                            WHERE Copy_ID = (
                                SELECT TOP 1 r.Copy_ID 
                                FROM TBL_Records r
                                INNER JOIN TBL_Users u ON r.User_ID = u.User_ID
                                INNER JOIN TBL_Book_Copies c ON r.Copy_ID = c.Copy_ID
                                INNER JOIN TBL_Books b ON c.Book_ID = b.Book_ID
                                WHERE u.student_id = @StudentID AND b.Title = @BookTitle)";
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@StudentID", studentID);
                cmd.Parameters.AddWithValue("@BookTitle", bookTitle);
                cmd.ExecuteNonQuery();

                
                cmd.CommandText = @"UPDATE TBL_Records 
                            SET Return_Date = NULL 
                            WHERE User_ID = (SELECT User_ID FROM TBL_Users WHERE student_id = @StudentID)
                            AND Copy_ID = (
                                SELECT TOP 1 c.Copy_ID 
                                FROM TBL_Book_Copies c
                                INNER JOIN TBL_Books b ON c.Book_ID = b.Book_ID
                                WHERE b.Title = @BookTitle)";
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@StudentID", studentID);
                cmd.Parameters.AddWithValue("@BookTitle", bookTitle);
                cmd.ExecuteNonQuery();

                MessageBox.Show("Book marked as Lost. Due date removed, borrower history retained.", "Status Updated");
            
                con.Close();
                LoadTransactionRecords();
                resetButtons();

        }

        private void dgvRecords_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            btnReturned.Enabled = true;
            btnLostBook.Enabled = true;
        }
    }
    }

