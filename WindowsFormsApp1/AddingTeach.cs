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
        private int editingTeacherId = -1;
        private bool isUpdateMode = true;
        public AddingTeach()
        {
            InitializeComponent();
            button15.Visible = true;
            button2.Visible = false;

        }

        public AddingTeach(Dictionary<string, object> teacherData)
        {
            InitializeComponent();
            if (teacherData != null)
            {
                if (teacherData != null)
                {
                    isUpdateMode = true;

                    textBox1.Text = teacherData["first_name"].ToString();
                    textBox2.Text = teacherData["last_name"].ToString();
                    textBox3.Text = teacherData["email"].ToString();
                    textBox4.Text = teacherData["phone"].ToString();
                    dateTimePicker1.Value = Convert.ToDateTime(teacherData["hire_date"]);
                    textBox5.Text = teacherData["department"].ToString();
                    textBox6.Text = teacherData["specialization"].ToString();
                    textBox7.Text = teacherData["status"].ToString();

                    editingTeacherId = Convert.ToInt32(teacherData["teacher_id"]);

                    // Hide Add button (button1), Show Update button (button2)
                    button15.Visible = false;
                    button2.Visible = true;

                    // Optional: update form title or show a message
                    this.Text = "Update Teacher";

                }
            }
        }

        private void Button15_Click(object sender, EventArgs e)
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

        private void button2_Click(object sender, EventArgs e)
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

            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            {
                MessageBox.Show("Please complete all required fields.");
                return;
            }

            string query;

            if (editingTeacherId != -1)
            {
                query = @"
UPDATE Teacher
SET first_name = @FirstName,
    last_name = @LastName,
    email = @Email,
    phone = @Phone,
    hire_date = @HireDate,
    department = @Department,
    specialization = @Specialization,
    status = @Status
WHERE teacher_id = @Id";
            }
            else
            {
                query = @"
INSERT INTO Teacher (first_name, last_name, email, phone, hire_date, department, specialization, status)
VALUES (@FirstName, @LastName, @Email, @Phone, @HireDate, @Department, @Specialization, @Status)";
            }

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

                        if (editingTeacherId != -1)
                        {
                            cmd.Parameters.AddWithValue("@Id", editingTeacherId);
                        }

                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show(editingTeacherId != -1 ? "Teacher updated successfully!" : "Teacher added successfully!");
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }
    }
}
