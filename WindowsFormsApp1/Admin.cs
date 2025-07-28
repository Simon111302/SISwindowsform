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
        }

        private void LoadStudentData()
        {
            string connectionString = "Server=LAB4-PC43\\LAB2PC45;Database=master;Integrated Security=True;";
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
            string connectionString = "Server=LAB4-PC43\\LAB2PC45;Database=master;Integrated Security=True;";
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
                MessageBox.Show("Error loading student data: " + ex.Message);
            }
        }

        private void LoadUserCountChart()
        {
            string connectionString = "
