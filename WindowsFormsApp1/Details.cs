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
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ListView;

namespace WindowsFormsApp1
{
    public partial class Details : Form
    {
        private bool _isProcessingClick = false;
        private Point _lastClickedCell = new Point(-1, -1);

        public Details(string personName, DataTable details, string type = "Student")
        {
            InitializeComponent();
            HideExtraInfo();
            ShowPersonalInfo();
            this.Text = $"{type} Details - {personName}";
            if (type == "Student")
            {
                label1.Text = $"Subjects and Teachers for: {personName}";
            }
            else if (type == "Teacher")
            {
                label1.Text = $"Teaching Assign for: {personName}";
            }
            else if (type == "StudentCourse") 
            {
                label1.Text = $"Enrolled Courses for: {personName}";
            }

            dataGridView1.DataSource = details;
            dataGridView1.DataError += dataGridView1_DataError;
            dataGridView1.CellClick += dataGridView1_CellClick;
            dataGridView1.EditingControlShowing += dataGridView1_EditingControlShowing;
            dataGridView1.SelectionMode = DataGridViewSelectionMode.CellSelect;
        }
        private void dataGridView1_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            e.Cancel = true;

            if (e.Exception is ArgumentException &&
                e.Exception.Message.Contains("DataGridViewComboBoxCell value is not valid"))
            {
                if (dataGridView1[e.ColumnIndex, e.RowIndex] is DataGridViewComboBoxCell comboCell)
                {
                    comboCell.Value = null;
                }
            }
        }
        public void HideColumn(string columnName)
        {
            if (dataGridView1.Columns.Contains(columnName))
            {
                dataGridView1.Columns[columnName].Visible = false;
            }
        }
        private void HideExtraInfo()
        {
            if (label2 != null) label2.Visible = false;
            if (label3 != null) label3.Visible = false;
            if (label4 != null) label4.Visible = false;
            if (label5 != null) label5.Visible = false;
            if (label6 != null) label6.Visible = false;
            if (label7 != null) label7.Visible = false;
            if (label8 != null) label8.Visible = false;
            if (label9 != null) label9.Visible = false;
            if (label10 != null) label10.Visible = false;
            if (label11 != null) label11.Visible = false;
            if (label12 != null) label12.Visible = false;
            if (label13 != null) label13.Visible = false;
        }
        private void label1_Click(object sender, EventArgs e)
        {
        }

        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (_isProcessingClick || e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            Point currentCell = new Point(e.ColumnIndex, e.RowIndex);
            if (currentCell == _lastClickedCell)
                return;

            _lastClickedCell = currentCell;
            _isProcessingClick = true;

            try
            {
                if (dataGridView1.Columns[e.ColumnIndex].HeaderText == "Total Students")
                {
                    if (dataGridView1[e.ColumnIndex, e.RowIndex] is DataGridViewComboBoxCell)
                        return;

                    string subjectName = dataGridView1.Rows[e.RowIndex].Cells["Subject"].Value?.ToString();
                    if (!string.IsNullOrEmpty(subjectName))
                    {
                        ConvertCellToComboBox(e.RowIndex, e.ColumnIndex, subjectName);
                    }
                }
                else
                {
                    RevertAllComboBoxCells();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Click Error: {ex.Message}");
            }
            finally
            {
                _isProcessingClick = false;
            }
        }
        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void ConvertCellToComboBox(int rowIndex, int columnIndex, string subjectName)
        {
            try
            {
                RevertAllComboBoxCells();

                string[] titleParts = this.Text.Split('-');
                if (titleParts.Length < 2)
                {
                    MessageBox.Show("Unable to get teacher name from form title.");
                    return;
                }
                string teacherName = titleParts[1].Trim();

                int teacherId = GetTeacherId(teacherName);

                if (teacherId == -1)
                {
                    MessageBox.Show("Teacher not found.");
                    return;
                }

                List<string> students = GetStudentsListForSubject(teacherId, subjectName);

                if (students.Count == 0)
                {
                    MessageBox.Show($"No students found for {subjectName}");
                    return;
                }

                string originalValue = dataGridView1[columnIndex, rowIndex].Value?.ToString() ?? students.Count.ToString();

                dataGridView1.DataError -= dataGridView1_DataError;
                dataGridView1.CellClick -= dataGridView1_CellClick;

                DataGridViewComboBoxCell comboCell = new DataGridViewComboBoxCell();

                foreach (string student in students)
                {
                    comboCell.Items.Add(student);
                }

                comboCell.DisplayStyle = DataGridViewComboBoxDisplayStyle.ComboBox;
                comboCell.Tag = originalValue;
                dataGridView1[columnIndex, rowIndex] = comboCell;
                dataGridView1.DataError += dataGridView1_DataError;
                dataGridView1.CellClick += dataGridView1_CellClick;
                dataGridView1.CurrentCell = dataGridView1[columnIndex, rowIndex];
                dataGridView1.BeginEdit(true);
                if (dataGridView1.EditingControl is ComboBox combo)
                {
                    combo.DroppedDown = true;
                }
            }
            catch (Exception ex)
            {
                dataGridView1.DataError += dataGridView1_DataError;
                dataGridView1.CellClick += dataGridView1_CellClick;
                MessageBox.Show($"Conversion Error: {ex.Message}");
            }
        }
        private void RevertAllComboBoxCells()
        {
            try
            {
                int totalStudentsColumnIndex = -1;
                for (int i = 0; i < dataGridView1.Columns.Count; i++)
                {
                    if (dataGridView1.Columns[i].HeaderText == "Total Students")
                    {
                        totalStudentsColumnIndex = i;
                        break;
                    }
                }

                if (totalStudentsColumnIndex == -1) return;
                dataGridView1.DataError -= dataGridView1_DataError;
                dataGridView1.CellClick -= dataGridView1_CellClick;

                for (int row = 0; row < dataGridView1.Rows.Count; row++)
                {
                    if (dataGridView1[totalStudentsColumnIndex, row] is DataGridViewComboBoxCell comboCell)
                    {
                        string originalValue = comboCell.Tag?.ToString() ?? "0";

                        DataGridViewTextBoxCell textCell = new DataGridViewTextBoxCell();
                        textCell.Value = originalValue;

                        dataGridView1[totalStudentsColumnIndex, row] = textCell;
                    }
                }

                dataGridView1.DataError += dataGridView1_DataError;
                dataGridView1.CellClick += dataGridView1_CellClick;

                _lastClickedCell = new Point(-1, -1);
            }
            catch (Exception ex)
            {
                dataGridView1.DataError += dataGridView1_DataError;
                dataGridView1.CellClick += dataGridView1_CellClick;
                MessageBox.Show($"Revert Error: {ex.Message}");
            }
        }

        private List<string> GetStudentsListForSubject(int teacherId, string subjectName)
        {
            List<string> students = new List<string>();

            string query = @"
                SELECT s.first_name + ' ' + s.last_name AS StudentName
                FROM StudentSubject ss
                INNER JOIN Student s ON ss.student_id = s.student_id
                INNER JOIN Subject sub ON ss.subject_id = sub.subject_id
                WHERE ss.teacher_id = @TeacherId 
                  AND sub.subject_name = @SubjectName
                  AND ss.status = 'Active'
                  AND s.status = 'Active'
                ORDER BY s.student_id DESC";

            try
            {
                using (SqlConnection conn = new SqlConnection(ConfigurationManager.ConnectionStrings["SchoolDb"].ConnectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@TeacherId", teacherId);
                        cmd.Parameters.AddWithValue("@SubjectName", subjectName);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                students.Add(reader["StudentName"].ToString());
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Database error: {ex.Message}");
            }

            return students;
        }
        private void dataGridView1_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            if (e.Control is ComboBox comboBox)
            {
                comboBox.SelectionChangeCommitted -= ComboBox_SelectionChangeCommitted;
                comboBox.Leave -= ComboBox_Leave;
                comboBox.SelectionChangeCommitted += ComboBox_SelectionChangeCommitted;
                comboBox.Leave += ComboBox_Leave;
            }
        }

        private void ComboBox_SelectionChangeCommitted(object sender, EventArgs e)
        {
            ComboBox combo = sender as ComboBox;
            if (combo != null && combo.SelectedItem != null)
            {
                string selectedStudent = combo.SelectedItem.ToString();
                MessageBox.Show($"Selected: {selectedStudent}", "Student Selected");
                dataGridView1.EndEdit();
                RevertAllComboBoxCells();
            }
        }
        private void ComboBox_Leave(object sender, EventArgs e)
        {
            RevertAllComboBoxCells();
        }
        private void ShowStudentsForSubject(string subjectName)
        {
            string[] titleParts = this.Text.Split('-');
            if (titleParts.Length < 2)
            {
                MessageBox.Show("Unable to get teacher name from form title.");
                return;
            }
            string teacherName = titleParts[1].Trim();

            int teacherId = GetTeacherId(teacherName);
            if (teacherId == -1)
            {
                MessageBox.Show("Teacher not found.");
                return;
            }
            string query = @"
                SELECT s.first_name + ' ' + s.last_name AS StudentName,
                       s.email AS Email,
                       ss.enrolled_date AS EnrolledDate 
                FROM StudentSubject ss
                INNER JOIN Student s ON ss.student_id = s.student_id
                INNER JOIN Subject sub ON ss.subject_id = sub.subject_id
                WHERE ss.teacher_id = @TeacherId 
                  AND sub.subject_name = @SubjectName
                  AND ss.status = 'Active'
                  AND s.status = 'Active'
                ORDER BY s.student_id DESC";
            try
            {
                using (SqlConnection conn = new SqlConnection(ConfigurationManager.ConnectionStrings["SchoolDb"].ConnectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@TeacherId", teacherId);
                        cmd.Parameters.AddWithValue("@SubjectName", subjectName);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            StringBuilder studentList = new StringBuilder();
                            int count = 0;
                            while (reader.Read())
                            {
                                count++;
                                studentList.AppendLine($"{count}. {reader["StudentName"]}");
                            }
                            if (count > 0)
                            {
                                MessageBox.Show(studentList.ToString(),
                                              $"Students in {subjectName} ({count} students)",
                                              MessageBoxButtons.OK,
                                              MessageBoxIcon.Information);
                            }
                            else
                            {
                                MessageBox.Show($"No students enrolled in {subjectName}",
                                              "No Students Found",
                                              MessageBoxButtons.OK,
                                              MessageBoxIcon.Information);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading students: {ex.Message}", "Database Error",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private int GetTeacherId(string teacherName)
        {
            string[] names = teacherName.Split(' ');
            if (names.Length < 2) return -1;
            string query = "SELECT teacher_id FROM Teacher WHERE first_name = @FirstName AND last_name = @LastName";
            try
            {
                using (SqlConnection conn = new SqlConnection(ConfigurationManager.ConnectionStrings["SchoolDb"].ConnectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@FirstName", names[0]);
                        cmd.Parameters.AddWithValue("@LastName", names[1]);
                        object result = cmd.ExecuteScalar();
                        return result != null ? Convert.ToInt32(result) : -1;
                    }
                }
            }
            catch
            {
                return -1;
            }
        }
        private void button1_Click(object sender, EventArgs e)
        {
            this.Close();
        }
        public void SetPersonalInfo(string email, string phone, string address, string username, string enrollmentDate, string courses)
        {
            label2.Text = "Email:";
            label3.Text = email;
            label4.Text = "Phone:";
            label5.Text = phone;
            label6.Text = "Address:";
            label7.Text = address;
            label8.Text = "Username:";
            label9.Text = username;
            label10.Text = "Enrollment Date:";
            label11.Text = enrollmentDate;
            label12.Text = "Courses:";
            label13.Text = courses;

            ShowPersonalInfo();
        }

        private void ShowPersonalInfo()
        {
            label2.Visible = true;
            label3.Visible = true;
            label4.Visible = true;
            label5.Visible = true;
            label6.Visible = true;
            label7.Visible = true;
            label8.Visible = true;
            label9.Visible = true;
            label10.Visible = true;
            label11.Visible = true;
            label12.Visible = true;
            label13.Visible = true;
        }
        public void SetTeacherInfo(string email, string phone, string department, string specialization, string username, string hireDate)
        {
            label2.Text = "Email:";
            label3.Text = email;
            label4.Text = "Phone:";
            label5.Text = phone;
            label6.Text = "Department:";
            label7.Text = department;
            label8.Text = "Specialization:";
            label9.Text = specialization;
            label10.Text = "Username:";
            label11.Text = username;
            label12.Text = "Hire Date:";
            label13.Text = hireDate;

            ShowTeacherInfo();
        }

        private void ShowTeacherInfo()
        {
            label2.Visible = true;
            label3.Visible = true;
            label4.Visible = true;
            label5.Visible = true;
            label6.Visible = true;
            label7.Visible = true;
            label8.Visible = true;
            label9.Visible = true;
            label10.Visible = true;
            label11.Visible = true;
            label12.Visible = true;
            label13.Visible = true;
        }
        public void SetSubjectInfo(string subjectName, string description, string status, string totalTeachers, string totalStudents, string firstAssigned)
        {
            label2.Text = "Subject:";
            label3.Text = subjectName;
            label4.Text = "Description:";
            label5.Text = description;
            label6.Text = "Status:";
            label7.Text = status;
            label8.Text = "Total Teachers:";
            label9.Text = totalTeachers;
            label10.Text = "Total Students:";
            label11.Text = totalStudents;
            label12.Text = "Date Assigned:";
            label13.Text = firstAssigned;
            ShowSubjectInfo();
        }

        private void ShowSubjectInfo()
        {
            label2.Visible = true;
            label3.Visible = true;
            label4.Visible = true;
            label5.Visible = true;
            label6.Visible = true;
            label7.Visible = true;
            label8.Visible = true;
            label9.Visible = true;
            label10.Visible = true;
            label11.Visible = true;
            label12.Visible = true;
            label13.Visible = true;
        }

        private void toolStripContainer1_ContentPanel_Load(object sender, EventArgs e)
        {

        }
    }
}
