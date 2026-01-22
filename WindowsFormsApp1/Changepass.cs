using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class Changepass : Form
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["SchoolDb"].ConnectionString;
        private string loggedInUser;
        public Changepass()
        {
            InitializeComponent();
        }
        public Changepass(string username)
        {
            InitializeComponent();
            loggedInUser = username;

            // Set password char for all textboxes
            textBox1.PasswordChar = '*';
            textBox2.PasswordChar = '*';
            textBox3.PasswordChar = '*';
        }

        // Change Password Button Click
        private void button1_Click_1(object sender, EventArgs e)
        {
            // Get values from the 3 textboxes
            string currentPassword = textBox1.Text.Trim();
            string newPassword = textBox2.Text.Trim();
            string confirmPassword = textBox3.Text.Trim();

            // Validation
            if (string.IsNullOrEmpty(currentPassword))
            {
                MessageBox.Show("Please enter your current password.");
                textBox1.Focus();
                return;
            }

            if (string.IsNullOrEmpty(newPassword))
            {
                MessageBox.Show("Please enter a new password.");
                textBox2.Focus();
                return;
            }

            if (newPassword != confirmPassword)
            {
                MessageBox.Show("New password and confirm password do not match.");
                textBox3.Clear();
                textBox3.Focus();
                return;
            }

            if (currentPassword == newPassword)
            {
                MessageBox.Show("New password must be different from current password.");
                textBox2.Clear();
                textBox3.Clear();
                textBox2.Focus();
                return;
            }

            // DATABASE UPDATE - This actually changes the password
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Step 1: Verify current password from database
                    string verifyQuery = "SELECT password_hash FROM user_login WHERE username = @Username";

                    string storedPasswordHash = "";
                    using (SqlCommand verifyCmd = new SqlCommand(verifyQuery, conn))
                    {
                        verifyCmd.Parameters.AddWithValue("@Username", loggedInUser);
                        object result = verifyCmd.ExecuteScalar();

                        if (result == null)
                        {
                            MessageBox.Show("User not found in database.");
                            return;
                        }

                        storedPasswordHash = result.ToString();
                    }

                    // Hash the current password entered and compare
                    string currentPasswordHash = Form1.PasswordUtils.HashPassword(currentPassword);

                    if (storedPasswordHash != currentPasswordHash)
                    {
                        MessageBox.Show("Current password is incorrect.");
                        textBox1.Clear();
                        textBox1.Focus();
                        return;
                    }

                    // Step 2: Update to new password in database
                    string newPasswordHash = Form1.PasswordUtils.HashPassword(newPassword);
                    string updateQuery = "UPDATE user_login SET password_hash = @NewPasswordHash WHERE username = @Username";

                    using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
                    {
                        updateCmd.Parameters.AddWithValue("@NewPasswordHash", newPasswordHash);
                        updateCmd.Parameters.AddWithValue("@Username", loggedInUser);

                        int rowsAffected = updateCmd.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            MessageBox.Show("Password changed successfully!");
                            textBox1.Clear();
                            textBox2.Clear();
                            textBox3.Clear();
                            this.Close();
                        }
                        else
                        {
                            MessageBox.Show("Failed to update password in database.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database error: " + ex.Message);
            }
        }

        // Cancel Button Click
        private void button2_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void Changepass_Load(object sender, EventArgs e)
        {

        }
        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void button2_Click_1(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
