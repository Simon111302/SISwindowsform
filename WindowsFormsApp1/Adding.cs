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
using System.Xml.Linq;

namespace WindowsFormsApp1
{
    public partial class Adding : Form
    {
        public Adding()
        {
            InitializeComponent();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            string connectionString = "Server=laptop-k7kacstt;Database=master;Integrated Security=True;";

            string firstName = textBox2.Text.Trim();
            string lastName = textBox5.Text.Trim();
            DateTime birthday = dateTimePicker1.Value;
            string gender = MALE.Checked ? "M" : (FEMALE.Checked ? "F" : "");
            string email = textBox3.Text.Trim();
            string phone = textBox1.Text.Trim();
            string address = textBox4.Text.Trim();
            DateTime dateRegistered = dateTimePicker2.Value;
            string status = textBox6.Text.Trim();

            if (comboBox1.SelectedItem == null || string.IsNullOrEmpty(gender))
            {
                MessageBox.Show("Please complete all fields.");
                return;
            }

            int roleId = comboBox1.SelectedIndex + 1; 
            string table = comboBox1.SelectedItem.ToString(); 

            string query = $@"
        INSERT INTO {table}
        (FirstName, LastName, Birthday, Gender, Email, Phone, Address, DateRegistered, Status, RoleId)
        VALUES
        (@FirstName, @LastName, @Birthday, @Gender, @Email, @Phone, @Address, @DateRegistered, @Status, @RoleId)";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@FirstName", firstName);
                        cmd.Parameters.AddWithValue("@LastName", lastName);
                        cmd.Parameters.AddWithValue("@Birthday", birthday);
                        cmd.Parameters.AddWithValue("@Gender", gender);
                        cmd.Parameters.AddWithValue("@Email", email);
                        cmd.Parameters.AddWithValue("@Phone", phone);
                        cmd.Parameters.AddWithValue("@Address", address);
                        cmd.Parameters.AddWithValue("@DateRegistered", dateRegistered);
                        cmd.Parameters.AddWithValue("@Status", status); 
                        cmd.Parameters.AddWithValue("@RoleId", roleId);

                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show($"{table} added successfully!");
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }
    }
}
