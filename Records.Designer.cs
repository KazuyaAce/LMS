namespace LMS
{
    partial class formRecords
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.Windows.Forms.DataGridViewCellStyle themeHeaderStyle_dgvRecords = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle themeAltStyle_dgvRecords = new System.Windows.Forms.DataGridViewCellStyle();
            System.Windows.Forms.DataGridViewCellStyle dataGridViewCellStyle1 = new System.Windows.Forms.DataGridViewCellStyle();
            this.dgvRecords = new System.Windows.Forms.DataGridView();
            this.btnReturned = new System.Windows.Forms.Button();
            this.btnLostBook = new System.Windows.Forms.Button();
            this.btnBack = new System.Windows.Forms.Button();
            ((System.ComponentModel.ISupportInitialize)(this.dgvRecords)).BeginInit();
            this.SuspendLayout();
            // 
            // dgvRecords
            // 
            this.dgvRecords.AllowUserToAddRows = false;
            this.dgvRecords.AllowUserToDeleteRows = false;
            this.dgvRecords.BackgroundColor = System.Drawing.Color.FromArgb(247, 243, 234);
            this.dgvRecords.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dataGridViewCellStyle1.Alignment = System.Windows.Forms.DataGridViewContentAlignment.MiddleLeft;
            dataGridViewCellStyle1.BackColor = System.Drawing.Color.White;
            dataGridViewCellStyle1.Font = new System.Drawing.Font("Segoe UI", 9.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            dataGridViewCellStyle1.ForeColor = System.Drawing.Color.FromArgb(43, 38, 32);
            dataGridViewCellStyle1.SelectionBackColor = System.Drawing.Color.FromArgb(220, 230, 223);
            dataGridViewCellStyle1.SelectionForeColor = System.Drawing.Color.FromArgb(43, 38, 32);
            dataGridViewCellStyle1.WrapMode = System.Windows.Forms.DataGridViewTriState.False;
            this.dgvRecords.DefaultCellStyle = dataGridViewCellStyle1;
            this.dgvRecords.Location = new System.Drawing.Point(12, 12);
            this.dgvRecords.Name = "dgvRecords";
            this.dgvRecords.ReadOnly = true;
            this.dgvRecords.SelectionMode = System.Windows.Forms.DataGridViewSelectionMode.FullRowSelect;
            this.dgvRecords.Size = new System.Drawing.Size(848, 338);
            this.dgvRecords.TabIndex = 0;
            this.dgvRecords.CellClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvRecords_CellClick);
            this.dgvRecords.CellContentClick += new System.Windows.Forms.DataGridViewCellEventHandler(this.dgvRecords_CellContentClick);
            this.dgvRecords.GridColor = System.Drawing.Color.FromArgb(221, 211, 191);
            this.dgvRecords.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.dgvRecords.CellBorderStyle = System.Windows.Forms.DataGridViewCellBorderStyle.SingleHorizontal;
            this.dgvRecords.ColumnHeadersBorderStyle = System.Windows.Forms.DataGridViewHeaderBorderStyle.None;
            this.dgvRecords.EnableHeadersVisualStyles = false;
            this.dgvRecords.RowHeadersVisible = false;
            this.dgvRecords.RowTemplate.Height = 28;
            themeHeaderStyle_dgvRecords.BackColor = System.Drawing.Color.FromArgb(239, 233, 221);
            themeHeaderStyle_dgvRecords.ForeColor = System.Drawing.Color.FromArgb(47, 79, 67);
            themeHeaderStyle_dgvRecords.Font = new System.Drawing.Font("Georgia", 9.5F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            themeHeaderStyle_dgvRecords.SelectionBackColor = System.Drawing.Color.FromArgb(239, 233, 221);
            themeHeaderStyle_dgvRecords.SelectionForeColor = System.Drawing.Color.FromArgb(47, 79, 67);
            themeHeaderStyle_dgvRecords.Padding = new System.Windows.Forms.Padding(6, 4, 6, 4);
            this.dgvRecords.ColumnHeadersDefaultCellStyle = themeHeaderStyle_dgvRecords;
            themeAltStyle_dgvRecords.BackColor = System.Drawing.Color.FromArgb(251, 249, 244);
            themeAltStyle_dgvRecords.ForeColor = System.Drawing.Color.FromArgb(43, 38, 32);
            themeAltStyle_dgvRecords.SelectionBackColor = System.Drawing.Color.FromArgb(220, 230, 223);
            themeAltStyle_dgvRecords.SelectionForeColor = System.Drawing.Color.FromArgb(43, 38, 32);
            this.dgvRecords.AlternatingRowsDefaultCellStyle = themeAltStyle_dgvRecords;
            // 
            // btnReturned
            // 
            this.btnReturned.BackColor = System.Drawing.Color.FromArgb(47, 79, 67);
            this.btnReturned.Enabled = false;
            this.btnReturned.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnReturned.Location = new System.Drawing.Point(12, 356);
            this.btnReturned.Name = "btnReturned";
            this.btnReturned.Size = new System.Drawing.Size(135, 48);
            this.btnReturned.TabIndex = 1;
            this.btnReturned.Text = "Returned";
            this.btnReturned.UseVisualStyleBackColor = false;
            this.btnReturned.Click += new System.EventHandler(this.btnReturned_Click);
            this.btnReturned.ForeColor = System.Drawing.Color.White;
            this.btnReturned.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnReturned.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnReturned.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(47, 79, 67);
            this.btnReturned.FlatAppearance.BorderSize = 1;
            this.btnReturned.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(59, 99, 84);
            this.btnReturned.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(36, 62, 52);
            // 
            // btnLostBook
            // 
            this.btnLostBook.BackColor = System.Drawing.Color.White;
            this.btnLostBook.Enabled = false;
            this.btnLostBook.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnLostBook.Location = new System.Drawing.Point(12, 423);
            this.btnLostBook.Name = "btnLostBook";
            this.btnLostBook.Size = new System.Drawing.Size(135, 48);
            this.btnLostBook.TabIndex = 1;
            this.btnLostBook.Text = "Lost Book";
            this.btnLostBook.UseVisualStyleBackColor = false;
            this.btnLostBook.Click += new System.EventHandler(this.btnLostBook_Click);
            this.btnLostBook.ForeColor = System.Drawing.Color.FromArgb(140, 59, 59);
            this.btnLostBook.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnLostBook.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnLostBook.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(140, 59, 59);
            this.btnLostBook.FlatAppearance.BorderSize = 1;
            this.btnLostBook.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(246, 233, 231);
            this.btnLostBook.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(238, 218, 215);
            // 
            // btnBack
            // 
            this.btnBack.BackColor = System.Drawing.Color.White;
            this.btnBack.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnBack.Location = new System.Drawing.Point(725, 356);
            this.btnBack.Name = "btnBack";
            this.btnBack.Size = new System.Drawing.Size(135, 48);
            this.btnBack.TabIndex = 1;
            this.btnBack.Text = "Back";
            this.btnBack.UseVisualStyleBackColor = false;
            this.btnBack.Click += new System.EventHandler(this.btnBack_Click);
            this.btnBack.ForeColor = System.Drawing.Color.FromArgb(43, 38, 32);
            this.btnBack.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnBack.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnBack.FlatAppearance.BorderColor = System.Drawing.Color.FromArgb(221, 211, 191);
            this.btnBack.FlatAppearance.BorderSize = 1;
            this.btnBack.FlatAppearance.MouseOverBackColor = System.Drawing.Color.FromArgb(239, 233, 221);
            this.btnBack.FlatAppearance.MouseDownBackColor = System.Drawing.Color.FromArgb(221, 211, 191);
            // 
            // formRecords
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(247, 243, 234);
            this.ClientSize = new System.Drawing.Size(870, 483);
            this.Controls.Add(this.btnBack);
            this.Controls.Add(this.btnLostBook);
            this.Controls.Add(this.btnReturned);
            this.Controls.Add(this.dgvRecords);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.MaximizeBox = false;
            this.Name = "formRecords";
            this.Text = "Records";
            this.Load += new System.EventHandler(this.formRecords_Load);
            ((System.ComponentModel.ISupportInitialize)(this.dgvRecords)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.DataGridView dgvRecords;
        private System.Windows.Forms.Button btnReturned;
        private System.Windows.Forms.Button btnLostBook;
        private System.Windows.Forms.Button btnBack;
    }
}