using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using Org.BouncyCastle.Utilities;
using System.Configuration;

namespace WindowsFormsApp1
{
    public partial class SubjectSelect : Form
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["SchoolDb"].ConnectionString;
        public TimeSpan SelectedStartTime { get; private set; } 
        public TimeSpan SelectedEndTime { get; private set; }
        private DateTimePicker startTimePicker; 
        private DateTimePicker endTimePicker;
        public int SelectedSubjectId { get; private set; }
        public int SelectedIndex { get; private set; }
        private bool isStudentAssignment;
        public SubjectSelect(DataTable data, string title, bool isStudentAssignment = false)
        {
            InitializeComponent();
            this.Text = title;
            this.isStudentAssignment = isStudentAssignment;

            // Use your existing label1
            label1.Text = isStudentAssignment ? "Select Subject and Teacher:" : "Select Subject:";

            // Use your existing comboBox1
            comboBox1.DataSource = data;
            if (isStudentAssignment)
            {
                comboBox1.DisplayMember = "display_text";
                comboBox1.ValueMember = "subject_id";
            }
            else
            {
                comboBox1.DisplayMember = "subject_name";
                comboBox1.ValueMember = "subject_id";
            }
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;

            // Add time pickers for schedule selection
            dateTimePicker1.Format = DateTimePickerFormat.Time;
            dateTimePicker1.ShowUpDown = true;
            dateTimePicker1.Value = DateTime.Today.AddHours(7);

            dateTimePicker2.Format = DateTimePickerFormat.Time;
            dateTimePicker2.ShowUpDown = true;
            dateTimePicker2.Value = DateTime.Today.AddHours(8);

            // For students, pickers will be disabled when schedule loads
            // For teachers, pickers are enabled by default
            dateTimePicker1.Enabled = !isStudentAssignment;
            dateTimePicker2.Enabled = !isStudentAssignment;

            comboBox1.SelectedIndexChanged += ComboBox1_SelectedIndexChanged;
        }

        private void ComboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Load schedule for both teacher and student
            if (comboBox1.SelectedItem is DataRowView selectedRow)
            {
                if (selectedRow.Row.Table.Columns.Contains("subject_id"))
                {
                    int subjectId = Convert.ToInt32(selectedRow["subject_id"]);
                    LoadScheduleFromDatabase(subjectId);
                }
            }
        }


        private void LoadScheduleFromDatabase(int subjectId)
        {
            string query = @"SELECT start_time, end_time 
                     FROM dbo.SubjectSchedule 
                     WHERE subject_id = @SubjectId";

            try
            {
                using (System.Data.SqlClient.SqlConnection conn = new System.Data.SqlClient.SqlConnection(connectionString))
                using (System.Data.SqlClient.SqlCommand cmd = new System.Data.SqlClient.SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SubjectId", subjectId);

                    conn.Open();
                    using (System.Data.SqlClient.SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            // Schedule found - load times into DateTimePickers
                            TimeSpan startTime = (TimeSpan)reader["start_time"];
                            TimeSpan endTime = (TimeSpan)reader["end_time"];

                            // Update DateTimePicker values
                            dateTimePicker1.Value = DateTime.Today.Add(startTime);
                            dateTimePicker2.Value = DateTime.Today.Add(endTime);

                            // Store for later use
                            SelectedStartTime = startTime;
                            SelectedEndTime = endTime;

                            // For students, disable the pickers (read-only)
                            if (isStudentAssignment)
                            {
                                dateTimePicker1.Enabled = false;
                                dateTimePicker2.Enabled = false;
                            }
                        }
                        else
                        {
                            // No schedule found
                            if (isStudentAssignment)
                            {
                                MessageBox.Show("No schedule set for this subject yet. Please contact your teacher.");
                                dateTimePicker1.Enabled = false;
                                dateTimePicker2.Enabled = false;
                            }
                            else
                            {
                                // Teacher can set new schedule
                                dateTimePicker1.Value = DateTime.Today.AddHours(7);
                                dateTimePicker2.Value = DateTime.Today.AddHours(8);
                                dateTimePicker1.Enabled = true;
                                dateTimePicker2.Enabled = true;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading schedule: {ex.Message}");
            }
        }
        private void label1_Click(object sender, EventArgs e)
        {

        }
     

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (comboBox1.SelectedValue != null)
            {
                if (dateTimePicker2.Value.TimeOfDay <= dateTimePicker1.Value.TimeOfDay)
                {
                    MessageBox.Show("End time must be after start time.");
                    return;
                }

                SelectedSubjectId = Convert.ToInt32(comboBox1.SelectedValue);
                SelectedIndex = comboBox1.SelectedIndex;
                SelectedStartTime = dateTimePicker1.Value.TimeOfDay;
                SelectedEndTime = dateTimePicker2.Value.TimeOfDay;

                // Validate: Check if student changed the time
                if (isStudentAssignment)  // ← Add this condition
                {
                    if (!ValidateScheduleTime())
                    {
                        MessageBox.Show("You cannot change the schedule time set by the teacher!\nPlease use the time shown.");
                        return;
                    }
                }

                SaveScheduleToDatabase();
            }
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private bool ValidateScheduleTime()
        {
            string query = @"SELECT start_time, end_time 
                     FROM dbo.SubjectSchedule 
                     WHERE subject_id = @SubjectId";

            try
            {
                using (System.Data.SqlClient.SqlConnection conn = new System.Data.SqlClient.SqlConnection(connectionString))
                using (System.Data.SqlClient.SqlCommand cmd = new System.Data.SqlClient.SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SubjectId", SelectedSubjectId);

                    conn.Open();
                    using (System.Data.SqlClient.SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            TimeSpan dbStartTime = (TimeSpan)reader["start_time"];
                            TimeSpan dbEndTime = (TimeSpan)reader["end_time"];

                            // Compare selected time with database time
                            if (SelectedStartTime != dbStartTime || SelectedEndTime != dbEndTime)
                            {
                                return false;
                            }
                            else
                            {
                                return true;
                            }
                        }
                        else
                        {
                            if (isStudentAssignment)
                            {
                                MessageBox.Show("No schedule set for this subject yet. Please contact your teacher.");
                                return false;
                            }
                            else
                            {
                                return true;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error validating schedule: {ex.Message}");
                return false;
            }
        }
        private void SaveScheduleToDatabase()
        {
            string query = @"INSERT INTO dbo.SubjectSchedule (subject_id, start_time, end_time) 
                     VALUES (@SubjectId, @StartTime, @EndTime)";

            try
            {
                using (System.Data.SqlClient.SqlConnection conn = new System.Data.SqlClient.SqlConnection(connectionString))
                using (System.Data.SqlClient.SqlCommand cmd = new System.Data.SqlClient.SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SubjectId", SelectedSubjectId);
                    cmd.Parameters.AddWithValue("@StartTime", SelectedStartTime);
                    cmd.Parameters.AddWithValue("@EndTime", SelectedEndTime);

                    conn.Open();
                    cmd.ExecuteNonQuery();

                    MessageBox.Show($"Schedule saved successfully!\nTime: {SelectedStartTime:hh\\:mm} - {SelectedEndTime:hh\\:mm}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving schedule: {ex.Message}");
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void SubjectSelect_Load(object sender, EventArgs e)
        {

        }
    }
}
