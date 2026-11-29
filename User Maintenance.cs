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
            con.Open();
            string query = @"SELECT 
                            u.User_ID,
                            u.FirstName,
                            u.LastName,
                            u.ContactNumber,
                            u.Student_ID
                         FROM TBL_Users u";

            using (SqlCommand cmd = new SqlCommand(query, con))
            {
                SqlDataAdapter da = new SqlDataAdapter(cmd);
                DataTable dt = new DataTable();
                da.Fill(dt);
                dgvUsers.DataSource = dt;

                dgvUsers.Columns["User_ID"].Visible = false;
                dgvUsers.Columns["FirstName"].FillWeight = 100;
                dgvUsers.Columns["LastName"].FillWeight = 100;
                dgvUsers.Columns["ContactNumber"].FillWeight = 100;
                dgvUsers.Columns["Student_ID"].FillWeight = 120;

                con.Close();
            }
        }
        public frmUserMaintenance()
        {
            InitializeComponent();
            Theme.Apply(this);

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
        }

        private void frmUserMaintenance_Load(object sender, EventArgs e)
        {
            RoundButton.roundbutton(this);
            LayoutFill();
            resetFields();
            loadUsers();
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
                if (string.IsNullOrEmpty(txtFirstName.Text) || string.IsNullOrEmpty(txtLastName.Text) || string.IsNullOrEmpty(txtContactNumber.Text) || string.IsNullOrEmpty(txtStudentID.Text))
                {
                    MessageBox.Show("Please fill in all fields.", "Incomplete Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (!long.TryParse(txtContactNumber.Text, out _))
                {
                    MessageBox.Show("Contact Number must be numbers only!", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtContactNumber.Focus();
                    return;
                }
                if (!long.TryParse(txtStudentID.Text, out _))
                {
                    MessageBox.Show("Student ID must be numbers only!", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtStudentID.Focus();
                    return;
                }

                con.Open();

                string query = "INSERT INTO TBL_Users (FirstName, LastName, ContactNumber, Student_ID) VALUES (@FirstName, @LastName, @ContactNumber, @StudentID) SELECT SCOPE_IDENTITY()";
                
                cmd = new SqlCommand(query, con);
                cmd.Parameters.AddWithValue("@FirstName", txtFirstName.Text);
                cmd.Parameters.AddWithValue("@LastName", txtLastName.Text);
                cmd.Parameters.AddWithValue("@ContactNumber", txtContactNumber.Text);
                cmd.Parameters.AddWithValue("@StudentID", txtStudentID.Text);

                object result = cmd.ExecuteScalar();
                int newUserId = Convert.ToInt32(result);

                
                con.Close();

                MessageBox.Show("User added successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                resetFields();
                loadUsers();
            }
        }

        private void dgvUsers_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            txtFirstName.Text = dgvUsers.CurrentRow.Cells["FirstName"].Value.ToString();
            txtLastName.Text = dgvUsers.CurrentRow.Cells["LastName"].Value.ToString();
            txtContactNumber.Text = dgvUsers.CurrentRow.Cells["ContactNumber"].Value.ToString();
            txtStudentID.Text = dgvUsers.CurrentRow.Cells["Student_ID"].Value.ToString();

            btnAdd.Enabled = false;
            btnEdit.Enabled = true;
            btnRemove.Enabled = true;
            btnBack.Text = "Cancel";
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (btnEdit.Text == "Edit")
            {
                btnEdit.Text = "Update";
                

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
            if (string.IsNullOrEmpty(txtFirstName.Text) || string.IsNullOrEmpty(txtLastName.Text) || string.IsNullOrEmpty(txtContactNumber.Text) || string.IsNullOrEmpty(txtStudentID.Text))
                {
                    MessageBox.Show("Please fill in all fields.", "Incomplete Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            if (!long.TryParse(txtContactNumber.Text, out _))
                {
                    MessageBox.Show("Contact Number must be numbers only!", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtContactNumber.Focus();
                    return;
                }
            if (!long.TryParse(txtStudentID.Text, out _))
                {
                    MessageBox.Show("Student ID must be numbers only!", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtStudentID.Focus();
                    return;
                }

                con.Open();
                string query = "UPDATE TBL_Users SET FirstName = @FirstName, LastName = @LastName, ContactNumber = @ContactNumber, Student_ID = @StudentID WHERE User_ID = @UserID";
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@FirstName", txtFirstName.Text);
                    cmd.Parameters.AddWithValue("@LastName", txtLastName.Text);
                    cmd.Parameters.AddWithValue("@ContactNumber", txtContactNumber.Text);
                    cmd.Parameters.AddWithValue("@StudentID", txtStudentID.Text);
                    cmd.Parameters.AddWithValue("@UserID", dgvUsers.CurrentRow.Cells["User_ID"].Value);
                    cmd.ExecuteNonQuery();
                }
                con.Close();
                resetFields();
                loadUsers();
            }

        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            try
            {
                DialogResult result = MessageBox.Show("Are you sure you want to remove this User?", "Confirm Removal", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (result == DialogResult.Yes)
                {
                    con.Open();
                    string query = "DELETE FROM TBL_Users WHERE User_ID = @UserID";
                    using (SqlCommand cmd = new SqlCommand(query, con))
                    {
                        cmd.Parameters.AddWithValue("@UserID", dgvUsers.CurrentRow.Cells["User_ID"].Value);
                        cmd.ExecuteNonQuery();
                    }
                    con.Close();
                    loadUsers();
                    resetFields();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("The user could not be removed.(Still in use or have records)", "Error removing user", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
