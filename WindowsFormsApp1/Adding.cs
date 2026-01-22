using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using System.Xml.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static WindowsFormsApp1.Form1;

namespace WindowsFormsApp1
{

    public partial class Adding : Form
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["SchoolDb"].ConnectionString;
        private Dictionary<string, object> loadedStudentData = null;
        private int studentId = -1;
        public bool isUpdateMode = false;
        public int editingStudentId = -1;
        private int editingTeacherId = -1;

        public Adding()
        {
            InitializeComponent();
            this.isUpdateMode = false;
            textBox1.MaxLength = 11;
            textBox1.KeyPress += textBox1_KeyPress;
            textBox1.TextChanged += textBox1_TextChanged;
        }

        public Adding(int id)
        {
            InitializeComponent();
            studentId = id;
            isUpdateMode = true;
            editingStudentId = id;
            HideComboBoxAndLabel8();
            LoadStudentData();
        }

    
        public Adding(Dictionary<string, object> studentData)
        {
            InitializeComponent();
            textBox1.MaxLength = 11;
            textBox1.KeyPress += textBox1_KeyPress;
            if (studentData != null)
            {
                isUpdateMode = true;
                // Populate form fields with student data
                textBox2.Text = studentData["first_name"].ToString();
                textBox5.Text = studentData["last_name"].ToString();
                textBox3.Text = studentData["email"].ToString();
                textBox1.Text = studentData["phone"].ToString();
                textBox4.Text = studentData["address"].ToString();
                
                // Set ComboBox value properly for status
                string status = studentData["status"].ToString();
                if (comboBox1.Items.Contains(status))
                {
                    comboBox1.SelectedItem = status;
                }
                else
                {
                    comboBox1.Text = status; 
                }

                string gender = studentData["gender"].ToString();
                if (gender == "M") MALE.Checked = true;
                else if (gender == "F") FEMALE.Checked = true;

                // Set the date pickers
                dateTimePicker1.Value = Convert.ToDateTime(studentData["date_of_birth"]);
                dateTimePicker2.Value = Convert.ToDateTime(studentData["enrollment_date"]);

                // Set login fields
                textBox12.Text = studentData["username"].ToString();
                textBox11.Text = studentData["password_hash"].ToString();
                editingStudentId = Convert.ToInt32(studentData["student_id"]);

                // Show/hide appropriate buttons
                this.Text = "Update Student";
            }
        }

