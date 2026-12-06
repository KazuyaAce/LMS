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
        private bool _suppressFilter = false;
        private formMainLibary _mainForm;

        private void resetButtons()
        {
            btnReturned.Enabled = false;
            btnLostBook.Enabled = false;
            btnUserDetails.Enabled = false;
        }

        private string GetFilterWhereClause()
        {
            string selected = cmbFilter.SelectedItem != null ? cmbFilter.SelectedItem.ToString() : "-All Records-";
            switch (selected)
            {
                case "On-going":
                    return " WHERE r.Return_Date IS NULL";
                case "Completed":
                    return " WHERE r.Return_Date IS NOT NULL";
                case "Borrowed":
                    return " WHERE r.Return_Date IS NULL AND ISNULL(r.Is_Lost, 0) = 0 AND c.Status <> 'Lost' AND (r.Due_Date IS NULL OR r.Due_Date >= CAST(GETDATE() AS DATE))";
                case "Overdue":
                    return " WHERE r.Return_Date IS NULL AND ISNULL(r.Is_Lost, 0) = 0 AND c.Status <> 'Lost' AND r.Due_Date < CAST(GETDATE() AS DATE)";
                case "Lost":
                    return " WHERE r.Return_Date IS NULL AND (ISNULL(r.Is_Lost, 0) = 1 OR c.Status = 'Lost')";
                case "Returned":
                    return " WHERE r.Return_Date IS NOT NULL AND ISNULL(r.Is_Lost, 0) = 0";
                case "Lost (Returned)":
                    return " WHERE r.Return_Date IS NOT NULL AND ISNULL(r.Is_Lost, 0) = 1";
                default:
                    return "";
            }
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
                            r.Return_Notes,
                            u.ContactNumber
                         FROM TBL_Records r
                         INNER JOIN TBL_Users u ON r.User_ID = u.User_ID
                         INNER JOIN TBL_Book_Copies c ON r.Copy_ID = c.Copy_ID
                         INNER JOIN TBL_Books b ON c.Book_ID = b.Book_ID"
                         + GetFilterWhereClause() +
                         @" ORDER BY CASE WHEN r.Return_Date IS NULL THEN 0 ELSE 1 END,
                                  r.Borrow_Date DESC, r.Record_ID DESC";

                cmd.CommandText = query;
                cmd.Parameters.Clear();

                SqlDataAdapter da = new SqlDataAdapter(cmd);
                DataTable dt = new DataTable();
                da.Fill(dt);

                dgvRecords.DataSource = dt;

                dgvRecords.MultiSelect = false;
                dgvRecords.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

                if (dgvRecords.Columns.Contains("DataSelect"))
                {
                    DataGridViewColumn selCol = dgvRecords.Columns["DataSelect"];
                    selCol.DisplayIndex = 0;
                    selCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    selCol.Width = 58;
                    selCol.MinimumWidth = 58;
                    selCol.Resizable = DataGridViewTriState.False;
                }

                // Date formats
                dgvRecords.Columns["Borrow Date"].DefaultCellStyle.Format = "dd/MM/yy";
                dgvRecords.Columns["Due Date"].DefaultCellStyle.Format = "dd/MM/yy";
                dgvRecords.Columns["Return Date"].DefaultCellStyle.Format = "dd/MM/yy";
                dgvRecords.Columns["Return Date"].DefaultCellStyle.NullValue = "-";

                // Hide the internal columns and shorten the long header
                dgvRecords.Columns["Record_ID"].Visible = false;
                dgvRecords.Columns["Return_Notes"].Visible = false;   // shown in Details & tooltip
                dgvRecords.Columns["ContactNumber"].Visible = false;  // shown in Details
                dgvRecords.Columns["Student_ID"].HeaderText = "ID";

                dgvRecords.Columns["Student_ID"].MinimumWidth = 80;
                dgvRecords.Columns["Borrower Name"].MinimumWidth = 150;
                dgvRecords.Columns["Book Title"].MinimumWidth = 180;
                dgvRecords.Columns["Borrow Date"].MinimumWidth = 110;
                dgvRecords.Columns["Due Date"].MinimumWidth = 100;
                dgvRecords.Columns["Return Date"].MinimumWidth = 110;
                dgvRecords.Columns["Status"].MinimumWidth = 120;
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

        public formRecords(formMainLibary mainForm)
        {
            InitializeComponent();
            Theme.Apply(this);

            _suppressFilter = true;
            cmbFilter.Items.Clear();
            cmbFilter.Items.AddRange(new object[]
            {
                "-All Records-",
                "On-going",
                "Completed"
            });
            cmbFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbFilter.SelectedIndex = 0;
            _suppressFilter = false;
            cmbFilter.SelectedIndexChanged += cmbFilter_SelectedIndexChanged;

            dgvRecords.MultiSelect = false;
            dgvRecords.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvRecords.CellToolTipTextNeeded += dgvRecords_CellToolTipTextNeeded;
            dgvRecords.SelectionChanged += dgvRecords_SelectionChanged;
            dgvRecords.CellDoubleClick += dgvRecords_CellDoubleClick;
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

            cmbFilter.Location = new Point(pad, 14);

            // buttons in one row along the bottom: Returned, Lost Book on the left, Details on the right
            int btnTop = H - pad - bh;
            btnReturned.SetBounds(pad, btnTop, bw, bh);
            btnLostBook.SetBounds(pad + bw + gap, btnTop, bw, bh);
            btnUserDetails.SetBounds(W - pad - bw, btnTop, bw, bh);

            // grid takes everything between filter and buttons
            int gridTop = cmbFilter.Bottom + 10;
            dgvRecords.SetBounds(pad, gridTop, W - 2 * pad, Math.Max(80, btnTop - 12 - gridTop));
            RoundButton.roundbutton(this);
        }

        private void formRecords_Load(object sender, EventArgs e)
        {
            LayoutFill();
            LoadTransactionRecords();
            UpdateActionButtons();
        }

        private void cmbFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressFilter) return;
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

        private static bool IsReturnable(string status)
        {
            return status == "Borrowed" || status == "Overdue" || status == "Lost";
        }

        private static bool IsActiveBorrow(string status)
        {
            return status == "Borrowed" || status == "Overdue";
        }

        private List<DataGridViewRow> GetCheckedRows()
        {
            List<DataGridViewRow> checkedRows = new List<DataGridViewRow>();
            if (!dgvRecords.Columns.Contains("DataSelect")) return checkedRows;

            foreach (DataGridViewRow row in dgvRecords.Rows)
            {
                object val = row.Cells["DataSelect"].Value;
                if (val != null && val != DBNull.Value && Convert.ToBoolean(val))
                {
                    checkedRows.Add(row);
                }
            }
            return checkedRows;
        }

        private List<DataGridViewRow> GetTargetRows()
        {
            List<DataGridViewRow> checkedRows = GetCheckedRows();
            if (checkedRows.Count > 0) return checkedRows;

            if (dgvRecords.CurrentRow != null && dgvRecords.SelectedRows.Count > 0)
            {
                return new List<DataGridViewRow> { dgvRecords.CurrentRow };
            }
            return new List<DataGridViewRow>();
        }

        private void ToggleSelectCell(int rowIndex, int columnIndex)
        {
            if (rowIndex < 0 || !dgvRecords.Columns.Contains("DataSelect")) return;
            if (columnIndex != dgvRecords.Columns["DataSelect"].Index) return;

            DataGridViewCell cell = dgvRecords.Rows[rowIndex].Cells["DataSelect"];
            bool current = cell.Value != null && cell.Value != DBNull.Value && Convert.ToBoolean(cell.Value);
            cell.Value = !current;
        }

        // The record is KEPT: we only stamp today's date in Return_Date and free the copy.
        // If any selected book had been lost, the librarian types how it was returned first.
        private void btnReturned_Click(object sender, EventArgs e)
        {
            List<DataGridViewRow> targets = GetTargetRows();
            if (targets.Count == 0)
            {
                MessageBox.Show("Please select at least one record from the list first.", "Selection Required");
                return;
            }

            List<DataGridViewRow> eligible = targets.Where(r => IsReturnable(StatusOf(r))).ToList();
            int skippedCount = targets.Count - eligible.Count;

            if (eligible.Count == 0)
            {
                MessageBox.Show("The selected book(s) were already returned.", "Already Returned");
                UpdateActionButtons();
                return;
            }

            // Collect return details for any lost books BEFORE modifying the database
            Dictionary<int, string> lostReturnNotes = new Dictionary<int, string>();
            bool isBatch = eligible.Count > 1;
            foreach (DataGridViewRow row in eligible)
            {
                if (StatusOf(row) == "Lost")
                {
                    int recordId = Convert.ToInt32(row.Cells["Record_ID"].Value);
                    string bookTitle = Convert.ToString(row.Cells["Book Title"].Value);
                    string borrowerName = Convert.ToString(row.Cells["Borrower Name"].Value);

                    using (ReturnDetailsForm dlg = new ReturnDetailsForm(bookTitle, isBatch ? borrowerName : null))
                    {
                        if (dlg.ShowDialog() != DialogResult.OK) return;   // cancelled - change nothing
                        lostReturnNotes[recordId] = dlg.Details;
                    }
                }
            }

            if (eligible.Count > 1)
            {
                string prompt = "Return " + eligible.Count + " selected book(s)?";
                if (skippedCount > 0)
                    prompt += "\n\n(" + skippedCount + " already-returned record(s) will be skipped.)";
                if (MessageBox.Show(prompt, "Confirm Multiple Returns",
                                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    return;
                }
            }

            int returnedCount = 0;
            int lostReturnedCount = 0;

            try
            {
                con.Open();
                using (SqlTransaction tran = con.BeginTransaction())
                {
                    foreach (DataGridViewRow row in eligible)
                    {
                        int recordId = Convert.ToInt32(row.Cells["Record_ID"].Value);
                        bool wasLost = (StatusOf(row) == "Lost");
                        string details = wasLost && lostReturnNotes.ContainsKey(recordId) ? lostReturnNotes[recordId] : null;

                        object result;
                        using (SqlCommand getCmd = new SqlCommand(
                            "SELECT Copy_ID FROM TBL_Records WHERE Record_ID = @RID AND Return_Date IS NULL", con, tran))
                        {
                            getCmd.Parameters.AddWithValue("@RID", recordId);
                            result = getCmd.ExecuteScalar();
                        }

                        if (result == null)
                        {
                            continue;
                        }

                        int copyId = Convert.ToInt32(result);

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

                        returnedCount++;
                        if (wasLost) lostReturnedCount++;
                    }

                    tran.Commit();
                }

                if (returnedCount == 0)
                {
                    MessageBox.Show("The selected book(s) were already returned.", "Already Returned");
                }
                else if (eligible.Count == 1 && skippedCount == 0)
                {
                    MessageBox.Show(lostReturnedCount > 0
                        ? "Lost book returned. The details were saved on its record."
                        : "Book returned successfully!", "Success");
                }
                else
                {
                    string msg = returnedCount + " book(s) returned successfully!";
                    if (skippedCount > 0)
                        msg += "\n" + skippedCount + " already-returned record(s) were skipped.";
                    MessageBox.Show(msg, "Success");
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
            List<DataGridViewRow> targets = GetTargetRows();
            if (targets.Count == 0)
            {
                MessageBox.Show("Please select at least one record from the list first.", "Selection Required");
                return;
            }

            List<DataGridViewRow> eligible = targets.Where(r => IsActiveBorrow(StatusOf(r))).ToList();
            int skippedCount = targets.Count - eligible.Count;

            if (eligible.Count == 0)
            {
                MessageBox.Show("Only a book that is currently borrowed or overdue can be marked as lost.", "Cannot Mark as Lost");
                UpdateActionButtons();
                return;
            }

            string confirmMsg;
            if (eligible.Count == 1 && skippedCount == 0)
            {
                string bookTitle = Convert.ToString(eligible[0].Cells["Book Title"].Value);
                confirmMsg = "Mark \"" + bookTitle + "\" as lost?";
            }
            else
            {
                confirmMsg = "Mark " + eligible.Count + " selected book(s) as lost?";
                if (skippedCount > 0)
                    confirmMsg += "\n\n(" + skippedCount + " record(s) that are already lost or returned will be skipped.)";
            }

            if (MessageBox.Show(confirmMsg, "Confirm Lost Book",
                                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            int markedCount = 0;

            try
            {
                con.Open();
                using (SqlTransaction tran = con.BeginTransaction())
                {
                    foreach (DataGridViewRow row in eligible)
                    {
                        int recordId = Convert.ToInt32(row.Cells["Record_ID"].Value);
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

                        if (changed > 0)
                        {
                            // flag the record itself (its due date and borrower history stay as they were)
                            using (SqlCommand recCmd = new SqlCommand(
                                "UPDATE TBL_Records SET Is_Lost = 1 WHERE Record_ID = @RID AND Return_Date IS NULL", con, tran))
                            {
                                recCmd.Parameters.AddWithValue("@RID", recordId);
                                recCmd.ExecuteNonQuery();
                            }
                            markedCount++;
                        }
                    }

                    tran.Commit();
                }

                if (markedCount == 0)
                {
                    MessageBox.Show("The selected record(s) are already closed, so they can't be marked as lost.", "Cannot Mark as Lost");
                }
                else if (eligible.Count == 1 && skippedCount == 0)
                {
                    MessageBox.Show("Book marked as Lost. The borrower's record has been kept.", "Status Updated");
                }
                else
                {
                    string msg = markedCount + " book(s) marked as Lost. The borrower records have been kept.";
                    if (skippedCount > 0)
                        msg += "\n" + skippedCount + " non-active record(s) were skipped.";
                    MessageBox.Show(msg, "Status Updated");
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

        private void btnUserDetails_Click(object sender, EventArgs e)
        {
            List<DataGridViewRow> checkedRows = GetCheckedRows();
            if (checkedRows.Count > 1)
            {
                MessageBox.Show("Please select only one record to view details.", "Multiple Selection");
                return;
            }

            DataGridViewRow row = checkedRows.Count == 1 ? checkedRows[0] : dgvRecords.CurrentRow;
            if (row == null)
            {
                MessageBox.Show("Please select a record from the list first.", "Selection Required");
                return;
            }

            string studentId = Convert.ToString(row.Cells["Student_ID"].Value);
            string borrowerName = Convert.ToString(row.Cells["Borrower Name"].Value);
            string contactNumber = Convert.ToString(row.Cells["ContactNumber"].Value);
            string bookTitle = Convert.ToString(row.Cells["Book Title"].Value);
            DateTime? borrowDate = AsNullableDate(row.Cells["Borrow Date"].Value);
            DateTime? dueDate = AsNullableDate(row.Cells["Due Date"].Value);
            DateTime? returnDate = AsNullableDate(row.Cells["Return Date"].Value);
            string status = StatusOf(row);
            string returnNotes = Convert.ToString(row.Cells["Return_Notes"].Value);

            using (RecordDetailsForm dlg = new RecordDetailsForm(
                studentId, borrowerName, contactNumber, bookTitle,
                borrowDate, dueDate, returnDate, status, returnNotes))
            {
                dlg.ShowDialog();
            }
        }

        private static DateTime? AsNullableDate(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            return Convert.ToDateTime(value);
        }

        private void UpdateActionButtons()
        {
            List<DataGridViewRow> checkedRows = GetCheckedRows();
            List<DataGridViewRow> targets = GetTargetRows();

            if (targets.Count == 0)
            {
                resetButtons();
                return;
            }

            btnReturned.Enabled = targets.Any(r => IsReturnable(StatusOf(r)));
            btnLostBook.Enabled = targets.Any(r => IsActiveBorrow(StatusOf(r)));
            btnUserDetails.Enabled = checkedRows.Count == 1
                || (checkedRows.Count == 0 && dgvRecords.CurrentRow != null && dgvRecords.SelectedRows.Count > 0);
        }

        private void dgvRecords_SelectionChanged(object sender, EventArgs e)
        {
            UpdateActionButtons();
        }

        private void dgvRecords_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;   // clicked a column header
            ToggleSelectCell(e.RowIndex, e.ColumnIndex);
            UpdateActionButtons();
        }

        private void dgvRecords_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            ToggleSelectCell(e.RowIndex, e.ColumnIndex);
            UpdateActionButtons();
        }
    }
}
