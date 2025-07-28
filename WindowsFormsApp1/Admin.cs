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

namespace WindowsFormsApp1
{
    public partial class Admin : Form
    {
        private string loggedInUser;
        private object textBox2;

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
        }

        private void dataGridView1_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void button4_Click(object sender, EventArgs e)
        {
            LoadTeacherData();
            dataGridView1.Visible = true;
            chart1.Visible = false;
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
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Adding addForm = new Adding();
            addForm.ShowDialog();
            LoadStudentData();
        }
    }
}
