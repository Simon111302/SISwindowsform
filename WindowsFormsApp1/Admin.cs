using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using CrystalDecisions.CrystalReports.Engine;
using CrystalDecisions.Shared;
using CrystalDecisions.Windows.Forms;
using Org.BouncyCastle.Pqc.Crypto.Lms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ToolBar;

namespace WindowsFormsApp1
{


    public partial class Admin : Form
    {

        private readonly string connectionString = ConfigurationManager.ConnectionStrings["SchoolDb"].ConnectionString;
        private string loggedInUser;
        private DataTable logsTable;
        private string currentReportTitle = "";
        private DataTable peopleTable;
        private static bool isGeneratingReport = false;
        private string currentGroup = "Student";
        public Admin(string username)
        {
            InitializeComponent();
            loggedInUser = username;
            MessageBox.Show("Welcome, " + loggedInUser + "!");
            LoadLogs();

        }
        private void Admin_Load(object sender, EventArgs e)
        {
            button19.Visible = false;
            textBox3.Visible = false;
            chart1.Visible = false;
            chart2.Visible = false;
            chart3.Visible = false;
            chart4.Visible = false;
            dataGridView1.Visible = false;
            button12.Visible = false;
            button9.Visible = false;
            button11.Visible = false;
            button2.Visible = false;
            comboBox2.Visible = false;
            label2.Visible = false;
            button1.Visible = true;
            LoadProfileImage(loggedInUser);
            SetWelcomeLabelFromDatabase();
            comboBox2.Items.Clear();
            comboBox2.Items.Add("Students Report");
            comboBox2.Items.Add("Teachers Report");
            comboBox2.Items.Add("Subjects Report");
            comboBox2.Items.Add("Subject Students Report");
            comboBox2.Items.Add("Student Teachers Report");
            comboBox2.SelectedIndex = -1;


        }

        private void LoadProfileImage(string username)
        {
            using (var conn = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(@"
        SELECT a.[image]
        FROM dbo.user_login u
        JOIN dbo.Admin a ON a.admin_id = u.admin_id
        WHERE u.username = @u;", conn))
            {
                cmd.Parameters.AddWithValue("@u", (username ?? string.Empty).Trim());
                conn.Open();

                object result = cmd.ExecuteScalar();
                if (result is byte[] bytes && bytes.Length > 0)
                {
                    using (var ms = new MemoryStream(bytes))
                    {
                        pictureBox1.Image = Image.FromStream(ms);
                        pictureBox1.SizeMode = PictureBoxSizeMode.StretchImage;
                    }
                }
                else
                {
                    pictureBox1.Image = null;
                }
            }
        }

        private int SaveProfileImage(string username, Image image)
        {
            if (image == null) return 0;

            using (var ms = new MemoryStream())
            {
                image.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                byte[] bytes = ms.ToArray();

                using (var conn = new SqlConnection(connectionString))
                using (var cmd = new SqlCommand(@"
            UPDATE dbo.Admin
            SET [image] = @img
            WHERE admin_id = (SELECT admin_id FROM dbo.user_login WHERE username = @u);", conn))
                {
                    cmd.Parameters.Add("@img", SqlDbType.VarBinary).Value = bytes;
                    cmd.Parameters.AddWithValue("@u", (username ?? string.Empty).Trim());

                    conn.Open();
                    return cmd.ExecuteNonQuery(); // 1 if success, 0 if no matching admin_id
                }
            }
        }
        private void SetWelcomeLabelFromDatabase()
        {
            string query = "SELECT username FROM user_login WHERE username = @username";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", loggedInUser);

                        object result = cmd.ExecuteScalar();
                        if (result != null)
                        {
                            label1.Text = "Welcome, " + result.ToString();
                        }
                        else
                        {
                            label1.Text = "Welcome!";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                label1.Text = "Welcome!";
                MessageBox.Show("Error: " + ex.Message);
            }
        }
        private void LoadStudentData()
        {
            string status = "Active";
            string query = "SELECT student_id, first_name, last_name, date_of_birth, gender, enrollment_date, status FROM Student WHERE status = @status ORDER BY student_id DESC";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@status", status);
                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);
                            dataGridView1.DataSource = dt;
                            HideIdColumns(dataGridView1);

                            // Hide status column too
                            if (dataGridView1.Columns.Contains("status"))
                                dataGridView1.Columns["status"].Visible = false;

                            AddEyeIconColumn();
                            FormatStudentDataGridColumns();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading student data: " + ex.Message);
            }
        }
        private void FormatStudentDataGridColumns()
        {
            if (dataGridView1.Columns.Contains("first_name"))
                dataGridView1.Columns["first_name"].HeaderText = "First Name";

            if (dataGridView1.Columns.Contains("last_name"))
                dataGridView1.Columns["last_name"].HeaderText = "Last Name";

            if (dataGridView1.Columns.Contains("date_of_birth"))
            {
                dataGridView1.Columns["date_of_birth"].HeaderText = "Date of Birth";
                dataGridView1.Columns["date_of_birth"].DefaultCellStyle.Format = "MM/dd/yyyy";
            }

            if (dataGridView1.Columns.Contains("gender"))
                dataGridView1.Columns["gender"].HeaderText = "Gender";

            if (dataGridView1.Columns.Contains("enrollment_date"))
            {
                dataGridView1.Columns["enrollment_date"].HeaderText = "Enrollment Date";
                dataGridView1.Columns["enrollment_date"].DefaultCellStyle.Format = "MM/dd/yyyy";
            }

            // Auto-resize columns to fit content
            dataGridView1.AutoResizeColumns();
        }

        private void LoadTeacherData()
        {
            string status = "Active";
            string query = "SELECT teacher_id, first_name, last_name, department, specialization, hire_date, status FROM Teacher WHERE status = @status ORDER BY teacher_id DESC";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@status", status);
                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            button1.Visible = false;
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);
                            dataGridView1.DataSource = dt;
                            HideIdColumns(dataGridView1);

                            // Hide status column too
                            if (dataGridView1.Columns.Contains("status"))
                                dataGridView1.Columns["status"].Visible = false;

                            AddEyeIconColumn();
                            FormatTeacherDataGridColumns();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading teacher data: " + ex.Message);
            }
        }
        private void FormatTeacherDataGridColumns()
        {
            if (dataGridView1.Columns.Contains("first_name"))
                dataGridView1.Columns["first_name"].HeaderText = "First Name";

            if (dataGridView1.Columns.Contains("last_name"))
                dataGridView1.Columns["last_name"].HeaderText = "Last Name";

            if (dataGridView1.Columns.Contains("department"))
                dataGridView1.Columns["department"].HeaderText = "Department";

            if (dataGridView1.Columns.Contains("specialization"))
                dataGridView1.Columns["specialization"].HeaderText = "Specialization";

            if (dataGridView1.Columns.Contains("hire_date"))
            {
                dataGridView1.Columns["hire_date"].HeaderText = "Hire Date";
                dataGridView1.Columns["hire_date"].DefaultCellStyle.Format = "MM/dd/yyyy";
            }

            // Auto-resize columns to fit content
            dataGridView1.AutoResizeColumns();
        }


        private void button1_Click(object sender, EventArgs e)
        {
            Form1 loginForm = new Form1();
            InsertLog(loggedInUser, "Logout", "User logged out");
            LoadLogs();
            loginForm.Show();
            this.Close();
        }
        private void button3_Click(object sender, EventArgs e)
        {
            LoadStudentData();
            button19.Visible = true;
            textBox3.Visible = true;
            dataGridView1.Visible = true;
            chart1.Visible = false;
            chart2.Visible = false;
            chart3.Visible = false;
            chart4.Visible = false;
            button12.Visible = true;
            button11.Visible = true;
            button9.Visible = true;
            button2.Visible = false;
            comboBox2.Visible = false;
            label2.Visible = true;
            currentGroup = "Student";
            int activeStudentCount = 0;

            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.IsNewRow) continue; // Skip new row placeholder

                var status = row.Cells["status"].Value?.ToString() ?? "";
                if (string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
                {
                    activeStudentCount++;
                }
            }

