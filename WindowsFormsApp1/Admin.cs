using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data.SqlClient;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ListView;
using System.Xml.Linq;
using System.Windows.Forms.VisualStyles;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ToolBar;

namespace WindowsFormsApp1
{
    public partial class Admin : Form
    {
        private string loggedInUser;

        public Admin(string username)
        {
            InitializeComponent();
            loggedInUser = username;
            MessageBox.Show("Welcome, " + loggedInUser + "!");
        }

        private void Admin_Load(object sender, EventArgs e)
        {
            chart1.Visible = false;
            dataGridView1.Visible = true;
            button2.Visible = false;
            button10.Visible = false;
            button8.Visible = false;
            button11.Visible = false;
            button9.Visible = false;
            button12.Visible = false;

        }

        private void LoadStudentData()
        {
            string connectionString = "Server=laptop-k7kacstt;Database=master;Integrated Security=True;";
            string query = "SELECT * FROM Student";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dataGridView1.DataSource = dt;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading student data: " + ex.Message);
            }
        }

        private void LoadTeacherData()
        {
            string connectionString = "Server=laptop-k7kacstt;Database=master;Integrated Security=True;";
            string query = "SELECT * FROM Teacher";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlDataAdapter adapter = new SqlDataAdapter(query, conn))
                    {
                        button1.Visible = false;
                        DataTable dt = new DataTable();
                        adapter.Fill(dt);
                        dataGridView1.DataSource = dt;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading teacher data: " + ex.Message);
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Form1 loginForm = new Form1();
            loginForm.Show();
            this.Close();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            LoadStudentData();
            dataGridView1.Visible = true;
            chart1.Visible = false;
            button2.Visible = true;
            button10.Visible = false;
            button8.Visible = true;
            button11.Visible = false;
            button9.Visible = true;
            button12.Visible = false;
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void button4_Click(object sender, EventArgs e)
        {
            LoadTeacherData();
            dataGridView1.Visible = true;
            chart1.Visible = false;
            button2.Visible = false;
            button10.Visible = true;
            button8.Visible = false;
            button11.Visible = true;
            button9.Visible = false;
            button12.Visible = true;
        }

        private void panel2_Paint(object sender, PaintEventArgs e)
        {

        }

        private void LoadUserCountChart1()
        {
            string connectionString = "Server=laptop-k7kacstt;Database=master;Integrated Security=True;";
            string query = "SELECT COUNT(*) AS UserCount, role_id FROM user_login GROUP BY role_id";
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        SqlDataReader reader = cmd.ExecuteReader();
                        chart1.Series.Clear();
                        chart1.Series.Add("User Count");
                        chart1.Series["User Count"].ChartType = SeriesChartType.Column;
                        while (reader.Read())
                        {
                            int userCount = reader.GetInt32(0);
                            int roleId = reader.GetInt32(1);
                            chart1.Series["User Count"].Points.AddXY(roleId, userCount);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading user count data: " + ex.Message);
            }
        }
        private void DASHBOARD_Click(object sender, EventArgs e)
        {
            LoadUserCountChart1();
            chart1.Visible = true;
            dataGridView1.Visible = false;
            button2.Visible = false;
            button10.Visible = false;
            button8.Visible = false;
            button11.Visible = false;
            button9.Visible = false;
            button1.Visible = false;
            button12.Visible = false;
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Adding addForm = new Adding();
            addForm.ShowDialog();
            LoadStudentData();
        }

        private void button10_Click(object sender, EventArgs e)
        {
            AddingTeach addForm = new AddingTeach();
            addForm.ShowDialog();
            LoadTeacherData();
        }
        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void button8_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {

                string columnName = "student_id";


                int selectedId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells[columnName].Value);

                // Confirm deletion
                DialogResult result = MessageBox.Show("Are you sure you want to delete this record?", "Confirm Delete", MessageBoxButtons.YesNo);
                if (result == DialogResult.Yes)
                {
                    string connectionString = "Server=laptop-k7kacstt;Database=master;Integrated Security=True;";
                    string tableName = "student";

                    string deleteQuery = $"DELETE FROM {tableName} WHERE {columnName} = @Id";

                    try
                    {
                        using (SqlConnection conn = new SqlConnection(connectionString))
                        {
                            conn.Open();
                            using (SqlCommand cmd = new SqlCommand(deleteQuery, conn))
                            {
                                cmd.Parameters.AddWithValue("@Id", selectedId);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        MessageBox.Show("Record deleted successfully!");
                        LoadStudentData();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error deleting record: " + ex.Message);
                    }
                }
            }
            else
            {
                MessageBox.Show("Please select a row to delete.");
            }
        }

        private void button11_Click(object sender, EventArgs e)
        {
            string teacher_id = "teacher_id";
            int selectedId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells[teacher_id].Value);

            DialogResult confirm = MessageBox.Show("Are you sure you want to delete this teacher?",
                                                   "Confirm Delete", MessageBoxButtons.YesNo);
            if (confirm != DialogResult.Yes)
                return;

            string connectionString = "Server=laptop-k7kacstt;Database=master;Integrated Security=True;";
            string query = "DELETE FROM Teacher WHERE teacher_id = @Id";

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    conn.Open();
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Id", selectedId);
                        cmd.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Teacher deleted successfully.");
                LoadTeacherData(); 
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private void button5_Click(object sender, EventArgs e)
        {

        }

        private void button9_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                if (dataGridView1.SelectedRows.Count > 0)
                {
                    int selectedId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["student_id"].Value);

                    string connectionString = "Server=laptop-k7kacstt;Database=master;Integrated Security=True;";
                    string query = "SELECT student_id, first_name, last_name, email, phone, address, gender, status, date_of_birth, enrollment_date FROM student WHERE student_id = @Id";

                    Dictionary<string, object> studentData = new Dictionary<string, object>();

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
                                        studentData["student_id"] = reader["student_id"];
                                        studentData["first_name"] = reader["first_name"];
                                        studentData["last_name"] = reader["last_name"];
                                        studentData["email"] = reader["email"];
                                        studentData["phone"] = reader["phone"];
                                        studentData["address"] = reader["address"];
                                        studentData["gender"] = reader["gender"];
                                        studentData["status"] = reader["status"];
                                        studentData["birthday"] = reader["date_of_birth"]; 
                                        studentData["enrollment_date"] = reader["enrollment_date"];
                                    }
                                    else
                                    {
                                        MessageBox.Show("Student not found.");
                                        return;
                                    }
                                }
                            }
                        }

                        Adding updateForm = new Adding(studentData);
                        updateForm.ShowDialog();

                        LoadStudentData();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error loading student data: " + ex.Message);
                    }
                }
                else
                {
                    MessageBox.Show("Please select a student to update.");
                }
            }
        }

        private void button12_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count > 0)
            {
                int selectedId = Convert.ToInt32(dataGridView1.SelectedRows[0].Cells["teacher_id"].Value);

                string connectionString = "Server=laptop-k7kacstt;Database=master;Integrated Security=True;";
                string query = "SELECT teacher_id, first_name, last_name, email, phone, hire_date, department, specialization, status, role_id FROM Teacher WHERE teacher_id = @Id";

                Dictionary<string, object> teacherData = new Dictionary<string, object>();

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
                                    teacherData["teacher_id"] = reader["teacher_id"];
                                    teacherData["first_name"] = reader["first_name"];
                                    teacherData["last_name"] = reader["last_name"];
                                    teacherData["email"] = reader["email"];
                                    teacherData["phone"] = reader["phone"];
                                    teacherData["hire_date"] = reader["hire_date"];
                                    teacherData["department"] = reader["department"];
                                    teacherData["specialization"] = reader["specialization"];
                                    teacherData["status"] = reader["status"];
                                    teacherData["role_id"] = reader["role_id"];
                                }
                                else
                                {
                                    MessageBox.Show("Teacher not found.");
                                    return;
                                }
                            }
                        }
                    }

                    AddingTeach updateForm = new AddingTeach(teacherData);
                    updateForm.ShowDialog();

                    LoadTeacherData();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error loading teacher data: " + ex.Message);
                }
            }
            else
            {
                MessageBox.Show("Please select a teacher to update.");
            }
        }
    }
}

