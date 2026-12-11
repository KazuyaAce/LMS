using System;
using System.Drawing;
using System.Windows.Forms;

namespace LMS
{
    /// <summary>
    /// Small popup shown when a LOST or OVERDUE book is returned.
    /// The librarian types how it came back and presses Submit.
    /// </summary>
    internal class ReturnDetailsForm : Form
    {
        private readonly TextBox txtDetails;

        /// <summary>What the librarian typed.</summary>
        public string Details
        {
            get { return txtDetails.Text.Trim(); }
        }

        public ReturnDetailsForm(string bookTitle, string borrowerName = null, string status = "Lost")
        {
            bool isOverdue = string.Equals(status, "Overdue", StringComparison.OrdinalIgnoreCase);
            Text = isOverdue ? "Overdue Book Returned" : "Lost Book Returned";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(247, 243, 234);
            ForeColor = Color.FromArgb(43, 38, 32);
            Font = new Font("Segoe UI", 10F);
            ClientSize = new Size(480, 290);

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.Padding = new Padding(16);
            layout.ColumnCount = 1;
            layout.RowCount = 3;
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            Label lbl = new Label();
            lbl.AutoSize = true;
            lbl.MaximumSize = new Size(440, 0);
            lbl.Margin = new Padding(0, 0, 0, 10);
            string borrowerNote = string.IsNullOrWhiteSpace(borrowerName) ? "" : " (borrowed by " + borrowerName + ")";
            lbl.Text = isOverdue
                ? "\"" + bookTitle + "\"" + borrowerNote + " is overdue.\r\nHow was it returned? (for example: returned late, fine paid, or condition)"
                : "\"" + bookTitle + "\"" + borrowerNote + " was marked as lost.\r\nHow was it returned? (for example: found it, replaced it, paid for it)";

            txtDetails = new TextBox();
            txtDetails.Multiline = true;
            txtDetails.ScrollBars = ScrollBars.Vertical;
            txtDetails.MaxLength = 500;
            txtDetails.Dock = DockStyle.Fill;
            txtDetails.BackColor = Color.White;
            txtDetails.BorderStyle = BorderStyle.FixedSingle;
            txtDetails.Margin = new Padding(0, 0, 0, 10);

            Button btnSubmit = MakeButton("Submit", true);
            Button btnCancel = MakeButton("Cancel", false);
            btnCancel.DialogResult = DialogResult.Cancel;

            btnSubmit.Click += delegate
            {
                if (Details.Length == 0)
                {
                    MessageBox.Show("Please type how the book was returned first.", "Details Required");
                    return;
                }
                DialogResult = DialogResult.OK;
            };

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.AutoSize = true;
            buttons.Dock = DockStyle.Fill;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.Margin = new Padding(0);
            buttons.Controls.Add(btnCancel);   // right-most
            buttons.Controls.Add(btnSubmit);   // sits to its left

            layout.Controls.Add(lbl, 0, 0);
            layout.Controls.Add(txtDetails, 0, 1);
            layout.Controls.Add(buttons, 0, 2);
            Controls.Add(layout);

            CancelButton = btnCancel;
        }

        private static Button MakeButton(string text, bool primary)
        {
            Button b = new Button();
            b.Text = text;
            b.Size = new Size(110, 40);
            b.FlatStyle = FlatStyle.Flat;
            b.Cursor = Cursors.Hand;
            b.Margin = new Padding(8, 0, 0, 0);
            if (primary)
            {
                b.BackColor = Color.FromArgb(47, 79, 67);
                b.ForeColor = Color.White;
                b.FlatAppearance.BorderSize = 0;
            }
            else
            {
                b.BackColor = Color.White;
                b.ForeColor = Color.FromArgb(43, 38, 32);
                b.FlatAppearance.BorderColor = Color.FromArgb(221, 211, 191);
            }
            return b;
        }
    }
}
