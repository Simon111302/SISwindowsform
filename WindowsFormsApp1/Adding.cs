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
        private int studentId = -1;
        private bool isUpdateMode = false;
        public int editingStudentId = -1;
        public Adding()
        {
            InitializeComponent();
            button2.Visible = false;
            this.isUpdateMode = true;
        }

        public Adding(int id)
        {
            InitializeComponent();
            studentId = id;
            isUpdateMode = true;
            editingStudentId = id;
        }
        public Adding(Dictionary<string, object> studentData)
        {
            InitializeComponent();
            isUpdateMode = true;

            // Fill the fields with data
            textBox2.Text = studentData["first_name"].ToString();
            textBox5.Text = studentData["last_name"].ToString();
            textBox3.Text = studentData["email"].ToString();
            textBox1.Text = studentData["phone"].ToString();
            textBox4.Text = studentData["address"].ToString();
            textBox6.Text = studentData["status"].ToString();

            string gender = studentData["gender"].ToString();
            if (gender == "M") MALE.Checked = true;
            else if (gender == "F") FEMALE.Checked = true;

            dateTimePicker1.Value = Convert.ToDateTime(studentData["birthday"]);
            dateTimePicker2.Value = Convert.ToDateTime(studentData["enrollment_date"]);

            studentId = Convert.ToInt32(studentData["student_id"]);  // set for updating
            editingStudentId = studentId;

            button1.Visible = false;  // hide Add
            button2.Visible = true;   // show Update
        }
        private void AddingStudent_Load(object sender, EventArgs e)
        {
            if (isUpdateMode)
            {
                LoadStudentData();              // load existing student info
                button1.Visible = false;        // hide "Add" button
                button2.Visible = true;         // show "Update" button
                button2.Text = "Update Student";
            }
            else
            {
                button1.Visible = true;         // show Add
                button2.Visible = false;

            }
        }
        private void LoadStudentData()
        {
            string connectionString = "Server=laptop-k7kacstt;Database=master;Integrated Security=True;";
            string query = "SELECT * FROM Student WHERE student_id = @Id";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", studentId);
                    SqlDataReader reader = cmd.ExecuteReader();

                    if (reader.Read())
                    {
                        textBox2.Text = reader["first_name"].ToString();
                        textBox5.Text = reader["last_name"].ToString();
                        textBox3.Text = reader["email"].ToString();
                        textBox1.Text = reader["phone"].ToString();
                        textBox4.Text = reader["address"].ToString();
                        textBox6.Text = reader["status"].ToString();

                        string gender = reader["gender"].ToString();
                        if (gender == "M") MALE.Checked = true;
                        else if (gender == "F") FEMALE.Checked = true;

                        dateTimePicker1.Value = Convert.ToDateTime(reader["birthday"]);
                        dateTimePicker2.Value = Convert.ToDateTime(reader["enrollment_date"]);
                    }
                }
            }
        }
        private void button1_Click(object sender, EventArgs e)
        {

            string connectionString = "Server=laptop-k7kacstt;Database=master;Integrated Security=True;";
            string firstName = textBox2.Text.Trim();
            string lastName = textBox5.Text.Trim();
            string gender = MALE.Checked ? "M" : (FEMALE.Checked ? "F" : "");
            string email = textBox3.Text.Trim();
            string phone = textBox1.Text.Trim();
            string status = textBox6.Text.Trim();
            string address = textBox4.Text.Trim();
            DateTime birthday = dateTimePicker1.Value;
            DateTime enrollmentDate = dateTimePicker2.Value;

            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            {
                MessageBox.Show("Please complete all required fields.");
                return;
            }

            string query;

            if (editingStudentId != -1)
            {
                query = @"
            UPDATE Student
            SET first_name = @FirstName,
                last_name = @LastName,
                gender = @Gender,
                email = @Email,
                phone = @Phone,
                status = @Status,
                address = @Address,
                date_of_birth = @Birthday,
                enrollment_date = @EnrollmentDate
            WHERE student_id = @Id";
            }
            else
            {
                query = @"
            INSERT INTO Student (first_name, last_name, gender, email, phone, status, address, date_of_birth, enrollment_date)
            VALUES (@FirstName, @LastName, @Gender, @Email, @Phone, @Status, @Address, @Birthday, @EnrollmentDate)";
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
                        cmd.Parameters.AddWithValue("@Gender", gender);
                        cmd.Parameters.AddWithValue("@Email", email);
                        cmd.Parameters.AddWithValue("@Phone", phone);
                        cmd.Parameters.AddWithValue("@Status", status);
                        cmd.Parameters.AddWithValue("@Address", address);
                        cmd.Parameters.AddWithValue("@Birthday", birthday);
                        cmd.Parameters.AddWithValue("@EnrollmentDate", enrollmentDate);

                        if (editingStudentId != -1)
                        {
                            cmd.Parameters.AddWithValue("@Id", editingStudentId);
                        }

                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show(editingStudentId != -1 ? "Student updated successfully!" : "Student added successfully!");
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            string connectionString = "Server=laptop-k7kacstt;Database=master;Integrated Security=True;";
            string firstName = textBox2.Text.Trim();
            string lastName = textBox5.Text.Trim();
            string gender = MALE.Checked ? "M" : (FEMALE.Checked ? "F" : "");
            string email = textBox3.Text.Trim();
            string phone = textBox1.Text.Trim();
            string status = textBox6.Text.Trim();
            string address = textBox4.Text.Trim();
            DateTime dateOfBirth = dateTimePicker1.Value;
            DateTime enrollmentDate = dateTimePicker2.Value;

            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
            {
                MessageBox.Show("Please complete all required fields.");
                return;
            }

            string query;

            if (editingStudentId != -1)
            {
                query = @"
        UPDATE Student
        SET first_name = @FirstName,
            last_name = @LastName,
            gender = @Gender,
            email = @Email,
            phone = @Phone,
            status = @Status,
            address = @Address,
            date_of_birth = @DateOfBirth,
            enrollment_date = @EnrollmentDate
        WHERE student_id = @Id";
            }
            else
            {
                query = @"
        INSERT INTO Student (first_name, last_name, gender, email, phone, status, address, date_of_birth, enrollment_date)
        VALUES (@FirstName, @LastName, @Gender, @Email, @Phone, @Status, @Address, @DateOfBirth, @EnrollmentDate)";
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
                        cmd.Parameters.AddWithValue("@Gender", gender);
                        cmd.Parameters.AddWithValue("@Email", email);
                        cmd.Parameters.AddWithValue("@Phone", phone);
                        cmd.Parameters.AddWithValue("@Status", status);
                        cmd.Parameters.AddWithValue("@Address", address);
                        cmd.Parameters.AddWithValue("@DateOfBirth", dateOfBirth);
                        cmd.Parameters.AddWithValue("@EnrollmentDate", enrollmentDate);

                        if (editingStudentId != -1)
                        {
                            cmd.Parameters.AddWithValue("@Id", editingStudentId);
                        }

                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show(editingStudentId != -1 ? "Student updated successfully!" : "Student added successfully!");
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }
    }
}

