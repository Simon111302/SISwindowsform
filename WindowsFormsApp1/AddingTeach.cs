using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using static WindowsFormsApp1.Form1;

namespace WindowsFormsApp1
{
    public partial class AddingTeach : Form
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["SchoolDb"].ConnectionString;
        private int editingTeacherId = -1;
        private bool isUpdateMode = false; // Fixed: Should be false for new records
        private string departmentToSelect = null;
        public AddingTeach()
        {
            InitializeComponent();
            isUpdateMode = false;
            this.Load += Form_Load;
            textBox4.MaxLength = 11;
            textBox4.KeyPress += TextBox4_KeyPress;
            textBox4.TextChanged += TextBox4_TextChanged;
        }

        public AddingTeach(Dictionary<string, object> teacherData)
        {
            InitializeComponent();
            InitializeComboBoxes();

            textBox4.MaxLength = 11; 
            textBox4.KeyPress += TextBox4_KeyPress;
            if (teacherData != null)
            {
                isUpdateMode = true;

                textBox1.Text = teacherData["first_name"].ToString();
                textBox2.Text = teacherData["last_name"].ToString();
                textBox3.Text = teacherData["email"].ToString();
                textBox4.Text = teacherData["phone"].ToString();
                dateTimePicker1.Value = Convert.ToDateTime(teacherData["hire_date"]);
                departmentToSelect = teacherData["department"].ToString();
                string department = teacherData["department"].ToString();
                int deptIndex = comboBox2.FindStringExact(department);
                if (deptIndex >= 0)
                {
                    comboBox2.SelectedIndex = deptIndex;
                }
                textBox6.Text = teacherData["specialization"].ToString();

                // Set ComboBox value properly
                string status = teacherData["status"].ToString();
                if (comboBox1.Items.Contains(status))
                {
                    comboBox1.SelectedItem = status;
                }
                else
                {
                    comboBox1.Text = status; // Fallback if item not in list
                }

                textBox8.Text = teacherData["username"].ToString();
                textBox9.Text = teacherData["password_hash"].ToString();
                editingTeacherId = Convert.ToInt32(teacherData["teacher_id"]);

                // Hide Add button, Show Update button
                this.Text = "Update Teacher";
            }
        }
        private void InitializeComboBoxes()
        {
            // Status ComboBox
            if (comboBox1.Items.Count == 0)
            {
                comboBox1.Items.Add("Active");
                comboBox1.Items.Add("Inactive");
            }

            // Department ComboBox
            if (comboBox2.Items.Count == 0)
            {
                comboBox2.Items.Add("Accounting (BSA)");
                comboBox2.Items.Add("Business Administration (BSBA)");
                comboBox2.Items.Add("Computer Science");
                comboBox2.Items.Add("Education");
                comboBox2.Items.Add("Information Technology");
            }

            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox2.DropDownStyle = ComboBoxStyle.DropDownList;
        }
        private void Form_Load(object sender, EventArgs e)
        {
            // Initialize ComboBox items
            if (comboBox1.Items.Count == 0)
            {
                comboBox1.Items.Add("Active");
                comboBox1.Items.Add("Inactive");
            }
            if (comboBox2.Items.Count == 0)
            {
                comboBox2.Items.Add("Accounting (BSA)");
                comboBox2.Items.Add("Business Administration (BSBA)");
                comboBox2.Items.Add("Computer Science");
                comboBox2.Items.Add("Education");
                comboBox2.Items.Add("Information Technology");
            }

            if (!isUpdateMode)
            {
                comboBox1.SelectedIndex = 0; 
                comboBox2.SelectedIndex = 0; 
            }
            else
            {
                if (!string.IsNullOrEmpty(departmentToSelect))
                {
                    int deptIndex = comboBox2.Items.IndexOf(departmentToSelect);
                    if (deptIndex >= 0)
                    {
                        comboBox2.SelectedIndex = deptIndex;
                    }
                }
            }
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBox2.DropDownStyle = ComboBoxStyle.DropDownList;
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox1.SelectedItem != null)
            {
                string selectedStatus = comboBox1.SelectedItem.ToString();

                // Visual feedback based on status selection
                switch (selectedStatus.ToLower())
                {
                    case "active":
                        break;

                    case "inactive":
                        break;

                    default:
                        break;
                }
            }
        }


        private void button1_Click(object sender, EventArgs e)
        {
            // Gather inputs (adjust control names if different)
            string firstName = textBox1.Text.Trim();
            string lastName = textBox2.Text.Trim();
            string email = textBox3.Text.Trim();
            string phone = textBox4.Text.Trim();
            DateTime hireDate = dateTimePicker1.Value;
            string department = comboBox2.SelectedItem != null ? comboBox2.SelectedItem.ToString() : "";
            string specialization = textBox6.Text.Trim();
            string status = comboBox1.SelectedItem != null ? comboBox1.SelectedItem.ToString() : "Active";
            string username = textBox8.Text.Trim();
            string passwordPlain = textBox9.Text.Trim();
            int roleId = 3; // Teacher role

            // Validation
            if (string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName) ||
                string.IsNullOrWhiteSpace(department) ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(passwordPlain))
            {
                MessageBox.Show("Please complete all required fields (First, Last, Department, Username, Password).");
                return;
            }
            if (!Regex.IsMatch(phone, @"^\d+$"))
            {
                MessageBox.Show("Phone number can only contain digits.");
                return;
            }
            if (!Regex.IsMatch(firstName, @"^[a-zA-Z]+$"))
            {
                MessageBox.Show("First name can only contain letters.");
                return;
            }

            // Validate last name (only letters)
            if (!Regex.IsMatch(lastName, @"^[a-zA-Z]+$"))
            {
                MessageBox.Show("Last name can only contain letters.");
                return;
            }
            // ADD EMAIL DOMAIN VALIDATION HERE
            if (!string.IsNullOrWhiteSpace(email))
            {
                // List of allowed email domains
                string[] allowedDomains = { "gmail.com", "yahoo.com", "outlook.com", "hotmail.com" };

                // Basic email format validation
                if (!Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                {
                    MessageBox.Show("Please enter a valid email address format.");
                    return;
                }

                // Extract domain from email
                string domain = email.Substring(email.LastIndexOf('@') + 1).ToLower();

                // Check if domain is in allowed list
                if (!allowedDomains.Contains(domain))
                {
                    string allowedDomainsText = string.Join(", ", allowedDomains);
                    MessageBox.Show($"Email domain not allowed. Please use one of the following domains: {allowedDomainsText}");
                    return;
                }
            }

            // Validate phone number (only digits)
            if (!Regex.IsMatch(phone, @"^\d+$"))
            {
                MessageBox.Show("Phone number can only contain digits.");
                return;
            }

            if (string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Please choose a specific status (Active or Inactive) for the teacher.");
                return;
            }
            using (SqlConnection checkConn = new SqlConnection(connectionString))
            {
                checkConn.Open();
                string emailCheckSql = @"
        SELECT COUNT(*) FROM (
            SELECT email FROM Teacher WHERE email IS NOT NULL AND (@TeacherId IS NULL OR teacher_id != @TeacherId)
            UNION ALL
            SELECT email FROM Student WHERE email IS NOT NULL
            UNION ALL
            SELECT email FROM Admin WHERE email IS NOT NULL
        ) AS AllEmails
        WHERE email = @Email;";

                using (SqlCommand checkCmd = new SqlCommand(emailCheckSql, checkConn))
                {
                    checkCmd.Parameters.AddWithValue("@Email", (object)email ?? DBNull.Value);
                    checkCmd.Parameters.AddWithValue("@TeacherId", editingTeacherId != -1 ? (object)editingTeacherId : DBNull.Value);

                    int count = (int)checkCmd.ExecuteScalar();
                    if (count > 0)
                    {
                        MessageBox.Show("This email already exists in the system. Please use a unique email.");
                        return;
                    }
                }
            }
            using (SqlConnection checkConn2 = new SqlConnection(connectionString))
            {
                checkConn2.Open();
                const string usernameCheckSql = @"
        SELECT COUNT(*) FROM user_login 
        WHERE username = @Username 
        AND (@TeacherId IS NULL OR teacher_id != @TeacherId)";

                using (SqlCommand checkCmd2 = new SqlCommand(usernameCheckSql, checkConn2))
                {
                    checkCmd2.Parameters.AddWithValue("@Username", username);
                    checkCmd2.Parameters.AddWithValue("@TeacherId",
                        editingTeacherId != -1 ? (object)editingTeacherId : DBNull.Value);

                    int usernameCount = (int)checkCmd2.ExecuteScalar();
                    if (usernameCount > 0)
                    {
                        MessageBox.Show("This username already exists in the system. Please choose a different username.");
                        return; // Stop save
                    }
                }
            }
            // --- Hash the password here ---
            string passwordHash = PasswordUtils.HashPassword(passwordPlain);

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    SqlTransaction tx = conn.BeginTransaction();
                    try
                    {
                        int teacherId;
                        if (editingTeacherId != -1)
                        {
                            // UPDATE existing teacher
                            string updateSql = @"
                    UPDATE Teacher
                    SET first_name     = @FirstName,
                        last_name      = @LastName,
                        email          = @Email,
                        phone          = @Phone,
                        hire_date      = @HireDate,
                        department     = @Department,
                        specialization = @Specialization,
                        status         = @Status
                    WHERE teacher_id   = @TeacherId;";
                            using (SqlCommand cmd = new SqlCommand(updateSql, conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@FirstName", firstName);
                                cmd.Parameters.AddWithValue("@LastName", lastName);
                                cmd.Parameters.AddWithValue("@Email", (object)email ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Phone", (object)phone ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@HireDate", hireDate);
                                cmd.Parameters.AddWithValue("@Department", department);
                                cmd.Parameters.AddWithValue("@Specialization", specialization);
                                cmd.Parameters.AddWithValue("@Status", status);
                                cmd.Parameters.AddWithValue("@TeacherId", editingTeacherId);
                                cmd.ExecuteNonQuery();
                            }
                            teacherId = editingTeacherId;
                        }
                        else
                        {
                            // INSERT new teacher
                            string insertSql = @"
                    INSERT INTO Teacher
                        (first_name, last_name, email, phone, hire_date, department, specialization, status, role_id)
                    VALUES
                        (@FirstName, @LastName, @Email, @Phone, @HireDate, @Department, @Specialization, @Status, @RoleId);
                    SELECT CAST(SCOPE_IDENTITY() AS int);";
                            using (SqlCommand cmd = new SqlCommand(insertSql, conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@FirstName", firstName);
                                cmd.Parameters.AddWithValue("@LastName", lastName);
                                cmd.Parameters.AddWithValue("@Email", (object)email ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Phone", (object)phone ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@HireDate", hireDate);
                                cmd.Parameters.AddWithValue("@Department", department);
                                cmd.Parameters.AddWithValue("@Specialization", specialization);
                                cmd.Parameters.AddWithValue("@Status", status);
                                cmd.Parameters.AddWithValue("@RoleId", roleId);
                                object scalar = cmd.ExecuteScalar();
                                teacherId = Convert.ToInt32(scalar);
                            }
                        }
                        // Upsert user_login for this teacher (hash used!)
                        string upsertLoginSql = @"
                IF EXISTS (SELECT 1 FROM user_login WHERE teacher_id = @TeacherId)
                    UPDATE user_login
                    SET username      = @Username,
                        password_hash  = @PasswordHash,
                        role_id        = @RoleId
                    WHERE teacher_id   = @TeacherId;
                ELSE
                    INSERT INTO user_login (teacher_id, username, password_hash, role_id)
                    VALUES (@TeacherId, @Username, @PasswordHash, @RoleId);";
                        using (SqlCommand cmd = new SqlCommand(upsertLoginSql, conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@TeacherId", teacherId);
                            cmd.Parameters.AddWithValue("@Username", username);
                            cmd.Parameters.AddWithValue("@PasswordHash", passwordHash); // store the hash!
                            cmd.Parameters.AddWithValue("@RoleId", roleId);
                            cmd.ExecuteNonQuery();
                        }
                        tx.Commit();
                        bool updated = (editingTeacherId != -1);
                        MessageBox.Show(
                            (updated ? "Teacher updated successfully!" : "Teacher added successfully!"));
                        this.DialogResult = DialogResult.OK; // if this form is used as a dialog
                        this.Close();
                    }
                    catch (Exception exTx)
                    {
                        try { tx.Rollback(); } catch { /* ignore rollback errors */ }
                        MessageBox.Show("Error (transaction): " + exTx.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error (connection): " + ex.Message);
            }
        }
        private void TextBox4_TextChanged(object sender, EventArgs e)
        {
            if (textBox4.Text.Length > 11)
            {
                int cursorPos = textBox4.SelectionStart;
                textBox4.Text = textBox4.Text.Substring(0, 11);
                textBox4.SelectionStart = cursorPos > 11 ? 11 : cursorPos;
            }
        }
        private void TextBox4_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Allow only digits and control characters (backspace, delete, arrows, etc.)
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true; // reject non-digit input
            }
        }
        public void HideComboBoxAndLabel9()
        {
            comboBox1.Visible = false;
            label9.Visible = false;
        }
        private void label8_Click(object sender, EventArgs e)
        {
        }
        private void label7_Click(object sender, EventArgs e)
        {
        }
        private void button21_Click(object sender, EventArgs e)
        {
        }

        private void button2_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
