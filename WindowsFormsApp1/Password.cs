using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Org.BouncyCastle.Crypto.Macs;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Button;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ListView;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;
using static WindowsFormsApp1.Form1;

namespace WindowsFormsApp1
{
    public partial class Password : Form
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["SchoolDb"].ConnectionString;
        private string verificationCode;
        private string userEmail;
        private string username;

        public Password()
        {
            InitializeComponent();
            label2.Visible = false;
            textBox2.Visible = false;
            button2.Visible = false;
            textBox3.Visible = false;
            label4.Visible = false;
            textBox4.Visible = false;
            button3.Visible = false;
            label3.Visible = false;
            username = userEmail;
        }

        private bool ContactExists(string contactNorm)
        {
            string variant1 = contactNorm;
            string variant2 = contactNorm;

            if (!string.IsNullOrEmpty(contactNorm) && !contactNorm.Contains("@"))
            {
                if (contactNorm.StartsWith("+63") && contactNorm.Length == 13)
                    variant2 = "0" + contactNorm.Substring(3);
                else if (contactNorm.StartsWith("09") && contactNorm.Length == 11)
                    variant2 = "+63" + contactNorm.Substring(1);
            }

            using (var con = new SqlConnection(connectionString))
            {
                con.Open();
                string sql = @"
                    SELECT COUNT(*) FROM (
                        SELECT email AS contact FROM Teacher
                        UNION ALL SELECT phone FROM Teacher
                        UNION ALL SELECT email FROM Student
                        UNION ALL SELECT phone FROM Student
                        UNION ALL SELECT email FROM Admin
                    ) AS AllContacts
                    WHERE LTRIM(RTRIM(contact)) = @val1
                       OR LTRIM(RTRIM(contact)) = @val2";

                using (var cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.Add("@val1", System.Data.SqlDbType.NVarChar, 50).Value = variant1;
                    cmd.Parameters.Add("@val2", System.Data.SqlDbType.NVarChar, 50).Value = variant2;
                    object result = cmd.ExecuteScalar();
                    return Convert.ToInt32(result ?? 0) > 0;
                }
            }
        }

        private void rdoEmail_CheckedChanged(object sender, EventArgs e)
        {
            if (radioButton2.Checked)
                SetPlaceholder("Enter your Gmail");
        }

        private void rdoPhone_CheckedChanged(object sender, EventArgs e)
        {
            if (radioButton1.Checked)
                SetPlaceholder("Enter your Phone Number");
        }

        private void SetPlaceholder(string text)
        {
            textBox1.ForeColor = Color.Gray;
            textBox1.Text = text;

            textBox1.GotFocus -= RemovePlaceholder;
            textBox1.LostFocus -= AddPlaceholder;

            void RemovePlaceholder(object s, EventArgs ea)
            {
                if (textBox1.Text == text)
                {
                    textBox1.Text = "";
                    textBox1.ForeColor = Color.Black;
                }
            }
            void AddPlaceholder(object s, EventArgs ea)
            {
                if (string.IsNullOrWhiteSpace(textBox1.Text))
                {
                    textBox1.Text = text;
                    textBox1.ForeColor = Color.Gray;
                }
            }

            textBox1.GotFocus += RemovePlaceholder;
            textBox1.LostFocus += AddPlaceholder;
        }

