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

        private string bookTitle;
        public Details(string ISBN,string title, string author, string category, string description, string status)
        {
            InitializeComponent();
            Theme.Apply(this);
            lblISBN.Text = "ISBN: " + ISBN;
            lblTitle.Text = title;
            lblAuthor.Text = author;
            lblCategoryInput.Text = category;
            lblDescription.Text = description;
            lblAvailableInput.Text = status;

            this.bookTitle = title;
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
                                            COUNT(CASE WHEN c.Status = 'Available' THEN 1 END) AS Available
                                          FROM TBL_Book_Copies c
                                          INNER JOIN TBL_Books b ON c.Book_ID = b.Book_ID
                                          WHERE b.Title = @Title";

                    using (SqlCommand cmd = new SqlCommand(countQuery, con))
                    {
                        cmd.Parameters.AddWithValue("@Title", bookTitle);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                int totalCopies = Convert.ToInt32(reader["Total"]);
                                int availableCopies = Convert.ToInt32(reader["Available"]);

                                
                                if (availableCopies <= 0)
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
