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
    public partial class Courses : Form
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["SchoolDb"].ConnectionString;
        private int editCourseId = 0;
        private bool isEditMode = false;

        public Courses()
        {
            InitializeComponent();
            isEditMode = false;
        }
        public Courses(int courseId, string courseCode, string courseName, string description, int credits)
        {
            InitializeComponent();

            isEditMode = true;
            editCourseId = courseId;
            textBox1.Text = courseCode;
            textBox2.Text = courseName;
            textBox4.Text = description;
            textBox3.Text = credits.ToString();
            this.Text = "Edit Course";
        }
        private void button1_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBox1.Text) ||
            string.IsNullOrWhiteSpace(textBox2.Text))
            {
                MessageBox.Show("Please fill Course Code and Course Name!",
                                "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string query;
            if (isEditMode)
            {
                // UPDATE existing course
                query = @"UPDATE dbo.Course 
                  SET course_code = @code, course_name = @name, description = @desc, credits = @credits
                  WHERE course_id = @id";
            }
            else
            {
                // INSERT new course
                query = @"INSERT INTO dbo.Course (course_code, course_name, description, credits)
                  VALUES (@code, @name, @desc, @credits)";
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@code", textBox1.Text.Trim());
                    cmd.Parameters.AddWithValue("@name", textBox2.Text.Trim());
                    cmd.Parameters.AddWithValue("@desc", textBox4.Text.Trim());

                    int credits = 0;
                    if (!string.IsNullOrWhiteSpace(textBox3.Text) && int.TryParse(textBox3.Text, out credits))
                    {
                        cmd.Parameters.AddWithValue("@credits", credits);
                    }
                    else
                    {
                        cmd.Parameters.AddWithValue("@credits", 0);
                    }

                    if (isEditMode)
                    {
                        cmd.Parameters.AddWithValue("@id", editCourseId);
                    }

                    conn.Open();
                    cmd.ExecuteNonQuery();

                    MessageBox.Show(isEditMode ? "Course updated successfully!" : "Course added successfully!",
                                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Database Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void button2_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
