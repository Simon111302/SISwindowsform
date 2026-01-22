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

namespace WindowsFormsApp1
{
    public partial class Student : Form
    {
        private string loggedInUser;
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["SchoolDb"].ConnectionString;
        private bool isChatVisible = false;
        public Student()
        {
            InitializeComponent();
        }

        // Constructor that accepts username
        public Student(string username)
        {
            InitializeComponent();
            InitializeChatUI();
            loggedInUser = username;
            LoadStudentData();
            LoadStudentProfileImage();
            groupBox1.Visible = false;
            groupBox2.Visible = false;
            groupBox3.Visible = false;
            dataGridView1.Visible = false;
            if (string.IsNullOrEmpty(loggedInUser))
            {
                MessageBox.Show("Error: Username not provided. Returning to login.");
                this.Close();
                return;
            }
        }
        private void InitializeChatUI()
        {
            richTextBox1.ReadOnly = true;
            richTextBox1.BackColor = Color.White;

            button11.Click += button11_Click;
            button10.Click += button10_Click;
            textBox1.KeyPress += textBox1_KeyPress;

            panel2.Visible = false;

            button10.Text = "💬";
            button10.BackColor = Color.FromArgb(0, 120, 212);
            button10.ForeColor = Color.White;
            button10.Click += button10_Click;
        }
        private void button3_Click(object sender, EventArgs e)
        {
            Form1 loginForm = new Form1();
            loginForm.Show();

            this.Close();
        }
        private string GetStudentData()
        {
            int studentId = GetStudentId(loggedInUser);
            if (studentId == -1) return "No student found.";

            StringBuilder data = new StringBuilder();

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Get student info
                    string infoQuery = @"
                SELECT first_name, last_name, email, phone, address, status
                FROM Student WHERE student_id = @StudentId";

                    using (SqlCommand cmd = new SqlCommand(infoQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@StudentId", studentId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                data.AppendLine($"Student Name: {reader["first_name"]} {reader["last_name"]}");
                                data.AppendLine($"Email: {reader["email"]}");
                                data.AppendLine($"Status: {reader["status"]}");
                            }
                        }
                    }

                    // Get enrolled subjects
                    string subjectsQuery = @"
                SELECT sub.subject_name, CONCAT(t.first_name, ' ', t.last_name) as Teacher
                FROM StudentSubject ss
                INNER JOIN Subject sub ON ss.subject_id = sub.subject_id
                INNER JOIN Teacher t ON ss.teacher_id = t.teacher_id
                WHERE ss.student_id = @StudentId";

                    data.AppendLine("\nEnrolled Subjects:");
                    using (SqlCommand cmd = new SqlCommand(subjectsQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@StudentId", studentId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            int num = 1;
                            while (reader.Read())
                            {
                                data.AppendLine($"{num}. {reader["subject_name"]} (Teacher: {reader["Teacher"]})");
                                num++;
                            }
                        }
                    }

                    // Get grades
                    string gradesQuery = @"
                SELECT sub.subject_name, g.grade, g.semester
                FROM Grade g
                INNER JOIN Subject sub ON g.course_id = sub.subject_id
                WHERE g.student_id = @StudentId
                ORDER BY g.semester, sub.subject_name";

                    data.AppendLine("\nYour Grades:");
                    using (SqlCommand cmd = new SqlCommand(gradesQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@StudentId", studentId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                data.AppendLine($"- {reader["subject_name"]} | Grade: {reader["grade"]} | Semester: {reader["semester"]}");
                            }
                        }
                    }

                    // Get schedule
                    string scheduleQuery = @"
                SELECT sub.subject_name, sch.start_time, sch.end_time
                FROM StudentSubject ss
                INNER JOIN Subject sub ON ss.subject_id = sub.subject_id
                LEFT JOIN SubjectSchedule sch ON sub.subject_id = sch.subject_id
                WHERE ss.student_id = @StudentId";

