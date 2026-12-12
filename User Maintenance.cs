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
        private static readonly Color LockedFieldBackColor = Color.FromArgb(212, 204, 188);
        private readonly Dictionary<TextBox, CueHintWindow> _cueHints = new Dictionary<TextBox, CueHintWindow>();
        private readonly ToolTip _lockedTip = new ToolTip();

        string connectionString = Db.ConnectionString;
        SqlConnection con;
        SqlCommand cmd;
        private bool _suppressIdEvents = false;
        private bool _suppressFilter = false;

        // for cmbUserType if one of them selected, txtStudentID will print one of these prefixes
        private static string GetPrefixForUserType(string userType)
        {
            if (string.Equals(userType, "Teacher", StringComparison.OrdinalIgnoreCase)) return "TCH-";
            if (string.Equals(userType, "Student", StringComparison.OrdinalIgnoreCase)) return "STU-";
            return string.Empty;
        }
        // So it can detect the user type from the ID, if the user types in the ID first
        private static string DetectUserTypeFromId(string studentId)
        {
            if (string.IsNullOrWhiteSpace(studentId)) return "-User Type-";
            string trimmed = studentId.Trim();
            if (trimmed.StartsWith("TCH-", StringComparison.OrdinalIgnoreCase)) return "Teacher";
            if (trimmed.StartsWith("STU-", StringComparison.OrdinalIgnoreCase)) return "Student";
            return "-User Type-";
        }
        // Strips the prefix from the ID, if it has one, and returns the rest of the ID
        private static string StripIdBody(string text, string activePrefix)
        {
            string trimmed = (text ?? string.Empty).TrimStart();
            if (trimmed.StartsWith("TCH-", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("STU-", StringComparison.OrdinalIgnoreCase))
            {
                return trimmed.Substring(4);
            }

            if (!string.IsNullOrEmpty(activePrefix))
            {
                string stem = activePrefix.TrimEnd('-');
                if (activePrefix.StartsWith(trimmed, StringComparison.OrdinalIgnoreCase))
                    return string.Empty;
                if (trimmed.StartsWith(stem, StringComparison.OrdinalIgnoreCase))
                    return trimmed.Substring(stem.Length);
            }

            return trimmed;
        }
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
                SetCueBanner(txtFirstName, "e.g. Juan");
                SetCueBanner(txtLastName, "e.g. Dela Cruz");
                SetCueBanner(txtContactNumber, "Numbers only (e.g. 09123456789)");
                SetCueBanner(txtStudentID, "Select User Type, then enter ID (e.g. 2024-0001)");
            }
            else
            {
                SetCueBanner(txtFirstName, "");
                SetCueBanner(txtLastName, "");
                SetCueBanner(txtContactNumber, "");
                SetCueBanner(txtStudentID, "");
            }
        }

        private void ShowLockedHint(Control target)
        {
            string message = btnEdit.Enabled
                ? "Click 'Edit' to modify this user, or 'Cancel' to clear."
                : "Click 'Add' to add a new user, or select one from the list.";
            _lockedTip.Show(message, target, 0, target.Height + 4, 2500);
        }

        private void WireLockedInputHints()
        {
            foreach (TextBox tb in new TextBox[] { txtFirstName, txtLastName, txtContactNumber, txtStudentID })
            {
                tb.MouseDown += (s, e) =>
                {
                    if (tb.ReadOnly) ShowLockedHint(tb);
                };
            }

            this.MouseDown += (s, e) =>
            {
                Control hit = GetChildAtPoint(e.Location);
                if (hit == cmbUserType && !cmbUserType.Enabled)
                {
                    ShowLockedHint(hit);
                }
            };

            this.FormClosed += (s, e) => _lockedTip.Dispose();
        }

        private void SetFieldsEditable(bool editable)
        {
            if (editable) _lockedTip.RemoveAll();

            TextBox[] inputs = { txtFirstName, txtLastName, txtContactNumber, txtStudentID };
            foreach (TextBox tb in inputs)
            {
                tb.Enabled = true;
                tb.ReadOnly = !editable;
                tb.TabStop = editable;
                tb.BackColor = editable ? Color.White : LockedFieldBackColor;
                tb.ForeColor = editable ? Color.FromArgb(43, 38, 32) : Color.FromArgb(75, 68, 58);
            }

            cmbUserType.Enabled = editable;
            cmbUserType.BackColor = editable ? Color.White : LockedFieldBackColor;
            ApplyInputHints(editable);
        }

        private void resetFields()
        {
            _suppressIdEvents = true;
            txtFirstName.Clear();
            txtLastName.Clear();
            txtContactNumber.Clear();
            txtStudentID.Clear();
            cmbUserType.SelectedIndex = 0;
            _suppressIdEvents = false;

            btnBack.Text = "Cancel";
            btnEdit.Text = "Edit";
            btnAdd.Text = "Add";

            btnBack.Enabled = false;
            btnEdit.Enabled = false;
            btnRemove.Enabled = false;
            btnAdd.Enabled = true;
            dgvUsers.Enabled = true;
            cmbTSfilter.Enabled = true;
            SetFieldsEditable(false);
        }

        public void loadUsers()
        {
            string selectedFilter = cmbTSfilter.SelectedItem != null ? cmbTSfilter.SelectedItem.ToString() : string.Empty;
            string filterPrefix = null;
            if (selectedFilter == "Teacher") filterPrefix = "TCH-%";
            else if (selectedFilter == "Student") filterPrefix = "STU-%";

            string query = @"SELECT 
                            u.User_ID,
                            u.FirstName,
                            u.LastName,
                            u.ContactNumber,
                            u.Student_ID
                         FROM TBL_Users u";
            if (filterPrefix != null)
                query += " WHERE u.Student_ID LIKE @Prefix";

            try
            {
                con.Open();
                using (SqlCommand queryCmd = new SqlCommand(query, con))
                {
                    if (filterPrefix != null)
                        queryCmd.Parameters.AddWithValue("@Prefix", filterPrefix);

                    SqlDataAdapter da = new SqlDataAdapter(queryCmd);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvUsers.DataSource = dt;

                    if (dgvUsers.Columns.Contains("User_ID")) dgvUsers.Columns["User_ID"].Visible = false;
                    if (dgvUsers.Columns.Contains("FirstName")) dgvUsers.Columns["FirstName"].FillWeight = 100;
                    if (dgvUsers.Columns.Contains("LastName")) dgvUsers.Columns["LastName"].FillWeight = 100;
                    if (dgvUsers.Columns.Contains("ContactNumber")) dgvUsers.Columns["ContactNumber"].FillWeight = 100;
                    if (dgvUsers.Columns.Contains("Student_ID"))
                    {
                        dgvUsers.Columns["Student_ID"].HeaderText = "ID";
                        dgvUsers.Columns["Student_ID"].FillWeight = 120;
                    }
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

            if (!cmbUserType.Items.Contains("-User Type-"))
                cmbUserType.Items.Insert(0, "-User Type-");
            cmbUserType.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbUserType.SelectedIndex = 0;

            if (!cmbTSfilter.Items.Contains("-All Users-"))
                cmbTSfilter.Items.Insert(0, "-All Users-");
            cmbTSfilter.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTSfilter.SelectedIndex = 0;

            cmbUserType.SelectedIndexChanged += cmbUserType_SelectedIndexChanged;
            txtStudentID.TextChanged += txtStudentID_TextChanged;
            cmbTSfilter.SelectedIndexChanged += cmbTSfilter_SelectedIndexChanged;

            dgvUsers.MultiSelect = false;
            dgvUsers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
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
            const int pad = 24, gap = 16, labelRight = 106, fieldLeft = 122;

            int fieldW = Math.Max(200, W - fieldLeft - pad);
            foreach (TextBox tb in new TextBox[] { txtFirstName, txtLastName, txtContactNumber })
                tb.Width = fieldW;

            cmbUserType.Left = fieldLeft;
            int idLeft = cmbUserType.Right + 6;
            txtStudentID.Left = idLeft;
            txtStudentID.Width = Math.Max(100, fieldLeft + fieldW - idLeft);

            foreach (Label l in new Label[] { lblFirstName, lblLastName, lblContactNumber, lblStudentID })
                l.Left = labelRight - l.Width;

            Button[] buttons = { btnAdd, btnEdit, btnRemove, btnBack };
            int bw = (W - 2 * pad - gap * (buttons.Length - 1)) / buttons.Length;
            for (int i = 0; i < buttons.Length; i++)
                buttons[i].SetBounds(pad + i * (bw + gap), 216, bw, 35);

            cmbTSfilter.Location = new Point(pad, 263);

            int gridTop = 290;
            dgvUsers.SetBounds(pad, gridTop, W - 2 * pad, Math.Max(80, H - pad - gridTop));
            RoundButton.roundbutton(this);
        }

        private void frmUserMaintenance_Load(object sender, EventArgs e)
        {
            LayoutFill();
            _suppressFilter = true;
            cmbTSfilter.SelectedIndex = 0;
            _suppressFilter = false;
            resetFields();
            loadUsers();
        }

        private void cmbUserType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressIdEvents || txtStudentID.ReadOnly) return;

            string prefix = GetPrefixForUserType(cmbUserType.Text);
            string body = StripIdBody(txtStudentID.Text, prefix);

            _suppressIdEvents = true;
            txtStudentID.Text = prefix + body;
            _suppressIdEvents = false;

            txtStudentID.SelectionStart = txtStudentID.Text.Length;
            txtStudentID.SelectionLength = 0;
            txtStudentID.Focus();
        }

        private void txtStudentID_TextChanged(object sender, EventArgs e)
        {
            if (_suppressIdEvents || txtStudentID.ReadOnly) return;

            string prefix = GetPrefixForUserType(cmbUserType.Text);
            string current = txtStudentID.Text;

            if (string.IsNullOrEmpty(prefix))
            {
                string detected = DetectUserTypeFromId(current);
                if (detected != "-User Type-")
                {
                    string expectedPrefix = GetPrefixForUserType(detected);
                    int caret = txtStudentID.SelectionStart;
                    _suppressIdEvents = true;
                    cmbUserType.SelectedItem = detected;
                    if (!current.StartsWith(expectedPrefix, StringComparison.Ordinal))
                    {
                        txtStudentID.Text = expectedPrefix + current.Substring(expectedPrefix.Length);
                        txtStudentID.SelectionStart = Math.Min(caret, txtStudentID.Text.Length);
                    }
                    _suppressIdEvents = false;
                }
                return;
            }

            if (!current.StartsWith(prefix, StringComparison.Ordinal))
            {
                string body = StripIdBody(current, prefix);
                bool wasEmpty = string.IsNullOrEmpty(body);
                _suppressIdEvents = true;
                txtStudentID.Text = prefix + body;
                txtStudentID.SelectionStart = wasEmpty ? prefix.Length : txtStudentID.Text.Length;
                txtStudentID.SelectionLength = 0;
                _suppressIdEvents = false;
            }
        }

        private void cmbTSfilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_suppressFilter) return;
            resetFields();
            loadUsers();
        }

        private bool ValidateUserInputs()
        {
            string first = txtFirstName.Text.Trim();
            string last = txtLastName.Text.Trim();
            string contact = txtContactNumber.Text.Trim();
            string studentId = txtStudentID.Text.Trim();
            string prefix = GetPrefixForUserType(cmbUserType.Text);

            if (string.IsNullOrEmpty(prefix))
            {
                MessageBox.Show("Please select a User Type (Teacher or Student).", "Incomplete Information", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbUserType.Focus();
                return false;
            }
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
            if (contact.Length < 11 || contact.Length > 11)
            {
                MessageBox.Show("Contact Number must be exactly 11 digits.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtContactNumber.Focus();
                return false;
            }

            if (!studentId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                studentId = prefix + StripIdBody(studentId, prefix);
            }
            else
            {
                studentId = prefix + studentId.Substring(prefix.Length);
            }
            _suppressIdEvents = true;
            txtStudentID.Text = studentId;
            _suppressIdEvents = false;

            string idNumber = studentId.Substring(prefix.Length);
            if (string.IsNullOrEmpty(idNumber) || idNumber.StartsWith("-") || idNumber.EndsWith("-") || !idNumber.All(c => char.IsDigit(c) || c == '-') || !idNumber.Any(char.IsDigit))
            {
                MessageBox.Show("School ID number after " + prefix + " must contain numbers only (hyphens allowed, e.g. " + prefix + "2024-0001)!", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtStudentID.Focus();
                return false;
            }
            if (studentId.Length < 15 || studentId.Length > 15)
            {
                MessageBox.Show("School ID cannot exceed 11 characters.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                cmbTSfilter.Enabled = false;
                btnBack.Enabled = true;
                SetFieldsEditable(true);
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

            _suppressIdEvents = true;
            txtFirstName.Text = Convert.ToString(dgvUsers.CurrentRow.Cells["FirstName"].Value);
            txtLastName.Text = Convert.ToString(dgvUsers.CurrentRow.Cells["LastName"].Value);
            txtContactNumber.Text = Convert.ToString(dgvUsers.CurrentRow.Cells["ContactNumber"].Value);
            string studentId = Convert.ToString(dgvUsers.CurrentRow.Cells["Student_ID"].Value);
            txtStudentID.Text = studentId;
            cmbUserType.SelectedItem = DetectUserTypeFromId(studentId);
            _suppressIdEvents = false;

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
                cmbTSfilter.Enabled = false;
                btnRemove.Enabled = false;
                btnBack.Enabled = true;
                SetFieldsEditable(true);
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