        private async void button1_Click(object sender, EventArgs e)
        {
            // Require selection of Email or Phone
            if (!radioButton1.Checked && !radioButton2.Checked)
            {
                MessageBox.Show("Please select Email or Phone before entering your contact.");
                return;
            }

            string raw = textBox1.Text.Trim();

            // Block placeholders/empty
            if (string.IsNullOrEmpty(raw) ||
                raw == "Enter your Gmail" ||
                raw == "Enter your Phone Number")
            {
                MessageBox.Show($"Please enter your {(radioButton2.Checked ? "email" : "phone number")}.");
                return;
            }

            string contactForCheckOrSend = raw;

            // Validation
            if (radioButton2.Checked) // Email
            {
                if (!raw.Contains("@"))
                {
                    MessageBox.Show("Please enter a valid email address.");
                    return;
                }
            }
            else // Phone
            {
                if (!(raw.Length == 11 && raw.StartsWith("09") && raw.All(char.IsDigit)))
                {
                    MessageBox.Show("Please enter your PH number starting with 09 and with 11 digits.");
                    return;
                }
            }

            // DB check
            if (!ContactExists(contactForCheckOrSend))
            {
                MessageBox.Show("No account found with that contact.");
                return;
            }

            // Generate OTP
            string code = new Random().Next(1000, 9999).ToString();

            // Prepare the sending task (email or phone)
            Task sendTask;
            bool isEmail = radioButton2.Checked;

            if (isEmail)
            {
                sendTask = Task.Run(async () =>
                {
                    // Use async SMTP send
                    using (var smtp = new System.Net.Mail.SmtpClient("smtp.gmail.com", 587))
                    {
                        smtp.Credentials = new System.Net.NetworkCredential(
                            "simonbelenia1@gmail.com",
                            "epeh bqwy ytzx eehm" // ⚠️ Consider moving this to a secure config/secret
                        );
                        smtp.EnableSsl = true;

                        var mail = new System.Net.Mail.MailMessage();
                        mail.From = new System.Net.Mail.MailAddress("simonbelenia1@gmail.com", "Verification Service");
                        mail.To.Add(contactForCheckOrSend);
                        mail.Subject = "Your Verification Code";
                        mail.Body = $"Your password reset code is: {code}";

                        // Wrap SendMailAsync in TaskCompletionSource for .NET versions lacking true async
                        var tcs = new TaskCompletionSource<bool>();
                        try
                        {
                            await smtp.SendMailAsync(mail);
                            tcs.SetResult(true);
                        }
                        catch (Exception ex)
                        {
                            tcs.SetException(ex);
                        }
                        await tcs.Task;
                    }
                });
            }
            else
            {
                // Simulate phone OTP "send"
                sendTask = Task.Delay(1500);
            }

            // 🔵 Cool loading animation on the button while sending runs
            string originalText = button1.Text;
            button1.Enabled = false;

            int step = 0;
            while (!sendTask.IsCompleted)
            {
                button1.Text = "Sending" + new string('.', step % 4); // "", ".", "..", "..."
                step++;
                await Task.Delay(250);
            }

            // Await send result & handle errors
            try
            {
                await sendTask;
            }
            catch (Exception ex)
            {
                button1.Text = originalText;
                button1.Enabled = true;
                MessageBox.Show("Failed to send verification: " + ex.Message);
                return;
            }

            // Reset button UI
            button1.Text = originalText;
            button1.Enabled = true;

            // Notify user
            if (isEmail)
            {
                MessageBox.Show("Verification code sent to your email.");
            }
            else
            {
                MessageBox.Show($"[TEST MODE] OTP for {raw} is: {code}\n(No SMS sent)");
            }

            // Store OTP for verification screen
            textBox2.Tag = code;
            label2.Visible = true;
            textBox2.Visible = true;
            button2.Visible = true;
        }


        private void button2_Click(object sender, EventArgs e)
        {
            if (textBox2.Text.Trim() == (textBox2.Tag?.ToString() ?? ""))
            {
                MessageBox.Show("Code verified! Please enter your new password.");
                label4.Visible = true;
                textBox3.Visible = true;
                label3.Visible = true;
                textBox4.Visible = true;
                button3.Visible = true;
            }
            else
            {
                MessageBox.Show("Incorrect code, try again.");
            }
        }