                    data.AppendLine("\nClass Schedule:");
                    using (SqlCommand cmd = new SqlCommand(scheduleQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@StudentId", studentId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string startTime = "Not set";
                                string endTime = "Not set";

                                if (reader["start_time"] != DBNull.Value)
                                {
                                    TimeSpan startSpan = (TimeSpan)reader["start_time"];
                                    startTime = DateTime.Today.Add(startSpan).ToString("hh:mm tt");
                                }

                                if (reader["end_time"] != DBNull.Value)
                                {
                                    TimeSpan endSpan = (TimeSpan)reader["end_time"];
                                    endTime = DateTime.Today.Add(endSpan).ToString("hh:mm tt");
                                }

                                data.AppendLine($"- {reader["subject_name"]} | {startTime} - {endTime}");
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
            const string Model = "openai/gpt-oss-20b:free";
            const string BaseUrl = "https://openrouter.ai/api/v1";
            const string OpenRouterKey = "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";
            const int TimeoutMs = 30000;

            try
            {
                // Get current date/time
                DateTime now = DateTime.Now;
                string currentDateTime = now.ToString("dddd, MMMM dd, yyyy 'at' hh:mm:ss tt");

                // Only include student data if user is asking about specific portal features
                string enhancedMessage = message;
                bool needsStudentData = IsAskingAboutStudentInfo(message);

                if (needsStudentData)
                {
                    string studentData = GetStudentData();
                    enhancedMessage = $"USER QUESTION: {message}\n\nCURRENT DATA:\n{studentData}\n\nCURRENT DATE/TIME: {currentDateTime}\n\nAnswer using the real data above.";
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
                        content = $@"You are an AI assistant for the Student Portal in a School Management System.

**CURRENT DATE AND TIME (Only mention if asked):**
{currentDateTime}

**IMPORTANT CONVERSATION RULES:**
1. Respond naturally and conversationally
2. Keep responses SHORT unless specifically asked for details
3. For greetings (hi, hello, hey), respond with a simple friendly greeting
4. Only show information when specifically asked
5. Only help with features available in the STUDENT PORTAL

**STUDENT PORTAL FEATURES (What students can actually do):**

**INFO Button:**
- View your profile information (name, email, contact details)
- See your student ID and enrollment details
- Check your profile image

**SUBJECT Button:**
- View all subjects you're enrolled in
- See assigned teachers for each subject
- Check subject details and descriptions

**SCHEDULE Button:**
- View your class schedule
- See class times (start and end time)
- Check which subjects are on which days

**GRADES Button:**
- View your grades for all subjects
- See grades by semester (1st Semester, 2nd Semester, Final)
- Check which teacher assigned each grade
- Track your academic performance

**Reset Password Button:**
- Change your current password
- Update account security

**Logout Button:**
- Safely log out of the system

**STUDY RESOURCES & NOTES (Provide links when asked for help or study materials):**

**Mathematics:**
- Khan Academy Math: https://www.khanacademy.org/math
- Wolfram MathWorld: https://mathworld.wolfram.com/
- Brilliant Math: https://brilliant.org/courses/math/
- Paul's Online Math Notes: https://tutorial.math.lamar.edu/

**English:**
- Grammarly Handbook: https://www.grammarly.com/blog/category/handbook/
- Purdue OWL Writing Lab: https://owl.purdue.edu/
- BBC Learning English: https://www.bbc.co.uk/learningenglish
- SparkNotes: https://www.sparknotes.com/

**Science:**
- Khan Academy Science: https://www.khanacademy.org/science
- PhET Interactive Simulations: https://phet.colorado.edu/
- CK-12: https://www.ck12.org/
- Biology Online: https://www.biologyonline.com/

**Programming/Computer Science:**
- W3Schools: https://www.w3schools.com/
- Codecademy: https://www.codecademy.com/
- freeCodeCamp: https://www.freecodecamp.org/
- Khan Academy CS: https://www.khanacademy.org/computing/computer-programming
- MDN Web Docs: https://developer.mozilla.org/

**History & Social Studies:**
- Khan Academy History: https://www.khanacademy.org/humanities/world-history
- History.com: https://www.history.com/
- CrashCourse: https://thecrashcourse.com/

**General Study Help:**
- Quizlet: https://quizlet.com/ (Flashcards and study sets)
- Coursera: https://www.coursera.org/ (Free courses)
- YouTube Education: https://www.youtube.com/education
- Google Scholar: https://scholar.google.com/ (Research papers)

**CODE EXAMPLES & PROGRAMMING HELP:**
When students ask for code examples or programming help:
1. Provide working code examples in the requested language
2. Explain the code clearly with comments
3. Give step-by-step instructions
4. Suggest where they can practice more

**INSTRUCTIONS:**
- Keep responses SHORT and helpful
- For 'hi', just say 'Hi! How can I help you with the Student Portal?'
- When asked about study resources or notes, provide relevant links based on their subjects
- Only explain features that exist in the Student Portal
- Guide students on how to use the buttons (INFO, SUBJECT, SCHEDULE, GRADES)
- Don't mention features from other portals (Teacher or Admin)
- Be friendly, encouraging, and supportive
- Provide code examples when asked for programming help"
                    },
                    new {
                        role = "user",
                        content = enhancedMessage
                    }
                },
                        temperature = 0.7,
                        max_tokens = 1500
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
                        return !string.IsNullOrEmpty(botMessage) ? CleanBotResponse(botMessage) : "No response.";
                    }
                    return $"API Error: {response.StatusCode}\n{responseBody}";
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

        private bool IsAskingAboutStudentInfo(string message)
        {
            string lowerMessage = message.ToLower();
            string[] keywords = {
        "grade", "subject", "schedule", "class", "teacher",
        "score", "mark", "enrolled", "course", "time",
        "when", "what subject", "my grades", "my schedule",
        "show me", "tell me", "info", "profile", "study",
        "learn", "help with", "notes", "resource", "code",
        "programming", "how to"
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
        private void LoadStudentData()
        {
            string query = @"
                SELECT s.student_id, s.first_name, s.last_name, s.gender, 
                       s.date_of_birth, s.email, s.phone, s.address, 
                       s.enrollment_date, s.status, s.role_id, u.username
                FROM Student s
                INNER JOIN user_login u ON s.student_id = u.student_id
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
                            // First Name
                            label2.Text = "First Name: " + reader["first_name"].ToString();

                            // Last Name
                            label3.Text = "Last Name: " + reader["last_name"].ToString();

                            // Gender
                            string gender = reader["gender"].ToString();
                            label4.Text = "Gender: " + (gender == "M" ? "Male" : gender == "F" ? "Female" : "Not specified");

                            // Date of Birth
                            label5.Text = "Date of Birth: " + Convert.ToDateTime(reader["date_of_birth"]).ToString("MMMM dd, yyyy");

                            // Email
                            label6.Text = "Email: " + reader["email"].ToString();

                            // Phone
                            label7.Text = "Phone: " + reader["phone"].ToString();

                            // Address
                            label8.Text = "Address: " + reader["address"].ToString();

                            // Enrollment Date
                            label9.Text = "Enrollment Date: " + Convert.ToDateTime(reader["enrollment_date"]).ToString("MMMM dd, yyyy");
                            // Optional: Show welcome message
                            label10.Text = "Status: " + reader["status"].ToString();
                            int roleId = Convert.ToInt32(reader["role_id"]);
                            string roleText = roleId == 2 ? "Student" : roleId == 1 ? "Admin" : "Teacher";
                            label11.Text = "Role ID: " + roleText + "";
                            MessageBox.Show("Welcome, " + reader["first_name"].ToString() + " " + reader["last_name"].ToString() + "!");
                        }
                        else
                        {
                            MessageBox.Show("No student record found for this user.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading student data: " + ex.Message);
            }
        }
        private void LoadStudentProfileImage()
        {
            try
            {
                string query = @"
                    SELECT s.image
                    FROM Student s
                    INNER JOIN user_login u ON s.student_id = u.student_id
                    WHERE u.username = @Username";

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", loggedInUser);

                        object result = cmd.ExecuteScalar();

                        if (result != null && result != DBNull.Value)
                        {
                            byte[] imageBytes = (byte[])result;
                            using (MemoryStream ms = new MemoryStream(imageBytes))
                            {
                                pictureBox1.Image = Image.FromStream(ms);
                                pictureBox1.SizeMode = PictureBoxSizeMode.StretchImage;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading image: " + ex.Message);
            }
        }
        private int SaveStudentProfileImage(string username, Image img)
        {
            byte[] imageBytes;
            using (MemoryStream ms = new MemoryStream())
            {
                img.Save(ms, img.RawFormat);
                imageBytes = ms.ToArray();
            }

            string query = @"
            UPDATE Student
            SET image = @ImageData
            FROM Student s
            INNER JOIN user_login u ON s.student_id = u.student_id
            WHERE u.username = @Username";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Username", username);
                    cmd.Parameters.Add("@ImageData", SqlDbType.VarBinary).Value = imageBytes;
                    return cmd.ExecuteNonQuery();
                }
            }
        }

        private void button4_Click(object sender, EventArgs e)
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
                            int rows = SaveStudentProfileImage(loggedInUser, img);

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

        private void label4_Click(object sender, EventArgs e)
        {

        }

        private void button5_Click(object sender, EventArgs e)
        {
            Changepass passwords = new Changepass(loggedInUser);
            passwords.Show();
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {

        }

        private void button6_Click(object sender, EventArgs e)
        {
            groupBox1.Visible = true;
            groupBox2.Visible = true;
            groupBox3.Visible = true;
            dataGridView1.Visible = false;
        }

        private void button7_Click(object sender, EventArgs e)
        {
            groupBox1.Visible = false;
            groupBox2.Visible = false;
            groupBox3.Visible = false;
            dataGridView1.Visible = true;
            Subjects_teachers();
        }
        private void Subjects_teachers()
        {
            try
            {
                string query = @"
            SELECT 
                sub.subject_name AS 'Subject',
                CONCAT(t.first_name, ' ', t.last_name) AS 'Teacher'
            FROM StudentSubject ss
            INNER JOIN Subject sub ON ss.subject_id = sub.subject_id
            INNER JOIN Teacher t ON ss.teacher_id = t.teacher_id  
            INNER JOIN user_login u ON u.student_id = ss.student_id
            WHERE u.username = @Username
            ORDER BY ss.subject_id DESC";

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
                        }
                        else
                        {
                            MessageBox.Show("You are not enrolled in any subjects yet.");
                            dataGridView1.DataSource = null;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading subjects: " + ex.Message);
            }
        }
        private void Subjects_Sched()
        {
            try
            {
                string query = @"
    SELECT DISTINCT
        sub.subject_id,
        sub.subject_name AS 'Subject',
        sch.start_time AS 'Start Time',
        sch.end_time AS 'End Time'
    FROM StudentSubject ss
    INNER JOIN Subject sub ON ss.subject_id = sub.subject_id
    INNER JOIN user_login u ON u.student_id = ss.student_id
    LEFT JOIN SubjectSchedule sch ON sub.subject_id = sch.subject_id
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
                            MessageBox.Show("You are not enrolled in any subjects yet.");
                            dataGridView1.DataSource = null;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading subjects: " + ex.Message);
            }
        }


        private void panel1_Paint(object sender, PaintEventArgs e)
        {

        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
        private void ShowMyGrades()
        {
            int studentId = GetStudentId(loggedInUser);
            if (studentId == -1)
            {
                MessageBox.Show("Student ID not found!");
                return;
            }

            string query = @"
            SELECT 
                sub.subject_name AS 'Subject',
                g.grade AS 'Grade',
                g.semester AS 'Semester',
                CONVERT(VARCHAR(10), g.grade_date, 101) AS 'Date Graded'
            FROM Grade g
            INNER JOIN Subject sub ON g.course_id = sub.subject_id
            WHERE g.student_id = @StudentId
            ORDER BY g.semester ASC, sub.subject_name ASC";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        adapter.SelectCommand.Parameters.AddWithValue("@StudentId", studentId);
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
                            MessageBox.Show("You don't have any grades yet.");
                            dataGridView1.DataSource = null;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading grades: " + ex.Message);
            }
        }

        private int GetStudentId(string username)
        {
            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                string query = "SELECT student_id FROM User_Login WHERE username = @username";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@username", username);
                    var result = cmd.ExecuteScalar();
                    return result != null && result != DBNull.Value ? Convert.ToInt32(result) : -1;
                }
            }
        }

        private void button8_Click(object sender, EventArgs e)
        {
            groupBox1.Visible = false;
            groupBox2.Visible = false;
            groupBox3.Visible = false;
            dataGridView1.Visible = true;
            Subjects_Sched();
        }

        private void button9_Click(object sender, EventArgs e)
        {
            dataGridView1.Visible = true;
            ShowMyGrades();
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
        private void AppendChatMessage(string sender, string message)
        {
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
        private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                e.Handled = true;
                button11_Click(sender, e);
            }
        }
        private void button10_Click(object sender, EventArgs e)
        {
            isChatVisible = !isChatVisible;

            if (isChatVisible)
            {
                panel2.Visible = true;
                panel2.BringToFront();
                button10.Text = "✖";
                button10.BackColor = Color.FromArgb(220, 53, 69);

                if (richTextBox1.Text.Length == 0)
                {
                    AppendChatMessage("Admin", "Hello Student! I can help you with grades, subjects, and schedules. Ask me anything!");
                }

                textBox1.Focus();
            }
            else
            {
                panel2.Visible = false;
                button10.Text = "💬";
                button10.BackColor = Color.FromArgb(0, 120, 212);
            }
        }
    }
}
