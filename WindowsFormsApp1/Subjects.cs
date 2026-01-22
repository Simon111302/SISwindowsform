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
    public partial class Subjects : Form
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["SchoolDb"].ConnectionString;
        private int editingSubjectId = -1;
        private bool isUpdateMode = false;
        public Subjects()
        {
            InitializeComponent();
        }
        public Subjects(int subjectId, string subjectName, string description)
        {
            InitializeComponent();
            this.Text = "Add New Subject";
            isUpdateMode = true;
            editingSubjectId = subjectId;
            textBox1.Text = subjectName;
            textBox2.Text = description;

        }

        private void button1_Click(object sender, EventArgs e)
        {
            string subject = textBox1.Text.Trim();
            string description = textBox2.Text.Trim();

            // Basic validation
            if (string.IsNullOrWhiteSpace(subject))
            {
                MessageBox.Show("Please enter a subject name.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox1.Focus();
                return;
            }

            // Check subject name length
            if (subject.Length > 100)
            {
                MessageBox.Show("Subject name is too long. Maximum 100 characters allowed.",
                    "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                textBox1.Focus();
                return;
            }

            // Check for duplicate subject names (works for both add and update modes)
            using (SqlConnection dupConn = new SqlConnection(connectionString))
            {
                dupConn.Open();
                string dupSql = isUpdateMode
                    ? "SELECT COUNT(*) FROM Subject WHERE subject_name = @Name AND subject_id != @Id AND status = 'Active'"
                    : "SELECT COUNT(*) FROM Subject WHERE subject_name = @Name AND status = 'Active'";

                using (SqlCommand dupCmd = new SqlCommand(dupSql, dupConn))
                {
                    dupCmd.Parameters.AddWithValue("@Name", subject);
                    if (isUpdateMode)
                        dupCmd.Parameters.AddWithValue("@Id", editingSubjectId);

                    if ((int)dupCmd.ExecuteScalar() > 0)
                    {
                        MessageBox.Show($"A subject with the name '{subject}' already exists. Please choose a different name.",
                            "Duplicate Subject", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        textBox1.Focus();
                        return;
                    }
                }
            }

            // Save or update the subject
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string query = isUpdateMode
                        ? "UPDATE Subject SET subject_name = @Subject, description = @Description, status = @Status WHERE subject_id = @Id"
                        : "INSERT INTO Subject (subject_name, description, status) VALUES (@Subject, @Description, @Status)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Subject", subject);
                        cmd.Parameters.AddWithValue("@Description", string.IsNullOrWhiteSpace(description) ? (object)DBNull.Value : description);
                        cmd.Parameters.AddWithValue("@Status", "Active");

                        if (isUpdateMode)
                            cmd.Parameters.AddWithValue("@Id", editingSubjectId);

                        int rowsAffected = cmd.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            MessageBox.Show(isUpdateMode ? "Subject updated successfully!" : "Subject added successfully!",
                                "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            this.DialogResult = DialogResult.OK;
                            this.Close();
                        }
                        else
                        {
                            MessageBox.Show("No changes were made. Please try again.", "Warning",
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                MessageBox.Show($"Database error: {sqlEx.Message}", "Database Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unexpected error: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
