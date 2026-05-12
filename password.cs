using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ClientManagement
{

    public partial class password : Form
    {
        static string connectionstring = "Data Source=DESKTOP-0VHPSO2;Initial Catalog=ClientManagement;Integrated Security=True;Trust Server Certificate=True;";
        public password()
        {
            InitializeComponent();
        }



private string HashPassword(string password)
    {
        using (SHA256 sha256 = SHA256.Create())
        {
            byte[] bytes = Encoding.UTF8.GetBytes(password);
            byte[] hash = sha256.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }
    }


        private void guna2Button1_Click(object sender, EventArgs e)
        {
            try
            {
                string Pass = pass.Text;
                string hashedPass = HashPassword(Pass); 

                using (SqlConnection conn = new SqlConnection(connectionstring))
                {
                    conn.Open();
                    string query = "SELECT COUNT(*) FROM password WHERE Password = @Password";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Password", hashedPass);
                        int count = (int)cmd.ExecuteScalar();

                        if (count > 0)
                        {
                            MessageBox.Show("Correct password!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            login login = new login();
                            login.Show();
                            this.Close();
                        }
                        else
                        {
                            MessageBox.Show("Incorrect password.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Something went wrong:\n" + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }











        private void password_Load(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

       

        private void guna2PictureBox1_Click(object sender, EventArgs e)
        {

        }

        private void pictureBox3_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }
    }
}
