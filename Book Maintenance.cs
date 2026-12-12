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
    public partial class formBookMaintenance : Form
    {
        private static readonly Color LockedFieldBackColor = Color.FromArgb(212, 204, 188);
        private readonly Dictionary<TextBox, CueHintWindow> _cueHints = new Dictionary<TextBox, CueHintWindow>();
        private readonly ToolTip _lockedTip = new ToolTip();
        string connectionString = Db.ConnectionString;
        SqlConnection con;
        SqlCommand cmd;
        private bool _suppressSearch = false;

        private sealed class CueHintWindow : NativeWindow
        {
            private const int WM_PAINT = 0x000F;
            private readonly TextBox _box;
            public string Hint { get; set; }

            public CueHintWindow(TextBox box)
            {
                _box = box;
                _box.HandleCreated += (s, e) => AssignHandle(_box.Handle);
                _box.HandleDestroyed += (s, e) => ReleaseHandle();
                _box.TextChanged += (s, e) => _box.Invalidate();
                _box.ReadOnlyChanged += (s, e) => _box.Invalidate();
                _box.GotFocus += (s, e) => _box.Invalidate();
                _box.LostFocus += (s, e) => _box.Invalidate();
                _box.SizeChanged += (s, e) => _box.Invalidate();
                if (_box.IsHandleCreated) AssignHandle(_box.Handle);
            }

            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                if (m.Msg == WM_PAINT && string.IsNullOrEmpty(_box.Text) && !string.IsNullOrEmpty(Hint))
                {
                    DrawHint();
                }
            }

            private void DrawHint()
            {
                using (Graphics g = Graphics.FromHwnd(_box.Handle))
                {
                    Rectangle rect = _box.ClientRectangle;
                    rect.Inflate(-3, -2);
                    Color hintColor = _box.ReadOnly
                        ? Color.FromArgb(115, 108, 96)
                        : Color.FromArgb(145, 138, 126);
                    TextFormatFlags flags = _box.Multiline
                        ? TextFormatFlags.WordBreak | TextFormatFlags.Top | TextFormatFlags.Left | TextFormatFlags.NoPrefix
                        : TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPrefix;
                    TextRenderer.DrawText(g, Hint, _box.Font, rect, hintColor, flags);
                }
            }
        }

        private void SetCueBanner(TextBox box, string hint)
        {
            if (box == null) return;
            CueHintWindow helper;
            if (!_cueHints.TryGetValue(box, out helper))
            {
                helper = new CueHintWindow(box);
                _cueHints[box] = helper;
            }
            helper.Hint = hint;
            if (box.IsHandleCreated) box.Invalidate();
        }
        private void ApplyInputHints(bool editable)
        {
            if (editable)
            {
                SetCueBanner(txtISBN, "e.g. 978-0-123456-78-9");
                SetCueBanner(txbBookTitle, "e.g. Your Name");
                SetCueBanner(txbAuthor, "e.g. Makoto Shinkai");
                SetCueBanner(tbxDesc, "e.g. Best-selling Japanese novel");
            }
            else
            {
                SetCueBanner(txtISBN, "");
                SetCueBanner(txbBookTitle, "");
                SetCueBanner(txbAuthor, "");
                SetCueBanner(tbxDesc, "");
            }
        }

        private void ShowLockedHint(Control target)
        {
            string message = btnEdit.Enabled
                ? "Click 'Edit' to modify this book, or 'Cancel' to clear."
                : "Click 'Add Book' to add a new book, or select one from the list.";
            _lockedTip.Show(message, target, 0, target.Height + 4, 2500);
        }

        private void WireLockedInputHints()
        {
            foreach (TextBox tb in new TextBox[] { txtISBN, txbBookTitle, txbAuthor, tbxDesc })
            {
                tb.MouseDown += (s, e) =>
                {
                    if (tb.ReadOnly) ShowLockedHint(tb);
                };
            }

            this.MouseDown += (s, e) =>
            {
                Control hit = GetChildAtPoint(e.Location);
                if (hit != null && !hit.Enabled && (hit == cmbCategory || hit == numQuantity))
                {
                    ShowLockedHint(hit);
                }
            };

            this.FormClosed += (s, e) => _lockedTip.Dispose();
        }

        private void SetFieldsEditable(bool editable)
        {
            if (editable) _lockedTip.RemoveAll();

            TextBox[] inputs = { txtISBN, txbBookTitle, txbAuthor, tbxDesc };
            foreach (TextBox tb in inputs)
            {
                tb.Enabled = true;
                tb.ReadOnly = !editable;
                tb.TabStop = editable;
                tb.BackColor = editable ? Color.White : LockedFieldBackColor;
                tb.ForeColor = editable ? Color.FromArgb(43, 38, 32) : Color.FromArgb(75, 68, 58);
            }

            cmbCategory.Enabled = editable;
            cmbCategory.BackColor = editable ? Color.White : LockedFieldBackColor;
            numQuantity.Enabled = editable;
            numQuantity.BackColor = editable ? Color.White : LockedFieldBackColor;
            ApplyInputHints(editable);
        }

        private void ClearFields()
        {
            txbBookTitle.Clear();
            txbAuthor.Clear();
            cmbCategory.SelectedIndex = -1;
            tbxDesc.Clear();
            txtISBN.Clear();

            dgvBookList.Enabled = true;
            btnAddBook.Enabled = true;
            btnRemove.Enabled = false;
            btnEdit.Enabled = false;
            btnBack.Enabled = false;
            btnAddBook.Text = "Add Book";
            btnEdit.Text = "Edit";
            numQuantity.Value = 1;
            SetFieldsEditable(false);
            ApplyInputHints(false);
        }

        public void loadBooks(string searchKeyword = null)
        {
            bool hasSearch = !string.IsNullOrWhiteSpace(searchKeyword) && searchKeyword != "Search";
            string query = @"SELECT 
                            b.ISBN,
                            b.Book_ID,
                            b.Title, 
                            b.Author, 
                            c.Category_name, 
                            b.Description
                         FROM TBL_Books b
                         INNER JOIN TBL_Category c ON b.Category_ID = c.Category_ID"
                         + (hasSearch ? " WHERE b.Title LIKE @keyword OR b.Author LIKE @keyword" : "")
                         + " ORDER BY LTRIM(b.Title) ASC";

            try
            {
                dgvBookList.DataSource = null;
                con.Open();
                using (SqlCommand queryCmd = new SqlCommand(query, con))
                {
                    if (hasSearch)
                    {
                        queryCmd.Parameters.AddWithValue("@keyword", "%" + searchKeyword + "%");
                    }

                    SqlDataAdapter da = new SqlDataAdapter(queryCmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvBookList.DataSource = dt;

                    if (dgvBookList.Columns.Contains("Book_ID")) dgvBookList.Columns["Book_ID"].Visible = false;
                    if (dgvBookList.Columns.Contains("ISBN")) dgvBookList.Columns["ISBN"].Visible = false;
                    if (dgvBookList.Columns.Contains("Title")) dgvBookList.Columns["Title"].FillWeight = 220;
                    if (dgvBookList.Columns.Contains("Author")) dgvBookList.Columns["Author"].FillWeight = 180;
                    if (dgvBookList.Columns.Contains("Category_name")) dgvBookList.Columns["Category_name"].FillWeight = 120;
                    if (dgvBookList.Columns.Contains("Description")) dgvBookList.Columns["Description"].FillWeight = 250;
                }
            }
            finally
            {
                if (con.State != ConnectionState.Closed) con.Close();
            }
        }
        public formBookMaintenance()
        {
            InitializeComponent();
            Theme.Apply(this);
            cmbCategory.DropDownStyle = ComboBoxStyle.DropDownList;

            // grid columns share the full width (the old numbers are now relative weights)
            dgvBookList.MultiSelect = false;
            dgvBookList.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            // re-arrange the controls every time the page changes size
            this.Resize += (s, e) => LayoutFill();
            WireLockedInputHints();

            con = new SqlConnection(connectionString);
            cmd = new SqlCommand();
        }

        // Positions every control from the page's CURRENT size, so the page fills the window
        private void LayoutFill()
        {
            int W = ClientSize.Width, H = ClientSize.Height;
            if (W <= 0 || H <= 0) return;
            const int pad = 24, gap = 16, labelRight = 200, fieldLeft = 218;

            // text boxes stretch to the right edge
            int fieldW = Math.Max(200, W - fieldLeft - pad);
            txtISBN.Width = fieldW;
            txbBookTitle.Width = fieldW;
            txbAuthor.Width = fieldW;
            tbxDesc.Width = fieldW;

            // labels line up on one right edge, next to their fields
            foreach (Label l in new Label[] { label1, label2, label3, label4, label5, lblQuantity })
                l.Left = labelRight - l.Width;

            // four buttons share the width equally
            Button[] buttons = { btnAddBook, btnEdit, btnRemove, btnBack };
            int bw = (W - 2 * pad - gap * (buttons.Length - 1)) / buttons.Length;
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].SetBounds(pad + i * (bw + gap), 280, bw, 49);

            // search box sits at the bottom; the grid takes all the space between
            txbSearch.SetBounds(pad, H - pad - txbSearch.Height, W - 2 * pad, txbSearch.Height);
            int gridTop = 335;
            dgvBookList.SetBounds(pad, gridTop, W - 2 * pad, Math.Max(80, txbSearch.Top - 8 - gridTop));
            RoundButton.roundbutton(this);
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            if (btnBack.Text == "Cancel")
            {
                ClearFields();
                btnAddBook.Enabled = true;
                btnEdit.Enabled = false;
                btnRemove.Enabled = false;
                btnEdit.Text = "Edit";
                btnBack.Enabled = false;
            }
            
        }

        private void formBookMaintenance_Load(object sender, EventArgs e)
        {
            LayoutFill();
            ClearFields();
            loadBooks();
        }

        private void dgvBookList_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || dgvBookList.CurrentRow == null) return;

            txtISBN.Text = Convert.ToString(dgvBookList.CurrentRow.Cells["ISBN"].Value);
            txbBookTitle.Text = Convert.ToString(dgvBookList.CurrentRow.Cells["Title"].Value);
            txbAuthor.Text = Convert.ToString(dgvBookList.CurrentRow.Cells["Author"].Value);
            cmbCategory.SelectedIndex = cmbCategory.FindStringExact(Convert.ToString(dgvBookList.CurrentRow.Cells["Category_name"].Value));
            tbxDesc.Text = Convert.ToString(dgvBookList.CurrentRow.Cells["Description"].Value);

            if (dgvBookList.CurrentRow.Cells["Book_ID"].Value != null && dgvBookList.CurrentRow.Cells["Book_ID"].Value != DBNull.Value)
            {
                int selectedBookId = Convert.ToInt32(dgvBookList.CurrentRow.Cells["Book_ID"].Value);

                try
                {
                    con.Open();
                    using (SqlCommand countCmd = new SqlCommand("SELECT COUNT(*) FROM TBL_Book_Copies WHERE Book_ID = @BookID", con))
                    {
                        countCmd.Parameters.AddWithValue("@BookID", selectedBookId);
                        int totalCopiesCount = Convert.ToInt32(countCmd.ExecuteScalar());
                        if (totalCopiesCount > (int)numQuantity.Maximum)
                        {
                            numQuantity.Maximum = totalCopiesCount;
                        }
                        numQuantity.Value = Math.Max((int)numQuantity.Minimum, totalCopiesCount);
                    }
                }
                finally
                {
                    if (con.State != ConnectionState.Closed) con.Close();
                }
            }

            btnAddBook.Enabled = false;
            btnEdit.Enabled = true;
            btnRemove.Enabled = true;
            btnBack.Enabled = true;
        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            if (dgvBookList.CurrentRow == null) return;

            DialogResult result = MessageBox.Show("Are you sure you want to remove this book?", "Confirm Removal", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result != DialogResult.Yes) return;

            int bookId = Convert.ToInt32(dgvBookList.CurrentRow.Cells["Book_ID"].Value);
            bool removed = false;

            try
            {
                con.Open();
                using (SqlTransaction tran = con.BeginTransaction())
                {
                    using (SqlCommand copyCmd = new SqlCommand("DELETE FROM TBL_Book_Copies WHERE Book_ID = @BookID", con, tran))
                    {
                        copyCmd.Parameters.AddWithValue("@BookID", bookId);
                        copyCmd.ExecuteNonQuery();
                    }

                    using (SqlCommand bookCmd = new SqlCommand("DELETE FROM TBL_Books WHERE Book_ID = @BookID", con, tran))
                    {
                        bookCmd.Parameters.AddWithValue("@BookID", bookId);
                        bookCmd.ExecuteNonQuery();
                    }

                    tran.Commit();
                }
                removed = true;
            }
            catch (SqlException)
            {
                MessageBox.Show("This book cannot be removed because one or more of its copies are referenced by borrowing records.", "Cannot Remove Book", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not remove the book:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (con.State != ConnectionState.Closed) con.Close();
            }

            if (removed)
            {
                loadBooks(txbSearch.Text);
                ClearFields();
            }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (btnEdit.Text == "Edit")
            {
                if (dgvBookList.CurrentRow == null) return;
                btnEdit.Text = "Update";
                btnBack.Enabled = true;
                btnAddBook.Enabled = false;
                btnRemove.Enabled = false;
                dgvBookList.Enabled = false;
                SetFieldsEditable(true);
            }
            else
            {
                if (dgvBookList.CurrentRow == null) return;

                if (string.IsNullOrWhiteSpace(txtISBN.Text) || string.IsNullOrWhiteSpace(tbxDesc.Text) || string.IsNullOrWhiteSpace(txbAuthor.Text) || string.IsNullOrWhiteSpace(txbBookTitle.Text) || cmbCategory.SelectedIndex == -1 || string.IsNullOrWhiteSpace(cmbCategory.Text))
                {
                    MessageBox.Show("Please fill in all fields.", "Incomplete Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int targetBookId = Convert.ToInt32(dgvBookList.CurrentRow.Cells["Book_ID"].Value);
                bool updated = false;

                try
                {
                    con.Open();
                    using (SqlTransaction tran = con.BeginTransaction())
                    {
                        object catObj;
                        using (SqlCommand catCmd = new SqlCommand("SELECT Category_ID FROM TBL_Category WHERE Category_Name = @Category", con, tran))
                        {
                            catCmd.Parameters.AddWithValue("@Category", cmbCategory.Text);
                            catObj = catCmd.ExecuteScalar();
                        }

                        if (catObj == null || catObj == DBNull.Value)
                        {
                            tran.Rollback();
                            MessageBox.Show("Please select a valid category.", "Invalid Category", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        int categoryId = Convert.ToInt32(catObj);

                        string updateBookQuery = @"UPDATE TBL_Books SET ISBN = @ISBN, Title = @Title, Author = @Author, Category_ID = @CategoryID, Description = @Description WHERE Book_ID = @BookID";
                        using (SqlCommand updateCmd = new SqlCommand(updateBookQuery, con, tran))
                        {
                            updateCmd.Parameters.AddWithValue("@ISBN", txtISBN.Text.Trim());
                            updateCmd.Parameters.AddWithValue("@Title", txbBookTitle.Text.Trim());
                            updateCmd.Parameters.AddWithValue("@Author", txbAuthor.Text.Trim());
                            updateCmd.Parameters.AddWithValue("@CategoryID", categoryId);
                            updateCmd.Parameters.AddWithValue("@Description", tbxDesc.Text.Trim());
                            updateCmd.Parameters.AddWithValue("@BookID", targetBookId);
                            updateCmd.ExecuteNonQuery();
                        }
                        if (txtISBN.Text.StartsWith("-") || txtISBN.Text.Any(c => !char.IsDigit(c)))
                        {
                            tran.Rollback();
                            MessageBox.Show("Please enter a valid ISBN.", "Invalid ISBN", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        if (txtISBN.Text.Length > 13)
                        {
                            tran.Rollback();
                            MessageBox.Show("ISBN must contain less than 13 numbers.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            txtISBN.Focus();
                            return;
                        }

                        int desiredQuantity = (int)numQuantity.Value;
                        int currentCopiesCount;
                        using (SqlCommand countCmd = new SqlCommand("SELECT COUNT(*) FROM TBL_Book_Copies WHERE Book_ID = @BookID", con, tran))
                        {
                            countCmd.Parameters.AddWithValue("@BookID", targetBookId);
                            currentCopiesCount = Convert.ToInt32(countCmd.ExecuteScalar());
                        }

                        if (desiredQuantity > currentCopiesCount)
                        {
                            int copiesToAdd = desiredQuantity - currentCopiesCount;
                            string insertCopyQuery = "INSERT INTO TBL_Book_Copies (Book_ID, Status) VALUES (@BookID, 'Available')";

                            for (int i = 0; i < copiesToAdd; i++)
                            {
                                using (SqlCommand insertCopyCmd = new SqlCommand(insertCopyQuery, con, tran))
                                {
                                    insertCopyCmd.Parameters.AddWithValue("@BookID", targetBookId);
                                    insertCopyCmd.ExecuteNonQuery();
                                }
                            }
                        }
                        else if (desiredQuantity < currentCopiesCount)
                        {
                            int copiesToRemove = currentCopiesCount - desiredQuantity;
                            int availableCount;
                            using (SqlCommand availCmd = new SqlCommand("SELECT COUNT(*) FROM TBL_Book_Copies WHERE Book_ID = @BookID AND Status = 'Available'", con, tran))
                            {
                                availCmd.Parameters.AddWithValue("@BookID", targetBookId);
                                availableCount = Convert.ToInt32(availCmd.ExecuteScalar());
                            }

                            if (availableCount < copiesToRemove)
                            {
                                tran.Rollback();
                                MessageBox.Show("Cannot decrease the quantity to " + desiredQuantity + " because some copies are currently out on loan ('Borrowed') or marked lost.\n\n" +
                                                "Please wait until books are returned before reducing inventory size.",
                                                "Sync Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                return;
                            }

                            string deleteCopyQuery = @"DELETE FROM TBL_Book_Copies 
                                               WHERE Copy_ID IN (
                                                   SELECT TOP (@Count) Copy_ID 
                                                   FROM TBL_Book_Copies 
                                                   WHERE Book_ID = @BookID AND Status = 'Available'
                                               )";
                            using (SqlCommand delCmd = new SqlCommand(deleteCopyQuery, con, tran))
                            {
                                delCmd.Parameters.AddWithValue("@Count", copiesToRemove);
                                delCmd.Parameters.AddWithValue("@BookID", targetBookId);
                                delCmd.ExecuteNonQuery();
                            }
                        }

                        tran.Commit();
                        updated = true;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Could not update book details:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    if (con.State != ConnectionState.Closed) con.Close();
                }

                if (updated)
                {
                    MessageBox.Show("Book details successfully updated!", "Success");
                    loadBooks(txbSearch.Text);
                    ClearFields();
                }
            }
        }

        private void btnAddBook_Click(object sender, EventArgs e)
        {
            if (btnAddBook.Text == "Add Book")
            {
                btnBack.Enabled = true;
                btnAddBook.Text = "Save";
                btnEdit.Enabled = false;
                btnRemove.Enabled = false;
                dgvBookList.Enabled = false;
                SetFieldsEditable(true);
                txbBookTitle.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtISBN.Text) || string.IsNullOrWhiteSpace(tbxDesc.Text) || string.IsNullOrWhiteSpace(txbAuthor.Text) || string.IsNullOrWhiteSpace(txbBookTitle.Text) || cmbCategory.SelectedIndex == -1 || string.IsNullOrWhiteSpace(cmbCategory.Text))
            {
                MessageBox.Show("Please fill in all fields.", "Incomplete Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            bool added = false;

            try
            {
                con.Open();
                using (SqlTransaction tran = con.BeginTransaction())
                {
                    object catObj;
                    using (SqlCommand catCmd = new SqlCommand("SELECT Category_ID FROM TBL_Category WHERE Category_Name = @Category", con, tran))
                    {
                        catCmd.Parameters.AddWithValue("@Category", cmbCategory.Text);
                        catObj = catCmd.ExecuteScalar();
                    }

                    if (catObj == null || catObj == DBNull.Value)
                    {
                        tran.Rollback();
                        MessageBox.Show("Please select a valid category.", "Invalid Category", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    int categoryId = Convert.ToInt32(catObj);

                    int bookId;
                    using (SqlCommand insertCmd = new SqlCommand("INSERT INTO TBL_Books (ISBN, Title, Author, Category_ID, Description) VALUES (@ISBN, @Title, @Author, @CategoryID, @Description); SELECT SCOPE_IDENTITY();", con, tran))
                    {
                        insertCmd.Parameters.AddWithValue("@ISBN", txtISBN.Text.Trim());
                        insertCmd.Parameters.AddWithValue("@Title", txbBookTitle.Text.Trim());
                        insertCmd.Parameters.AddWithValue("@Author", txbAuthor.Text.Trim());
                        insertCmd.Parameters.AddWithValue("@CategoryID", categoryId);
                        insertCmd.Parameters.AddWithValue("@Description", tbxDesc.Text.Trim());
                        bookId = Convert.ToInt32(insertCmd.ExecuteScalar());
                    }

                    int quantityToAdd = (int)numQuantity.Value;
                    string copyQuery = "INSERT INTO TBL_Book_Copies (Book_ID, Status) VALUES (@BookID, 'Available')";

                    for (int i = 0; i < quantityToAdd; i++)
                    {
                        using (SqlCommand copyCmd = new SqlCommand(copyQuery, con, tran))
                        {
                            copyCmd.Parameters.AddWithValue("@BookID", bookId);
                            copyCmd.ExecuteNonQuery();
                        }
                    }

                    tran.Commit();
                    added = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not add the book:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (con.State != ConnectionState.Closed) con.Close();
            }

            if (added)
            {
                MessageBox.Show("Book added successfully!", "Success");
                ClearFields();
                loadBooks(txbSearch.Text);
            }
        }

        private void txbSearch_TextChanged(object sender, EventArgs e)
        {
            if (_suppressSearch) return;
            loadBooks(txbSearch.Text);
        }

        private void txbSearch_Enter(object sender, EventArgs e)
        {
            if (txbSearch.Text == "Search")
            {
                _suppressSearch = true;
                txbSearch.Text = "";
                txbSearch.ForeColor = Color.Black;
                _suppressSearch = false;
            }
        }

        private void txbSearch_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txbSearch.Text))
            {
                _suppressSearch = true;
                txbSearch.Text = "Search";
                txbSearch.ForeColor = Color.Gray;
                _suppressSearch = false;
            }
        }

        private void numQuantity_ValueChanged(object sender, EventArgs e)
        {

        }

        private void cmbCategory_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void tbxDesc_TextChanged(object sender, EventArgs e)
        {

        }

        private void txtISBN_TextChanged(object sender, EventArgs e)
        {

        }

        private void dgvBookList_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
    }
}