            // Display the count of active students in label2
            label2.Text = $"Active Students: {activeStudentCount}";
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            // Check if user clicked the "EyeIcon" button column (first column)
            if (e.ColumnIndex >= 0 && e.RowIndex >= 0 &&
                dataGridView1.Columns[e.ColumnIndex].Name == "EyeIcon")
            {
                // Select the row
                dataGridView1.Rows[e.RowIndex].Selected = true;
                // Show details based on what type of data is displayed
                if (dataGridView1.Columns.Contains("student_id"))
                {
                    // If the row contains a student_id, show student details with extra info
                    ShowStudentDetailsWithExtraInfo();
                }
                else if (dataGridView1.Columns.Contains("teacher_id"))
                {
                    // If the row contains a teacher_id, show teacher details
                    ShowTeacherDetails();
                }
                else if (dataGridView1.Columns.Contains("subject_id"))
                {
                    int subjectId = Convert.ToInt32(dataGridView1.Rows[e.RowIndex].Cells["subject_id"].Value);
                    string subjectName = dataGridView1.Rows[e.RowIndex].Cells["subject_name"].Value?.ToString();
                    ShowSubjectAssignmentDetails(subjectId, subjectName);
                }
                else if (dataGridView1.Columns.Contains("enrollment_id"))
                {
                    int enrollmentId = Convert.ToInt32(dataGridView1.Rows[e.RowIndex].Cells["enrollment_id"].Value);
                    string studentName = dataGridView1.Rows[e.RowIndex].Cells["student_name"].Value?.ToString();
                    string subjectName = dataGridView1.Rows[e.RowIndex].Cells["subject_name"].Value?.ToString();
                    ShowEnrollmentDetails(enrollmentId, studentName, subjectName);
                }
                else if (dataGridView1.Columns.Contains("teacher_name") && dataGridView1.Columns.Contains("student_name"))
                {
                    string teacherName = dataGridView1.Rows[e.RowIndex].Cells["teacher_name"].Value?.ToString();
                    ShowAllStudentsForTeacher(teacherName);
                }
            }
        }
        private void ShowAllStudentsForTeacher(string teacherName)
        {
            try
            {
                string query = @"
            SELECT 
                'Student: ' + s.first_name + ' ' + s.last_name as [Detail],
                'Subject: ' + sub.subject_name as [Subject Info],
                'Enrolled: ' + CONVERT(VARCHAR, ss.enrolled_date, 101) as [Enrollment Info],
                'Status: ' + ss.status as [Status Info]
            FROM StudentSubject ss
            JOIN Student s ON ss.student_id = s.student_id
            JOIN Subject sub ON ss.subject_id = sub.subject_id
            JOIN Teacher t ON ss.teacher_id = t.teacher_id
            WHERE (t.first_name + ' ' + t.last_name) = @teacherName
            AND ss.status = 'Active'
            ORDER BY s.first_name, s.last_name";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    DataTable details = new DataTable();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@teacherName", teacherName);
                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            adapter.Fill(details);
                        }
                    }

                    Details detailsForm = new Details($"{teacherName} - All Students", details, "TeacherStudents");
                    detailsForm.ShowDialog();

                    InsertLog(loggedInUser, "View", $"Viewed all students for teacher: {teacherName}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading students for teacher: " + ex.Message);
            }
        }

        private void ShowEnrollmentDetails(int enrollmentId, string studentName, string subjectName)
        {
            try
            {
                string query = @"
            SELECT 
                'Student: ' + s.first_name + ' ' + s.last_name as [Detail],
                'Subject: ' + sub.subject_name as [Subject Info],
                'Teacher: ' + t.first_name + ' ' + t.last_name as [Teacher Info],
                'Enrolled: ' + CONVERT(VARCHAR, ss.enrolled_date, 101) as [Enrollment Info],
                'Status: ' + ss.status as [Status Info]
            FROM StudentSubject ss
            JOIN Student s ON ss.student_id = s.student_id
            JOIN Subject sub ON ss.subject_id = sub.subject_id
            JOIN Teacher t ON ss.teacher_id = t.teacher_id
            WHERE ss.enrollment_id = @enrollmentId";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    DataTable details = new DataTable();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@enrollmentId", enrollmentId);
                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            adapter.Fill(details);
                        }
                    }

                    Details detailsForm = new Details($"{studentName} - {subjectName} Enrollment Details", details, "Enrollment");
                    detailsForm.ShowDialog();

                    InsertLog(loggedInUser, "View", $"Viewed enrollment details: {studentName} - {subjectName}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading enrollment details: " + ex.Message);
            }
        }

        private void ShowStudentDetailsWithExtraInfo()
        {
            try
            {
                int studentId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["student_id"].Value);
                string studentName = dataGridView1.SelectedRows[0].Cells["first_name"].Value + " " +
                                    dataGridView1.SelectedRows[0].Cells["last_name"].Value;

                // Get student's subjects with schedule times - USE DISTINCT
                string query = @"
                SELECT DISTINCT
                    sub.subject_id,
                    sub.subject_name as Subject,
                    t.first_name + ' ' + t.last_name as Teacher,
                    sch.start_time AS [Start Time],
                    sch.end_time AS [End Time],
                    CONVERT(VARCHAR, ss.enrolled_date, 101) as [Assigned Date]
                FROM StudentSubject ss
                JOIN Subject sub ON ss.subject_id = sub.subject_id
                JOIN Teacher t ON ss.teacher_id = t.teacher_id
                LEFT JOIN SubjectSchedule sch ON sub.subject_id = sch.subject_id
                WHERE ss.student_id = @id AND ss.status = 'Active'
                ORDER BY sub.subject_id DESC";

                // Get personal info for the labels (without enrollment date - it's now in DataGridView)
                string personalInfoQuery = @"
                SELECT 
                    CAST(s.email as NVARCHAR(MAX)) as email, 
                    CAST(s.phone as NVARCHAR(MAX)) as phone, 
                    CAST(s.address as NVARCHAR(MAX)) as address,
                    u.username,
                    CONVERT(VARCHAR, s.enrollment_date, 101) as enrollment_date
                FROM Student s
                LEFT JOIN user_login u ON s.student_id = u.student_id
                WHERE s.student_id = @id";

                // Get enrolled courses
                string coursesQuery = @"
                SELECT c.course_name
                FROM dbo.StudentCourse sc
                INNER JOIN dbo.Course c ON sc.course_id = c.course_id
                WHERE sc.student_id = @id
                ORDER BY sc.enrollment_date DESC";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Get subjects, teachers, and assignment dates for DataGridView
                    DataTable details = new DataTable();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", studentId);
                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            adapter.Fill(details);
                        }
                    }

                    // Get personal info for labels
                    string email = "", phone = "", address = "", username = "", enrollmentDate = "";

                    using (SqlCommand cmd = new SqlCommand(personalInfoQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", studentId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                email = reader["email"]?.ToString() ?? "Not provided";
                                phone = reader["phone"]?.ToString() ?? "Not provided";
                                address = reader["address"]?.ToString() ?? "Not provided";
                                username = reader["username"]?.ToString() ?? "No account";
                                enrollmentDate = reader["enrollment_date"]?.ToString() ?? "Not provided";
                            }
                        }
                    }

                    // Get enrolled courses
                    List<string> courseList = new List<string>();
                    using (SqlCommand cmd = new SqlCommand(coursesQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", studentId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                courseList.Add(reader["course_name"].ToString());
                            }
                        }
                    }

                    // Format courses as a string
                    string courses = courseList.Count > 0
                        ? string.Join(", ", courseList)
                        : "No courses enrolled";

                    // Open Details form and pass both data and personal info
                    Details detailsForm = new Details($"{studentName} - Complete Details", details, "Student");
                    detailsForm.SetPersonalInfo(email, phone, address, username, enrollmentDate, courses);
                    detailsForm.HideColumn("subject_id");
                    detailsForm.ShowDialog();

                    InsertLog(loggedInUser, "View", $"Viewed details for student: {studentName}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading student details: " + ex.Message);
            }
        }
        private void ShowSubjectAssignmentDetails(int subjectId, string subjectName)
        {
            try
            {
                // Keep your existing DataGridView query EXACTLY as it is - don't change anything
                string query = @"
            SELECT 
                s.first_name + ' ' + s.last_name as [Student Name],
                t.first_name + ' ' + t.last_name as [Teacher Name], 
                CONVERT(VARCHAR, ss.enrolled_date, 101) as [Student Enrolled Date],
                CONVERT(VARCHAR, ts.assigned_date, 101) as [Teacher Assigned Date]
            FROM StudentSubject ss
            JOIN Student s ON ss.student_id = s.student_id
            JOIN Teacher t ON ss.teacher_id = t.teacher_id
            JOIN TeacherSubject ts ON ts.subject_id = ss.subject_id AND ts.teacher_id = ss.teacher_id
            WHERE ss.subject_id = @subjectId AND ss.status = 'Active' AND ts.status = 'Active'
            ORDER BY s.first_name, s.last_name";

                // NEW: Add this query ONLY for the labels below
                string subjectInfoQuery = @"
            SELECT 
                s.subject_name,
                s.description,
                s.status,
                COUNT(DISTINCT ts.teacher_id) as total_teachers,
                COUNT(DISTINCT ss.student_id) as total_students,
                (SELECT TOP 1 CONVERT(VARCHAR, ts2.assigned_date, 101) 
                 FROM TeacherSubject ts2 
                 WHERE ts2.subject_id = s.subject_id AND ts2.status = 'Active'
                 ORDER BY ts2.assigned_date ASC) as first_assigned_date
            FROM Subject s
            LEFT JOIN TeacherSubject ts ON s.subject_id = ts.subject_id AND ts.status = 'Active'
            LEFT JOIN StudentSubject ss ON s.subject_id = ss.subject_id AND ss.status = 'Active'
            WHERE s.subject_id = @subjectId
            GROUP BY s.subject_id, s.subject_name, s.description, s.status";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Keep your existing DataGridView code unchanged
                    DataTable details = new DataTable();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@subjectId", subjectId);
                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            adapter.Fill(details);
                        }
                    }

                    // NEW: Get subject info for labels only
                    string description = "", status = "", totalTeachers = "", totalStudents = "", firstAssigned = "";

                    using (SqlCommand cmd = new SqlCommand(subjectInfoQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@subjectId", subjectId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                description = reader["description"]?.ToString() ?? "No description";
                                status = reader["status"]?.ToString() ?? "Unknown";
                                totalTeachers = reader["total_teachers"]?.ToString() ?? "0";
                                totalStudents = reader["total_students"]?.ToString() ?? "0";
                                firstAssigned = reader["first_assigned_date"]?.ToString() ?? "Not assigned";
                            }
                        }
                    }

                    // Your existing Details form - just add the SetSubjectInfo call
                    Details detailsForm = new Details($"{subjectName} - Complete Details", details, "Subject");
                    detailsForm.SetSubjectInfo(subjectName, description, status, totalTeachers, totalStudents, firstAssigned);
                    detailsForm.ShowDialog();

                    InsertLog(loggedInUser, "View", $"Viewed assignment details for subject: {subjectName}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading subject assignment details: " + ex.Message);
            }
        }


        private void ShowStudentsInNewForm(DataTable students)
        {
            Details detailsForm = new Details("Enrolled Students", students, "Student");
            detailsForm.ShowDialog();
        }
        private void button4_Click(object sender, EventArgs e)
        {
            LoadTeacherData();
            button19.Visible = true;
            textBox3.Visible = true;
            dataGridView1.Visible = true;
            chart1.Visible = false;
            chart2.Visible = false;
            chart3.Visible = false;
            chart4.Visible = false;
            button1.Visible = true;
            button12.Visible = true;
            button11.Visible = true;
            button9.Visible = true;
            button2.Visible = false;
            comboBox2.Visible = false;
            label2.Visible = true;
            currentGroup = "Teacher";
            int activeTeacherCount = 0;

            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.IsNewRow) continue; // Skip new row placeholder

                var status = row.Cells["status"].Value?.ToString() ?? "";
                if (string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
                {
                    activeTeacherCount++;
                }
            }

            // Display the count of active teachers in label2
            label2.Text = $"Active Teachers: {activeTeacherCount}";

        }

        private void panel2_Paint(object sender, PaintEventArgs e)
        {

        }

        private void LoadStudentStatusChart()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    chart1.Series.Clear();
                    chart1.Titles.Clear();
                    chart1.Legends.Clear();

                    chart1.Series.Add("Student Status");
                    chart1.Series["Student Status"].ChartType = SeriesChartType.Pie;

                    // Get data
                    string activeQuery = "SELECT COUNT(*) FROM Student WHERE status = 'Active'";
                    string inactiveQuery = "SELECT COUNT(*) FROM Student WHERE status = 'Inactive'";

                    using (SqlCommand cmd = new SqlCommand(activeQuery, conn))
                    {
                        int activeCount = (int)cmd.ExecuteScalar();
                        chart1.Series["Student Status"].Points.AddXY("Active", activeCount);
                    }

                    using (SqlCommand cmd = new SqlCommand(inactiveQuery, conn))
                    {
                        int inactiveCount = (int)cmd.ExecuteScalar();
                        chart1.Series["Student Status"].Points.AddXY("Inactive", inactiveCount);
                    }

                    // Enhanced 3D effect settings
                    chart1.ChartAreas[0].Area3DStyle.Enable3D = true;
                    chart1.ChartAreas[0].Area3DStyle.Inclination = 25;  // Increased for more dramatic effect
                    chart1.ChartAreas[0].Area3DStyle.Rotation = 20;     // Increased rotation
                    chart1.ChartAreas[0].Area3DStyle.WallWidth = 0;
                    chart1.ChartAreas[0].Area3DStyle.PointDepth = 60;   // Increased depth
                    chart1.ChartAreas[0].Area3DStyle.LightStyle = LightStyle.Realistic;

                    // Apply vibrant colors
                    if (chart1.Series["Student Status"].Points.Count > 0)
                    {
                        // Active students - Bright electric blue
                        chart1.Series["Student Status"].Points[0].Color = Color.FromArgb(255, 0, 191, 255);  // Deep sky blue
                        chart1.Series["Student Status"].Points[0].BackSecondaryColor = Color.FromArgb(255, 135, 206, 250);  // Light sky blue
                        chart1.Series["Student Status"].Points[0].BorderColor = Color.FromArgb(0, 100, 200);  // Dark blue border
                        chart1.Series["Student Status"].Points[0].BorderWidth = 2;
                    }

                    if (chart1.Series["Student Status"].Points.Count > 1)
                    {
                        // Inactive students - Bright hot pink
                        chart1.Series["Student Status"].Points[1].Color = Color.FromArgb(255, 255, 20, 147);  // Deep pink
                        chart1.Series["Student Status"].Points[1].BackSecondaryColor = Color.FromArgb(255, 255, 105, 180);  // Hot pink
                        chart1.Series["Student Status"].Points[1].BorderColor = Color.FromArgb(199, 21, 133);  // Medium violet red
                        chart1.Series["Student Status"].Points[1].BorderWidth = 2;
                    }

                    // Enhanced styling with colorful elements
                    chart1.Series["Student Status"].IsValueShownAsLabel = true;
                    chart1.Series["Student Status"]["PieLabelStyle"] = "Outside";
                    chart1.Series["Student Status"].Font = new Font("Arial", 11, FontStyle.Bold);
                    chart1.Series["Student Status"]["PieLineColor"] = "White";
                    chart1.Series["Student Status"].LabelForeColor = Color.FromArgb(75, 0, 130);  // Indigo labels

                    // Colorful shadow effect
                    chart1.Series["Student Status"].ShadowOffset = 4;
                    chart1.Series["Student Status"].ShadowColor = Color.FromArgb(120, 138, 43, 226);  // Blue violet shadow

                    // Colorful title
                    chart1.Titles.Add("Student Status");
                    chart1.Titles[0].Font = new Font("Arial", 14, FontStyle.Bold);
                    chart1.Titles[0].ForeColor = Color.FromArgb(128, 0, 128);  // Purple title

                    // ADD LEGEND BELOW THE CHART
                    Legend legend = new Legend("StudentStatusLegend");
                    legend.Docking = Docking.Bottom;
                    legend.Alignment = StringAlignment.Center;
                    legend.Font = new Font("Arial", 10, FontStyle.Bold);
                    legend.ForeColor = Color.FromArgb(75, 0, 130);  // Indigo legend text
                    legend.BackColor = Color.Transparent;
                    chart1.Legends.Add(legend);

                    // Apply clean appearance
                    CleanChartAppearance(chart1);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading student status chart: " + ex.Message);
            }
        }

        private void LoadSubjectStatusChart()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    chart3.Series.Clear();
                    chart3.Titles.Clear();
                    chart3.Legends.Clear();
                    chart3.Series.Add("Subject Status");
                    chart3.Series["Subject Status"].ChartType = SeriesChartType.Column;

                    // Get data
                    string activeQuery = "SELECT COUNT(*) FROM Subject WHERE status = 'Active'";
                    string inactiveQuery = "SELECT COUNT(*) FROM Subject WHERE status = 'Inactive'";

                    using (SqlCommand cmd = new SqlCommand(activeQuery, conn))
                    {
                        int activeCount = (int)cmd.ExecuteScalar();
                        chart3.Series["Subject Status"].Points.AddXY("Active", activeCount);
                    }

                    using (SqlCommand cmd = new SqlCommand(inactiveQuery, conn))
                    {
                        int inactiveCount = (int)cmd.ExecuteScalar();
                        chart3.Series["Subject Status"].Points.AddXY("Inactive", inactiveCount);
                    }

                    // Enhanced 3D effect for column chart
                    chart3.ChartAreas[0].Area3DStyle.Enable3D = true;
                    chart3.ChartAreas[0].Area3DStyle.Inclination = 20;
                    chart3.ChartAreas[0].Area3DStyle.Rotation = 15;
                    chart3.ChartAreas[0].Area3DStyle.Perspective = 15;
                    chart3.ChartAreas[0].Area3DStyle.PointDepth = 70;  // Increased depth
                    chart3.ChartAreas[0].Area3DStyle.WallWidth = 30;
                    chart3.ChartAreas[0].Area3DStyle.LightStyle = LightStyle.Realistic;

                    // Clean styling
                    chart3.Series["Subject Status"].IsValueShownAsLabel = true;
                    chart3.Series["Subject Status"].Font = new Font("Arial", 11, FontStyle.Bold);
                    chart3.Series["Subject Status"].LabelForeColor = Color.White;  // White labels for better contrast

                    // Vibrant colors for column chart
                    chart3.Series["Subject Status"].Points[0].Color = Color.FromArgb(255, 50, 205, 50);  // Lime green
                    chart3.Series["Subject Status"].Points[0].BackSecondaryColor = Color.FromArgb(255, 144, 238, 144);  // Light green
                    chart3.Series["Subject Status"].Points[0].BorderColor = Color.FromArgb(34, 139, 34);  // Forest green
                    chart3.Series["Subject Status"].Points[0].BorderWidth = 2;

                    chart3.Series["Subject Status"].Points[1].Color = Color.FromArgb(255, 255, 69, 0);  // Red orange
                    chart3.Series["Subject Status"].Points[1].BackSecondaryColor = Color.FromArgb(255, 255, 140, 0);  // Dark orange
                    chart3.Series["Subject Status"].Points[1].BorderColor = Color.FromArgb(220, 20, 60);  // Crimson
                    chart3.Series["Subject Status"].Points[1].BorderWidth = 2;

                    // Colorful shadow effect
                    chart3.Series["Subject Status"].ShadowOffset = 4;
                    chart3.Series["Subject Status"].ShadowColor = Color.FromArgb(100, 72, 61, 139);  // Dark slate blue shadow

                    // Colorful axes
                    chart3.ChartAreas[0].AxisX.LabelStyle.Font = new Font("Arial", 10, FontStyle.Bold);
                    chart3.ChartAreas[0].AxisY.LabelStyle.Font = new Font("Arial", 10, FontStyle.Bold);
                    chart3.ChartAreas[0].AxisX.LabelStyle.ForeColor = Color.FromArgb(25, 25, 112);  // Midnight blue
                    chart3.ChartAreas[0].AxisY.LabelStyle.ForeColor = Color.FromArgb(25, 25, 112);
                    chart3.ChartAreas[0].AxisX.LineColor = Color.FromArgb(138, 43, 226);  // Blue violet
                    chart3.ChartAreas[0].AxisY.LineColor = Color.FromArgb(138, 43, 226);
                    chart3.ChartAreas[0].AxisX.LineWidth = 2;
                    chart3.ChartAreas[0].AxisY.LineWidth = 2;

                    // Colorful title
                    chart3.Titles.Add("Subject Status");
                    chart3.Titles[0].Font = new Font("Arial", 14, FontStyle.Bold);
                    chart3.Titles[0].ForeColor = Color.FromArgb(75, 0, 130);  // Indigo title

                    // Apply clean appearance
                    CleanChartAppearance(chart3);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading subject status chart: " + ex.Message);
            }
        }

        private void LoadTeacherStatusChart()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    chart2.Series.Clear();
                    chart2.Titles.Clear();
                    chart2.Legends.Clear();

                    chart2.Series.Add("Teacher Status");
                    chart2.Series["Teacher Status"].ChartType = SeriesChartType.Doughnut;

                    // Get data
                    string activeQuery = "SELECT COUNT(*) FROM Teacher WHERE status = 'Active'";
                    string inactiveQuery = "SELECT COUNT(*) FROM Teacher WHERE status = 'Inactive'";

                    using (SqlCommand cmd = new SqlCommand(activeQuery, conn))
                    {
                        int activeCount = (int)cmd.ExecuteScalar();
                        chart2.Series["Teacher Status"].Points.AddXY("Active", activeCount);
                    }

                    using (SqlCommand cmd = new SqlCommand(inactiveQuery, conn))
                    {
                        int inactiveCount = (int)cmd.ExecuteScalar();
                        chart2.Series["Teacher Status"].Points.AddXY("Inactive", inactiveCount);
                    }

                    // Enhanced 3D effect for doughnut chart
                    chart2.ChartAreas[0].Area3DStyle.Enable3D = true;
                    chart2.ChartAreas[0].Area3DStyle.Inclination = 20;
                    chart2.ChartAreas[0].Area3DStyle.Rotation = 15;
                    chart2.ChartAreas[0].Area3DStyle.PointDepth = 50;  // Increased depth
                    chart2.ChartAreas[0].Area3DStyle.WallWidth = 0;
                    chart2.ChartAreas[0].Area3DStyle.LightStyle = LightStyle.Realistic;

                    // Enhanced styling
                    chart2.Series["Teacher Status"].IsValueShownAsLabel = true;
                    chart2.Series["Teacher Status"]["PieLabelStyle"] = "Outside";
                    chart2.Series["Teacher Status"]["DoughnutRadius"] = "50";  // Smaller radius for thicker doughnut
                    chart2.Series["Teacher Status"].Font = new Font("Arial", 11, FontStyle.Bold);
                    chart2.Series["Teacher Status"]["PieLineColor"] = "White";
                    chart2.Series["Teacher Status"].LabelForeColor = Color.FromArgb(75, 0, 130);  // Indigo labels

                    // Vibrant colors for doughnut chart
                    if (chart2.Series["Teacher Status"].Points.Count > 0)
                    {
                        chart2.Series["Teacher Status"].Points[0].Color = Color.FromArgb(255, 148, 0, 211);  // Dark violet
                        chart2.Series["Teacher Status"].Points[0].BackSecondaryColor = Color.FromArgb(255, 186, 85, 211);  // Medium orchid
                        chart2.Series["Teacher Status"].Points[0].BorderColor = Color.FromArgb(72, 61, 139);  // Dark slate blue
                        chart2.Series["Teacher Status"].Points[0].BorderWidth = 2;
                    }

                    if (chart2.Series["Teacher Status"].Points.Count > 1)
                    {
                        chart2.Series["Teacher Status"].Points[1].Color = Color.FromArgb(255, 255, 215, 0);  // Gold
                        chart2.Series["Teacher Status"].Points[1].BackSecondaryColor = Color.FromArgb(255, 255, 255, 0);  // Yellow
                        chart2.Series["Teacher Status"].Points[1].BorderColor = Color.FromArgb(255, 140, 0);  // Dark orange
                        chart2.Series["Teacher Status"].Points[1].BorderWidth = 2;
                    }

                    // Colorful shadow effect
                    chart2.Series["Teacher Status"].ShadowOffset = 4;
                    chart2.Series["Teacher Status"].ShadowColor = Color.FromArgb(120, 255, 20, 147);  // Deep pink shadow

                    // Colorful title
                    chart2.Titles.Add("Teacher Status");
                    chart2.Titles[0].Font = new Font("Arial", 14, FontStyle.Bold);
                    chart2.Titles[0].ForeColor = Color.FromArgb(220, 20, 60);  // Crimson title

                    // ADD LEGEND BELOW THE CHART
                    Legend legend = new Legend("TeacherStatusLegend");
                    legend.Docking = Docking.Bottom;
                    legend.Alignment = StringAlignment.Center;
                    legend.Font = new Font("Arial", 10, FontStyle.Bold);
                    legend.ForeColor = Color.FromArgb(75, 0, 130);  // Indigo legend text
                    legend.BackColor = Color.Transparent;
                    chart2.Legends.Add(legend);

                    // Apply clean appearance
                    CleanChartAppearance(chart2);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading teacher status chart: " + ex.Message);
            }
        }


        private void LoadOverallSummaryChart()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    chart4.Series.Clear();
                    chart4.Titles.Clear();
                    chart4.Legends.Clear();
                    chart4.Series.Add("Overall Summary");
                    chart4.Series["Overall Summary"].ChartType = SeriesChartType.Line;

                    // Get data (same as before)
                    string activeTotalQuery = @"
                SELECT 
                    (SELECT COUNT(*) FROM Student WHERE status = 'Active') +
                    (SELECT COUNT(*) FROM Teacher WHERE status = 'Active') +
                    (SELECT COUNT(*) FROM Subject WHERE status = 'Active') AS ActiveTotal";

                    string inactiveTotalQuery = @"
                SELECT 
                    (SELECT COUNT(*) FROM Student WHERE status = 'Inactive') +
                    (SELECT COUNT(*) FROM Teacher WHERE status = 'Inactive') +
                    (SELECT COUNT(*) FROM Subject WHERE status = 'Inactive') AS InactiveTotal";

                    string usersQuery = "SELECT COUNT(*) FROM user_login";

                    using (SqlCommand cmd = new SqlCommand(activeTotalQuery, conn))
                    {
                        int activeTotal = (int)cmd.ExecuteScalar();
                        chart4.Series["Overall Summary"].Points.AddXY("Total Active", activeTotal);
                    }

                    using (SqlCommand cmd = new SqlCommand(inactiveTotalQuery, conn))
                    {
                        int inactiveTotal = (int)cmd.ExecuteScalar();
                        chart4.Series["Overall Summary"].Points.AddXY("Total Inactive", inactiveTotal);
                    }

                    using (SqlCommand cmd = new SqlCommand(usersQuery, conn))
                    {
                        int usersTotal = (int)cmd.ExecuteScalar();
                        chart4.Series["Overall Summary"].Points.AddXY("Total Users", usersTotal);
                    }

                    // Enhanced 3D effect for line chart
                    chart4.ChartAreas[0].Area3DStyle.Enable3D = true;
                    chart4.ChartAreas[0].Area3DStyle.Inclination = 20;
                    chart4.ChartAreas[0].Area3DStyle.Rotation = 15;
                    chart4.ChartAreas[0].Area3DStyle.Perspective = 15;
                    chart4.ChartAreas[0].Area3DStyle.PointDepth = 60;  // Increased depth
                    chart4.ChartAreas[0].Area3DStyle.WallWidth = 30;
                    chart4.ChartAreas[0].Area3DStyle.LightStyle = LightStyle.Realistic;

                    // Vibrant styling for line chart
                    chart4.Series["Overall Summary"].IsValueShownAsLabel = true;
                    chart4.Series["Overall Summary"].BorderWidth = 5;  // Thicker line
                    chart4.Series["Overall Summary"].Color = Color.FromArgb(255, 0, 255, 127);  // Spring green
                    chart4.Series["Overall Summary"].MarkerStyle = MarkerStyle.Diamond;  // Diamond markers
                    chart4.Series["Overall Summary"].MarkerSize = 12;  // Larger markers
                    chart4.Series["Overall Summary"].MarkerColor = Color.FromArgb(255, 255, 0, 255);  // Magenta markers
                    chart4.Series["Overall Summary"].MarkerBorderColor = Color.FromArgb(128, 0, 128);  // Purple border
                    chart4.Series["Overall Summary"].MarkerBorderWidth = 2;
                    chart4.Series["Overall Summary"].Font = new Font("Arial", 10, FontStyle.Bold);
                    chart4.Series["Overall Summary"].LabelForeColor = Color.FromArgb(25, 25, 112);  // Midnight blue labels

                    // Colorful shadow effect
                    chart4.Series["Overall Summary"].ShadowOffset = 4;
                    chart4.Series["Overall Summary"].ShadowColor = Color.FromArgb(100, 255, 69, 0);  // Red orange shadow

                    // Colorful axes
                    chart4.ChartAreas[0].AxisX.LabelStyle.Font = new Font("Arial", 10, FontStyle.Bold);
                    chart4.ChartAreas[0].AxisY.LabelStyle.Font = new Font("Arial", 10, FontStyle.Bold);
                    chart4.ChartAreas[0].AxisX.LabelStyle.ForeColor = Color.FromArgb(220, 20, 60);  // Crimson
                    chart4.ChartAreas[0].AxisY.LabelStyle.ForeColor = Color.FromArgb(220, 20, 60);
                    chart4.ChartAreas[0].AxisX.LineColor = Color.FromArgb(50, 205, 50);  // Lime green
                    chart4.ChartAreas[0].AxisY.LineColor = Color.FromArgb(50, 205, 50);
                    chart4.ChartAreas[0].AxisX.LineWidth = 3;
                    chart4.ChartAreas[0].AxisY.LineWidth = 3;

                    // Rainbow gradient background for chart area
                    chart4.ChartAreas[0].BackColor = Color.FromArgb(20, 240, 248, 255);  // Very light blue background

                    // Colorful title
                    chart4.Titles.Add("Overall Summary");
                    chart4.Titles[0].Font = new Font("Arial", 14, FontStyle.Bold);
                    chart4.Titles[0].ForeColor = Color.FromArgb(255, 20, 147);  // Deep pink title

                    // Apply clean appearance
                    CleanChartAppearance(chart4);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading overall summary chart: " + ex.Message);
            }
        }


        private void CleanChartAppearance(Chart chart)
        {
            // Remove grid lines
            chart.ChartAreas[0].AxisX.MajorGrid.Enabled = false;
            chart.ChartAreas[0].AxisY.MajorGrid.Enabled = false;
            chart.ChartAreas[0].AxisX.MinorGrid.Enabled = false;
            chart.ChartAreas[0].AxisY.MinorGrid.Enabled = false;

            // Remove axis lines for pie/donut charts
            if (chart.Series[0].ChartType == SeriesChartType.Pie ||
                chart.Series[0].ChartType == SeriesChartType.Doughnut)
            {
                chart.ChartAreas[0].AxisX.Enabled = AxisEnabled.False;
                chart.ChartAreas[0].AxisY.Enabled = AxisEnabled.False;
            }

            // Clean background
            chart.BackColor = Color.Transparent;
            chart.ChartAreas[0].BackColor = Color.Transparent;

            // Remove chart border
            chart.BorderSkin.SkinStyle = BorderSkinStyle.None;

            // Clean legend (for pie/donut charts)
            if (chart.Legends.Count > 0)
            {
                chart.Legends[0].BackColor = Color.Transparent;
                chart.Legends[0].BorderColor = Color.Transparent;
                chart.Legends[0].Font = new Font("Arial", 9, FontStyle.Regular);
            }
        }


        private void DASHBOARD_Click(object sender, EventArgs e)
        {
            LoadOverallSummaryChart();
            LoadSubjectStatusChart();
            LoadTeacherStatusChart();
            LoadStudentStatusChart();
            chart1.Visible = true;
            chart2.Visible = true;
            chart3.Visible = true;
            chart4.Visible = true;
            dataGridView1.Visible = false;
            button1.Visible = true;
            button12.Visible = false;
            button11.Visible = false;
            button9.Visible = false;
            comboBox2.Visible = false;
            label2.Visible = false;
            textBox3.Visible = false;
            button19.Visible = false;
            if (dataGridView1.Columns.Contains("EyeIcon"))
                dataGridView1.Columns.Remove("EyeIcon");
        }
     
        private void button5_Click(object sender, EventArgs e)
        {
            
            chart1.Visible = false;
            chart2.Visible = false;
            chart3.Visible = false;
            chart4.Visible = false;
            button19.Visible = false;
            textBox3.Visible = true;
            button1.Visible = true;
            dataGridView1.Visible = true;
            button12.Visible = true;
            button11.Visible = true;
            button9.Visible = true;
            button2.Visible = false;
            comboBox2.Visible = false;
            label2.Visible = true;
            LoadSubjectData();
            AddEyeIconColumn();
            int activeSubjectCount = 0;
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.IsNewRow) continue;

                var status = row.Cells["status"].Value?.ToString() ?? "";
                if (string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
                {
                    activeSubjectCount++;
                }
            }

            // Show count in label2
            label2.Text = $"Active Subjects: {activeSubjectCount}";
        }



        private void button6_Click(object sender, EventArgs e)
        {
            button19.Visible = false;
            button1.Visible = true;
            dataGridView1.Visible = true;
            chart1.Visible = false;
            chart2.Visible = false;
            chart3.Visible = false;
            chart4.Visible = false;
            button12.Visible = false;
            button11.Visible = false;
            button9.Visible = false;
            button2.Visible = false;
            comboBox2.Visible = false;
            label2.Visible = false;
            LoadLogs();
            if (dataGridView1.Columns.Contains("EyeIcon"))
                dataGridView1.Columns.Remove("EyeIcon");

        }
        private void LoadActiveStudents()
        {
            string query = "SELECT student_id, first_name, last_name, date_of_birth, email, gender, enrollment_date FROM Student WHERE status = 'Active' ORDER BY student_id DESC";
            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
            {
                DataTable dt = new DataTable();
                adapter.Fill(dt);
                dataGridView1.DataSource = dt;
                HideIdColumns(dataGridView1);
                dataGridView1.Sort(dataGridView1.Columns["student_id"], ListSortDirection.Descending);

                currentReportTitle = "Active Students Report";
            }
        }

        private void LoadActiveTeachers()
        {
            string query = "SELECT teacher_id, first_name, last_name, email, status FROM Teacher WHERE status = 'Active' ORDER BY teacher_id DESC";
            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
            {
                DataTable dt = new DataTable();
                adapter.Fill(dt);
                dataGridView1.DataSource = dt;

                // 👈 ADD THIS LINE TO ENSURE DATAGRIDVIEW SORTS CORRECTLY
                dataGridView1.Sort(dataGridView1.Columns["teacher_id"], ListSortDirection.Descending);

                currentReportTitle = "Active Teachers Report";
            }
        }

        //private void LoadAllSubjects()
        //{
        //    // Include the status column in the SELECT query
        //    string query = "SELECT subject_id, subject_name, description, status FROM Subject ORDER BY subject_id DESC";

        //    using (SqlConnection conn = new SqlConnection(connectionString))
        //    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
        //    {
        //        DataTable dt = new DataTable();
        //        adapter.Fill(dt);
        //        dataGridView1.DataSource = dt;

        //        // Hide ID columns if needed
        //        HideIdColumns(dataGridView1);

        //        // Set the current report title
        //        currentReportTitle = "All Subjects Report";
        //    }
        //}
        private void button7_Click(object sender, EventArgs e)
        {
            
            LoadActiveStudents();
            LoadActiveTeachers();
            LoadSubjectData();
            LoadStudentEnrollmentData();
            LoadTeacherEnrollmentData();
            button19.Visible = false;
            button1.Visible = true;
            button12.Visible = false;
            button11.Visible = false;
            button9.Visible = false;
            button2.Visible = true;
            comboBox2.Visible = true;
            chart1.Visible = false;
            chart2.Visible = false;
            chart3.Visible = false;
            chart4.Visible = false;
            dataGridView1.Visible = true;
            label2.Visible = false;
            textBox3.Visible = false;
            if (dataGridView1.Columns.Contains("EyeIcon"))
                dataGridView1.Columns.Remove("EyeIcon");
        }
        private void ShowCrystalReportsMenu()
        {
            try
            {
                Form reportMenuForm = new Form();
                reportMenuForm.Text = "Select Report Type";
                reportMenuForm.Size = new Size(400, 300);
                reportMenuForm.StartPosition = FormStartPosition.CenterParent;

                // Use full namespace for Button
                System.Windows.Forms.Button btnStudentReport = new System.Windows.Forms.Button();
                btnStudentReport.Text = "Active Students Report";
                btnStudentReport.Size = new Size(300, 40);
                btnStudentReport.Location = new Point(50, 30);
                btnStudentReport.Click += (s, e) => {
                    GenerateStudentReport();
                    reportMenuForm.Close();
                };

                System.Windows.Forms.Button btnTeacherReport = new System.Windows.Forms.Button();
                btnTeacherReport.Text = "Active Teachers Report";
                btnTeacherReport.Size = new Size(300, 40);
                btnTeacherReport.Location = new Point(50, 80);
                btnTeacherReport.Click += (s, e) => {
                    GenerateTeacherReport();
                    reportMenuForm.Close();
                };

                System.Windows.Forms.Button btnSubjectReport = new System.Windows.Forms.Button();
                btnSubjectReport.Text = "Active Subjects Report";
                btnSubjectReport.Size = new Size(300, 40);
                btnSubjectReport.Location = new Point(50, 130);
                btnSubjectReport.Click += (s, e) => {
                    GenerateSubjectReport();
                    reportMenuForm.Close();
                };

                reportMenuForm.Controls.Add(btnStudentReport);
                reportMenuForm.Controls.Add(btnTeacherReport);
                reportMenuForm.Controls.Add(btnSubjectReport);

                reportMenuForm.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error showing reports menu: " + ex.Message);
            }
        }


        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
        }

        private void button13_Click(object sender, EventArgs e)
        {
            using (var openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Title = "Select an Image";
                openFileDialog.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.gif";

                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        using (var img = Image.FromFile(openFileDialog.FileName))
                        {
                            // Preview in PictureBox
                            pictureBox1.Image = (Image)img.Clone();
                            pictureBox1.SizeMode = PictureBoxSizeMode.StretchImage;

                            // Save into Admin.image through user_login link
                            int rows = SaveProfileImage(loggedInUser, img);

                            if (rows > 0)
                                MessageBox.Show("Profile image saved successfully.");
                            else
                                MessageBox.Show("Save failed. Make sure this username is linked to an admin_id in user_login.");
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error loading image: " + ex.Message);
                    }
                }
            }
        }
        private void label2_Click(object sender, EventArgs e)
        {
        }
        private void label3_Click(object sender, EventArgs e)
        {
        }
        private void LoadLogs(string actionFilter = "", string searchText = "")
        {
            string query = @"
SELECT LogID, UserName, Action, LogDate, Description
FROM Logs
WHERE 
    (@ActionFilter = '' OR Action IN ('Add', 'Update', 'Delete')) AND
    (
        @SearchText = '' OR
        UserName LIKE '%' + @SearchText + '%' OR
        CONVERT(VARCHAR, LogDate, 120) LIKE '%' + @SearchText + '%' OR
        Description LIKE '%' + @SearchText + '%'
    )
ORDER BY LogID DESC";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@ActionFilter", actionFilter);
                        cmd.Parameters.AddWithValue("@SearchText", searchText);

                        SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dataGridView1.DataSource = dt;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading logs: " + ex.Message);
            }
        }


        public void InsertLog(string username, string action, string description)
        {
            string insertLogQuery = @"
        INSERT INTO Logs (UserName, Action, LogDate, Description)
        VALUES (@UserName, @Action, @LogDate, @Description)";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(insertLogQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@UserName", username);
                        cmd.Parameters.AddWithValue("@Action", action);
                        cmd.Parameters.AddWithValue("@LogDate", DateTime.Now);
                        cmd.Parameters.AddWithValue("@Description", description);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error inserting log: " + ex.Message);
            }
        }
        private void LoadSubjectData()
        {
            string query = "SELECT subject_id, subject_name, description, status " +
                           "FROM Subject " +
                           "WHERE status = 'Active' " +
                           "ORDER BY subject_id DESC";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))  // Pass cmd, not query
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dataGridView1.DataSource = dt;

                        // Ensure that the status column is visible (if necessary)
                        if (dataGridView1.Columns.Contains("status"))
                        {
                            dataGridView1.Columns["status"].Visible = true;
                        }

                        HideIdColumns(dataGridView1);

                        // Set the current report title
                        currentReportTitle = "All Active Subjects Report";
                    }
                }
            }
        }

        private void button12_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a row to update.");
                return;
            }

            // Detect which view is currently displayed
            bool isSubjectView = dataGridView1.Columns.Contains("subject_id");
            bool isTeacherView = dataGridView1.Columns.Contains("teacher_id");
            bool isCourseView = dataGridView1.Columns.Contains("course_id");

            if (isCourseView)
            {
                // COURSE UPDATE
                int selectedId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["course_id"].Value);
                string currentCourseCode = dataGridView1.SelectedRows[0].Cells["Course Code"].Value?.ToString() ?? "";
                string currentCourseName = dataGridView1.SelectedRows[0].Cells["Course Name"].Value?.ToString() ?? "";
                string currentDescription = dataGridView1.SelectedRows[0].Cells["Description"].Value?.ToString() ?? "";
                int currentCredits = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["Credits"].Value ?? 0);

                Courses editForm = new Courses(selectedId, currentCourseCode, currentCourseName, currentDescription, currentCredits);
                editForm.ShowDialog();

                LoadCourses();
                InsertLog(loggedInUser, "Update", $"Updated course: {currentCourseCode}");
                UpdateActiveCount();
                return;
            }

            if (isSubjectView)
            {
                // SUBJECT UPDATE - Simplified Version
                int selectedId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["subject_id"].Value);
                string currentSubject = dataGridView1.SelectedRows[0].Cells["subject_name"].Value?.ToString() ?? "";
                string currentDescription = dataGridView1.SelectedRows[0].Cells["description"].Value?.ToString() ?? "";

                Subjects editForm = new Subjects(selectedId, currentSubject, currentDescription);
                editForm.ShowDialog();

                // Reload data and update UI
                LoadSubjectData();
                InsertLog(loggedInUser, "Update", $"Updated subject: {currentSubject}");
                UpdateActiveCount();
                return;
            }
            if (isTeacherView)
            {
                // TEACHER UPDATE
                int selectedId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["teacher_id"].Value);

                string query = @"
    SELECT t.teacher_id,
           t.first_name, t.last_name, t.email, t.phone,
           t.hire_date, t.department, t.specialization, t.status, t.role_id,
           u.username, u.password_hash
    FROM Teacher t
    LEFT JOIN user_login u ON t.teacher_id = u.teacher_id
    WHERE t.teacher_id = @Id";

                try
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@Id", selectedId);
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    string username = reader["username"] != DBNull.Value ? reader["username"].ToString() : "No Username";
                                    var teacherData = new Dictionary<string, object>
                    {
                        { "teacher_id", reader["teacher_id"] },
                        { "first_name", reader["first_name"] },
                        { "last_name", reader["last_name"] },
                        { "email", reader["email"] },
                        { "phone", reader["phone"] },
                        { "hire_date", reader["hire_date"] },
                        { "department", reader["department"] ?? "" },
                        { "specialization", reader["specialization"] },
                        { "status", reader["status"] },
                        { "role_id", reader["role_id"] },
                        { "username", username },
                        { "password_hash", reader["password_hash"] != DBNull.Value ? reader["password_hash"].ToString() : "" }
                    };

                                    AddingTeach editForm = new AddingTeach(teacherData);
                                    editForm.HideComboBoxAndLabel9();
                                    editForm.ShowDialog();

                                    LoadTeacherData();
                                    InsertLog(loggedInUser, "Update", $"Updated teacher: {username}");
                                    UpdateActiveCount();
                                }

                                else
                                {
                                    MessageBox.Show($"No data found for teacher with ID {selectedId}");
                                }
                            }
                        }
                    }

                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error loading teacher data: " + ex.Message);
                }

                return;
            }

            // STUDENT UPDATE (default if not subject/teacher)
            {
                int selectedId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["student_id"].Value);

                string query = @"
    SELECT s.student_id,
           s.first_name, s.last_name, s.email, s.phone, s.address,
           s.status, s.gender, s.date_of_birth, s.enrollment_date,
           u.username, u.password_hash
    FROM Student s
    LEFT JOIN user_login u ON s.student_id = u.student_id
    WHERE s.student_id = @Id";

                try
                {
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand(query, conn))
                        {
                            cmd.Parameters.AddWithValue("@Id", selectedId);
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    string username = reader["username"] != DBNull.Value ? reader["username"].ToString() : "No Username";
                                    var studentData = new Dictionary<string, object>
                    {
                        { "student_id", reader["student_id"] },
                        { "first_name", reader["first_name"] },
                        { "last_name", reader["last_name"] },
                        { "email", reader["email"] },
                        { "phone", reader["phone"] },
                        { "address", reader["address"] },
                        { "status", reader["status"] },
                        { "gender", reader["gender"] },
                        { "date_of_birth", reader["date_of_birth"] },
                        { "enrollment_date", reader["enrollment_date"] },
                        { "username", username },
                        { "password_hash", reader["password_hash"] != DBNull.Value ? reader["password_hash"].ToString() : "" }
                    };

                                    Adding editForm = new Adding(studentData);
                                    editForm.HideComboBoxAndLabel8();
                                    editForm.ShowDialog();

                                    LoadStudentData();
                                    InsertLog(loggedInUser, "Update", $"Updated student: {username}");
                                }
                                else
                                {
                                    MessageBox.Show($"No data found for student with ID {selectedId}");
                                }
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error loading student data: " + ex.Message);
                }
            }
        }
        private void button11_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a row to delete/deactivate.");
                return;
            }

            bool isTeacherView = dataGridView1.Columns.Contains("teacher_id");
            bool isStudentView = dataGridView1.Columns.Contains("student_id");
            bool isSubjectView = dataGridView1.Columns.Contains("subject_id");
            bool isCourseView = dataGridView1.Columns.Contains("course_id");

            int selectedId;
            string entityName;
            string sqlQuery = "";
            string targetIdentifier = "Unknown";
            Action reloadData = null;
            bool isSoftDelete = false; // true = mark Inactive, false = hard delete

            if (isCourseView)
            {
                // COURSE → hard delete
                selectedId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["course_id"].Value);
                targetIdentifier = dataGridView1.SelectedRows[0].Cells["Course Code"].Value?.ToString() ?? "Unknown";
                entityName = "course";
                sqlQuery = "DELETE FROM Course WHERE course_id = @Id";
                reloadData = LoadCourses;
                isSoftDelete = false;
            }
            else if (isSubjectView)
            {
                // SUBJECT → soft delete (inactive)
                selectedId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["subject_id"].Value);
                targetIdentifier = dataGridView1.SelectedRows[0].Cells["subject_name"].Value?.ToString() ?? "Unknown";
                entityName = "subject";
                sqlQuery = "UPDATE Subject SET status = 'Inactive' WHERE subject_id = @Id"; // Update to 'Inactive' instead of deleting
                reloadData = LoadSubjectData;
                isSoftDelete = true;
            }
            else if (isTeacherView)
            {
                // TEACHER → soft delete (inactive)
                selectedId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["teacher_id"].Value);
                targetIdentifier = dataGridView1.SelectedRows[0].Cells["first_name"].Value?.ToString() + " " +
                                   dataGridView1.SelectedRows[0].Cells["last_name"].Value?.ToString();
                entityName = "teacher";
                sqlQuery = "UPDATE Teacher SET status = 'Inactive' WHERE teacher_id = @Id";
                reloadData = LoadTeacherData;
                isSoftDelete = true;
            }
            else if (isStudentView)
            {
                // STUDENT → soft delete (inactive)
                selectedId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["student_id"].Value);
                targetIdentifier = dataGridView1.SelectedRows[0].Cells["first_name"].Value?.ToString() + " " +
                                   dataGridView1.SelectedRows[0].Cells["last_name"].Value?.ToString();
                entityName = "student";
                sqlQuery = "UPDATE Student SET status = 'Inactive' WHERE student_id = @Id";
                reloadData = LoadStudentData;
                isSoftDelete = true;
            }
            else
            {
                MessageBox.Show("Unknown data type in the table.");
                return;
            }

            // Confirm action
            string confirmMsg = isSoftDelete
                ? $"Are you sure you want to mark this {entityName} as inactive?"
                : $"Are you sure you want to delete this {entityName}?";

            DialogResult confirm = MessageBox.Show(confirmMsg, "Confirm", MessageBoxButtons.YesNo);
            if (confirm != DialogResult.Yes) return;
            UpdateActiveCount();
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(sqlQuery, conn))
                {
                    conn.Open();
                    cmd.Parameters.AddWithValue("@Id", selectedId);
                    int rowsAffected = cmd.ExecuteNonQuery();
                    if (rowsAffected > 0)
                    {
                        if (isSoftDelete)
                        {
                            MessageBox.Show($"{char.ToUpper(entityName[0])}{entityName.Substring(1)} '{targetIdentifier}' marked as inactive.");
                            InsertLog(loggedInUser, "Update", $"Marked {entityName} as inactive: {targetIdentifier}");
                        }
                        else
                        {
                            MessageBox.Show($"{char.ToUpper(entityName[0])}{entityName.Substring(1)} '{targetIdentifier}' deleted successfully.");
                            InsertLog(loggedInUser, "Delete", $"Deleted {entityName}: {targetIdentifier}");
                        }

                        reloadData?.Invoke();
                        UpdateActiveCount();
                    }
                    else
                    {
                        MessageBox.Show("Operation failed. Record not found.");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Database error: {ex.Message}");
            }
        }
        private void button9_Click(object sender, EventArgs e)
        {
            // Detect what type of data is currently displayed
            bool isSubjectView = dataGridView1.Columns.Contains("subject_id");
            bool isTeacherView = dataGridView1.Columns.Contains("teacher_id");
            bool isStudentView = dataGridView1.Columns.Contains("student_id");
            bool isCourseView = dataGridView1.Columns.Contains("course_id");

            if (isCourseView)
            {
                // --- ADD COURSE ---
                Courses addForm = new Courses();
                addForm.ShowDialog();
                LoadCourses(); // Refresh the course data

                // Log last added course
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string getLastCourseQuery = "SELECT TOP 1 course_name FROM Course ORDER BY course_id DESC";
                    using (SqlCommand cmd = new SqlCommand(getLastCourseQuery, conn))
                    {
                        var result = cmd.ExecuteScalar();
                        string courseName = result?.ToString() ?? "Unknown Course";
                        InsertLog(loggedInUser, "Add", $"Added new course: {courseName}");
                        UpdateActiveCount();
                    }
                }
            }
            else if (isSubjectView)
            {
                // --- ADD SUBJECT ---
                Subjects addForm = new Subjects();
                addForm.ShowDialog();
                LoadSubjectData();

                // Log last added subject
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string getLastSubjectQuery = "SELECT TOP 1 subject_name FROM Subject ORDER BY subject_id DESC";
                    using (SqlCommand cmd = new SqlCommand(getLastSubjectQuery, conn))
                    {
                        var result = cmd.ExecuteScalar();
                        string subjectName = result?.ToString() ?? "Unknown Subject";
                        InsertLog(loggedInUser, "Add", $"Added new subject: {subjectName}");
                        UpdateActiveCount();
                    }
                }
            }
            else if (isTeacherView)
            {
                // --- ADD TEACHER ---
                AddingTeach addForm = new AddingTeach();
                addForm.HideComboBoxAndLabel9();
                addForm.ShowDialog();
                LoadTeacherData();

                // Log last added TEACHER (not subject!)
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string getLastTeacherQuery = @"
            SELECT TOP 1 u.username 
            FROM user_login u 
            INNER JOIN Teacher t ON u.teacher_id = t.teacher_id 
            ORDER BY t.teacher_id DESC";
                    using (SqlCommand cmd = new SqlCommand(getLastTeacherQuery, conn))
                    {
                        var result = cmd.ExecuteScalar();
                        string username = result?.ToString() ?? "Unknown Teacher";
                        InsertLog(loggedInUser, "Add", $"Added new teacher: {username}");
                    }
                }
                UpdateActiveCount();
            }
            else if (isStudentView)
            {
                // --- ADD STUDENT ---
                Adding addForm = new Adding();
                addForm.HideComboBoxAndLabel8();
                addForm.ShowDialog();
                LoadStudentData();

                // Log last added student
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string getLastStudentQuery = @"
                SELECT TOP 1 u.username 
                FROM user_login u 
                INNER JOIN Student s ON u.student_id = s.student_id 
                ORDER BY s.student_id DESC";
                    using (SqlCommand cmd = new SqlCommand(getLastStudentQuery, conn))
                    {
                        var result = cmd.ExecuteScalar();
                        string username = result?.ToString() ?? "Unknown User";
                        InsertLog(loggedInUser, "Add", $"Added new student: {username}");
                    }
                }
                UpdateActiveCount();
            }
            else
            {
                MessageBox.Show("Unknown data type in the current view.");
            }
        }
        private void UpdateActiveCount()
        {
            int activeCount = 0;

            // Check if we're viewing Course data (check for visible column)
            if (dataGridView1.Columns.Contains("Course Code") &&
                dataGridView1.Columns.Contains("course_id"))
            {
                // Count total courses (no status column in Course table)
                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    if (row.IsNewRow) continue;
                    activeCount++;
                }
                label2.Text = $"Total Courses: {activeCount}";
                return; // Exit early to avoid checking status column
            }

            // For tables WITH status column
            if (!dataGridView1.Columns.Contains("status"))
            {
                // No status column, just count all records
                foreach (DataGridViewRow row in dataGridView1.Rows)
                {
                    if (row.IsNewRow) continue;
                    activeCount++;
                }
                label2.Text = $"Total Records: {activeCount}";
                return;
            }

            // Count active records for tables with status column
            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.IsNewRow) continue;

                try
                {
                    var status = row.Cells["status"].Value?.ToString() ?? "";
                    if (string.Equals(status, "Active", StringComparison.OrdinalIgnoreCase))
                    {
                        activeCount++;
                    }
                }
                catch
                {
                    continue;
                }
            }

            // Display the count based on data type
            if (dataGridView1.Columns.Contains("student_id"))
            {
                label2.Text = $"Active Students: {activeCount}";
            }
            else if (dataGridView1.Columns.Contains("teacher_id"))
            {
                label2.Text = $"Active Teachers: {activeCount}";
            }
            else if (dataGridView1.Columns.Contains("subject_id"))
            {
                label2.Text = $"Active Subjects: {activeCount}";
            }
            else if (dataGridView1.Columns.Contains("enrollment_id"))
            {
                label2.Text = $"Active Enrollments: {activeCount}";
            }
            else
            {
                label2.Text = $"Active Records: {activeCount}";
            }
        }


        private static string EscapeForRowFilter(string value)
        {
            if (value == null) return "";
            return value
                .Replace("'", "''")
                .Replace("[", "[[]")
                .Replace("%", "[%]")
                .Replace("*", "[*]");
        }
        private void comboBox2_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Just for selection - no report generation here
            string choice = comboBox2.SelectedItem?.ToString() ?? "";
            if (string.IsNullOrWhiteSpace(choice)) return;

            // You can optionally load data in DataGridView for preview
            if (choice == "Students Report")
            {
                LoadActiveStudents(); 
            }
            else if (choice == "Teachers Report")
            {
                LoadActiveTeachers(); 
            }
            else if (choice == "Subjects Report")
            {
                LoadSubjectData(); 
            }
            else if (choice == "Subject Students Report")
            {
                LoadStudentEnrollmentData();
            }
            else if (choice == "Student Teachers Report") 
            {
                LoadTeacherEnrollmentData();
            }

        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (comboBox2.SelectedItem == null)
            {
                MessageBox.Show("Please select a report type from the dropdown first.");
                return;
            }
            string selectedReport = comboBox2.SelectedItem.ToString();
            try
            {
                if (selectedReport == "Students Report")
                {
                    Filter filterForm = new Filter();
                    if (filterForm.ShowDialog() == DialogResult.OK)
                    {
                        string selectedGender = filterForm.SelectedGender;
                        GenerateStudentReportWithGender(selectedGender);
                    }
                }
                else if (selectedReport == "Teachers Report")
                {
                    GenerateTeacherReport();
                }
                else if (selectedReport == "Subjects Report")
                {
                    GenerateSubjectReport();
                }
                else if (selectedReport == "Subject Students Report")
                {
                    if (isGeneratingReport) return;

                    DataTable subjectsData = GetSubjectsData();
                    Filter filterForm = new Filter(subjectsData, "subject");
                    if (filterForm.ShowDialog() == DialogResult.OK)
                    {
                        int selectedSubjectId = filterForm.SelectedSubjectId;
                        string selectedSubjectName = filterForm.SelectedSubjectName;
                        GenerateStudentEnrollmentReport(selectedSubjectId, selectedSubjectName);
                    }
                }

                else if (selectedReport == "Student Teachers Report")
                {
                    if (isGeneratingReport) return;

                    DataTable teachersData = GetTeachersData();  // ✅ This is perfect
                    Filter filterForm = new Filter(teachersData, "teacher");
                    if (filterForm.ShowDialog() == DialogResult.OK)
                    {
                        int selectedTeacherId = filterForm.SelectedTeacherId;
                        string selectedTeacherName = filterForm.SelectedTeacherName;
                        GenerateTeacherEnrollmentData(selectedTeacherId, selectedTeacherName);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error generating report: " + ex.Message);
            }
        }
        private DataTable GetTeachersData()
        {
            DataTable teachersData = new DataTable();

            string teacherQuery = @"
        SELECT 
            t.teacher_id,
            t.first_name + ' ' + t.last_name as teacher_name
        FROM Teacher t
        WHERE t.status = 'Active'
        ORDER BY t.teacher_id DESC";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlDataAdapter adapter = new SqlDataAdapter(teacherQuery, conn))
                {
                    adapter.Fill(teachersData);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error retrieving teacher data: " + ex.Message);
            }

            return teachersData;
        }
        // Add this helper method to your main form
        private DataTable GetSubjectsData()
        {
            DataTable subjectsData = new DataTable();

            string subjectQuery = @"
        SELECT 
            s.subject_id,
            s.subject_name
        FROM Subject s
        WHERE s.status = 'Active'
        ORDER BY s.subject_id DESC";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlDataAdapter adapter = new SqlDataAdapter(subjectQuery, conn))
                {
                    adapter.Fill(subjectsData);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error retrieving subject data: " + ex.Message);
            }

            return subjectsData;
        }


        private void GenerateStudentEnrollmentReport(int selectedSubjectId, string selectedSubjectName)
        {
            try
            {
                // Create DataTable with EXACT column names as your Crystal Report expects
                DataTable enrollmentData = new DataTable("StudentSubject");
                enrollmentData.Columns.Add("enrollment_id", typeof(int));
                enrollmentData.Columns.Add("student_name", typeof(string));
                enrollmentData.Columns.Add("student_id", typeof(string));
                enrollmentData.Columns.Add("enrolled_date", typeof(DateTime));

                // Modified query to get all students enrolled in the selected subject
                string query = @"
            SELECT 
                ss.enrollment_id,
                s.first_name + ' ' + s.last_name as student_name,
                ss.enrolled_date
            FROM StudentSubject ss
            JOIN Student s ON ss.student_id = s.student_id
            JOIN Subject sub ON ss.subject_id = sub.subject_id  
            WHERE ss.subject_id = @subjectId AND ss.status = 'Active' AND s.status = 'Active'
            ORDER BY s.first_name, s.last_name";

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@subjectId", selectedSubjectId);
                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable tempData = new DataTable();
                        adapter.Fill(tempData);

                        if (tempData.Rows.Count == 0)
                        {
                            MessageBox.Show($"No students found enrolled in subject: {selectedSubjectName}");
                            return;
                        }

                        foreach (DataRow row in tempData.Rows)
                        {
                            DataRow newRow = enrollmentData.NewRow();
                            newRow["enrollment_id"] = Convert.ToInt32(row["enrollment_id"]);
                            newRow["student_name"] = row["student_name"]?.ToString() ?? "";
                            newRow["student_id"] = row["student_name"]?.ToString() ?? "";
                            newRow["enrolled_date"] = Convert.ToDateTime(row["enrolled_date"]);
                            enrollmentData.Rows.Add(newRow);
                        }
                    }
                }

                // Crystal Report generation
                ReportDocument crystalReport = new ReportDocument();
                string reportPath = Path.Combine(Application.StartupPath, "CrystalReport4.rpt");

                if (!File.Exists(reportPath))
                {
                    MessageBox.Show($"Crystal Report file not found: {reportPath}");
                    return;
                }

                crystalReport.Load(reportPath);
                crystalReport.SetDataSource(enrollmentData);

                try
                {
                    crystalReport.SetParameterValue("StudentName", selectedSubjectName);
                }
                catch (Exception)
                {
                    // Parameter doesn't exist, that's OK
                }

                Form reportForm = new Form();
                CrystalReportViewer reportViewer = new CrystalReportViewer();
                reportViewer.ReportSource = crystalReport;
                reportViewer.Dock = DockStyle.Fill;

                reportForm.Text = $"Students Report for Subject: {selectedSubjectName}";
                reportForm.WindowState = FormWindowState.Maximized;
                reportForm.Controls.Add(reportViewer);
                reportForm.StartPosition = FormStartPosition.CenterScreen;

                reportForm.ShowDialog();
                crystalReport.Close();
                crystalReport.Dispose();

                InsertLog(loggedInUser, "Generate Report", $"Generated students report for subject: {selectedSubjectName}");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error generating student enrollment report: " + ex.Message);
            }
        }

        private void GenerateTeacherEnrollmentData(int selectedTeacherId, string selectedTeacherName)
        {
            try
            {
                // Create DataTable with EXACT column names matching your Crystal Report
                DataTable enrollmentData = new DataTable("StudentSubject");
                enrollmentData.Columns.Add("enrollment_id", typeof(int));
                enrollmentData.Columns.Add("student_name", typeof(string));
                enrollmentData.Columns.Add("student_id", typeof(string));
                enrollmentData.Columns.Add("enrolled_date", typeof(DateTime));

                // Query to get all students taught by the selected teacher
                string query = @"
            SELECT 
                ss.enrollment_id,
                s.first_name + ' ' + s.last_name as student_name,
                ss.enrolled_date
            FROM StudentSubject ss
            JOIN Student s ON ss.student_id = s.student_id  
            WHERE ss.teacher_id = @teacherId AND ss.status = 'Active' AND s.status = 'Active'
            ORDER BY s.first_name, s.last_name";

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@teacherId", selectedTeacherId);
                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable tempData = new DataTable();
                        adapter.Fill(tempData);

                        if (tempData.Rows.Count == 0)
                        {
                            MessageBox.Show($"No students found for teacher: {selectedTeacherName}");
                            return;
                        }

                        foreach (DataRow row in tempData.Rows)
                        {
                            DataRow newRow = enrollmentData.NewRow();
                            newRow["enrollment_id"] = Convert.ToInt32(row["enrollment_id"]);
                            newRow["student_name"] = row["student_name"]?.ToString() ?? "";
                            newRow["student_id"] = row["student_name"]?.ToString() ?? "";
                            newRow["enrolled_date"] = Convert.ToDateTime(row["enrolled_date"]);
                            enrollmentData.Rows.Add(newRow);
                        }
                    }
                }

                // Crystal Report generation
                ReportDocument crystalReport = new ReportDocument();
                string reportPath = Path.Combine(Application.StartupPath, "CrystalReport5.rpt");

                if (!File.Exists(reportPath))
                {
                    MessageBox.Show($"Crystal Report file not found: {reportPath}");
                    return;
                }

                crystalReport.Load(reportPath);
                crystalReport.SetDataSource(enrollmentData);

                try
                {
                    crystalReport.SetParameterValue("TeacherName", selectedTeacherName);
                }
                catch (Exception)
                {
                    // Parameter doesn't exist, that's OK
                }

                Form reportForm = new Form();
                CrystalReportViewer reportViewer = new CrystalReportViewer();
                reportViewer.ReportSource = crystalReport;
                reportViewer.Dock = DockStyle.Fill;

                reportForm.Text = $"Students Report for Teacher: {selectedTeacherName}";
                reportForm.WindowState = FormWindowState.Maximized;
                reportForm.Controls.Add(reportViewer);
                reportForm.StartPosition = FormStartPosition.CenterScreen;

                reportForm.ShowDialog();

                crystalReport.Close();
                crystalReport.Dispose();

                InsertLog(loggedInUser, "Generate Report", $"Generated students report for teacher: {selectedTeacherName}");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error generating teacher enrollment report: " + ex.Message);
            }
        }



        private void LoadTeacherEnrollmentData()
    {
        string query = @"
        SELECT 
            t.first_name + ' ' + t.last_name as teacher_name,           
            s.first_name + ' ' + s.last_name as student_name,
            ss.enrolled_date as assigned_date
        FROM StudentSubject ss
        JOIN Student s ON ss.student_id = s.student_id
        JOIN Teacher t ON ss.teacher_id = t.teacher_id
        WHERE ss.status = 'Active'
        ORDER BY t.first_name, t.last_name, s.first_name, s.last_name";

            try
    {
        using (SqlConnection conn = new SqlConnection(connectionString))
        {
            conn.Open();
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);
                    dataGridView1.DataSource = dt;
                    
                    // Hide ID columns
                    if (dataGridView1.Columns.Contains("enrollment_id"))
                        dataGridView1.Columns["enrollment_id"].Visible = false;
                    
                    // Hide status column
                    if (dataGridView1.Columns.Contains("status"))
                        dataGridView1.Columns["status"].Visible = false;
                }
            }
        }
    }
    catch (Exception ex)
    {
        MessageBox.Show("Error loading enrollment data: " + ex.Message);
    }
}

        private void LoadStudentEnrollmentData()
        {
            string query = @"
            SELECT 
                ss.enrollment_id,
                s.first_name + ' ' + s.last_name as student_name,
                sub.subject_name,
                ss.enrolled_date
            FROM StudentSubject ss
            JOIN Student s ON ss.student_id = s.student_id
            JOIN Subject sub ON ss.subject_id = sub.subject_id
            JOIN Teacher t ON ss.teacher_id = t.teacher_id
            WHERE ss.status = 'Active'
            ORDER BY ss.enrolled_date DESC";


            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            adapter.Fill(dt);
                            dataGridView1.DataSource = dt;

                            // Hide ID columns
                            if (dataGridView1.Columns.Contains("enrollment_id"))
                                dataGridView1.Columns["enrollment_id"].Visible = false;

                            // Hide status column
                            if (dataGridView1.Columns.Contains("status"))
                                dataGridView1.Columns["status"].Visible = false;

                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading enrollment data: " + ex.Message);
            }
        }


        private DataTable GetDataForReport()
        {
            DataTable reportData = new DataTable();

            foreach (DataGridViewColumn column in dataGridView1.Columns)
            {
                if (column.Visible && column.Name != "EyeIcon")
                {
                    reportData.Columns.Add(column.HeaderText, typeof(string));
                }
            }

            foreach (DataGridViewRow row in dataGridView1.Rows)
            {
                if (row.IsNewRow) continue;

                DataRow newRow = reportData.NewRow();
                int columnIndex = 0;

                foreach (DataGridViewColumn column in dataGridView1.Columns)
                {
                    if (column.Visible && column.Name != "EyeIcon")
                    {
                        newRow[columnIndex] = row.Cells[column.Index].Value?.ToString() ?? "";
                        columnIndex++;
                    }
                }

                reportData.Rows.Add(newRow);
            }

            return reportData;
        }

        private void GenerateStudentReport()
        {
            try
            {
                // Create DataTable with EXACT field names matching CrystalReport1.rpt
                DataTable studentData = new DataTable();
                studentData.Columns.Add("first_name", typeof(string));
                studentData.Columns.Add("last_name", typeof(string));
                studentData.Columns.Add("date_of_birth", typeof(string));
                studentData.Columns.Add("email", typeof(string));
                studentData.Columns.Add("gender", typeof(string));
                studentData.Columns.Add("enrollment_date", typeof(string));

                string query = "SELECT first_name, last_name, date_of_birth, email, gender, enrollment_date FROM Student WHERE status = 'Active' ORDER BY student_id DESC";

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                {
                    DataTable tempData = new DataTable();
                    adapter.Fill(tempData);

                    foreach (DataRow row in tempData.Rows)
                    {
                        DataRow newRow = studentData.NewRow();
                        newRow["first_name"] = row["first_name"]?.ToString() ?? "";
                        newRow["last_name"] = row["last_name"]?.ToString() ?? "";
                        newRow["date_of_birth"] = row["date_of_birth"] != DBNull.Value ? Convert.ToDateTime(row["date_of_birth"]).ToString("MM/dd/yyyy") : "";
                        newRow["email"] = row["email"]?.ToString() ?? "";
                        newRow["gender"] = row["gender"]?.ToString() ?? "";
                        newRow["enrollment_date"] = row["enrollment_date"] != DBNull.Value ? Convert.ToDateTime(row["enrollment_date"]).ToString("MM/dd/yyyy") : "";
                        studentData.Rows.Add(newRow);
                    }
                }

                // Use CrystalReport1.rpt for students
                ReportDocument crystalReport = new ReportDocument();
                string reportPath = Path.Combine(Application.StartupPath, "CrystalReport1.rpt");

                crystalReport.Load(reportPath);
                crystalReport.SetDataSource(studentData);

                Form reportForm = new Form();
                CrystalReportViewer reportViewer = new CrystalReportViewer();

                reportViewer.ReportSource = crystalReport;
                reportViewer.Dock = DockStyle.Fill;

                reportForm.Text = "Active Students Report";
                reportForm.WindowState = FormWindowState.Maximized;
                reportForm.Controls.Add(reportViewer);

                reportForm.ShowDialog();

                crystalReport.Close();
                crystalReport.Dispose();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error generating student report: " + ex.Message);
            }
        }

        private void GenerateTeacherReport()
        {
            try
            {
                // Create DataTable with EXACT field names matching CrystalReport2.rpt
                DataTable teacherData = new DataTable();
                teacherData.Columns.Add("teacher_id", typeof(int));
                teacherData.Columns.Add("first_name", typeof(string));
                teacherData.Columns.Add("last_name", typeof(string));
                teacherData.Columns.Add("email", typeof(string));
                teacherData.Columns.Add("phone", typeof(string));
                teacherData.Columns.Add("hire_date", typeof(string));
                teacherData.Columns.Add("department", typeof(string));
                teacherData.Columns.Add("specialization", typeof(string));
                teacherData.Columns.Add("status", typeof(string));
                teacherData.Columns.Add("role_id", typeof(int));

                // SQL query to get all active teacher data
                string query = "SELECT teacher_id, first_name, last_name, email, phone, hire_date, department, specialization, status, role_id FROM Teacher WHERE status = 'Active' ORDER BY teacher_id DESC";

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                {
                    DataTable tempData = new DataTable();
                    adapter.Fill(tempData);

                    if (tempData.Rows.Count == 0)
                    {
                        MessageBox.Show("No active teachers found to generate report.", "No Data",
                                      MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }

                    foreach (DataRow row in tempData.Rows)
                    {
                        DataRow newRow = teacherData.NewRow();
                        newRow["teacher_id"] = row["teacher_id"] != DBNull.Value ? Convert.ToInt32(row["teacher_id"]) : 0;
                        newRow["first_name"] = row["first_name"]?.ToString() ?? "";
                        newRow["last_name"] = row["last_name"]?.ToString() ?? "";
                        newRow["email"] = row["email"]?.ToString() ?? "";
                        newRow["phone"] = row["phone"]?.ToString() ?? "";
                        newRow["hire_date"] = row["hire_date"] != DBNull.Value ? Convert.ToDateTime(row["hire_date"]).ToString("MM/dd/yyyy") : "";
                        newRow["department"] = row["department"]?.ToString() ?? "";
                        newRow["specialization"] = row["specialization"]?.ToString() ?? "";
                        newRow["status"] = row["status"]?.ToString() ?? "";
                        newRow["role_id"] = row["role_id"] != DBNull.Value ? Convert.ToInt32(row["role_id"]) : 0;

                        teacherData.Rows.Add(newRow);
                    }
                }

                // Use CrystalReport2.rpt for teachers
                ReportDocument crystalReport = new ReportDocument();
                string reportPath = Path.Combine(Application.StartupPath, "CrystalReport2.rpt");

                if (!File.Exists(reportPath))
                {
                    MessageBox.Show($"Crystal Report file not found: {reportPath}");
                    return;
                }

                crystalReport.Load(reportPath);
                crystalReport.SetDataSource(teacherData);

                Form reportForm = new Form();
                CrystalReportViewer reportViewer = new CrystalReportViewer();

                reportViewer.ReportSource = crystalReport;
                reportViewer.Dock = DockStyle.Fill;
                reportViewer.ShowRefreshButton = true;
                reportViewer.ShowPrintButton = true;
                reportViewer.ShowExportButton = true;

                // Dynamic report title
                string reportTitle = "Active Teachers Report";
                reportForm.Text = $"{reportTitle} - {DateTime.Now:MM/dd/yyyy}";
                reportForm.WindowState = FormWindowState.Maximized;
                reportForm.Controls.Add(reportViewer);
                reportForm.StartPosition = FormStartPosition.CenterScreen;

                reportForm.FormClosed += (sender, e) => {
                    crystalReport.Close();
                    crystalReport.Dispose();
                };

                reportForm.ShowDialog();

                InsertLog(loggedInUser, "Generate Report", $"Generated {reportTitle} with {teacherData.Rows.Count} records");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error generating teacher report: " + ex.Message);
            }
        }

        private void GenerateStudentReportWithGender(string genderFilter)
        {
            try
            {
                // Create DataTable with EXACT field names matching CrystalReport1.rpt
                DataTable studentData = new DataTable();
                studentData.Columns.Add("first_name", typeof(string));
                studentData.Columns.Add("last_name", typeof(string));
                studentData.Columns.Add("date_of_birth", typeof(string));
                studentData.Columns.Add("email", typeof(string));
                studentData.Columns.Add("gender", typeof(string));
                studentData.Columns.Add("enrollment_date", typeof(string));

                // Build query with gender filter
                string whereClause = "WHERE status = 'Active'";
                if (genderFilter != "All")
                {
                    whereClause += " AND gender = @gender";
                }

                string query = $"SELECT first_name, last_name, date_of_birth, email, gender, enrollment_date FROM Student {whereClause} ORDER BY student_id DESC";

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    if (genderFilter != "All")
                    {
                        cmd.Parameters.AddWithValue("@gender", genderFilter);
                    }

                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        DataTable tempData = new DataTable();
                        adapter.Fill(tempData);

                        if (tempData.Rows.Count == 0)
                        {
                            string filterText = genderFilter == "All" ? "students" : $"{genderFilter.ToLower()} students";
                            MessageBox.Show($"No active {filterText} found to generate report.", "No Data",
                                          MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }

                        foreach (DataRow row in tempData.Rows)
                        {
                            DataRow newRow = studentData.NewRow();
                            newRow["first_name"] = row["first_name"]?.ToString() ?? "";
                            newRow["last_name"] = row["last_name"]?.ToString() ?? "";
                            newRow["date_of_birth"] = row["date_of_birth"] != DBNull.Value ? Convert.ToDateTime(row["date_of_birth"]).ToString("MM/dd/yyyy") : "";
                            newRow["email"] = row["email"]?.ToString() ?? "";
                            newRow["gender"] = row["gender"]?.ToString() ?? "";
                            newRow["enrollment_date"] = row["enrollment_date"] != DBNull.Value ? Convert.ToDateTime(row["enrollment_date"]).ToString("MM/dd/yyyy") : "";
                            studentData.Rows.Add(newRow);
                        }
                    }
                }

                // Use CrystalReport1.rpt for students
                ReportDocument crystalReport = new ReportDocument();
                string reportPath = Path.Combine(Application.StartupPath, "CrystalReport1.rpt");

                if (!File.Exists(reportPath))
                {
                    MessageBox.Show($"Crystal Report file not found: {reportPath}");
                    return;
                }

                crystalReport.Load(reportPath);
                crystalReport.SetDataSource(studentData);

                Form reportForm = new Form();
                CrystalReportViewer reportViewer = new CrystalReportViewer();

                reportViewer.ReportSource = crystalReport;
                reportViewer.Dock = DockStyle.Fill;
                reportViewer.ShowRefreshButton = true;
                reportViewer.ShowPrintButton = true;
                reportViewer.ShowExportButton = true;

                // Dynamic report title based on gender filter
                string reportTitle = genderFilter == "All" ?
                    "Active Students Report" :
                    $"Active {genderFilter} Students Report";

                reportForm.Text = $"{reportTitle} - {DateTime.Now:MM/dd/yyyy}";
                reportForm.WindowState = FormWindowState.Maximized;
                reportForm.Controls.Add(reportViewer);
                reportForm.StartPosition = FormStartPosition.CenterScreen;

                reportForm.FormClosed += (sender, e) => {
                    crystalReport.Close();
                    crystalReport.Dispose();
                };

                reportForm.ShowDialog();

                InsertLog(loggedInUser, "Generate Report", $"Generated {reportTitle} with {studentData.Rows.Count} records");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error generating student report: " + ex.Message);
            }
        }


        private void GenerateSubjectReport()
        {
            try
            {
                // Create DataTable with EXACT field names matching CrystalReport3.rpt
                DataTable subjectData = new DataTable();
                subjectData.Columns.Add("subject_id", typeof(string));
                subjectData.Columns.Add("subject_name", typeof(string));
                subjectData.Columns.Add("description", typeof(string));
                subjectData.Columns.Add("status", typeof(string));

                string query = "SELECT subject_id, subject_name, description, status FROM Subject WHERE status = 'Active' ORDER BY subject_id DESC";

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                {
                    DataTable tempData = new DataTable();
                    adapter.Fill(tempData);

                    // Copy data to properly named DataTable
                    foreach (DataRow row in tempData.Rows)
                    {
                        DataRow newRow = subjectData.NewRow();
                        newRow["subject_id"] = row["subject_id"]?.ToString() ?? "";
                        newRow["subject_name"] = row["subject_name"]?.ToString() ?? "";
                        newRow["description"] = row["description"]?.ToString() ?? "";
                        newRow["status"] = row["status"]?.ToString() ?? "";
                        subjectData.Rows.Add(newRow);
                    }
                }

                // Use CrystalReport3.rpt for subjects
                ReportDocument crystalReport = new ReportDocument();
                string reportPath = Path.Combine(Application.StartupPath, "CrystalReport3.rpt");

                if (!File.Exists(reportPath))
                {
                    MessageBox.Show($"Crystal Report file not found: {reportPath}");
                    return;
                }

                crystalReport.Load(reportPath);
                crystalReport.SetDataSource(subjectData);

                Form reportForm = new Form();
                CrystalReportViewer reportViewer = new CrystalReportViewer();

                reportViewer.ReportSource = crystalReport;
                reportViewer.Dock = DockStyle.Fill;
                reportViewer.ShowRefreshButton = true;
                reportViewer.ShowPrintButton = true;
                reportViewer.ShowExportButton = true;

                reportForm.Text = "Active Subjects Report";
                reportForm.WindowState = FormWindowState.Maximized;
                reportForm.Controls.Add(reportViewer);
                reportForm.StartPosition = FormStartPosition.CenterScreen;

                reportForm.ShowDialog();

                crystalReport.Close();
                crystalReport.Dispose();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error generating subject report: " + ex.Message);
            }
        }
     


        private void GenerateCurrentViewReport()
        {
            // Use the existing button2_Click logic
            button2_Click(null, null);
        }

        private DataTable ExecuteQuery(string query)
        {
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(connectionString))
            using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
            {
                adapter.Fill(dt);
            }
            return dt;
        }

        private void chart1_Click(object sender, EventArgs e)
        {
        }

        private void label2_Click_1(object sender, EventArgs e)
        {
        }
        private (int Active, int Inactive, int Total) GetPeopleStatusCounts()
        {
            string sql = @"
        WITH AllPeople AS (
            SELECT status FROM Student
            UNION ALL
            SELECT status FROM Teacher
        )
        SELECT
            SUM(CASE WHEN status = 'Active' THEN 1 ELSE 0 END) AS ActiveCount,
            SUM(CASE WHEN status = 'Inactive' THEN 1 ELSE 0 END) AS InactiveCount,
            COUNT(*) AS TotalCount
        FROM AllPeople;";

            using (var con = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                con.Open();
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        int active = r.IsDBNull(0) ? 0 : r.GetInt32(0);
                        int inactive = r.IsDBNull(1) ? 0 : r.GetInt32(1);
                        int total = r.IsDBNull(2) ? 0 : r.GetInt32(2);
                        return (active, inactive, total);
                    }
                }
            }
            return (0, 0, 0);
        }
        private (int Active, int Inactive, int Total) GetStudentStatusCounts()
        {
            string sql = @"
        SELECT
            SUM(CASE WHEN status = 'Active' THEN 1 ELSE 0 END) AS ActiveCount,
            SUM(CASE WHEN status = 'Inactive' THEN 1 ELSE 0 END) AS InactiveCount,
            COUNT(*) AS TotalCount
        FROM Student;";

            using (var con = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                con.Open();
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        int active = r.IsDBNull(0) ? 0 : r.GetInt32(0);
                        int inactive = r.IsDBNull(1) ? 0 : r.GetInt32(1);
                        int total = r.IsDBNull(2) ? 0 : r.GetInt32(2);
                        return (active, inactive, total);
                    }
                }
            }
            return (0, 0, 0);
        }

        private (int Active, int Inactive, int Total) GetTeacherStatusCounts()
        {
            string sql = @"
        SELECT
            SUM(CASE WHEN status = 'Active' THEN 1 ELSE 0 END) AS ActiveCount,
            SUM(CASE WHEN status = 'Inactive' THEN 1 ELSE 0 END) AS InactiveCount,
            COUNT(*) AS TotalCount
        FROM Teacher;";

            using (var con = new SqlConnection(connectionString))
            using (var cmd = new SqlCommand(sql, con))
            {
                con.Open();
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        int active = r.IsDBNull(0) ? 0 : r.GetInt32(0);
                        int inactive = r.IsDBNull(1) ? 0 : r.GetInt32(1);
                        int total = r.IsDBNull(2) ? 0 : r.GetInt32(2);
                        return (active, inactive, total);
                    }
                }
            }
            return (0, 0, 0);
        }
        private void HideIdColumns(DataGridView dgv)
        {
            foreach (var colName in new[] { "student_id", "teacher_id", "subject_id", "enrollment_id" })
            {
                if (dgv.Columns.Contains(colName))
                    dgv.Columns[colName].Visible = false;
            }
        }
        private void panel1_Paint(object sender, PaintEventArgs e)
        {
        }
        private void textBox3_TextChanged(object sender, EventArgs e)
        {
            string searchText = (textBox3.Text ?? string.Empty).Trim();

            // Get the current data source
            var dt = dataGridView1.DataSource as DataTable;
            if (dt == null) return;

            // Check what type of data we're currently viewing
            bool isLogView = dt.Columns.Contains("LogID");

            // Handle logs separately since they have different search logic
            if (isLogView)
            {
                LoadLogs("", searchText);
                return;
            }

            // For other views, apply filtering
            if (string.IsNullOrEmpty(searchText))
            {
                // Show only active records when no search text
                if (dt.Columns.Contains("status"))
                {
                    dt.DefaultView.RowFilter = "status = 'Active'";
                }
                else
                {
                    dt.DefaultView.RowFilter = "";
                }
                return;
            }

            // Escape special characters for RowFilter
            string escapedText = EscapeForRowFilter(searchText);

            // Build search conditions based on available columns
            var searchConditions = new List<string>();

            if (dt.Columns.Contains("first_name"))
                searchConditions.Add($"first_name LIKE '%{escapedText}%'");
            if (dt.Columns.Contains("last_name"))
                searchConditions.Add($"last_name LIKE '%{escapedText}%'");
            if (dt.Columns.Contains("email"))
                searchConditions.Add($"email LIKE '%{escapedText}%'");
            if (dt.Columns.Contains("department"))
                searchConditions.Add($"department LIKE '%{escapedText}%'");
            if (dt.Columns.Contains("subject_name"))
                searchConditions.Add($"subject_name LIKE '%{escapedText}%'");
            if (dt.Columns.Contains("description"))
                searchConditions.Add($"description LIKE '%{escapedText}%'");
            if (dt.Columns.Contains("Course Code"))
                searchConditions.Add($"[Course Code] LIKE '%{escapedText}%'");
            if (dt.Columns.Contains("Course Name"))
                searchConditions.Add($"[Course Name] LIKE '%{escapedText}%'");
            // Combine search conditions
            string searchFilter = searchConditions.Count > 0
                ? $"({string.Join(" OR ", searchConditions)})"
                : "";

            // Combine with status filter for active records
            string statusFilter = dt.Columns.Contains("status") ? "status = 'Active'" : "";

            // Build final filter
            string finalFilter;
            if (!string.IsNullOrEmpty(statusFilter) && !string.IsNullOrEmpty(searchFilter))
            {
                finalFilter = $"{statusFilter} AND {searchFilter}";
            }
            else if (!string.IsNullOrEmpty(statusFilter))
            {
                finalFilter = statusFilter;
            }
            else
            {
                finalFilter = searchFilter;
            }

            try
            {
                dt.DefaultView.RowFilter = finalFilter;
            }
            catch (Exception ex)
            {
                // If filtering fails, clear the filter and show error
                dt.DefaultView.RowFilter = "";
                MessageBox.Show($"Search filter error: {ex.Message}");
            }
        }
        private void ShowStudentDetails()
        {
            int studentId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["student_id"].Value);
            string studentName = dataGridView1.SelectedRows[0].Cells["first_name"].Value + " " +
                                dataGridView1.SelectedRows[0].Cells["last_name"].Value;
            string query = @"
            SELECT 
                sub.subject_name AS 'Subject',
                t.first_name + ' ' + t.last_name AS 'Teacher',
                t.department AS 'Department',
                ss.enrolled_date AS 'Enrolled Date'
            FROM StudentSubject ss
            JOIN Subject sub ON ss.subject_id = sub.subject_id
            JOIN Teacher t ON ss.teacher_id = t.teacher_id
            WHERE ss.student_id = @id AND ss.status = 'Active'
            ORDER BY ss.enrolled_date DESC";
            ExecuteDetailsQuery(query, studentId, studentName, "Student");
        }
        private void ShowTeacherDetails()
        {
            try
            {
                int teacherId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["teacher_id"].Value);
                string teacherName = dataGridView1.SelectedRows[0].Cells["first_name"].Value + " " +
                                    dataGridView1.SelectedRows[0].Cells["last_name"].Value;

                // Get teaching assignments for DataGridView
                string query = @"
              SELECT 
                    sub.subject_name as Subject,
                    COUNT(DISTINCT ss.student_id) as [Total Students],
                    sch.start_time AS [Start Time],
                    sch.end_time AS [End Time],
                    sub.description as [Subject Description]
                FROM TeacherSubject ts
                JOIN Subject sub ON ts.subject_id = sub.subject_id
                LEFT JOIN StudentSubject ss ON ts.subject_id = ss.subject_id AND ts.teacher_id = ss.teacher_id AND ss.status = 'Active'
                LEFT JOIN SubjectSchedule sch ON sub.subject_id = sch.subject_id
                WHERE ts.teacher_id = @id AND ts.status = 'Active'
                GROUP BY sub.subject_id, sub.subject_name, sub.description, sch.start_time, sch.end_time
                ORDER BY sub.subject_id DESC";


                // Get teacher's personal info for labels (email and phone not shown in main grid)
                string personalInfoQuery = @"
            SELECT 
                CAST(t.email as NVARCHAR(MAX)) as email, 
                CAST(t.phone as NVARCHAR(MAX)) as phone,
                t.department,
                t.specialization,
                u.username,
                CONVERT(VARCHAR, t.hire_date, 101) as hire_date
            FROM Teacher t
            LEFT JOIN user_login u ON t.teacher_id = u.teacher_id
            WHERE t.teacher_id = @id";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Get teaching assignments for DataGridView
                    DataTable details = new DataTable();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", teacherId);
                        using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                        {
                            adapter.Fill(details);
                        }
                    }

                    // Get personal info for labels
                    string email = "", phone = "", department = "", specialization = "", username = "", hireDate = "";

                    using (SqlCommand cmd = new SqlCommand(personalInfoQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", teacherId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                email = reader["email"]?.ToString() ?? "Not provided";
                                phone = reader["phone"]?.ToString() ?? "Not provided";
                                department = reader["department"]?.ToString() ?? "Not specified";
                                specialization = reader["specialization"]?.ToString() ?? "Not specified";
                                username = reader["username"]?.ToString() ?? "No account";
                                hireDate = reader["hire_date"]?.ToString() ?? "Not provided";
                            }
                        }
                    }

                    // Open Details form and pass both data and personal info
                    Details detailsForm = new Details($"{teacherName} - Complete Details", details, "Teacher");
                    detailsForm.SetTeacherInfo(email, phone, department, specialization, username, hireDate);
                    detailsForm.ShowDialog();

                    InsertLog(loggedInUser, "View", $"Viewed details for teacher: {teacherName}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading teacher details: " + ex.Message);
            }
        }




        private void ExecuteDetailsQuery(string query, int id, string name, string type)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    conn.Open();
                    DataTable details = new DataTable();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        adapter.Fill(details);
                    }

                    if (details.Rows.Count == 0)
                    {
                        MessageBox.Show($"{name} has no assigned subjects yet.");
                        return;
                    }

                    // Use your Details form - modify the constructor to handle both types
                    Details detailsForm = new Details(name, details, type);
                    detailsForm.ShowDialog();
                    InsertLog(loggedInUser, "View", $"Viewed details for {type.ToLower()}: {name}");
                }
            }
            catch (SqlException sqlEx)
            {
                MessageBox.Show($"Database error while loading {type.ToLower()} details: {sqlEx.Message}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading {type.ToLower()} details: {ex.Message}");
            }
        }

        private void AddEyeIconColumn()
        {
            // Only add for students and teachers
            if (dataGridView1.Columns.Contains("student_id") ||
                dataGridView1.Columns.Contains("teacher_id") ||
                dataGridView1.Columns.Contains("subject_id")
                ) 
            {
                // Remove if already exists
                if (dataGridView1.Columns.Contains("EyeIcon"))
                    dataGridView1.Columns.Remove("EyeIcon");

                DataGridViewButtonColumn eyeColumn = new DataGridViewButtonColumn();
                eyeColumn.Name = "EyeIcon";
                eyeColumn.HeaderText = "Details";
                eyeColumn.Text = "👁";
                eyeColumn.UseColumnTextForButtonValue = true;
                eyeColumn.Width = 70;
                eyeColumn.DefaultCellStyle.BackColor = Color.LightBlue;
                eyeColumn.DefaultCellStyle.ForeColor = Color.DarkBlue;

                dataGridView1.Columns.Insert(0, eyeColumn);
            }
        }

        private void button8_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a row first.");
                return;
            }

            // COURSE VIEW - assign students to course
            if (dataGridView1.Columns.Contains("course_id"))
            {
                int courseId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["course_id"].Value);
                string courseName = dataGridView1.SelectedRows[0].Cells["Course Name"].Value?.ToString() ?? "Unknown Course";

                string query = @"
                SELECT s.student_id, s.first_name + ' ' + s.last_name AS subject_name
                FROM dbo.Student s
                WHERE s.student_id NOT IN (
                    SELECT sc.student_id 
                    FROM dbo.StudentCourse sc 
                    WHERE sc.course_id = @courseId
                )
                ORDER BY s.first_name";

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@courseId", courseId);
                    conn.Open();
                    DataTable students = new DataTable();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        adapter.Fill(students);
                    }
                    if (students.Rows.Count == 0)
                    {
                        MessageBox.Show("No available students to assign to this course.");
                        return;
                    }

                    Filter selectForm = new Filter(students, "subject");
                    if (selectForm.ShowDialog() == DialogResult.OK)
                    {
                        int selectedStudentId = selectForm.SelectedSubjectId;

                        string insertQuery = "INSERT INTO dbo.StudentCourse (student_id, course_id) VALUES (@studentId, @courseId)";


                        using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                        {
                            insertCmd.Parameters.AddWithValue("@studentId", selectedStudentId);
                            insertCmd.Parameters.AddWithValue("@courseId", courseId);
                            insertCmd.ExecuteNonQuery();
                        }
                        MessageBox.Show("Student assigned to course successfully!");
                        InsertLog(loggedInUser, "Assign", $"Assigned student to course: {courseName}");
                    }
                }
                return;
            }
            // TEACHER VIEW - assign subject to teacher
            if (dataGridView1.Columns.Contains("teacher_id"))
            {
                int teacherId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["teacher_id"].Value);
                string teacherName = dataGridView1.SelectedRows[0].Cells["first_name"].Value + " " +
                                     dataGridView1.SelectedRows[0].Cells["last_name"].Value;

                string query = @"
                SELECT s.subject_id, s.subject_name 
                FROM Subject s 
                WHERE s.status = 'Active' 
                AND s.subject_id NOT IN (
                    SELECT ts.subject_id 
                    FROM TeacherSubject ts 
                    WHERE ts.teacher_id = @teacherId AND ts.status = 'Active'
                )";

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@teacherId", teacherId);
                    conn.Open();
                    DataTable subjects = new DataTable();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        adapter.Fill(subjects);
                    }
                    if (subjects.Rows.Count == 0)
                    {
                        MessageBox.Show("No available subjects to assign to this teacher.");
                        return;
                    }
                    SubjectSelect selectForm = new SubjectSelect(subjects, $"Select subject for {teacherName}");
                    if (selectForm.ShowDialog() == DialogResult.OK)
                    {
                        int selectedSubjectId = selectForm.SelectedSubjectId;

                        // ✅ FIXED: Added status and assigned_date columns
                        string insertQuery = "INSERT INTO TeacherSubject (teacher_id, subject_id, status, assigned_date) VALUES (@teacherId, @subjectId, 'Active', GETDATE())";

                        using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                        {
                            insertCmd.Parameters.AddWithValue("@teacherId", teacherId);
                            insertCmd.Parameters.AddWithValue("@subjectId", selectedSubjectId);
                            insertCmd.ExecuteNonQuery();
                        }
                        MessageBox.Show("Subject assigned to teacher successfully!");
                        InsertLog(loggedInUser, "Assign", $"Assigned subject to teacher: {teacherName}");
                    }
                }
                return;
            }

            if (dataGridView1.Columns.Contains("student_id"))
            {
                // Get list of selected student IDs and names
                var selectedStudents = new List<(int Id, string Name)>();
                foreach (DataGridViewRow row in dataGridView1.SelectedRows)
                {
                    int id = Convert.ToInt32(row.Cells["student_id"].Value);
                    string name = row.Cells["first_name"].Value + " " + row.Cells["last_name"].Value;
                    selectedStudents.Add((id, name));
                }

                if (selectedStudents.Count == 0)
                {
                    MessageBox.Show("Please select at least one student.");
                    return;
                }

                string studentNames = string.Join(", ", selectedStudents.Select(s => s.Name));
                int firstStudentId = selectedStudents[0].Id;

                // ← THIS IS WHERE YOUR QUERY GOES
                string query = @"
                SELECT 
                    ts.teacher_id,
                    ts.subject_id,
                    s.subject_name + ' - ' + t.first_name + ' ' + t.last_name AS display_text
                FROM TeacherSubject ts
                JOIN Subject s ON ts.subject_id = s.subject_id
                JOIN Teacher t ON ts.teacher_id = t.teacher_id
                WHERE ts.status = 'Active' 
                AND s.status = 'Active' 
                AND t.status = 'Active'
                AND NOT EXISTS (
                    SELECT 1 FROM StudentSubject ss 
                    WHERE ss.student_id = @studentId 
                    AND ss.subject_id = ts.subject_id 
                    AND ss.status = 'Active'
                )";

                using (SqlConnection conn = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@studentId", firstStudentId);
                    conn.Open();
                    DataTable assignments = new DataTable();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
                    {
                        adapter.Fill(assignments);
                    }
                    if (assignments.Rows.Count == 0)
                    {
                        MessageBox.Show("No available subject-teacher combinations for the selected students.");
                        return;
                    }

                    SubjectSelect selectForm = new SubjectSelect(assignments, $"Select subject and teacher for: {studentNames}", true);
                    if (selectForm.ShowDialog() == DialogResult.OK)
                    {
                        DataRow selectedRow = assignments.Rows[selectForm.SelectedIndex];
                        int selectedTeacherId = Convert.ToInt32(selectedRow["teacher_id"]);
                        int selectedSubjectId = Convert.ToInt32(selectedRow["subject_id"]);

                        string insertQuery = @"
            INSERT INTO StudentSubject (student_id, subject_id, teacher_id, status, enrolled_date) 
            VALUES (@studentId, @subjectId, @teacherId, 'Active', GETDATE())";

                        foreach (var student in selectedStudents)
                        {
                            using (SqlCommand checkCmd = new SqlCommand("SELECT COUNT(*) FROM StudentSubject WHERE student_id=@studentId AND subject_id=@subjectId AND status='Active'", conn))
                            {
                                checkCmd.Parameters.AddWithValue("@studentId", student.Id);
                                checkCmd.Parameters.AddWithValue("@subjectId", selectedSubjectId);
                                int count = (int)checkCmd.ExecuteScalar();
                                if (count > 0)
                                    continue;
                            }

                            using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                            {
                                insertCmd.Parameters.AddWithValue("@studentId", student.Id);
                                insertCmd.Parameters.AddWithValue("@subjectId", selectedSubjectId);
                                insertCmd.Parameters.AddWithValue("@teacherId", selectedTeacherId);
                                insertCmd.ExecuteNonQuery();
                            }
                        }

                        MessageBox.Show("Subject assigned to selected students successfully!");
                        LoadStudentData();
                        InsertLog(loggedInUser, "Assign", $"Assigned subject to students: {studentNames}");
                    }
                }
                return;
            }
        }
        private void crystalReportViewer1_Load(object sender, EventArgs e)
        {

        }

        private void chart4_Click(object sender, EventArgs e)
        {

        }

        private void button8_Click_1(object sender, EventArgs e)
        {
            chart1.Visible = false;
            chart2.Visible = false;
            chart3.Visible = false;
            chart4.Visible = false;
            button19.Visible = true;
            textBox3.Visible = true;
            button1.Visible = true;
            dataGridView1.Visible = true;
            button12.Visible = true;
            button11.Visible = true;
            button9.Visible = true;
            button2.Visible = false;
            comboBox2.Visible = false;
            label2.Visible = true;
            LoadCourses();
            if (dataGridView1.Columns.Contains("EyeIcon"))
                dataGridView1.Columns.Remove("EyeIcon");
        }
        private void LoadCourses()
        {
            string query = @"SELECT 
                        course_id,
                        course_code AS 'Course Code',
                        course_name AS 'Course Name',
                        description AS 'Description',
                        credits AS 'Credits'
                     FROM dbo.Course
                     ORDER BY course_id";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    SqlDataAdapter adapter = new SqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    dataGridView1.DataSource = dt;
                    UpdateActiveCount();
                    // Hide course_id column
                    if (dataGridView1.Columns.Contains("course_id"))
                    {
                        dataGridView1.Columns["course_id"].Visible = false;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading course data: " + ex.Message, "Error",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}

