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

namespace WindowsFormsApp1
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string connectionString = "Server=LAB4-PC43\\LAB2PC45;Database=master;Integrated Security=True;";
            string username = textBox1.Text.Trim();
            string password = textBox2.Text.Trim();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please enter both username and password.");
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string loginQuery = "SELECT username, password_hash, role_id FROM user_login WHERE username = @username AND password_hash = @password";

                    using (SqlCommand cmd = new SqlCommand(loginQuery, conn))
                    {
                        cmd.Parameters.Add("@username", SqlDbType.VarChar).Value = username;
                        cmd.Parameters.Add("@password", SqlDbType.VarChar).Value = password;

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string dbUsername = reader["username"].ToString(); 
                                int role = Convert.ToInt32(reader["role_id"]);

                                if (role == 1)
                                {
                                    MessageBox.Show("Welcome, " + dbUsername + "! (Admin)");
                                    Admin dashboard = new Admin(dbUsername);  
                                    dashboard.Show();
                                    this.Hide();
                                }
                                else if (role == 2)
                                {
                                    MessageBox.Show("Welcome, " + dbUsername + "! (Student)");
                                    Student studentForm = new Student(dbUsername); 
                                    studentForm.Show();
                                    this.Hide();
                                }
                                else
                                {
                                    MessageBox.Show("Welcome, " + dbUsername + "! (Teacher)");
                                    Teacher teacherForm = new Teacher(dbUsername); 
                                    teacherForm.Show();
                                    this.Hide();
                                }
                            }
                            else
                            {
                                MessageBox.Show("Invalid username or password.");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }
    }
}
