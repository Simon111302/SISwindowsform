using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json;         
using Newtonsoft.Json.Linq;
using static WindowsFormsApp1.Admin;

namespace WindowsFormsApp1
{

    public partial class Form1 : Form
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["SchoolDb"].ConnectionString;
        private int loginAttempts = 0;
        private const int MaxAttempts = 3;
        private Timer cooldownTimer;
        private int cooldownSeconds = 120;
        private string loggedInUser;
        private int currentUserId;
        private int loggedInUserId;
        private int cooldownDurationSeconds = 120;
        private int cooldownRemainingSeconds = 0;
        private bool isChatExpanded = false;
        private Button btnToggleChat;

        public Form1()
        {
            InitializeComponent();
            cooldownTimer = new Timer();
            cooldownTimer.Interval = 1000; // 1 second
            cooldownTimer.Tick += CooldownTimer_Tick;
        }
        private void Form1_Load(object sender, EventArgs e)
        {
            textBox2.PasswordChar = '*';
            label3.Text = "Forgot Password?";
            label4.Visible = false;
            label4.Text = string.Empty;
            ConvertPlainPasswordsToHashes();
            SetupSimplePlaceholders();
            InitializeChatUI();
        }
        private void InitializeChatUI()
        {
            AppendChatMessage("Simon", "Hello! I'm an AI assistant. Ask me anything!");
            richTextBox1.ReadOnly = true;
            richTextBox1.BackColor = Color.White;
            button2.Click += BtnSend_Click;
            textBox3.KeyPress += TxtUserInput_KeyPress;
            panel1.Visible = false;
            button3.Text = "💬";
            button3.Font = new Font("Segoe UI Emoji", 12, FontStyle.Bold);
            button3.BackColor = Color.FromArgb(0, 120, 212);
            button3.ForeColor = Color.White;
            button3.FlatStyle = FlatStyle.Flat;
        }
        private async void BtnSend_Click(object sender, EventArgs e)
        {
            string userMessage = textBox3.Text.Trim();
            if (string.IsNullOrEmpty(userMessage)) return;

            AppendChatMessage("You", userMessage);
            textBox3.Clear();
            button2.Enabled = false;
            textBox3.Enabled = false;

            try
            {
                string botResponse = await CallOpenRouter(userMessage);
                AppendChatMessage("Simon", botResponse);
            }
            catch (Exception ex)
            {
                AppendChatMessage("Simon", "Error: " + ex.Message);
            }
            finally
            {
                button2.Enabled = true;
                textBox3.Enabled = true;
                textBox3.Focus();
            }
        }
        private async Task<string> CallOpenRouter(string message)
        {
            const string Model = "openai/gpt-oss-20b:nitro";
            const string BaseUrl = "https://openrouter.ai/api/v1";
            const string OpenRouterKey = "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";
            const int StreamIdleTimeoutMs = 30000; // 30 seconds

            try
            {
                // Always get current date/time for every request
                bool isTimeQuery = IsTimeRelatedQuery(message);
                string enhancedMessage = message;
                string timeContext = "";

                if (isTimeQuery)
                {
                    DateTime now = DateTime.Now;
                    string currentDateTime = now.ToString("dddd, MMMM dd, yyyy 'at' hh:mm:ss tt");
                    enhancedMessage = $"{message}\n\n[CURRENT DATE/TIME: {currentDateTime}]";
                    timeContext = $"\n\n**CURRENT DATE AND TIME:**\nToday is {currentDateTime}";
                }
                using (HttpClient client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromMilliseconds(StreamIdleTimeoutMs);

                    // Complete endpoint URL
                    string apiEndpoint = $"{BaseUrl}/chat/completions";

                    // Required headers for OpenRouter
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
                        content = $@"You are an AI assistant for a School Management System Login Page. Help users with login and navigation ONLY.{timeContext}

                **IMPORTANT: You have access to real-time date and time information. Use it when users ask about the current date, time, day, or related questions.**

                **LOGIN FORM FEATURES:**

                **How to Login:**
                1. Enter your username in the USERNAME field
                2. Enter your password in the PASSWORD field
                3. Click the LOGIN button
                4. The system will verify your credentials and direct you to your dashboard

                **Forgot Password:**
                - Click ""Forgot Password?"" link below the login button
                - Enter your registered email address
                - Check your email inbox for the password reset link
                - Follow the email instructions to reset your password
                - Return to login with your new password

                **Password Reset Steps:**
                1. Go to Login page
                2. Click ""Forgot Password?""
                3. Enter your email address
                4. Check email inbox (and spam folder)
                5. Click reset link in email
                6. Enter new password
                7. Confirm new password
                8. Login with new credentials

                **User Roles in the System:**
                There are 3 types of users:
                - **Student**: After login, students access their portal
                - **Teacher**: After login, teachers access their portal  
                - **Admin**: After login, admins access the dashboard

                **Common Login Issues:**
                - Wrong username or password - Double-check spelling and Caps Lock
                - Account locked - Contact your school administrator
                - Email not received - Check spam/junk folder
                - First time login - Use credentials provided by administrator

                **IMPORTANT INSTRUCTIONS:**
                - When users ask about current date or time, use the real-time information provided above
                - ONLY help with LOGIN and PASSWORD RESET features
                - Do NOT explain what Students, Teachers, or Admins can do after login
                - Do NOT discuss features from other portals (grades, subjects, reports, etc.)
                - If users ask about features AFTER login, tell them: ""Once you log in, you'll see all available features in your dashboard. For now, let me help you with the login process.""
                - Keep responses focused ONLY on the login form functions
                - Be clear and helpful about login troubleshooting"
                    },
                    new {
                        role = "user",
                        content = enhancedMessage
                    }
                },
                        temperature = 0.7,
                        max_tokens = 512
                    };

