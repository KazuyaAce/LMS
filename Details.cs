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
    public partial class Details : Form
    {
        string connectionString = Db.ConnectionString;

        private readonly int _bookId;
        public Details(int bookId, string ISBN, string title, string author, string category, string description, string status)
        {
            InitializeComponent();
            Theme.Apply(this);
            lblISBN.Text = "ISBN: " + ISBN;
            lblTitle.Text = title;
            lblAuthor.Text = author;
            lblCategoryInput.Text = category;
            lblDescription.Text = description;
            lblAvailableInput.Text = status;

            this._bookId = bookId;
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void lblCategory_Click(object sender, EventArgs e)
        {

        }

        private void Details_Load(object sender, EventArgs e)
        {
            RoundButton.roundbutton(this);

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                try
                {
                    con.Open();

                    
                    string countQuery = @"SELECT 
                                            COUNT(c.Copy_ID) AS Total,
                                            COUNT(CASE WHEN c.Status = 'Available' THEN 1 END) AS Available,
                                            COUNT(CASE WHEN c.Status = 'Lost' THEN 1 END) AS Lost
                                          FROM TBL_Book_Copies c
                                          WHERE c.Book_ID = @BookID";

                    using (SqlCommand cmd = new SqlCommand(countQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@BookID", _bookId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                int totalCopies = Convert.ToInt32(reader["Total"]);
                                int availableCopies = Convert.ToInt32(reader["Available"]);
                                int lostCopies = Convert.ToInt32(reader["Lost"]);

                                if (totalCopies == 0)
                                {
                                    lblAvailableInput.Text = "No copies in inventory (0 copies)";
                                }
                                else if (lostCopies == totalCopies)
                                {
                                    lblAvailableInput.Text = "Lost (all " + totalCopies + " copies are lost)";
                                }
                                else if (availableCopies <= 0)
                                {
                                    lblAvailableInput.Text = "Borrowed (0 out of " + totalCopies + " available)";
                                }
                                else
                                {
                                    lblAvailableInput.Text = "Available (" + availableCopies + " out of " + totalCopies + " copies left)";
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error loading inventory counts: " + ex.Message);
                }
            }
        }

        private void lblDescription_Click(object sender, EventArgs e)
        {

        }
    }
}
