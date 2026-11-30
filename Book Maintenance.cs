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
        string connectionString = Db.ConnectionString;
        SqlConnection con;
        SqlCommand cmd;

        private void ClearFields()
        {
            txbBookTitle.Clear();
            txbAuthor.Clear();
            cmbCategory.SelectedIndex = -1;
            tbxDesc.Clear();
            txtISBN.Clear();
            tbxDesc.BackColor = Color.WhiteSmoke;
            txbBookTitle.BackColor = Color.WhiteSmoke;
            txbAuthor.BackColor = Color.WhiteSmoke;
            txtISBN.BackColor = Color.WhiteSmoke;

            txtISBN.Enabled = false;
            dgvBookList.Enabled = true;
            btnAddBook.Enabled = true;
            txbBookTitle.Enabled = false;
            txbAuthor.Enabled = false;
            cmbCategory.Enabled = false;
            tbxDesc.Enabled = false;
            btnRemove.Enabled = false;
            btnEdit.Enabled = false;
            numQuantity.Enabled = false;
            btnBack.Enabled = false;
            btnAddBook.Text = "Add Book";
            numQuantity.Value = 1;
        }

        public void loadBooks()
        {
            dgvBookList.DataSource = null;
            con.Open();
                string query = @"SELECT 
                            b.ISBN,
                            b.Book_ID,
                            b.Title, 
                            b.Author, 
                            c.Category_name, 
                            b.Description
                         FROM TBL_Books b
                         INNER JOIN TBL_Category c ON b.Category_ID = c.Category_ID
                         ORDER BY LTRIM(b.Title) ASC";

            using (SqlCommand cmd = new SqlCommand(query, con))
            {
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                DataTable dt = new DataTable();
                da.Fill(dt);
                dgvBookList.DataSource = dt;

                dgvBookList.Columns["Book_ID"].Visible = false;
                dgvBookList.Columns["ISBN"].Visible = false;
                dgvBookList.Columns["Title"].FillWeight = 220;
                dgvBookList.Columns["Author"].FillWeight = 180;
                dgvBookList.Columns["Category_name"].FillWeight = 120;
                dgvBookList.Columns["Description"].FillWeight = 250;

                con.Close();
            }
        }
        public formBookMaintenance()
        {
            InitializeComponent();
            Theme.Apply(this);

            // grid columns share the full width (the old numbers are now relative weights)
            dgvBookList.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            // re-arrange the controls every time the page changes size
            this.Resize += (s, e) => LayoutFill();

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
            RoundButton.roundbutton(this);
            LayoutFill();
            ClearFields();
            loadBooks();
        }

        private void dgvBookList_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            txtISBN.Text = dgvBookList.CurrentRow.Cells["ISBN"].Value.ToString();
            txbBookTitle.Text = dgvBookList.CurrentRow.Cells["Title"].Value.ToString();
            txbAuthor.Text = dgvBookList.CurrentRow.Cells["Author"].Value.ToString();
            cmbCategory.Text = dgvBookList.CurrentRow.Cells["Category_name"].Value.ToString();
            tbxDesc.Text = dgvBookList.CurrentRow.Cells["Description"].Value.ToString();

            if (dgvBookList.CurrentRow.Cells["Book_ID"].Value != null)
            {
                int selectedBookId = Convert.ToInt32(dgvBookList.CurrentRow.Cells["Book_ID"].Value);

                cmd.Connection = con;
                con.Open();
                string countQuery = "SELECT COUNT(*) FROM TBL_Book_Copies WHERE Book_ID = @BookID";
                cmd.CommandText = countQuery;
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("@BookID", selectedBookId);

                int totalCopiesCount = Convert.ToInt32(cmd.ExecuteScalar());
                numQuantity.Value = totalCopiesCount;
                con.Close();
            }


                btnAddBook.Enabled = false;
            btnEdit.Enabled = true;
            btnRemove.Enabled = true;
            btnBack.Enabled = true;
        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("Are you sure you want to remove this book?", "Confirm Removal", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result == DialogResult.Yes)
            {
                con.Open();
                string copyQuery = "DELETE FROM TBL_Book_Copies WHERE Book_ID = @BookID";
                using (SqlCommand cmd = new SqlCommand(copyQuery, con))
                {
                    cmd.Parameters.AddWithValue("@BookID", dgvBookList.CurrentRow.Cells["Book_ID"].Value);
                    cmd.ExecuteNonQuery();
                }

                string query = "DELETE FROM TBL_Books WHERE Book_ID = @BookID";
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@BookID", dgvBookList.CurrentRow.Cells["Book_ID"].Value);
                    cmd.ExecuteNonQuery();
                }
                con.Close();
                loadBooks();
                ClearFields();
            }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (btnEdit.Text == "Edit")
            {
                btnEdit.Text = "Update";
                txtISBN.Enabled = true;
                btnBack.Enabled = true;
                btnAddBook.Enabled = false;
                btnRemove.Enabled = false;
                txbBookTitle.Enabled = true;
                txbAuthor.Enabled = true;
                cmbCategory.Enabled = true;
                tbxDesc.Enabled = true;
                numQuantity.Enabled = true;
                tbxDesc.BackColor = Color.White;
                txbBookTitle.BackColor = Color.White;
                txbAuthor.BackColor = Color.White;
                txtISBN.BackColor = Color.White;
            }
            else
            {
                if (string.IsNullOrEmpty(txtISBN.Text) || string.IsNullOrEmpty(tbxDesc.Text) || string.IsNullOrEmpty(txbAuthor.Text) || string.IsNullOrEmpty(txbBookTitle.Text))
                {
                    MessageBox.Show("Please fill in all fields.", "Incomplete Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                con.Open();
                int targetBookId = Convert.ToInt32(dgvBookList.CurrentRow.Cells["Book_ID"].Value);

                string catQuery = "SELECT Category_ID FROM TBL_Category WHERE Category_Name = @Category";
                cmd = new SqlCommand(catQuery, con);
                cmd.Parameters.AddWithValue("@Category", cmbCategory.Text);
                object catObj = cmd.ExecuteScalar();
                int categoryId = Convert.ToInt32(cmd.ExecuteScalar());

                string updateBookQuery = @"UPDATE TBL_Books SET ISBN = @ISBN,Title = @Title, Author = @Author, Category_ID = @CategoryID, Description = @Description WHERE Book_ID = @BookID";

                    cmd = new SqlCommand(updateBookQuery, con);
                    cmd.Parameters.AddWithValue("@ISBN", txtISBN.Text);
                    cmd.Parameters.AddWithValue("@Title", txbBookTitle.Text);
                    cmd.Parameters.AddWithValue("@Author", txbAuthor.Text);
                    cmd.Parameters.AddWithValue("@CategoryID", categoryId);
                    cmd.Parameters.AddWithValue("@Description", tbxDesc.Text);
                    cmd.Parameters.AddWithValue("@BookID", dgvBookList.CurrentRow.Cells["Book_ID"].Value);
                    cmd.ExecuteNonQuery();

                int desiredQuantity = (int)numQuantity.Value;

                string currentCountQuery = "SELECT COUNT(*) FROM TBL_Book_Copies WHERE Book_ID = @BookID";
                cmd = new SqlCommand(currentCountQuery, con);
                cmd.Parameters.AddWithValue("@BookID", targetBookId);
                int currentCopiesCount = Convert.ToInt32(cmd.ExecuteScalar());

                if (desiredQuantity > currentCopiesCount)
                {
                    int copiesToAdd = desiredQuantity - currentCopiesCount;
                    string insertCopyQuery = "INSERT INTO TBL_Book_Copies (Book_ID, Status) VALUES (@BookID, 'Available')";

                    for (int i = 0; i < copiesToAdd; i++)
                    {
                        cmd = new SqlCommand(insertCopyQuery, con);
                        cmd.Parameters.AddWithValue("@BookID", targetBookId);
                        cmd.ExecuteNonQuery();
                    }
                }
                else if (desiredQuantity < currentCopiesCount)
                {
                    int copiesToRemove = currentCopiesCount - desiredQuantity;
                    string checkAvailableQuery = "SELECT COUNT(*) FROM TBL_Book_Copies WHERE Book_ID = @BookID AND Status = 'Available'";
                    cmd = new SqlCommand(checkAvailableQuery, con);
                    cmd.Parameters.AddWithValue("@BookID", targetBookId);
                    int availableCount = Convert.ToInt32(cmd.ExecuteScalar());

                    if (availableCount < copiesToRemove)
                    {
                        MessageBox.Show("Cannot decrease the quantity to " + desiredQuantity + " because some copies are currently out on loan ('Borrowed').\n\n" +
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

                    cmd = new SqlCommand(deleteCopyQuery, con);
                    cmd.Parameters.AddWithValue("@Count", copiesToRemove);
                    cmd.Parameters.AddWithValue("@BookID", targetBookId);
                    cmd.ExecuteNonQuery();
                }

                con.Close();
                MessageBox.Show("Book details successfully updated!", "Success");

                loadBooks();
                ClearFields();
                btnEdit.Text = "Edit";
            }
        }

        private void btnAddBook_Click(object sender, EventArgs e)
        {
            try
            {
                if (btnAddBook.Text == "Add Book")
                {
                    btnBack.Enabled = true;
                    txtISBN.Enabled = true;
                    btnAddBook.Text = "Save";
                    btnEdit.Enabled = false;
                    btnRemove.Enabled = false;
                    txbBookTitle.Enabled = true;
                    txbAuthor.Enabled = true;
                    cmbCategory.Enabled = true;
                    tbxDesc.Enabled = true;
                    dgvBookList.Enabled = false;
                    numQuantity.Enabled = true;
                    tbxDesc.BackColor = Color.White;
                    txbBookTitle.BackColor = Color.White;
                    txbAuthor.BackColor = Color.White;
                    txtISBN.BackColor = Color.White;
                    txbBookTitle.Focus();
                }
                else
                {
                    if (string.IsNullOrEmpty(txtISBN.Text) || string.IsNullOrEmpty(tbxDesc.Text) || string.IsNullOrEmpty(txbAuthor.Text) || string.IsNullOrEmpty(txbBookTitle.Text))
                    {
                        MessageBox.Show("Please fill in all fields.", "Incomplete Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    con.Open();
                    string catQuery = "SELECT Category_ID FROM TBL_Category WHERE Category_Name = @Category";
                    cmd = new SqlCommand(catQuery, con);
                    cmd.Parameters.AddWithValue("@Category", cmbCategory.Text);
                    int categoryId = Convert.ToInt32(cmd.ExecuteScalar());

                    cmd.CommandText = "INSERT INTO TBL_Books (ISBN,Title, Author, Category_ID, Description) VALUES (@ISBN,@Title, @Author, @CategoryID, @Description) SELECT SCOPE_IDENTITY()";
                    cmd.Parameters.AddWithValue("@ISBN", txtISBN.Text);
                    cmd.Parameters.AddWithValue("@Title", txbBookTitle.Text);
                    cmd.Parameters.AddWithValue("@Author", txbAuthor.Text);
                    cmd.Parameters.AddWithValue("@CategoryID", categoryId);
                    cmd.Parameters.AddWithValue("@Description", tbxDesc.Text);

                    int bookId = Convert.ToInt32(cmd.ExecuteScalar());

                    int quantityToAdd = (int)numQuantity.Value;

                    string copyQuery = "INSERT INTO TBL_Book_Copies (Book_ID, Status) VALUES (@BookID, 'Available')";

                    for (int i = 0; i <= quantityToAdd; i++)
                    {
                        cmd = new SqlCommand(copyQuery, con);
                        cmd.Parameters.AddWithValue("@BookID", bookId);
                        cmd.ExecuteNonQuery();  
                    }
                    con.Close();
                    MessageBox.Show("Book added successfully!", "Success");
                    ClearFields();
                    loadBooks();
                }
            }
            catch (Exception ex) {
                MessageBox.Show("Input Missing: " + ex, "Error");
            }
        }

        private void txbSearch_TextChanged(object sender, EventArgs e)
        {
            if (txbSearch.Text == "Search")
            {
                loadBooks();
            }
            else
            {
                cmbCategory.SelectedIndex = 0;

                con.Open();
                String query = "SELECT b.Book_ID, b.Title, b.Author, c.Category_Name, b.Description FROM TBL_Books b INNER JOIN TBL_Category c ON b.Category_ID = c.Category_ID WHERE b.Title LIKE @keyword OR b.Author LIKE @keyword";

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@keyword", "%" + txbSearch.Text + "%");
                    SqlDataAdapter da = new SqlDataAdapter(cmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvBookList.DataSource = dt;
                    dgvBookList.Columns["Book_ID"].Visible = false;
                    dgvBookList.Columns["Title"].FillWeight = 220;
                    dgvBookList.Columns["Author"].FillWeight = 180;
                    dgvBookList.Columns["Category_Name"].FillWeight = 120;
                    dgvBookList.Columns["Description"].FillWeight = 250;
                    dgvBookList.Columns["ISBN"].Visible = false;

                    con.Close();
                }
            }
        }

        private void txbSearch_Enter(object sender, EventArgs e)
        {
            if (txbSearch.Text == "Search")
            {
                txbSearch.Text = "";
                txbSearch.ForeColor = Color.Black;
            }
        }

        private void txbSearch_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txbSearch.Text))
            {
                txbSearch.Text = "Search";
                txbSearch.ForeColor = Color.Gray;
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
