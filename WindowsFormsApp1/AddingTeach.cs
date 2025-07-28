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
using System.Windows.Forms.VisualStyles;

namespace WindowsFormsApp1
{
    public partial class AddingTeach : Form
    {
        public AddingTeach()
        {
        }

        public AddingTeach(Dictionary<string, object> teacherData)
        {
            InitializeComponent();

        }

        private void button1_Click(object sender, EventArgs e)
        {
            string connectionString = "Server=laptop-k7kacstt;Database=master;Integrated Security=True;";

            string firstName = textBox1.Text.Trim();
            string lastName = textBox2.Text.Trim();
            string email = textBox3.Text.Trim();
            string phone = textBox4.Text.Trim();
            DateTime hireDate = dateTimePicker1.Value; 
            string department = textBox5.Text.Trim();
            string specialization = textBox6.Text.Trim();
            string status = textBox7.Text.Trim();
            int roleId = 3; 

            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(department))
            {
                MessageBox.Show("Please complete all required fields.");
                return;
            }

            string query = @"
        INSERT INTO Teacher 
        (first_name, last_name, email, phone, hire_date, department, specialization, status, role_id) 
        VALUES 
        (@FirstName, @LastName, @Email, @Phone, @HireDate, @Department, @Specialization, @Status, @RoleId)";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@FirstName", firstName);
                        cmd.Parameters.AddWithValue("@LastName", lastName);
                        cmd.Parameters.AddWithValue("@Email", email);
                        cmd.Parameters.AddWithValue("@Phone", phone);
                        cmd.Parameters.AddWithValue("@HireDate", hireDate);
                        cmd.Parameters.AddWithValue("@Department", department);
                        cmd.Parameters.AddWithValue("@Specialization", specialization);
                        cmd.Parameters.AddWithValue("@Status", status);
                        cmd.Parameters.AddWithValue("@RoleId", roleId);

                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Teacher added successfully!");
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void textBox7_TextChanged(object sender, EventArgs e)
        {

        }
    }
}