        private bool TryGetUserIdByEmail(string email, out int userId)
        {
            userId = 0;

            try
            {
                // Check if the email exists in any user type
                string query = @"
            SELECT ul.username
            FROM user_login ul
            LEFT JOIN Student s ON ul.student_id = s.student_id
            LEFT JOIN Teacher t ON ul.teacher_id = t.teacher_id
            LEFT JOIN Admin a ON ul.admin_id = a.admin_id
            WHERE LOWER(s.email) = LOWER(@Email) 
               OR LOWER(t.email) = LOWER(@Email)
               OR LOWER(a.email) = LOWER(@Email)";

                using (SqlConnection sqlConnection = new SqlConnection(connectionString))
                using (SqlCommand cmd = new SqlCommand(query, sqlConnection))
                {
                    cmd.Parameters.AddWithValue("@Email", email);
                    sqlConnection.Open();
                    object result = cmd.ExecuteScalar();

                    if (result != null)
                    {
                        // Fetch the user's ID
                        string getIdQuery = @"
                    SELECT 
                        CASE 
                            WHEN ul.student_id IS NOT NULL THEN ul.student_id
                            WHEN ul.teacher_id IS NOT NULL THEN ul.teacher_id
                            WHEN ul.admin_id IS NOT NULL THEN ul.admin_id
                            ELSE 0
                        END AS user_ref_id
                    FROM user_login ul
                    LEFT JOIN Student s ON ul.student_id = s.student_id
                    LEFT JOIN Teacher t ON ul.teacher_id = t.teacher_id
                    LEFT JOIN Admin a ON ul.admin_id = a.admin_id
                    WHERE LOWER(s.email) = LOWER(@Email)
                       OR LOWER(t.email) = LOWER(@Email)
                       OR LOWER(a.email) = LOWER(@Email)";

                        using (SqlCommand idCmd = new SqlCommand(getIdQuery, sqlConnection))
                        {
                            idCmd.Parameters.AddWithValue("@Email", email);
                            object idResult = idCmd.ExecuteScalar();

                            if (idResult != null && int.TryParse(idResult.ToString(), out userId))
                            {
                                return true;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error finding user by email: " + ex.Message);
            }

            return false;
        }



        private void button3_Click(object sender, EventArgs e)
        {
            string newPassword = textBox3.Text.Trim();
            string confirmPassword = textBox4.Text.Trim();
            string emailOrPhone = textBox1.Text.Trim();

            if (string.IsNullOrWhiteSpace(newPassword) || string.IsNullOrWhiteSpace(confirmPassword) || string.IsNullOrWhiteSpace(emailOrPhone))
            {
                MessageBox.Show("Please enter email/phone and both password fields.");
                return;
            }

            if (newPassword != confirmPassword)
            {
                MessageBox.Show("Passwords do not match. Please try again.");
                return;
            }

            string hashedPassword = PasswordUtils.HashPassword(newPassword);

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string updateQuery = @"
                UPDATE user_login
                SET password_hash = @Password
                WHERE
                    (student_id IN (
                        SELECT student_id FROM Student
                        WHERE LTRIM(RTRIM(LOWER(email))) = LOWER(@EmailOrPhone)
                           OR LTRIM(RTRIM(phone)) = @EmailOrPhone
                    ))
                    OR
                    (teacher_id IN (
                        SELECT teacher_id FROM Teacher
                        WHERE LTRIM(RTRIM(LOWER(email))) = LOWER(@EmailOrPhone)
                           OR LTRIM(RTRIM(phone)) = @EmailOrPhone
                    ))
                    OR
                    (admin_id IN (
                        SELECT admin_id FROM Admin
                        WHERE LTRIM(RTRIM(LOWER(email))) = LOWER(@EmailOrPhone)
                    ))
                    ";

                    using (SqlCommand cmd = new SqlCommand(updateQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@Password", hashedPassword);
                        string searchValue = emailOrPhone.Trim().ToLower();
                        cmd.Parameters.AddWithValue("@EmailOrPhone", searchValue);

                        int rows = cmd.ExecuteNonQuery();

                        if (rows > 0)
                        {
                            MessageBox.Show("Password has been updated successfully!");
                        }
                        else
                        {
                            MessageBox.Show("No account found with that email or phone. Please check your input.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating password: " + ex.Message);
            }

            this.Close();
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }
    }
}