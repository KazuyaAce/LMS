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
    public partial class frmUserMaintenance : Form
    {
        string connectionString = Db.ConnectionString;
        SqlConnection con;
        SqlCommand cmd;
        private void resetFields()
        {
            txtFirstName.Clear();
            txtLastName.Clear();
            txtContactNumber.Clear();
            txtStudentID.Clear();

            btnBack.Text = "Cancel";
            btnEdit.Text = "Edit";
            btnAdd.Text = "Add";

            btnBack.Enabled = false;
            btnEdit.Enabled = false;
            btnRemove.Enabled = false;
            btnAdd.Enabled = true;
            dgvUsers.Enabled = true;
            txtFirstName.Enabled = false;
            txtLastName.Enabled = false;
            txtContactNumber.Enabled = false;
            txtStudentID.Enabled = false;

            txtFirstName.BackColor = Color.WhiteSmoke;
            txtLastName.BackColor = Color.WhiteSmoke;
            txtContactNumber.BackColor = Color.WhiteSmoke;
            txtStudentID.BackColor = Color.WhiteSmoke;
        }

        public void loadUsers()
        {
            string query = @"SELECT 
                            u.User_ID,
                            u.FirstName,
                            u.LastName,
                            u.ContactNumber,
                            u.Student_ID
                         FROM TBL_Users u";

            try
            {
                con.Open();
                using (SqlCommand queryCmd = new SqlCommand(query, con))
                {
                    SqlDataAdapter da = new SqlDataAdapter(queryCmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvUsers.DataSource = dt;

                    if (dgvUsers.Columns.Contains("User_ID")) dgvUsers.Columns["User_ID"].Visible = false;
                    if (dgvUsers.Columns.Contains("FirstName")) dgvUsers.Columns["FirstName"].FillWeight = 100;
                    if (dgvUsers.Columns.Contains("LastName")) dgvUsers.Columns["LastName"].FillWeight = 100;
                    if (dgvUsers.Columns.Contains("ContactNumber")) dgvUsers.Columns["ContactNumber"].FillWeight = 100;
                    if (dgvUsers.Columns.Contains("Student_ID")) dgvUsers.Columns["Student_ID"].FillWeight = 120;
                }
            }
            finally
            {
                if (con.State != ConnectionState.Closed) con.Close();
            }
        }
        public frmUserMaintenance()
        {
            InitializeComponent();
            Theme.Apply(this);

            dgvUsers.MultiSelect = false;
            dgvUsers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            this.Resize += (s, e) => LayoutFill();

            con = new SqlConnection(connectionString);
            cmd = new SqlCommand();
        }

       
        // Positions every control from the page's CURRENT size, so the page fills the window
        private void LayoutFill()
        {
            int W = ClientSize.Width, H = ClientSize.Height;
            if (W <= 0 || H <= 0) return;
            const int pad = 24, gap = 16, labelRight = 106, fieldLeft = 122;

            int fieldW = Math.Max(200, W - fieldLeft - pad);
            foreach (TextBox tb in new TextBox[] { txtFirstName, txtLastName, txtContactNumber, txtStudentID })
                tb.Width = fieldW;

            foreach (Label l in new Label[] { lblFirstName, lblLastName, lblContactNumber, lblStudentID })
                l.Left = labelRight - l.Width;

            Button[] buttons = { btnAdd, btnEdit, btnRemove, btnBack };
            int bw = (W - 2 * pad - gap * (buttons.Length - 1)) / buttons.Length;
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].SetBounds(pad + i * (bw + gap), 216, bw, 35);

            int gridTop = 261;
            dgvUsers.SetBounds(pad, gridTop, W - 2 * pad, Math.Max(80, H - pad - gridTop));
            RoundButton.roundbutton(this);
        }

        private void frmUserMaintenance_Load(object sender, EventArgs e)
        {
            LayoutFill();
            resetFields();
            loadUsers();
        }

        private bool ValidateUserInputs()
        {
            string first = txtFirstName.Text.Trim();
            string last = txtLastName.Text.Trim();
            string contact = txtContactNumber.Text.Trim();
            string studentId = txtStudentID.Text.Trim();

            if (string.IsNullOrEmpty(first) || string.IsNullOrEmpty(last) || string.IsNullOrEmpty(contact) || string.IsNullOrEmpty(studentId))
            {
                MessageBox.Show("Please fill in all fields.", "Incomplete Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (!contact.All(char.IsDigit))
            {
                MessageBox.Show("Contact Number must be numbers only!", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtContactNumber.Focus();
                return false;
            }
            if (studentId.StartsWith("-") || studentId.EndsWith("-") || !studentId.All(c => char.IsDigit(c) || c == '-') || !studentId.Any(char.IsDigit))
            {
                MessageBox.Show("Student ID must contain numbers only (hyphens allowed, e.g. 2024-0001)!", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtStudentID.Focus();
                return false;
            }
            return true;
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (btnBack.Text == "Cancel")
            {
                resetFields();
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            if (btnAdd.Text == "Add")
            {
                btnAdd.Text = "Save";

                dgvUsers.Enabled = false;
                btnBack.Enabled = true;
                txtFirstName.Enabled = true;
                txtLastName.Enabled = true;
                txtContactNumber.Enabled = true;
                txtStudentID.Enabled = true;

                txtFirstName.BackColor = Color.White;
                txtLastName.BackColor = Color.White;
                txtContactNumber.BackColor = Color.White;
                txtStudentID.BackColor = Color.White;
                txtFirstName.Focus();
            }
            else
            {
                if (!ValidateUserInputs()) return;

                bool added = false;
                try
                {
                    con.Open();
                    string query = "INSERT INTO TBL_Users (FirstName, LastName, ContactNumber, Student_ID) VALUES (@FirstName, @LastName, @ContactNumber, @StudentID); SELECT SCOPE_IDENTITY();";

                    using (SqlCommand insertCmd = new SqlCommand(query, con))
                    {
                        insertCmd.Parameters.AddWithValue("@FirstName", txtFirstName.Text.Trim());
                        insertCmd.Parameters.AddWithValue("@LastName", txtLastName.Text.Trim());
                        insertCmd.Parameters.AddWithValue("@ContactNumber", txtContactNumber.Text.Trim());
                        insertCmd.Parameters.AddWithValue("@StudentID", txtStudentID.Text.Trim());
                        insertCmd.ExecuteScalar();
                    }
                    added = true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Could not add user:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    if (con.State != ConnectionState.Closed) con.Close();
                }

                if (added)
                {
                    MessageBox.Show("User added successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    resetFields();
                    loadUsers();
                }
            }
        }

        private void dgvUsers_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || dgvUsers.CurrentRow == null) return;

            txtFirstName.Text = Convert.ToString(dgvUsers.CurrentRow.Cells["FirstName"].Value);
            txtLastName.Text = Convert.ToString(dgvUsers.CurrentRow.Cells["LastName"].Value);
            txtContactNumber.Text = Convert.ToString(dgvUsers.CurrentRow.Cells["ContactNumber"].Value);
            txtStudentID.Text = Convert.ToString(dgvUsers.CurrentRow.Cells["Student_ID"].Value);

            btnAdd.Enabled = false;
            btnEdit.Enabled = true;
            btnRemove.Enabled = true;
            btnBack.Text = "Cancel";
            btnBack.Enabled = true;
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (btnEdit.Text == "Edit")
            {
                if (dgvUsers.CurrentRow == null) return;
                btnEdit.Text = "Update";

                dgvUsers.Enabled = false;
                btnRemove.Enabled = false;
                btnBack.Enabled = true;
                txtFirstName.Enabled = true;
                txtLastName.Enabled = true;
                txtContactNumber.Enabled = true;
                txtStudentID.Enabled = true;

                txtFirstName.BackColor = Color.White;
                txtLastName.BackColor = Color.White;
                txtContactNumber.BackColor = Color.White;
                txtStudentID.BackColor = Color.White;
                txtFirstName.Focus();
            }
            else
            {
                if (dgvUsers.CurrentRow == null) return;
                if (!ValidateUserInputs()) return;

                bool updated = false;
                try
                {
                    con.Open();
                    string query = "UPDATE TBL_Users SET FirstName = @FirstName, LastName = @LastName, ContactNumber = @ContactNumber, Student_ID = @StudentID WHERE User_ID = @UserID";
                    using (SqlCommand updateCmd = new SqlCommand(query, con))
                    {
                        updateCmd.Parameters.AddWithValue("@FirstName", txtFirstName.Text.Trim());
                        updateCmd.Parameters.AddWithValue("@LastName", txtLastName.Text.Trim());
                        updateCmd.Parameters.AddWithValue("@ContactNumber", txtContactNumber.Text.Trim());
                        updateCmd.Parameters.AddWithValue("@StudentID", txtStudentID.Text.Trim());
                        updateCmd.Parameters.AddWithValue("@UserID", dgvUsers.CurrentRow.Cells["User_ID"].Value);
                        updateCmd.ExecuteNonQuery();
                    }
                    updated = true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Could not update user:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    if (con.State != ConnectionState.Closed) con.Close();
                }

                if (updated)
                {
                    MessageBox.Show("User updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    resetFields();
                    loadUsers();
                }
            }
        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            if (dgvUsers.CurrentRow == null) return;

            DialogResult result = MessageBox.Show("Are you sure you want to remove this User?", "Confirm Removal", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result != DialogResult.Yes) return;

            bool removed = false;
            try
            {
                con.Open();
                string query = "DELETE FROM TBL_Users WHERE User_ID = @UserID";
                using (SqlCommand delCmd = new SqlCommand(query, con))
                {
                    delCmd.Parameters.AddWithValue("@UserID", dgvUsers.CurrentRow.Cells["User_ID"].Value);
                    delCmd.ExecuteNonQuery();
                }
                removed = true;
            }
            catch (Exception)
            {
                MessageBox.Show("The user could not be removed.(Still in use or have records)", "Error removing user", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (con.State != ConnectionState.Closed) con.Close();
            }

            if (removed)
            {
                loadUsers();
                resetFields();
            }
        }

        private void lblStudentID_Click(object sender, EventArgs e)
        {

        }

        private void dgvUsers_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void txtFirstName_TextChanged(object sender, EventArgs e)
        {

        }
    }
}
