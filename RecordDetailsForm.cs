using System;
using System.Drawing;
using System.Windows.Forms;

namespace LMS
{
    /// <summary>
    /// Popup showing full details for a single borrow record:
    /// borrower info, book title, dates, days remaining / overdue, and return details.
    /// </summary>
    internal class RecordDetailsForm : Form
    {
        public RecordDetailsForm(
            string studentId,
            string borrowerName,
            string contactNumber,
            string bookTitle,
            DateTime? borrowDate,
            DateTime? dueDate,
            DateTime? returnDate,
            string status,
            string returnNotes)
        {
            Text = "Record Details";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(247, 243, 234);
            ForeColor = Color.FromArgb(43, 38, 32);
            Font = new Font("Segoe UI", 10F);
            ClientSize = new Size(490, 480);

            TableLayoutPanel root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(20),
                ColumnCount = 1,
                RowCount = 3
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Header: Book Title + Status subtitle
            Panel header = new Panel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                Margin = new Padding(0, 0, 0, 12)
            };

            Label lblBookTitle = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(440, 0),
                Font = new Font("Georgia", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(47, 79, 67),
                Text = string.IsNullOrWhiteSpace(bookTitle) ? "(Untitled Book)" : bookTitle,
                Location = new Point(0, 0)
            };

            Label lblStatusBadge = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = GetStatusColor(status),
                Text = "Status: " + (string.IsNullOrWhiteSpace(status) ? "-" : status),
                Location = new Point(0, lblBookTitle.PreferredHeight + 4)
            };

            header.Controls.Add(lblBookTitle);
            header.Controls.Add(lblStatusBadge);

            // Details grid
            TableLayoutPanel details = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                ColumnCount = 2,
                BackColor = Color.White,
                Padding = new Padding(12),
                Margin = new Padding(0, 0, 0, 12)
            };
            details.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145F));
            details.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            details.CellBorderStyle = TableLayoutPanelCellBorderStyle.Single;

            AddRow(details, "Borrower", string.IsNullOrWhiteSpace(borrowerName) ? "-" : borrowerName);
            AddRow(details, "User ID", string.IsNullOrWhiteSpace(studentId) ? "-" : studentId);
            AddRow(details, "Contact No.", string.IsNullOrWhiteSpace(contactNumber) ? "-" : contactNumber);
            AddRow(details, "Borrow Date", FormatDate(borrowDate));
            AddRow(details, "Due Date", FormatDate(dueDate));
            AddRow(details, "Return Date", returnDate.HasValue ? FormatDate(returnDate) : "Not yet returned");
            AddRow(details, "Days Left / Time", BuildTimeSummary(status, dueDate, returnDate), GetStatusColor(status), true);
            AddRow(details, "Return Details", BuildReturnSummary(status, returnDate, returnNotes));

            Button btnClose = new Button
            {
                Text = "Close",
                Size = new Size(110, 40),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(47, 79, 67),
                ForeColor = Color.White,
                DialogResult = DialogResult.OK,
                Margin = new Padding(0)
            };
            btnClose.FlatAppearance.BorderSize = 0;

            FlowLayoutPanel footer = new FlowLayoutPanel
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                Margin = new Padding(0)
            };
            footer.Controls.Add(btnClose);

            root.Controls.Add(header, 0, 0);
            root.Controls.Add(details, 0, 1);
            root.Controls.Add(footer, 0, 2);
            Controls.Add(root);

            AcceptButton = btnClose;
            CancelButton = btnClose;
            Load += (s, e) => RoundButton.roundbutton(this);
        }

        private static void AddRow(TableLayoutPanel table, string labelText, string valueText, Color? valueColor = null, bool boldValue = false)
        {
            int rowIndex = table.RowCount++;
            table.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            Label lblKey = new Label
            {
                AutoSize = true,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(47, 79, 67),
                Text = labelText,
                Padding = new Padding(4, 6, 4, 6),
                Dock = DockStyle.Fill
            };

            Label lblVal = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(265, 0),
                Font = new Font("Segoe UI", 9.5F, boldValue ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = valueColor ?? Color.FromArgb(43, 38, 32),
                Text = valueText,
                Padding = new Padding(4, 6, 4, 6),
                Dock = DockStyle.Fill
            };

            table.Controls.Add(lblKey, 0, rowIndex);
            table.Controls.Add(lblVal, 1, rowIndex);
        }

        private static string FormatDate(DateTime? dt)
        {
            return dt.HasValue ? dt.Value.ToString("MMM dd, yyyy") : "-";
        }

        private static Color GetStatusColor(string status)
        {
            switch (status)
            {
                case "Overdue":
                case "Lost":
                    return Color.FromArgb(140, 59, 59);
                case "Returned":
                case "Lost (Returned)":
                    return Color.FromArgb(47, 79, 67);
                default:
                    return Color.FromArgb(43, 38, 32);
            }
        }

        private static string BuildTimeSummary(string status, DateTime? dueDate, DateTime? returnDate)
        {
            if (returnDate.HasValue)
            {
                if (!dueDate.HasValue) return "Completed";
                int diff = (returnDate.Value.Date - dueDate.Value.Date).Days;
                if (diff < 0) return "Completed (" + Math.Abs(diff) + " day(s) early)";
                if (diff == 0) return "Completed (returned on due date)";
                return "Completed (" + diff + " day(s) late)";
            }

            if (!dueDate.HasValue) return "-";
            int daysLeft = (dueDate.Value.Date - DateTime.Today).Days;

            if (status == "Lost")
            {
                if (daysLeft > 0) return "Marked as lost (" + daysLeft + " day(s) before due date)";
                if (daysLeft == 0) return "Marked as lost (due today)";
                return "Marked as lost (" + Math.Abs(daysLeft) + " day(s) past due)";
            }

            if (daysLeft > 1) return daysLeft + " days left";
            if (daysLeft == 1) return "1 day left (Due tomorrow)";
            if (daysLeft == 0) return "Due today (0 days left)";
            return Math.Abs(daysLeft) + " day(s) overdue";
        }

        private static string BuildReturnSummary(string status, DateTime? returnDate, string returnNotes)
        {
            if (!returnDate.HasValue)
                return "Not yet returned.";

            if (!string.IsNullOrWhiteSpace(returnNotes))
                return returnNotes;

            if (status == "Lost (Returned)")
                return "Lost book returned (no return notes recorded).";

            return "Returned in normal condition (no special notes).";
        }
    }
}