        private void AddingStudent_Load(object sender, EventArgs e)
        {
           
            // Initialize ComboBox items
            if (comboBox1.Items.Count == 0)
            {
                comboBox1.Items.Add("Active");
                comboBox1.Items.Add("Inactive");
            }

            // Set dropdown style to prevent manual typing
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;

            if (isUpdateMode)
            {
                if (loadedStudentData == null)
                {
                    LoadStudentData();  // Only load if no dictionary passed
                }
            }
            else
            {
                comboBox1.SelectedIndex = 0; 
            }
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

        private void LoadStudentData()
        {
            string query = @"
                SELECT s.*, u.username, u.password_hash
                FROM Student s
                LEFT JOIN user_login u ON s.student_id = u.student_id
                WHERE s.student_id = @Id";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", studentId);
                    SqlDataReader reader = cmd.ExecuteReader();
                    if (reader.Read())
                    {
                        // Student info
                        textBox2.Text = reader["first_name"].ToString();
                        textBox5.Text = reader["last_name"].ToString();
                        textBox3.Text = reader["email"].ToString();
                        textBox1.Text = reader["phone"].ToString();
                        textBox1.TextChanged += textBox1_TextChanged;
                        textBox4.Text = reader["address"].ToString();
                        
                        // Set status in ComboBox
                        string status = reader["status"].ToString();
                        if (comboBox1.Items.Contains(status))
                        {
                            comboBox1.SelectedItem = status;
                        }

                        string gender = reader["gender"].ToString();
                        if (gender == "M") MALE.Checked = true;
                        else if (gender == "F") FEMALE.Checked = true;

                        dateTimePicker1.Value = Convert.ToDateTime(reader["date_of_birth"]);
                        dateTimePicker2.Value = Convert.ToDateTime(reader["enrollment_date"]);
                        textBox12.Text = reader["username"].ToString();
                        textBox11.Text = reader["password_hash"].ToString();
                    }
                }
            }
        }
        private void button2_Click_1(object sender, EventArgs e)
        {
            // Gather inputs
            string firstName = textBox2.Text.Trim();
            string lastName = textBox5.Text.Trim();
            string gender = MALE.Checked ? "M" : (FEMALE.Checked ? "F" : "");
            string email = textBox3.Text.Trim();
            string phone = textBox1.Text.Trim();
            string status = comboBox1.SelectedItem != null ? comboBox1.SelectedItem.ToString() : "Active";
            string address = textBox4.Text.Trim();
            DateTime dob = dateTimePicker1.Value;
            DateTime enroll = dateTimePicker2.Value;
            string username = textBox12.Text.Trim();
            string password = textBox11.Text.Trim();
            int roleId = 2; // Student

            // Validation
            if (string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName) ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Please complete all required fields (First, Last, Username, Password).");
                return;
            }
            if (!Regex.IsMatch(firstName, @"^[a-zA-Z]+$"))
            {
                MessageBox.Show("First name can only contain letters.");
                return;
            }
            if (phone.Length != 11)
            {
                MessageBox.Show("Phone number must be exactly 11 digits.");
                return;
            }

            if (!Regex.IsMatch(lastName, @"^[a-zA-Z]+$"))
            {
                MessageBox.Show("Last name can only contain letters.");
                return;
            }

            if (!Regex.IsMatch(phone, @"^\d+$"))
            {
                MessageBox.Show("Phone number can only contain digits.");
                return;
            }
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
            if (string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Please choose a specific status (Active or Inactive) for the student.");
                return;
            }
            using (SqlConnection checkConn = new SqlConnection(connectionString))
            {
                checkConn.Open();

                const string emailCheckSql = @"
        SELECT COUNT(*) FROM (
            SELECT email FROM Teacher WHERE email IS NOT NULL
            UNION ALL
            SELECT email FROM Student WHERE email IS NOT NULL
                                       AND (@StudentId IS NULL OR student_id <> @StudentId)
            UNION ALL
            SELECT email FROM Admin   WHERE email IS NOT NULL
        ) AS AllEmails
        WHERE email = @Email;";

                using (SqlCommand checkCmd = new SqlCommand(emailCheckSql, checkConn))
                {
                    checkCmd.Parameters.AddWithValue("@Email", (object)email ?? DBNull.Value);
                    checkCmd.Parameters.AddWithValue("@StudentId",
                        editingStudentId != -1 ? (object)editingStudentId : DBNull.Value);

                    int count = (int)checkCmd.ExecuteScalar();
                    if (count > 0)
                    {
                        MessageBox.Show("This e-mail already exists in the system. Please use a unique e-mail.");
                        return;      // stop save
                    }
                }
            }
            using (SqlConnection checkConn2 = new SqlConnection(connectionString))
            {
                checkConn2.Open();
                const string usernameCheckSql = @"
                SELECT COUNT(*) FROM user_login 
                WHERE username = @Username 
                AND (@StudentId IS NULL OR student_id != @StudentId)";

                using (SqlCommand checkCmd2 = new SqlCommand(usernameCheckSql, checkConn2))
                {
                    checkCmd2.Parameters.AddWithValue("@Username", username);
                    checkCmd2.Parameters.AddWithValue("@StudentId",
                        editingStudentId != -1 ? (object)editingStudentId : DBNull.Value);

                    int usernameCount = (int)checkCmd2.ExecuteScalar();
                    if (usernameCount > 0)
                    {
                        MessageBox.Show("This username already exists in the system. Please choose a different username.");
                        return; // Stop save
                    }
                }
            }
            // --- HERE: Hash the password ---
            string hashedPassword = PasswordUtils.HashPassword(password);

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    SqlTransaction tx = conn.BeginTransaction();
                    try
                    {
                        int studentId;
                        if (editingStudentId != -1)
                        {
                            // UPDATE
                            string updateStudentSql = @"
                        UPDATE Student
                        SET first_name      = @FirstName,
                            last_name       = @LastName,
                            gender          = @Gender,
                            email           = @Email,
                            phone           = @Phone,
                            status          = @Status,
                            address         = @Address,
                            date_of_birth   = @Dob,
                            enrollment_date = @Enroll
                        WHERE student_id   = @StudentId;";
                            using (SqlCommand cmd = new SqlCommand(updateStudentSql, conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@FirstName", firstName);
                                cmd.Parameters.AddWithValue("@LastName", lastName);
                                cmd.Parameters.AddWithValue("@Gender", (object)gender ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Email", (object)email ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Phone", (object)phone ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Status", status);
                                cmd.Parameters.AddWithValue("@Address", (object)address ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Dob", dob);
                                cmd.Parameters.AddWithValue("@Enroll", enroll);
                                cmd.Parameters.AddWithValue("@StudentId", editingStudentId);
                                cmd.ExecuteNonQuery();
                            }
                            studentId = editingStudentId;
                        }
                        else
                        {
                            // INSERT
                            string insertStudentSql = @"
                        INSERT INTO Student
                            (first_name, last_name, gender, email, phone, status, address, date_of_birth, enrollment_date, role_id)
                        VALUES
                            (@FirstName, @LastName, @Gender, @Email, @Phone, @Status, @Address, @Dob, @Enroll, @RoleId);
                        SELECT CAST(SCOPE_IDENTITY() AS int);";
                            using (SqlCommand cmd = new SqlCommand(insertStudentSql, conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@FirstName", firstName);
                                cmd.Parameters.AddWithValue("@LastName", lastName);
                                cmd.Parameters.AddWithValue("@Gender", (object)gender ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Email", (object)email ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Phone", (object)phone ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Status", status);
                                cmd.Parameters.AddWithValue("@Address", (object)address ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@Dob", dob);
                                cmd.Parameters.AddWithValue("@Enroll", enroll);
                                cmd.Parameters.AddWithValue("@RoleId", roleId);
                                object scalar = cmd.ExecuteScalar();
                                studentId = Convert.ToInt32(scalar);
                            }
                        }
                        // UPSERT USER_LOGIN
                        string upsertLoginSql = @"
                    IF EXISTS (SELECT 1 FROM user_login WHERE student_id = @StudentId)
                        UPDATE user_login
                        SET username     = @Username,
                            password_hash = @PasswordHash,
                            role_id       = @RoleId
                        WHERE student_id  = @StudentId;
                    ELSE
                        INSERT INTO user_login (student_id, username, password_hash, role_id)
                        VALUES (@StudentId, @Username, @PasswordHash, @RoleId);";
                        using (SqlCommand cmd = new SqlCommand(upsertLoginSql, conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@StudentId", studentId);
                            cmd.Parameters.AddWithValue("@Username", username);
                            cmd.Parameters.AddWithValue("@PasswordHash", hashedPassword); // save the hash!
                            cmd.Parameters.AddWithValue("@RoleId", roleId);
                            cmd.ExecuteNonQuery();
                        }
                        tx.Commit();
                        bool updated = (editingStudentId != -1);
                        MessageBox.Show(
                            (updated ? "Student updated successfully!" : "Student added successfully!"));
                        this.DialogResult = DialogResult.OK;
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
        private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true; // Only allow digits and control keys
            }
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            if (textBox1.Text.Length > 11)
            {
                int cursorPosition = textBox1.SelectionStart;
                textBox1.Text = textBox1.Text.Substring(0, 11);
                textBox1.SelectionStart = cursorPosition > 11 ? 11 : cursorPosition;
            }
        }
        public void HideComboBoxAndLabel8()
        {
            comboBox1.Visible = false;
            label8.Visible = false;
        }

        private void button1_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
