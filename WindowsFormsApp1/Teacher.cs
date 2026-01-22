using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Button;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace WindowsFormsApp1
{
    public partial class Teacher : Form
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["SchoolDb"].ConnectionString;
        private string loggedInUser;
        private bool isLoadingData = false;
        private bool isChatVisible = false;

        public Teacher()
        {
            InitializeComponent();
        }
        private void Teacher_Load(object sender, EventArgs e)
        {
            ProfilePicture();
            LoadTeacherData();
            InitializeChatUI();
        }
        public Teacher(string username)
        {

            InitializeComponent();
            loggedInUser = username;
            MessageBox.Show("Welcome, " + loggedInUser + "!");
            dataGridView1.Visible = false;
            groupBox1.Visible = false;
            groupBox2.Visible = false;
            groupBox3.Visible = false;
            groupBox4.Visible = false;
        }
        private void InitializeChatUI()
        {
            // Configure rich textbox for chat display
            richTextBox1.ReadOnly = true;
            richTextBox1.BackColor = Color.White;

            // Configure button11 as SEND button
            button11.Click += button11_Click;
            button10.Click += button10_Click;
            // Allow Enter key to send message
            textBox1.KeyPress += textBox1_KeyPress;

            // HIDE panel2 (which contains all chat controls)
            panel2.Visible = false;

            // Configure button10 (toggle button)
            button10.Text = "💬";
            button10.BackColor = Color.FromArgb(0, 120, 212);
            button10.ForeColor = Color.White;
            button10.Click += button10_Click;
        }
        private void button10_Click(object sender, EventArgs e)
        {
            isChatVisible = !isChatVisible;

            if (isChatVisible)
            {
                // SHOW panel2
                panel2.Visible = true;
                panel2.BringToFront();
                button10.Text = "✖";
                button10.BackColor = Color.FromArgb(220, 53, 69);
                button10.Font = new Font("Segoe UI", 16, FontStyle.Bold);
                // Show welcome message only once
                if (richTextBox1.Text.Length == 0)
                {
                    AppendChatMessage("Admin", "Hello Teacher! I can help you with grading, schedules, and student information. Ask me anything!");
                }

                textBox1.Focus();
            }
            else
            {
                // HIDE panel2
                panel2.Visible = false;

                button10.Text = "💬 Chat";
                button10.BackColor = Color.FromArgb(0, 120, 212);
                button10.Font = new Font("Segoe UI Emoji", 16, FontStyle.Bold);// Blue
            }
        }
        private async void button11_Click(object sender, EventArgs e)
        {
            string userMessage = textBox1.Text.Trim();
            if (string.IsNullOrEmpty(userMessage)) return;

            AppendChatMessage("You", userMessage);
            textBox1.Clear();
            button11.Enabled = false;
            textBox1.Enabled = false;

            try
            {
                string botResponse = await CallGeminiAPI(userMessage);
                AppendChatMessage("Admin", botResponse);
            }
            catch (Exception ex)
            {
                AppendChatMessage("Admin", "Error: " + ex.Message);
            }
            finally
            {
                button11.Enabled = true;
                textBox1.Enabled = true;
                textBox1.Focus();
            }
        }
        private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                e.Handled = true;
                button11_Click(sender, e);
            }
        }
        private void AppendChatMessage(string sender, string message)
        {
            if (richTextBox1 == null) return;

            richTextBox1.SelectionStart = richTextBox1.TextLength;
            richTextBox1.SelectionLength = 0;

            richTextBox1.SelectionFont = new Font(richTextBox1.Font, FontStyle.Bold);
            richTextBox1.SelectionColor = sender == "You" ? Color.Blue : Color.Green;
            richTextBox1.AppendText($"{sender}: ");

            richTextBox1.SelectionFont = new Font(richTextBox1.Font, FontStyle.Regular);
            richTextBox1.SelectionColor = Color.Black;
            richTextBox1.AppendText($"{message}\n\n");

            richTextBox1.ScrollToCaret();
        }

     
        private string GetStudentData()
        {
            int teacherId = GetTeacherId(loggedInUser);
            if (teacherId == -1) return "No teacher found.";

            StringBuilder data = new StringBuilder();

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Get student count
                    string countQuery = @"
                SELECT COUNT(DISTINCT s.student_id) as StudentCount
                FROM Student s
                INNER JOIN StudentSubject ss ON s.student_id = ss.student_id
                INNER JOIN TeacherSubject ts ON ss.subject_id = ts.subject_id
                WHERE ts.teacher_id = @TeacherId";

                    using (SqlCommand cmd = new SqlCommand(countQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@TeacherId", teacherId);
                        int count = (int)cmd.ExecuteScalar();
                        data.AppendLine($"Total Students: {count}");
                    }

                    // Get all student names
                    string namesQuery = @"
                SELECT DISTINCT (s.first_name + ' ' + s.last_name) as StudentName
                FROM Student s
                INNER JOIN StudentSubject ss ON s.student_id = ss.student_id
                INNER JOIN TeacherSubject ts ON ss.subject_id = ts.subject_id
                WHERE ts.teacher_id = @TeacherId
                ORDER BY StudentName";

                    data.AppendLine("\nStudent Names:");
                    using (SqlCommand cmd = new SqlCommand(namesQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@TeacherId", teacherId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            int num = 1;
                            while (reader.Read())
                            {
                                data.AppendLine($"{num}. {reader["StudentName"]}");
                                num++;
                            }
                        }
                    }

                    // Get highest and lowest grades
                    string gradesQuery = @"
                    SELECT 
                        MAX(CAST(g.grade AS DECIMAL(5,2))) as HighestGrade,
                        MIN(CAST(g.grade AS DECIMAL(5,2))) as LowestGrade
                    FROM Grade g
                    INNER JOIN Subject sub ON g.course_id = sub.subject_id
                    INNER JOIN TeacherSubject ts ON sub.subject_id = ts.subject_id
                    WHERE ts.teacher_id = @TeacherId";

                    using (SqlCommand cmd = new SqlCommand(gradesQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@TeacherId", teacherId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                data.AppendLine($"\nHighest Grade: {reader["HighestGrade"]}");
                                data.AppendLine($"Lowest Grade: {reader["LowestGrade"]}");
                            }
                        }
                    }

                    // NEW: Get ALL grades with student names and subjects
                    string allGradesQuery = @"
                    SELECT 
                        (s.first_name + ' ' + s.last_name) as StudentName,
                        sub.subject_name as Subject,
                        g.grade as Grade,
                        g.semester as Semester
                    FROM Grade g
                    INNER JOIN Student s ON g.student_id = s.student_id
                    INNER JOIN Subject sub ON g.course_id = sub.subject_id
                    INNER JOIN TeacherSubject ts ON sub.subject_id = ts.subject_id
                    WHERE ts.teacher_id = @TeacherId
                    ORDER BY s.last_name, sub.subject_name, g.semester";

                    data.AppendLine("\nAll Grades:");
                    using (SqlCommand cmd = new SqlCommand(allGradesQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@TeacherId", teacherId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                data.AppendLine($"- {reader["StudentName"]} | {reader["Subject"]} | Grade: {reader["Grade"]} | Semester: {reader["Semester"]}");
                            }
                        }
                    }
                    string scheduleQuery = @"
                    SELECT DISTINCT
                        sub.subject_name AS Subject,
                        sch.start_time AS StartTime,
                        sch.end_time AS EndTime
                    FROM TeacherSubject ts
                    INNER JOIN Subject sub ON ts.subject_id = sub.subject_id
                    LEFT JOIN SubjectSchedule sch ON sub.subject_id = sch.subject_id
                    WHERE ts.teacher_id = @TeacherId
                    ORDER BY sch.start_time";

                    data.AppendLine("\nTeaching Schedule:");
                    using (SqlCommand cmd = new SqlCommand(scheduleQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@TeacherId", teacherId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string startTime = "Not set";
                                string endTime = "Not set";

                                if (reader["StartTime"] != DBNull.Value)
                                {
                                    TimeSpan startSpan = (TimeSpan)reader["StartTime"];
                                    startTime = DateTime.Today.Add(startSpan).ToString("hh:mm tt");
                                }

                                if (reader["EndTime"] != DBNull.Value)
                                {
                                    TimeSpan endSpan = (TimeSpan)reader["EndTime"];
                                    endTime = DateTime.Today.Add(endSpan).ToString("hh:mm tt");
                                }

                                data.AppendLine($"- {reader["Subject"]} | {startTime} - {endTime}");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return $"Error fetching data: {ex.Message}";
            }

            return data.ToString();
        }
        private async Task<string> CallGeminiAPI(string message)
        {
            const string Model = "openai/gpt-oss-20b:nitro";
            const string BaseUrl = "https://openrouter.ai/api/v1";
            const string OpenRouterKey = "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";
            const int TimeoutMs = 30000;

            try
            {
                // Get current date/time
                DateTime now = DateTime.Now;
                string currentDateTime = now.ToString("dddd, MMMM dd, yyyy 'at' hh:mm:ss tt");

                // Only include teacher data if user is asking about specific information
                string enhancedMessage = message;
                bool needsTeacherData = IsAskingAboutTeacherInfo(message);

                if (needsTeacherData)
                {
                    string teacherData = GetStudentData(); // Gets teacher data
                    enhancedMessage = $"USER QUESTION: {message}\n\nCURRENT DATA:\n{teacherData}\n\nCURRENT DATE/TIME: {currentDateTime}\n\nAnswer using the real data above.";
                }

                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromMilliseconds(TimeoutMs);

                    string apiEndpoint = $"{BaseUrl}/chat/completions";

                    client.DefaultRequestHeaders.Clear();
                    client.DefaultRequestHeaders.Add("Authorization", $"Bearer {OpenRouterKey}");
                    client.DefaultRequestHeaders.Add("HTTP-Referer", "https://schoolmanagement.com");
                    client.DefaultRequestHeaders.Add("X-Title", "School Management System");

                    var requestBody = new
                    {
                        model = Model,
                        messages = new[]
                        {
                    new {
                        role = "system",
                        content = $@"You are an AI assistant for a School Management System helping teachers.

**CURRENT DATE AND TIME (Only mention if asked):**
{currentDateTime}

**IMPORTANT CONVERSATION RULES:**
1. Respond naturally and conversationally
2. Keep responses SHORT unless specifically asked for details
3. For greetings (hi, hello, hey), respond with a simple friendly greeting
4. Only show teacher data (subjects, students, grades, schedule) when specifically asked
5. Don't volunteer information that wasn't requested

**TEACHER FEATURES (mention only when asked):**
- View assigned subjects and students
- Assign grades (1st Semester, 2nd Semester, Final)
- View teaching schedule with start/end times
- See all students in their subjects
- Update profile and change password
- View grades they've assigned

**GRADING SYSTEM:**
- Teachers select student, subject, and semester
- Enter grade and save
- System tracks grade date automatically
- Can analyze grade performance (highest/lowest grades)
- Track student progress across semesters

**GRADE ANALYSIS:**
- Find highest/lowest grades
- Calculate averages per subject
- Compare grades across semesters
- Identify top performers and students needing support

**PRESENTATION & TEACHING TOOLS:**

**PowerPoint & Presentation Tools:**
- Microsoft PowerPoint Online: https://www.office.com/launch/powerpoint
- Google Slides: https://slides.google.com/
- Canva Presentations: https://www.canva.com/presentations/
- Prezi: https://prezi.com/

**Presentation Templates:**
- SlidesCarnival: https://www.slidescarnival.com/
- SlidesGo: https://slidesgo.com/
- Slides AI: https://www.slidesai.io/
- Beautiful.ai: https://www.beautiful.ai/

**Teaching Resources:**
- Kahoot: https://kahoot.com/
- Quizizz: https://quizizz.com/
- Padlet: https://padlet.com/
- Nearpod: https://nearpod.com/

**INSTRUCTIONS:**
- Keep responses SHORT and conversational
- For simple messages like 'hi', just say 'Hello! How can I help you today?'
- Only show detailed information when specifically asked
- Be friendly, professional, and natural
- Don't overwhelm with information
- When asked for code or presentations, provide helpful examples"
                    },
                    new {
                        role = "user",
                        content = enhancedMessage
                    }
                },
                        temperature = 0.7,
                        max_tokens = 1500  // Reduced from 5000 for faster responses
                    };

                    string json = JsonConvert.SerializeObject(requestBody);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    HttpResponseMessage response = await client.PostAsync(apiEndpoint, content);
                    string responseBody = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        JObject jsonObj = JObject.Parse(responseBody);

                        var finishReason = jsonObj["choices"]?[0]?["finish_reason"]?.ToString();

                        if (finishReason == "length")
                        {
                            return "Response was too long. Please ask a more specific question or break it into parts.";
                        }

                        if (finishReason == "content_filter")
                        {
                            return "Response blocked by content filters. Please rephrase your question.";
                        }

                        string botMessage = jsonObj["choices"]?[0]?["message"]?["content"]?.ToString();

                        if (!string.IsNullOrEmpty(botMessage))
                        {
                            return CleanBotResponse(botMessage);
                        }

                        return $"No response generated. Finish reason: {finishReason ?? "unknown"}";
                    }
                    else
                    {
                        return $"API Error ({response.StatusCode}):\n{responseBody}";
                    }
                }
            }
            catch (TaskCanceledException)
            {
                return "Request timed out. Please try again.";
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        // Helper method to detect when teacher wants specific information
        private bool IsAskingAboutTeacherInfo(string message)
        {
            string lowerMessage = message.ToLower();
            string[] keywords = {
        "student", "subject", "schedule", "grade", "class",
        "assigned", "teaching", "enrolled", "my students",
        "my subjects", "my schedule", "show me", "tell me about",
        "who", "what", "when", "which students", "highest", "lowest",
        "average", "performance", "list"
    };

            foreach (string keyword in keywords)
            {
                if (lowerMessage.Contains(keyword))
                    return true;
            }
            return false;
        }

        private string CleanBotResponse(string response)
        {
            if (string.IsNullOrEmpty(response))
                return response;

            response = Regex.Replace(response, @"<br\s*/?>", Environment.NewLine, RegexOptions.IgnoreCase);

            response = Regex.Replace(response, @"<[^>]+>", "");

            response = System.Net.WebUtility.HtmlDecode(response);

            response = Regex.Replace(response, @"(\r\n|\n){3,}", Environment.NewLine + Environment.NewLine);

            return response.Trim();
        }
        private void LoadTeacherData()
        {
            string query = @"
     SELECT t.teacher_id, t.first_name, t.last_name, t.email, t.phone, t.hire_date, 
            t.department, t.specialization, t.status, t.role_id, u.username
     FROM Teacher t
     INNER JOIN user_login u ON t.teacher_id = u.teacher_id
     WHERE u.username = @Username";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", loggedInUser);
                        SqlDataReader reader = cmd.ExecuteReader();

                        if (reader.Read())
                        {
                            // Teacher ID

                            // First Name
                            label2.Text = "First Name: " + reader["first_name"].ToString();

                            // Last Name
                            label3.Text = "Last Name: " + reader["last_name"].ToString();

                            // Email
                            label4.Text = "Email: " + reader["email"].ToString();

                            // Phone
                            label5.Text = "Phone: " + reader["phone"].ToString();

                            // Hire Date
                            label6.Text = "Hire Date: " + Convert.ToDateTime(reader["hire_date"]).ToString("MMMM dd, yyyy");

                            // Department
                            label7.Text = "Department: " + reader["department"].ToString();

                            // Specialization
                            label8.Text = "Specialization: " + reader["specialization"].ToString();

                            // Status
                            label9.Text = "Status: " + reader["status"].ToString();

                            // Role (custom text)
                            int roleId = Convert.ToInt32(reader["role_id"]);
                            string roleText = roleId == 2 ? "Student" : roleId == 1 ? "Admin" : "Teacher";
                            label10.Text = "Role ID: " + roleText;
                        }
                        else
                        {
                            MessageBox.Show("No teacher record found for this user.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading teacher data: " + ex.Message);
            }
        }
        private void ProfilePicture()
        {
            using (var conn = new SqlConnection(connectionString))
            {
                conn.Open();
                // Get teacher_id first
                int teacherId = -1;
                string getTeacherIdSql = "SELECT teacher_id FROM User_Login WHERE username = @username";
                using (var cmdGetId = new SqlCommand(getTeacherIdSql, conn))
                {
                    cmdGetId.Parameters.AddWithValue("@username", loggedInUser);
                    var idResult = cmdGetId.ExecuteScalar();
                    if (idResult != null && idResult != DBNull.Value)
                        teacherId = Convert.ToInt32(idResult);
                }

                if (teacherId == -1)
                {
                    pictureBox1.Image = null;
                    return;
                }

                // Fetch image from Teacher table
                string sql = "SELECT image FROM Teacher WHERE teacher_id = @tid";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@tid", teacherId);
                    var result = cmd.ExecuteScalar();

                    if (result != DBNull.Value && result != null)
                    {
                        byte[] imgBytes = (byte[])result;
                        using (var ms = new MemoryStream(imgBytes))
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
        }
        private void button1_Click(object sender, EventArgs e)
        {
            Form1 loginForm = new Form1();
            loginForm.Show();

            this.Close();
        }

        private int SaveTeacherProfileImage(string username, Image img)
        {
            using (var ms = new MemoryStream())
            {
                img.Save(ms, img.RawFormat);
                byte[] imgBytes = ms.ToArray();

                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Get teacher_id from User_Login for this username
                    int teacherId = -1;
                    string getTeacherIdSql = "SELECT teacher_id FROM User_Login WHERE username = @username";
                    using (var cmdGetId = new SqlCommand(getTeacherIdSql, conn))
                    {
                        cmdGetId.Parameters.AddWithValue("@username", username);
                        var idResult = cmdGetId.ExecuteScalar();
                        if (idResult != null && idResult != DBNull.Value)
                            teacherId = Convert.ToInt32(idResult);
                    }

                    if (teacherId == -1)
                        return 0;

                    // Now update Teacher image using teacher_id
                    string updateSql = "UPDATE Teacher SET image = @img WHERE teacher_id = @tid";
                    using (var cmdUpdate = new SqlCommand(updateSql, conn))
                    {
                        cmdUpdate.Parameters.AddWithValue("@img", imgBytes);
                        cmdUpdate.Parameters.AddWithValue("@tid", teacherId);
                        return cmdUpdate.ExecuteNonQuery();
                    }
                }
            }
        }


        private void button2_Click(object sender, EventArgs e)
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
                            pictureBox1.Image = (Image)img.Clone();
                            pictureBox1.SizeMode = PictureBoxSizeMode.StretchImage;

                            // Use the Student-specific method
                            int rows = SaveTeacherProfileImage(loggedInUser, img);

                            if (rows > 0)
                                MessageBox.Show("Profile image saved successfully.");
                            else
                                MessageBox.Show("Save failed. Make sure this username is linked to a student_id.");
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error loading image: " + ex.Message);
                    }
                }
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            groupBox1.Visible = true;
            groupBox2.Visible = true;
            groupBox3.Visible = true;
            groupBox4.Visible = false;
            dataGridView1.Visible = false;
        }

        private void button4_Click(object sender, EventArgs e)
        {
            groupBox1.Visible = false;
            groupBox2.Visible = false;
            groupBox3.Visible = false;
            groupBox4.Visible = false;
            dataGridView1.Visible = true;
            StudentandSubject();
        }
        public void StudentandSubject()
        {
            int teacherId = -1;
            using (var conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string getIdSql = "SELECT teacher_id FROM User_Login WHERE username = @username";
                using (var cmdGetId = new SqlCommand(getIdSql, conn))
                {
                    cmdGetId.Parameters.AddWithValue("@username", loggedInUser);
                    var idResult = cmdGetId.ExecuteScalar();
                    if (idResult != null && idResult != DBNull.Value)
                        teacherId = Convert.ToInt32(idResult);
                }
                if (teacherId == -1)
                    return;

                string query = @"
                    SELECT 
                    s.subject_name,
                    (st.first_name + ' ' + st.last_name) AS Student
                FROM TeacherSubject ts
                INNER JOIN Subject s ON ts.subject_id = s.subject_id
                INNER JOIN StudentSubject ss ON ss.subject_id = s.subject_id
                INNER JOIN Student st ON st.student_id = ss.student_id
                WHERE ts.teacher_id = @TeacherId
                ORDER BY s.subject_id DESC
                ";

                using (var adapter = new SqlDataAdapter(query, conn))
                {
                    adapter.SelectCommand.Parameters.AddWithValue("@TeacherId", teacherId);
                    DataTable dt = new DataTable();
                    adapter.Fill(dt);

                    dataGridView1.DataSource = dt;
                }
            }
        }
        private void button5_Click(object sender, EventArgs e)
        {
            groupBox1.Visible = false;
            groupBox2.Visible = false;
            groupBox3.Visible = false;
            groupBox4.Visible = false;
            TeacherSubject_Sched();
        }
        private void TeacherSubject_Sched()
        {
            try
            {
                string query = @"
            SELECT DISTINCT
                sub.subject_id,
                sub.subject_name AS 'Subject',
                sch.start_time AS 'Start Time',
                sch.end_time AS 'End Time'
            FROM TeacherSubject ts
            INNER JOIN Subject sub ON ts.subject_id = sub.subject_id
            LEFT JOIN SubjectSchedule sch ON sub.subject_id = sch.subject_id
            INNER JOIN user_login u ON u.teacher_id = ts.teacher_id
            WHERE u.username = @Username
            ORDER BY sub.subject_id DESC";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", loggedInUser);

                        SqlDataAdapter adapter = new SqlDataAdapter(cmd);
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);

                        if (dt.Rows.Count > 0)
                        {
                            dataGridView1.DataSource = dt;
                            dataGridView1.ReadOnly = true;
                            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

                            // Hide the subject_id column
                            if (dataGridView1.Columns.Contains("subject_id"))
                            {
                                dataGridView1.Columns["subject_id"].Visible = false;
                            }
                        }
                        else
                        {
                            MessageBox.Show("You are not assigned any subjects yet.");
                            dataGridView1.DataSource = null;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading teacher subjects: " + ex.Message);
            }
        }

        private void button6_Click(object sender, EventArgs e)
        {
            Changepass passwords = new Changepass(loggedInUser);
            passwords.Show();
        }

        private void button7_Click(object sender, EventArgs e)
        {
            groupBox1.Visible = false;
            groupBox2.Visible = false;
            groupBox3.Visible = false;
            groupBox4.Visible = true;
            dataGridView1.Visible = false;

            // Load subjects taught by this teacher
            LoadAllStudentsForTeacher();
            LoadSemesters();
        }
        private void LoadSemesters()
        {
            var semesters = new List<string>
            {
                "1st Semester",
                "2nd Semester",
                "Final"
            };
            comboBox1.DataSource = semesters;
        }

        private int GetTeacherId(string username)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT teacher_id FROM User_Login WHERE username = @username";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@username", username);
                    var result = cmd.ExecuteScalar();
                    return result != null && result != DBNull.Value ? Convert.ToInt32(result) : -1;
                }
            }
        }
        private void LoadAllStudentsForTeacher()
        {
            int teacherId = GetTeacherId(loggedInUser);
            if (teacherId == -1) return;

            string query = @"SELECT DISTINCT s.student_id, 
                    (s.first_name + ' ' + s.last_name) AS student_name,
                    s.last_name
                    FROM Student s
                    INNER JOIN StudentSubject ss ON s.student_id = ss.student_id
                    INNER JOIN TeacherSubject ts ON ss.subject_id = ts.subject_id
                    WHERE ts.teacher_id = @TeacherId
                    ORDER BY s.last_name";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        adapter.SelectCommand.Parameters.AddWithValue("@TeacherId", teacherId);
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);

                        cbStudent.DataSource = dt;
                        cbStudent.DisplayMember = "student_name";
                        cbStudent.ValueMember = "student_id";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading students: " + ex.Message);
            }
        }
        private void LoadSubjectsForStudent(int studentId)
        {
            int teacherId = GetTeacherId(loggedInUser);
            if (teacherId == -1) return;

            string selectedSemester = comboBox1.SelectedItem?.ToString();
            if (string.IsNullOrEmpty(selectedSemester)) return;

            string query = @"SELECT s.subject_id, s.subject_name 
                    FROM Subject s
                    INNER JOIN TeacherSubject ts ON s.subject_id = ts.subject_id
                    WHERE ts.teacher_id = @TeacherId
                    AND s.subject_id NOT IN (
                        SELECT course_id 
                        FROM Grade 
                        WHERE student_id = @StudentId
                        AND semester = @Semester
                    )
                    ORDER BY s.subject_name";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        adapter.SelectCommand.Parameters.AddWithValue("@TeacherId", teacherId);
                        adapter.SelectCommand.Parameters.AddWithValue("@StudentId", studentId);
                        adapter.SelectCommand.Parameters.AddWithValue("@Semester", selectedSemester);
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);

                        // Suspend events while binding

                        cbSubject.DataSource = dt;
                        cbSubject.DisplayMember = "subject_name";
                        cbSubject.ValueMember = "subject_id";

                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }
        // Shared method
        private void LoadSubjectsBasedOnSelection()
        {
            if (isLoadingData) return;  // Prevent recursive calls

            if (cbStudent.SelectedValue == null || comboBox1.SelectedItem == null)
            {
                return;
            }

            if (int.TryParse(cbStudent.SelectedValue.ToString(), out int studentId))
            {
                LoadSubjectsForStudent(studentId);
            }
        }

        // When SEMESTER changes
        private void comboBox1_SelectedIndexChanged_1(object sender, EventArgs e)
        {
            cbSubject.DataSource = null;
            cbSubject.Items.Clear();
            LoadSubjectsBasedOnSelection();
        }

        // When STUDENT changes
        private void cbStudent_SelectedIndexChanged(object sender, EventArgs e)
        {
            cbSubject.DataSource = null;
            cbSubject.Items.Clear();
            LoadSubjectsBasedOnSelection();
        }


        private void button8_Click(object sender, EventArgs e)
        {
            if (cbStudent.SelectedValue == null || cbSubject.SelectedValue == null ||
                string.IsNullOrWhiteSpace(txtGrade.Text) || comboBox1.SelectedItem == null)
            {
                MessageBox.Show("Please fill in all fields.");
                return;
            }

            int studentId = Convert.ToInt32(cbStudent.SelectedValue);
            int courseId = Convert.ToInt32(cbSubject.SelectedValue);
            string grade = txtGrade.Text;
            string semester = comboBox1.SelectedItem.ToString();

            string query = @"INSERT INTO Grade (student_id, course_id, grade, grade_date, semester) 
                    VALUES (@StudentId, @CourseId, @Grade, GETDATE(), @Semester)";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@StudentId", studentId);
                        cmd.Parameters.AddWithValue("@CourseId", courseId);
                        cmd.Parameters.AddWithValue("@Grade", grade);
                        cmd.Parameters.AddWithValue("@Semester", semester);

                        cmd.ExecuteNonQuery();
                        MessageBox.Show("Grade saved successfully!");
                        txtGrade.Clear();

                        // Force clear subject ComboBox
                        cbSubject.DataSource = null;
                        cbSubject.Items.Clear();

                        // Reload subjects for THIS student (removes graded subject)
                        LoadSubjectsForStudent(studentId);

                        // Reload the grades DataGridView
                        LoadGrades();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error saving grade: " + ex.Message);
            }
        }

        private void LoadGrades()
        {
            int teacherId = GetTeacherId(loggedInUser);
            if (teacherId == -1) return;

            string query = @"SELECT 
                    sub.subject_name AS 'Subject',
                    (s.first_name + ' ' + s.last_name) AS 'Student Name',
                    g.grade AS 'Grade',
                    g.semester AS 'Semester',
                    CONVERT(VARCHAR(10), g.grade_date, 101) AS 'Date'
                    FROM Grade g
                    INNER JOIN Student s ON g.student_id = s.student_id
                    INNER JOIN Subject sub ON g.course_id = sub.subject_id
                    INNER JOIN TeacherSubject ts ON sub.subject_id = ts.subject_id
                    WHERE ts.teacher_id = @TeacherId
                    ORDER BY g.grade_id DESC";  // Changed from g.grade_date DESC to g.grade_id DESC

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        adapter.SelectCommand.Parameters.AddWithValue("@TeacherId", teacherId);
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dataGridView2.DataSource = dt;
                        dataGridView2.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                        dataGridView2.ReadOnly = true;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading grades: " + ex.Message);
            }
        }
        private void ShowAllStudentGrades()
        {
            int teacherId = GetTeacherId(loggedInUser);
            if (teacherId == -1) return;

            string query = @"
        SELECT 
            (s.first_name + ' ' + s.last_name) AS 'Student Name',
            sub.subject_name AS 'Subject',
            g.grade AS 'Grade',
            g.semester AS 'Semester',
            CONVERT(VARCHAR(10), g.grade_date, 101) AS 'Date'
        FROM Grade g
        INNER JOIN Student s ON g.student_id = s.student_id
        INNER JOIN Subject sub ON g.course_id = sub.subject_id
        INNER JOIN TeacherSubject ts ON sub.subject_id = ts.subject_id
        WHERE ts.teacher_id = @TeacherId
        ORDER BY s.last_name ASC, sub.subject_name ASC, g.semester ASC";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        adapter.SelectCommand.Parameters.AddWithValue("@TeacherId", teacherId);
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);

                        if (dt.Rows.Count > 0)
                        {
                            dataGridView1.DataSource = dt;
                            dataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                            dataGridView1.ReadOnly = true;
                        }
                        else
                        {
                            MessageBox.Show("No grades found for your students.");
                            dataGridView1.DataSource = null;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading student grades: " + ex.Message);
            }
        }


        private void cbSubject_SelectedIndexChanged_1(object sender, EventArgs e)
        {
        }

        private void groupBox4_Enter(object sender, EventArgs e)
        {

        }

        private void label12_Click(object sender, EventArgs e)
        {

        }

        private void button9_Click(object sender, EventArgs e)
        {
            groupBox1.Visible = false;
            groupBox2.Visible = false;
            groupBox3.Visible = false;
            groupBox4.Visible = false;
            dataGridView1.Visible = true;
            ShowAllStudentGrades();
        }
    }
}