                    string json = JsonConvert.SerializeObject(requestBody);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    HttpResponseMessage response = await client.PostAsync(apiEndpoint, content);
                    string responseBody = await response.Content.ReadAsStringAsync();

                    if (response.IsSuccessStatusCode)
                    {
                        JObject jsonObj = JObject.Parse(responseBody);
                        string botMessage = jsonObj["choices"]?[0]?["message"]?["content"]?.ToString();

                        if (!string.IsNullOrEmpty(botMessage))
                        {
                            return CleanBotResponse(botMessage);
                        }
                        return "No response generated.";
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

        private bool IsTimeRelatedQuery(string message)
        {
            string lowerMessage = message.ToLower();
            string[] timeKeywords = { "time", "date", "today", "now", "current", "when", "day", "year", "month" };

            foreach (string keyword in timeKeywords)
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
        private void TxtUserInput_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Enter)
            {
                e.Handled = true;
                BtnSend_Click(sender, e);
            }
        }
        private void SetupSimplePlaceholders()
        {
            SetTextBoxPlaceholder(textBox1, "Enter username...", false);
            SetTextBoxPlaceholder(textBox2, "Enter password...", true);
        }

        private void SetTextBoxPlaceholder(TextBox textBox, string placeholder, bool isPassword)
        {
            bool isPlaceholderActive = true;

            // Set initial placeholder
            textBox.Text = placeholder;
            textBox.ForeColor = Color.Gray;
            textBox.Font = new Font(textBox.Font, FontStyle.Italic);
            if (isPassword) textBox.PasswordChar = '\0';

            textBox.Enter += (s, e) =>
            {
                if (isPlaceholderActive)
                {
                    textBox.Text = "";
                    textBox.ForeColor = SystemColors.WindowText;
                    textBox.Font = new Font(textBox.Font, FontStyle.Regular);
                    if (isPassword) textBox.PasswordChar = '*';
                    isPlaceholderActive = false;
                }
            };

            textBox.Leave += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(textBox.Text))
                {
                    textBox.Text = placeholder;
                    textBox.ForeColor = Color.Gray;
                    textBox.Font = new Font(textBox.Font, FontStyle.Italic);
                    if (isPassword) textBox.PasswordChar = '\0';
                    isPlaceholderActive = true;
                }
            };
        }

        // Add this method to convert plain text passwords to hashes

        public void RegisterUser(string username, string plainPassword, int roleId)
        {
            string hashedPassword = PasswordUtils.HashPassword(plainPassword);

            string insertQuery = @"
        INSERT INTO user_login (username, password_hash, role_id, attempts, timers)
        VALUES (@username, @password_hash, @role_id, 0, NULL)";

            using (SqlConnection conn = new SqlConnection(connectionString))
            {
                conn.Open();
                using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@username", username);
                    cmd.Parameters.AddWithValue("@password_hash", hashedPassword); // Store hashed password
                    cmd.Parameters.AddWithValue("@role_id", roleId);
                    cmd.ExecuteNonQuery();
                }
            }
        }
        private void ConvertPlainPasswordsToHashes()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    // Get all users with plain text passwords
                    string selectQuery = "SELECT username, password_hash FROM user_login";
                    using (SqlCommand selectCmd = new SqlCommand(selectQuery, conn))
                    {
                        using (SqlDataReader reader = selectCmd.ExecuteReader())
                        {
                            var usersToUpdate = new List<(string username, string plainPassword)>();

                            while (reader.Read())
                            {
                                string username = reader["username"].ToString();
                                string currentPassword = reader["password_hash"].ToString();

                                // If password doesn't look like a hash (no = at end, too short, etc.)
                                // assume it's plain text and needs to be hashed
                                if (!currentPassword.Contains("=") || currentPassword.Length < 20)
                                {
                                    usersToUpdate.Add((username, currentPassword));
                                }
                            }
                            reader.Close();

                            // Update plain text passwords to hashed versions
                            foreach (var user in usersToUpdate)
                            {
                                string hashedPassword = PasswordUtils.HashPassword(user.plainPassword);
                                string updateQuery = "UPDATE user_login SET password_hash = @hashedPassword WHERE username = @username";

                                using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
                                {
                                    updateCmd.Parameters.AddWithValue("@hashedPassword", hashedPassword);
                                    updateCmd.Parameters.AddWithValue("@username", user.username);
                                    updateCmd.ExecuteNonQuery();
                                }

                                Console.WriteLine($"Updated {user.username}: {user.plainPassword} -> {hashedPassword}");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error converting passwords: " + ex.Message);
            }
        }

        private void UpdateUserLoginAttempts(string username, int attempts, DateTime? lastAttemptTime)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string updateQuery = @"
                UPDATE user_login
                SET attempts = @Attempts, timers = @Timers
                WHERE username = @Username";

                    using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", username);
                        cmd.Parameters.AddWithValue("@Attempts", attempts);
                        cmd.Parameters.AddWithValue("@Timers", lastAttemptTime ?? (object)DBNull.Value);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating login attempts: " + ex.Message);
            }
        }



        private void CooldownTimer_Tick(object sender, EventArgs e)
        {
            if (cooldownRemainingSeconds > 0)
            {
                cooldownRemainingSeconds--;
                label4.Text = FormatRemaining(cooldownRemainingSeconds);
            }

            if (cooldownRemainingSeconds <= 0)
            {
                cooldownTimer.Stop();
                button1.Enabled = true;
                loginAttempts = 0;

                // Reset and hide the label
                cooldownRemainingSeconds = 0;
                label4.Text = string.Empty;
                label4.Visible = false;

                MessageBox.Show("You can try logging in again.");
            }
        }

        private void label1_Click(object sender, EventArgs e)
        {
        }

        private void InsertLog(string username, string action, string description)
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

        private void label3_Click(object sender, EventArgs e)
        {
            Password forgotForm = new Password();
            forgotForm.ShowDialog();
        }

        private void label4_Click(object sender, EventArgs e)
        {

        }
        private string FormatRemaining(int totalSeconds)
        {
            if (totalSeconds < 0) totalSeconds = 0;
            int m = totalSeconds / 60;
            int s = totalSeconds % 60;
            return $"You can login again after: {m}m {s}s ({m:D2}:{s:D2})";
        }


        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
            textBox2.PasswordChar = checkBox1.Checked ? '\0' : '*';
        }
        public static class PasswordUtils
        {
            // Hash password with SHA-256
            public static string HashPassword(string password)
            {
                using (SHA256 sha256 = SHA256.Create())
                {
                    byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                    return Convert.ToBase64String(hashBytes); // Convert to base64 string to store in DB
                }
            }
        }
        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            string username = textBox1.Text.Trim();

            string password = textBox2.Text.Trim();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Please enter both username and password.");
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    string loginQuery = @"
        SELECT username, password_hash, role_id, 
               ISNULL(student_id, 0) AS student_id, 
               ISNULL(teacher_id, 0) AS teacher_id,
               attempts, timers
        FROM user_login 
        WHERE username = @username";

                    using (SqlCommand cmd = new SqlCommand(loginQuery, conn))
                    {
                        cmd.Parameters.Add("@username", SqlDbType.VarChar).Value = username;
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string storedPasswordHash = reader["password_hash"].ToString();
                                int attempts = reader["attempts"] != DBNull.Value ? Convert.ToInt32(reader["attempts"]) : 0;
                                DateTime lastAttemptTime = reader["timers"] != DBNull.Value ? Convert.ToDateTime(reader["timers"]) : DateTime.MinValue;

                                // Check cooldown logic (same as before)
                                if (attempts >= 3 && lastAttemptTime != DateTime.MinValue && DateTime.Now.Subtract(lastAttemptTime).TotalSeconds < cooldownDurationSeconds)
                                {
                                    int remainingTime = cooldownDurationSeconds - (int)DateTime.Now.Subtract(lastAttemptTime).TotalSeconds;
                                    label4.Text = FormatRemaining(remainingTime);
                                    label4.Visible = true;
                                    cooldownRemainingSeconds = remainingTime;
                                    cooldownTimer.Start();
                                    MessageBox.Show($"Maximum attempts reached! Please wait {remainingTime} seconds.");
                                    return;
                                }

                                // **UPDATED PASSWORD COMPARISON**
                                // Hash the entered password and compare with stored hash
                                string enteredPasswordHash = PasswordUtils.HashPassword(password);
                                if (storedPasswordHash == enteredPasswordHash)
                                {
                                    // Login successful - same logic as before
                                    loggedInUser = reader["username"].ToString();
                                    int role = Convert.ToInt32(reader["role_id"]);

                                    // Reset cooldown and attempts
                                    cooldownTimer.Stop();
                                    cooldownRemainingSeconds = 0;
                                    label4.Text = string.Empty;
                                    label4.Visible = false;
                                    loginAttempts = 0;
                                    button1.Enabled = true;

                                    UpdateUserLoginAttempts(username, 0, null);

                                    // Role-based redirection (same as before)
                                    if (role == 1) // Admin
                                    {
                                        Admin dashboard = new Admin(loggedInUser);
                                        dashboard.Show();
                                        this.Hide();
                                    }
                                    else if (role == 2) // Student
                                    {
                                        Student studentForm = new Student(loggedInUser);
                                        studentForm.Show();
                                        this.Hide();
                                    }
                                    else // Teacher
                                    {
                                        Teacher teacherForm = new Teacher(loggedInUser);
                                        teacherForm.Show();
                                        this.Hide();
                                    }
                                }
                                else
                                {
                                    // Failed login logic (same as before)
                                    int remainingAttempts = MaxAttempts - attempts;
                                    if (remainingAttempts > 0)
                                    {
                                        MessageBox.Show($"Invalid username or password. {remainingAttempts} attempt(s) remaining.");
                                    }
                                    else
                                    {
                                        MessageBox.Show($"Maximum attempts reached! Login disabled for {cooldownDurationSeconds} seconds.");
                                        button1.Enabled = false;
                                        cooldownRemainingSeconds = cooldownDurationSeconds;
                                        label4.Text = FormatRemaining(cooldownRemainingSeconds);
                                        label4.Visible = true;
                                        cooldownTimer.Start();
                                    }
                                    UpdateUserLoginAttempts(username, attempts + 1, DateTime.Now);
                                }
                            }
                            else
                            {
                                MessageBox.Show("Invalid username or password.");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void splitContainer1_Panel2_Paint(object sender, PaintEventArgs e)
        {

        }

        private void button2_Click(object sender, EventArgs e)
        {

        }

        private void button3_Click(object sender, EventArgs e)
        {
            isChatExpanded = !isChatExpanded;

            if (isChatExpanded)
            {
                panel1.Visible = true;

                button3.Text = "✖";
                button3.BackColor = Color.FromArgb(220, 53, 69);
                button3.Font = new Font("Segoe UI", 12, FontStyle.Bold);

                // Welcome message
                if (richTextBox1.Text.Length == 0)
                {
                    AppendChatMessage("Bot", "Hello! I'm an AI assistant for the School Management System. Ask me anything!");
                }

                textBox3.Focus();
            }
            else
            {
                // HIDE the panel inside Panel2 (hides all chat controls)
                panel1.Visible = false;

                // Reset button3
                button3.Text = "💬";
                button3.BackColor = Color.FromArgb(0, 120, 212);
                button3.Font = new Font("Segoe UI Emoji", 16, FontStyle.Bold);
            }
        }

    }
}
