using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;
using System.Runtime.InteropServices;

namespace LMS
{
    public partial class formMainLibary : Form
    {
        //testing
        string connectionString = Db.ConnectionString;
        // lets the borderless window be dragged by its green menu bar
        [DllImport("user32.dll")] private static extern bool ReleaseCapture();
        [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;

        private readonly Pen borderPen = new Pen(Theme.Line);

        SqlConnection con;
        SqlCommand cmd;
        private bool _suppressFilter = false;

        public void getbooks()
        {
            LoadBooks();
        }

        private void LoadBooks()
        {
            string search = txbSearchBook.Text;
            bool hasSearch = !string.IsNullOrWhiteSpace(search) && search != "Book & Author Search";
            string selectedCategory = cmbCategory.SelectedItem != null ? cmbCategory.SelectedItem.ToString() : null;
            bool hasCategory = !string.IsNullOrWhiteSpace(selectedCategory) && selectedCategory != "- Any -";

            StringBuilder sql = new StringBuilder(@"SELECT 
                            b.ISBN,
                            b.Book_ID,
                            b.Title, 
                            b.Author, 
                            c.Category_Name AS [Category_Name], 
                            b.Description,
                            CASE 
                                WHEN COUNT(CASE WHEN cp.Status = 'Available' THEN 1 END) > 0 THEN 'Available'
                                WHEN COUNT(cp.Copy_ID) > 0
                                     AND COUNT(CASE WHEN cp.Status = 'Lost' THEN 1 END) = COUNT(cp.Copy_ID) THEN 'Lost'
                                WHEN COUNT(cp.Copy_ID) = 0 THEN 'No Copies'
                                ELSE 'Borrowed'
                            END AS [Status]
                         FROM TBL_Books b
                         INNER JOIN TBL_Category c ON b.Category_ID = c.Category_ID
                         LEFT JOIN TBL_Book_Copies cp ON b.Book_ID = cp.Book_ID");

            List<string> where = new List<string>();
            if (hasSearch) where.Add("(b.Title LIKE @keyword OR b.Author LIKE @keyword)");
            if (hasCategory) where.Add("c.Category_Name = @CategoryName");
            if (where.Count > 0) sql.Append(" WHERE ").Append(string.Join(" AND ", where));

            sql.Append(" GROUP BY b.Book_ID, b.Title, b.Author, c.Category_Name, b.Description, b.ISBN");
            sql.Append(" ORDER BY LTRIM(b.Title) ASC, [Status] DESC");

            try
            {
                con.Open();
                using (SqlCommand queryCmd = new SqlCommand(sql.ToString(), con))
                {
                    if (hasSearch) queryCmd.Parameters.AddWithValue("@keyword", "%" + search + "%");
                    if (hasCategory) queryCmd.Parameters.AddWithValue("@CategoryName", selectedCategory);

                    SqlDataAdapter da = new SqlDataAdapter(queryCmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvBookList.DataSource = dt;
                    if (dgvBookList.Columns.Contains("ISBN")) dgvBookList.Columns["ISBN"].Visible = false;
                    if (dgvBookList.Columns.Contains("Book_ID")) dgvBookList.Columns["Book_ID"].Visible = false;
                    if (dgvBookList.Columns.Contains("Description")) dgvBookList.Columns["Description"].Visible = false;
                }
            }
            finally
            {
                if (con.State != ConnectionState.Closed) con.Close();
            }
        }

        public formMainLibary()
        {
            InitializeComponent();
            Theme.Apply(this);
            RoundButton.roundbutton(this);

            // thin border, since the window has no title bar; keep the title centered
            this.Paint += (s2, pe) => pe.Graphics.DrawRectangle(borderPen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            this.Resize += (s2, re) => { CenterTitle(); FitPage(currentPage); };
            CenterTitle();

            // Columns share the grid's full width (weights = relative widths)
            dgvBookList.MultiSelect = false;
            dgvBookList.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvBookList.DataBindingComplete += (s, ev) =>
            {
                if (dgvBookList.Columns.Contains("Title")) dgvBookList.Columns["Title"].FillWeight = 40;
                if (dgvBookList.Columns.Contains("Author")) dgvBookList.Columns["Author"].FillWeight = 30;
                if (dgvBookList.Columns.Contains("Category_Name"))
                {
                    dgvBookList.Columns["Category_Name"].FillWeight = 15;
                    dgvBookList.Columns["Category_Name"].HeaderText = "Category";
                }
                if (dgvBookList.Columns.Contains("Status")) dgvBookList.Columns["Status"].FillWeight = 15;
            };
            con = new SqlConnection(connectionString);
            cmd = new SqlCommand();
            cmd.Connection = con;
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void formMainLibary_Load(object sender, EventArgs e)
        {
            _suppressFilter = true;
            cmbCategory.SelectedIndex = 0;   // show "- Any -" instead of a blank box
            _suppressFilter = false;
            getbooks();
            dgvBookList.Focus();
        }

        private void bookMaintenanceToolStripMenuItem_Click(object sender, EventArgs e)
        {
            formBookMaintenance formBookMaintenance = new formBookMaintenance();
            ShowPage(formBookMaintenance);
        }

        private void recordsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            formRecords formRecords = new formRecords(this);
            ShowPage(formRecords);
        }

        private void txbSearch_TextChanged(object sender, EventArgs e)
        {
            if (_suppressFilter) return;
            LoadBooks();
        }

        private void btnDetails_Click(object sender, EventArgs e)
        {
            if (dgvBookList.CurrentRow != null) 
            {
                DataGridViewRow selectedRow = dgvBookList.CurrentRow;

                int bookId = Convert.ToInt32(selectedRow.Cells["Book_ID"].Value);
                string ISBN = Convert.ToString(selectedRow.Cells["ISBN"].Value);
                string title = Convert.ToString(selectedRow.Cells["Title"].Value);
                string author = Convert.ToString(selectedRow.Cells["Author"].Value);
                string category = Convert.ToString(selectedRow.Cells["Category_Name"].Value);
                string description = Convert.ToString(selectedRow.Cells["Description"].Value);
                string status = Convert.ToString(selectedRow.Cells["Status"].Value);

                Details detailWindow = new Details(bookId, ISBN, title, author, category, description, status);
                detailWindow.ShowDialog();
            }
            else
            {
                MessageBox.Show("Please select a book to view details.", "No Book Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
       

        private void dgvBookList_SelectionChanged(object sender, EventArgs e)
        {
            // CurrentRow is null while the grid is reloading or when a search returns no books
            if (dgvBookList.CurrentRow == null || dgvBookList.SelectedRows.Count == 0)
            {
                btnDetails.Enabled = false;
                btnBorrow.Enabled = false;
                return;
            }

            btnDetails.Enabled = true;

            object status = dgvBookList.CurrentRow.Cells["Status"].Value;
            btnBorrow.Enabled = status != null && status.ToString() == "Available";
        }

        private void cmbCategory_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressFilter || cmbCategory.SelectedItem == null) return;
            LoadBooks();
        }

        private void txbSearchBook_Enter(object sender, EventArgs e)
        {
            if (txbSearchBook.Text == "Book & Author Search")
            {
                _suppressFilter = true;
                txbSearchBook.Text = "";
                txbSearchBook.ForeColor = Color.Black;
                _suppressFilter = false;
            }
        }

        private void txbSearchBook_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txbSearchBook.Text))
            {
                _suppressFilter = true;
                txbSearchBook.Text = "Book & Author Search";
                txbSearchBook.ForeColor = Color.Gray;
                _suppressFilter = false;
            }
        }

        private void btnBorrow_Click(object sender, EventArgs e)
        {
            if (dgvBookList.CurrentRow != null && dgvBookList.SelectedRows.Count > 0)
            {
                DataGridViewRow selectedRow = dgvBookList.CurrentRow;
                int bookId = Convert.ToInt32(selectedRow.Cells["Book_ID"].Value);
                string bookTitle = Convert.ToString(selectedRow.Cells["Title"].Value);
                Form1 form1 = new Form1(bookId, bookTitle);
                form1.ShowDialog();
                getbooks();
            }
        }

        // -- Pages: Book Maintenance / User Maintenance / Records open INSIDE this window --
        private Form currentPage;

        private Control[] MainContent()
        {
            return new Control[] { label1, txbSearchBook, cmbCategory, dgvBookList, btnBorrow, btnDetails };
        }

        private void ShowPage(Form page)
        {
            // switching straight from one page to another: drop the old one quietly
            if (currentPage != null)
            {
                currentPage.FormClosed -= OnPageClosed;
                currentPage.Close();
                currentPage = null;
            }

            foreach (Control c in MainContent()) c.Visible = false;

            page.TopLevel = false;                       // lets a form live inside another form
            page.FormBorderStyle = FormBorderStyle.None; // no title bar, no minimize/maximize/X
            page.FormClosed += OnPageClosed;
            this.Controls.Add(page);

            // make the page fill the whole area under the green bar, whatever size it was designed at
            FitPage(page);

            currentPage = page;
            page.BringToFront();
            page.Show();
        }

        // Stretches a page to fill everything under the green menu bar (inside the thin border).
        // Called when a page opens and again whenever this window is resized.
        private void FitPage(Form page)
        {
            if (page == null || page.IsDisposed) return;
            int top = menuStrip1.Height;
            page.SetBounds(1, top, ClientSize.Width - 2, ClientSize.Height - top - 1);
        }

        private void OnPageClosed(object sender, FormClosedEventArgs e)
        {
            // the page's Back button closed it: bring the book list back and refresh it
            currentPage = null;
            foreach (Control c in MainContent()) c.Visible = true;
            getbooks();
            dgvBookList.Focus();
        }

        private void closeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void menuStrip1_MouseDown(object sender, MouseEventArgs e)
        {
            // only drag from empty space in the bar, not from the menu items
            if (e.Button == MouseButtons.Left && menuStrip1.GetItemAt(e.Location) == null)
            {
                ReleaseCapture();
                SendMessage(this.Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
        }

        private void CenterTitle()
        {
            label1.Left = (ClientSize.Width - label1.Width) / 2;
        }

        private void userMaintenanceToolStripMenuItem_Click(object sender, EventArgs e)
        {
            frmUserMaintenance frmUserMaintenance = new frmUserMaintenance();
            ShowPage(frmUserMaintenance);
        }

        private void homeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (currentPage == null)
            {
                
            }
            else
            {
                currentPage.Close();
            }
        }
    }
}
