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
            try
            {
                con.Open();

                string query = @"SELECT 
                            u.Student_ID, 
                            (u.LastName + ', ' + u.FirstName) AS [Borrower Name], 
                            r.Record_ID,
                            b.Title AS [Book Title], 
                            r.Borrow_Date AS [Borrow Date], 
                            r.Due_Date AS [Due Date], 
                            r.Return_Date AS [Return Date],
                            CASE
                                WHEN r.Return_Date IS NOT NULL AND r.Is_Lost = 1 THEN 'Lost (Returned)'
                                WHEN r.Return_Date IS NOT NULL THEN 'Returned'
                                WHEN r.Is_Lost = 1 OR c.Status = 'Lost' THEN 'Lost'
                                WHEN r.Due_Date < CAST(GETDATE() AS DATE) THEN 'Overdue'
                                ELSE 'Borrowed'
                            END AS [Status],
                            r.Return_Notes
                         FROM TBL_Records r
                         INNER JOIN TBL_Users u ON r.User_ID = u.User_ID
                         INNER JOIN TBL_Book_Copies c ON r.Copy_ID = c.Copy_ID
                         INNER JOIN TBL_Books b ON c.Book_ID = b.Book_ID 
                         ORDER BY CASE WHEN r.Return_Date IS NULL THEN 0 ELSE 1 END,
                                  r.Borrow_Date DESC, r.Record_ID DESC";

                cmd.CommandText = query;
                cmd.Parameters.Clear();

                SqlDataAdapter da = new SqlDataAdapter(cmd);
                DataTable dt = new DataTable();
                da.Fill(dt);

                dgvRecords.DataSource = dt;

                dgvRecords.MultiSelect = false;
            dgvRecords.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

                // Date formats
                dgvRecords.Columns["Borrow Date"].DefaultCellStyle.Format = "dd/MM/yy";
                dgvRecords.Columns["Due Date"].DefaultCellStyle.Format = "dd/MM/yy";
                dgvRecords.Columns["Return Date"].DefaultCellStyle.Format = "dd/MM/yy";
                dgvRecords.Columns["Return Date"].DefaultCellStyle.NullValue = "-";

                // Hide the internal columns and shorten the long header
                dgvRecords.Columns["Record_ID"].Visible = false;
                dgvRecords.Columns["Return_Notes"].Visible = false;   // shown as a tooltip instead
                dgvRecords.Columns["Student_ID"].HeaderText = "ID";

                dgvRecords.Columns["Student_ID"].MinimumWidth = 80;
                dgvRecords.Columns["Borrower Name"].MinimumWidth = 150;
                dgvRecords.Columns["Book Title"].MinimumWidth = 180;
                dgvRecords.Columns["Borrow Date"].MinimumWidth = 120;
                dgvRecords.Columns["Due Date"].MinimumWidth = 110;
                dgvRecords.Columns["Return Date"].MinimumWidth = 120;
                dgvRecords.Columns["Status"].MinimumWidth = 130;
                dgvRecords.Columns["Student_ID"].FillWeight = 70;
                dgvRecords.Columns["Borrower Name"].FillWeight = 150;
                dgvRecords.Columns["Book Title"].FillWeight = 190;
                dgvRecords.Columns["Borrow Date"].FillWeight = 90;
                dgvRecords.Columns["Due Date"].FillWeight = 90;
                dgvRecords.Columns["Return Date"].FillWeight = 100;
                dgvRecords.Columns["Status"].FillWeight = 100;
            }
            finally
            {
                if (con.State != ConnectionState.Closed) con.Close();
            }
        }
        private formMainLibary _mainForm;

        public formRecords(formMainLibary mainForm)
        {
            InitializeComponent();
            Theme.Apply(this);

            dgvRecords.MultiSelect = false;
            dgvRecords.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvRecords.CellToolTipTextNeeded += dgvRecords_CellToolTipTextNeeded;
            dgvRecords.SelectionChanged += dgvRecords_SelectionChanged;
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
            RoundButton.roundbutton(this);
        }

        private void formRecords_Load(object sender, EventArgs e)
        {
            LayoutFill();
            LoadTransactionRecords();
            UpdateActionButtons();
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void dgvRecords_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
        }

        // Hovering a returned-lost-book row shows what the librarian wrote about how it came back
        private void dgvRecords_CellToolTipTextNeeded(object sender, DataGridViewCellToolTipTextNeededEventArgs e)
        {
            if (e.RowIndex < 0) return;
            object notes = dgvRecords.Rows[e.RowIndex].Cells["Return_Notes"].Value;
            if (notes != null && notes != DBNull.Value && notes.ToString() != "")
            {
                e.ToolTipText = "Return details: " + notes.ToString();
            }
        }

        private static string StatusOf(DataGridViewRow row)
        {
            object v = row.Cells["Status"].Value;
            return (v == null || v == DBNull.Value) ? null : v.ToString();
        }

        // The record is KEPT: we only stamp today's date in Return_Date and free the copy.
        // If the book had been lost, the librarian first types how it was returned.
        private void btnReturned_Click(object sender, EventArgs e)
        {
            if (dgvRecords.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a record from the list first.", "Selection Required");
                return;
            }

            DataGridViewRow row = dgvRecords.SelectedRows[0];
            int recordId = Convert.ToInt32(row.Cells["Record_ID"].Value);
            string bookTitle = row.Cells["Book Title"].Value.ToString();
            string status = StatusOf(row);

            if (status == "Returned" || status == "Lost (Returned)")
            {
                MessageBox.Show("This book was already returned.", "Already Returned");
                resetButtons();
                return;
            }

            bool wasLost = (status == "Lost");
            string details = null;

            if (wasLost)
            {
                using (ReturnDetailsForm dlg = new ReturnDetailsForm(bookTitle))
                {
                    if (dlg.ShowDialog() != DialogResult.OK) return;   // cancelled - change nothing
                    details = dlg.Details;
                }
            }

            try
            {
                con.Open();
                using (SqlTransaction tran = con.BeginTransaction())
                {
                    int copyId;
                    using (SqlCommand getCmd = new SqlCommand(
                        "SELECT Copy_ID FROM TBL_Records WHERE Record_ID = @RID AND Return_Date IS NULL", con, tran))
                    {
                        getCmd.Parameters.AddWithValue("@RID", recordId);
                        object result = getCmd.ExecuteScalar();
                        if (result == null)
                        {
                            tran.Rollback();
                            MessageBox.Show("This book was already returned.", "Already Returned");
                        }
                        else
                        {
                            copyId = Convert.ToInt32(result);

                            // the copy goes back on the shelf
                            using (SqlCommand copyCmd = new SqlCommand(
                                "UPDATE TBL_Book_Copies SET Status = 'Available' WHERE Copy_ID = @CID", con, tran))
                            {
                                copyCmd.Parameters.AddWithValue("@CID", copyId);
                                copyCmd.ExecuteNonQuery();
                            }

                            // the record stays - it just gets its return date (and the notes, if it was lost)
                            using (SqlCommand recCmd = new SqlCommand(
                                @"UPDATE TBL_Records
                                  SET Return_Date  = CAST(GETDATE() AS DATE),
                                      Return_Notes = @Notes,
                                      Is_Lost      = CASE WHEN @WasLost = 1 THEN 1 ELSE Is_Lost END
                                  WHERE Record_ID = @RID", con, tran))
                            {
                                recCmd.Parameters.AddWithValue("@RID", recordId);
                                recCmd.Parameters.AddWithValue("@WasLost", wasLost ? 1 : 0);
                                recCmd.Parameters.AddWithValue("@Notes", (object)details ?? DBNull.Value);
                                recCmd.ExecuteNonQuery();
                            }

                            tran.Commit();
                            MessageBox.Show(wasLost ? "Lost book returned. The details were saved on its record."
                                                    : "Book returned successfully!", "Success");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not save the return:\n" + ex.Message, "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (con.State != ConnectionState.Closed) con.Close();
            }

            LoadTransactionRecords();
            UpdateActionButtons();
        }

        // The record is kept and flagged Is_Lost, so it can become "Lost (Returned)".
        private void btnLostBook_Click(object sender, EventArgs e)
        {
            if (dgvRecords.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a record from the list first.", "Selection Required");
                return;
            }

            DataGridViewRow row = dgvRecords.SelectedRows[0];
            int recordId = Convert.ToInt32(row.Cells["Record_ID"].Value);
            string bookTitle = row.Cells["Book Title"].Value.ToString();
            string status = StatusOf(row);

            if (status != "Borrowed" && status != "Overdue")
            {
                MessageBox.Show("Only a book that is currently borrowed can be marked as lost.", "Cannot Mark as Lost");
                resetButtons();
                return;
            }

            if (MessageBox.Show("Mark \"" + bookTitle + "\" as lost?", "Confirm Lost Book",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                con.Open();
                using (SqlTransaction tran = con.BeginTransaction())
                {
                    int changed;

                    // the copy is no longer available / borrowed
                    using (SqlCommand copyCmd = new SqlCommand(
                        @"UPDATE TBL_Book_Copies SET Status = 'Lost'
                          WHERE Copy_ID = (SELECT Copy_ID FROM TBL_Records
                                           WHERE Record_ID = @RID AND Return_Date IS NULL)", con, tran))
                    {
                        copyCmd.Parameters.AddWithValue("@RID", recordId);
                        changed = copyCmd.ExecuteNonQuery();
                    }

                    if (changed == 0)
                    {
                        tran.Rollback();
                        MessageBox.Show("This record is already closed, so it can't be marked as lost.", "Cannot Mark as Lost");
                    }
                    else
                    {
                        // flag the record itself (its due date and borrower history stay as they were)
                        using (SqlCommand recCmd = new SqlCommand(
                            "UPDATE TBL_Records SET Is_Lost = 1 WHERE Record_ID = @RID AND Return_Date IS NULL", con, tran))
                        {
                            recCmd.Parameters.AddWithValue("@RID", recordId);
                            recCmd.ExecuteNonQuery();
                        }

                        tran.Commit();
                        MessageBox.Show("Book marked as Lost. The borrower's record has been kept.", "Status Updated");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not mark the book as lost:\n" + ex.Message, "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (con.State != ConnectionState.Closed) con.Close();
            }

            LoadTransactionRecords();
            UpdateActionButtons();
        }

        private void UpdateActionButtons()
        {
            if (dgvRecords.CurrentRow == null || dgvRecords.SelectedRows.Count == 0)
            {
                resetButtons();
                return;
            }

            string status = StatusOf(dgvRecords.CurrentRow);
            bool stillOut = (status == "Borrowed" || status == "Overdue");

            btnReturned.Enabled = stillOut || status == "Lost";   // Lost books can come back too
            btnLostBook.Enabled = stillOut;                       // can't lose a book twice
        }

        private void dgvRecords_SelectionChanged(object sender, EventArgs e)
        {
            UpdateActionButtons();
        }

        private void dgvRecords_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;   // clicked a column header
            UpdateActionButtons();
        }
    }
}
