using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LMS
{
    public partial class formRecords : Form
    {
        private const int EM_SETCUEBANNER = 0x1501;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

        string connectionString = Db.ConnectionString;
        SqlConnection con;
        SqlCommand cmd;
        private bool _suppressFilter = false;
        private formMainLibary _mainForm;
        private Font _statusBoldFont;

        private void resetButtons()
        {
            btnReturned.Enabled = false;
            btnLostBook.Enabled = false;
            btnUserDetails.Enabled = false;
        }

        private string GetFilterCondition()
        {
            string selected = cmbFilter.SelectedItem != null ? cmbFilter.SelectedItem.ToString() : "-All Records-";
            switch (selected)
            {
                case "Ongoing":
                    return "r.Return_Date IS NULL AND ISNULL(r.Is_Lost, 0) = 0 AND c.Status <> 'Lost' AND (r.Due_Date IS NULL OR r.Due_Date >= CAST(GETDATE() AS DATE))";
                case "Completed":
                    return "r.Return_Date IS NOT NULL";
                case "Overdue":
                    return "r.Return_Date IS NULL AND ISNULL(r.Is_Lost, 0) = 0 AND c.Status <> 'Lost' AND r.Due_Date < CAST(GETDATE() AS DATE)";
                case "Lost":
                    return "r.Return_Date IS NULL AND (ISNULL(r.Is_Lost, 0) = 1 OR c.Status = 'Lost')";
                case "Lost (5+ Days)":
                    return "r.Return_Date IS NULL AND (ISNULL(r.Is_Lost, 0) = 1 OR c.Status = 'Lost') AND r.Lost_Date IS NOT NULL AND DATEDIFF(DAY, r.Lost_Date, CAST(GETDATE() AS DATE)) >= 5";
                default:
                    return null;
            }
        }

        private static string BuildRecordsQuery(string whereClause)
        {
            return @"SELECT 
                            u.Student_ID, 
                            (u.LastName + ', ' + u.FirstName) AS [Borrower Name], 
                            r.Record_ID,
                            b.Title AS [Book Title], 
                            r.Borrow_Date AS [Borrow Date], 
                            r.Due_Date AS [Due Date], 
                            r.Return_Date AS [Return Date],
                            r.Lost_Date,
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
                         + (string.IsNullOrEmpty(whereClause) ? "" : " WHERE " + whereClause) +
                         @" ORDER BY CASE WHEN r.Return_Date IS NULL THEN 0 ELSE 1 END,
                                  r.Borrow_Date DESC, r.Record_ID DESC";
        }

        private void LoadTransactionRecords()
        {
            try
            {
                con.Open();

                List<string> conditions = new List<string>();
                string filterCond = GetFilterCondition();
                if (!string.IsNullOrEmpty(filterCond)) conditions.Add(filterCond);

                string search = txtSearchUser.Text.Trim();
                bool hasSearch = !string.IsNullOrEmpty(search);
                if (hasSearch)
                {
                    conditions.Add(@"(u.Student_ID LIKE @Search
                        OR u.FirstName LIKE @Search
                        OR u.LastName LIKE @Search
                        OR (u.LastName + ', ' + u.FirstName) LIKE @Search
                        OR (u.FirstName + ' ' + u.LastName) LIKE @Search)");
                }

                string whereClause = conditions.Count > 0 ? string.Join(" AND ", conditions) : null;
                cmd.CommandText = BuildRecordsQuery(whereClause);
                cmd.Parameters.Clear();
                if (hasSearch)
                {
                    cmd.Parameters.AddWithValue("@Search", "%" + search + "%");
                }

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
                dgvRecords.Columns["Lost_Date"].Visible = false;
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
                "Ongoing",
                "Completed",
                "Overdue",
                "Lost",
                "Lost (5+ Days)"
            });
            cmbFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbFilter.SelectedIndex = 0;
            _suppressFilter = false;
            cmbFilter.SelectedIndexChanged += cmbFilter_SelectedIndexChanged;
            txtSearchUser.TextChanged += txtSearchUser_TextChanged;

            dgvRecords.MultiSelect = false;
            dgvRecords.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvRecords.CellFormatting += dgvRecords_CellFormatting;
            dgvRecords.CellToolTipTextNeeded += dgvRecords_CellToolTipTextNeeded;
            dgvRecords.SelectionChanged += dgvRecords_SelectionChanged;
            dgvRecords.CellDoubleClick += dgvRecords_CellDoubleClick;
            this.Resize += (s, e) => LayoutFill();
            this.FormClosed += (s, e) =>
            {
                if (_statusBoldFont != null)
                {
                    _statusBoldFont.Dispose();
                    _statusBoldFont = null;
                }
            };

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
            const int pad = 24, gap = 12, bh = 48;

            const int filterW = 175;
            int filterLeft = Math.Max(pad + 140, W - pad - filterW);
            cmbFilter.SetBounds(filterLeft, 13, filterW, cmbFilter.Height);

            int searchW = Math.Max(130, filterLeft - 10 - pad);
            txtSearchUser.SetBounds(pad, 13, searchW, 24);

            // buttons in one row along the bottom: Returned, Lost Book, Backup, Clear Completed, Details
            int bw = Math.Min(132, Math.Max(85, (W - 2 * pad - 4 * gap) / 5));
            int btnTop = H - pad - bh;
            btnReturned.SetBounds(pad, btnTop, bw, bh);
            btnLostBook.SetBounds(btnReturned.Right + gap, btnTop, bw, bh);
            btnBackup.SetBounds(btnLostBook.Right + gap, btnTop, bw, bh);
            btnClearCompleted.SetBounds(btnBackup.Right + gap, btnTop, bw, bh);
            btnUserDetails.SetBounds(W - pad - bw, btnTop, bw, bh);

            // grid takes everything between filter and buttons
            int gridTop = Math.Max(cmbFilter.Bottom, txtSearchUser.Bottom) + 10;
            dgvRecords.SetBounds(pad, gridTop, W - 2 * pad, Math.Max(80, btnTop - 12 - gridTop));
            RoundButton.roundbutton(this);
        }

        private void formRecords_Load(object sender, EventArgs e)
        {
            LayoutFill();
            if (txtSearchUser.IsHandleCreated)
            {
                SendMessage(txtSearchUser.Handle, EM_SETCUEBANNER, (IntPtr)1, "Search borrower name or ID...");
            }
            LoadTransactionRecords();
            UpdateActionButtons();
        }

        private void cmbFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressFilter) return;
            LoadTransactionRecords();
            UpdateActionButtons();
        }

        private void txtSearchUser_TextChanged(object sender, EventArgs e)
        {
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

        private static void GetStatusPalette(string status, out Color back, out Color fore, out Color selBack)
        {
            switch (status)
            {
                case "Returned":
                case "Lost (Returned)":
                    back = Color.FromArgb(232, 243, 235);
                    fore = Color.FromArgb(35, 75, 55);
                    selBack = Color.FromArgb(204, 224, 210);
                    return;
                case "Lost":
                    back = Color.FromArgb(249, 228, 228);
                    fore = Color.FromArgb(145, 38, 38);
                    selBack = Color.FromArgb(238, 200, 200);
                    return;
                case "Overdue":
                    back = Color.FromArgb(253, 240, 218);
                    fore = Color.FromArgb(168, 92, 12);
                    selBack = Color.FromArgb(242, 220, 185);
                    return;
                case "Borrowed":
                    back = Color.FromArgb(232, 241, 250);
                    fore = Color.FromArgb(32, 82, 132);
                    selBack = Color.FromArgb(204, 222, 242);
                    return;
                default:
                    back = Color.White;
                    fore = Color.FromArgb(43, 38, 32);
                    selBack = Color.FromArgb(220, 230, 223);
                    return;
            }
        }

        private void dgvRecords_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvRecords.Rows.Count) return;

            string status = StatusOf(dgvRecords.Rows[e.RowIndex]);
            Color back, fore, selBack;
            GetStatusPalette(status, out back, out fore, out selBack);

            e.CellStyle.BackColor = back;
            e.CellStyle.SelectionBackColor = selBack;
            e.CellStyle.SelectionForeColor = fore;

            if (dgvRecords.Columns[e.ColumnIndex].Name == "Status")
            {
                e.CellStyle.ForeColor = fore;
                if (_statusBoldFont == null)
                {
                    Font baseFont = e.CellStyle.Font ?? dgvRecords.DefaultCellStyle.Font ?? this.Font;
                    _statusBoldFont = new Font(baseFont, FontStyle.Bold);
                }
                e.CellStyle.Font = _statusBoldFont;
            }
            else
            {
                e.CellStyle.ForeColor = Color.FromArgb(43, 38, 32);
            }
        }

        // Hovering a returned-lost-book or lost-book row shows details & lost duration
        private void dgvRecords_CellToolTipTextNeeded(object sender, DataGridViewCellToolTipTextNeededEventArgs e)
        {
            if (e.RowIndex < 0) return;
            DataGridViewRow row = dgvRecords.Rows[e.RowIndex];
            List<string> lines = new List<string>();

            if (StatusOf(row) == "Lost" && dgvRecords.Columns.Contains("Lost_Date"))
            {
                DateTime? lostDate = AsNullableDate(row.Cells["Lost_Date"].Value);
                if (lostDate.HasValue)
                {
                    int days = Math.Max(0, (DateTime.Today - lostDate.Value.Date).Days);
                    lines.Add("Lost since: " + lostDate.Value.ToString("dd/MM/yy") + " (" + days + " day(s))");
                }
            }

            object notes = row.Cells["Return_Notes"].Value;
            if (notes != null && notes != DBNull.Value && notes.ToString() != "")
            {
                lines.Add("Return details: " + notes.ToString());
            }

            if (lines.Count > 0)
            {
                e.ToolTipText = string.Join("\n", lines);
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

        private void ToggleSelectCell(int rowIndex)
        {
            if (rowIndex < 0 || !dgvRecords.Columns.Contains("DataSelect")) return;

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
                                @"UPDATE TBL_Records
                                  SET Is_Lost = 1,
                                      Lost_Date = ISNULL(Lost_Date, CAST(GETDATE() AS DATE))
                                  WHERE Record_ID = @RID AND Return_Date IS NULL", con, tran))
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

        private bool SaveBackupDialog(DataTable table, string defaultFilePrefix, string subtitle)
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "Save Records Backup";
                sfd.Filter = "Excel Workbook (*.xlsx)|*.xlsx|PDF Document (*.pdf)|*.pdf";
                sfd.DefaultExt = "xlsx";
                sfd.AddExtension = true;
                sfd.FileName = defaultFilePrefix + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm");

                if (sfd.ShowDialog() != DialogResult.OK) return false;

                string ext = Path.GetExtension(sfd.FileName);
                if (string.Equals(ext, ".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    RecordsExporter.ExportToPdf(sfd.FileName, table, subtitle);
                }
                else
                {
                    RecordsExporter.ExportToExcel(sfd.FileName, table, subtitle);
                }

                MessageBox.Show("Backup saved successfully to:\n" + sfd.FileName, "Backup Created",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return true;
            }
        }

        private void btnBackup_Click(object sender, EventArgs e)
        {
            DataTable dt = dgvRecords.DataSource as DataTable;
            if (dt == null || dt.Rows.Count == 0)
            {
                MessageBox.Show("There are no records in the current view to back up.", "No Records",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string filterLabel = cmbFilter.SelectedItem != null ? cmbFilter.SelectedItem.ToString() : "-All Records-";
            string search = txtSearchUser.Text.Trim();
            string subtitle = "Filter: " + filterLabel + (string.IsNullOrEmpty(search) ? "" : " | Search: " + search);

            try
            {
                SaveBackupDialog(dt, "LibraryRecords_Backup", subtitle);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not create backup:\n" + ex.Message, "Backup Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private DataTable FetchCompletedRecords()
        {
            DataTable dt = new DataTable();
            try
            {
                con.Open();
                using (SqlCommand qCmd = new SqlCommand(BuildRecordsQuery("r.Return_Date IS NOT NULL"), con))
                using (SqlDataAdapter da = new SqlDataAdapter(qCmd))
                {
                    da.Fill(dt);
                }
            }
            finally
            {
                if (con.State != ConnectionState.Closed) con.Close();
            }
            return dt;
        }

        private void btnClearCompleted_Click(object sender, EventArgs e)
        {
            DataTable completedTable;
            try
            {
                completedTable = FetchCompletedRecords();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not check completed records:\n" + ex.Message, "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            int count = completedTable.Rows.Count;
            if (count == 0)
            {
                MessageBox.Show("There are no completed records to clear.\n(Active borrowed, overdue, and lost records are always kept.)",
                                "Nothing to Clear", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DialogResult choice = MessageBox.Show(
                "This will permanently clear " + count + " completed record(s).\n" +
                "(Active Borrowed, Overdue, and Lost records will NOT be removed.)\n\n" +
                "Would you like to create a backup (.xlsx or .pdf) before clearing?\n\n" +
                "Yes = Save Backup & Clear\n" +
                "No = Clear Without Backup\n" +
                "Cancel = Do Nothing",
                "Backup & Clear Completed Records",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (choice == DialogResult.Cancel) return;

            if (choice == DialogResult.Yes)
            {
                try
                {
                    if (!SaveBackupDialog(completedTable, "LibraryRecords_Completed_Backup", "Completed Records Backup"))
                    {
                        return; // user cancelled save dialog -> do not clear
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Backup failed, so no records were cleared:\n" + ex.Message, "Backup Error",
                                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
            }

            try
            {
                con.Open();
                int deleted;
                using (SqlTransaction tran = con.BeginTransaction())
                using (SqlCommand delCmd = new SqlCommand("DELETE FROM TBL_Records WHERE Return_Date IS NOT NULL", con, tran))
                {
                    deleted = delCmd.ExecuteNonQuery();
                    tran.Commit();
                }

                MessageBox.Show(deleted + " completed record(s) cleared.", "Records Cleared",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not clear completed records:\n" + ex.Message, "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (con.State != ConnectionState.Closed) con.Close();
            }

            LoadTransactionRecords();
            UpdateActionButtons();
        }

        private static DateTime? AsNullableDate(object value)
        {
            if (value == null || value == DBNull.Value) return null;
            return Convert.ToDateTime(value);
        }

        private void UpdateActionButtons()
        {
            btnBackup.Enabled = dgvRecords.Rows.Count > 0;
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
            ToggleSelectCell(e.RowIndex);
            UpdateActionButtons();
        }

        private void dgvRecords_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            ToggleSelectCell(e.RowIndex);
            UpdateActionButtons();
        }
    }
}
