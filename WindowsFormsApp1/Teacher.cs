using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.SqlClient;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace WindowsFormsApp1
{
    public partial class Teacher : Form
    {
        private string loggedInUser;
        public Teacher()
        {
            InitializeComponent();
        }

        public Teacher(string username)
        {
            InitializeComponent();
            loggedInUser = username;
            MessageBox.Show("Welcome, " + loggedInUser + "!");
        }

        private void Teacher_Load(object sender, EventArgs e)
        {
            LoadTeacherData();
        }

        private void LoadTeacherData()
        {
            
        }
    }
}
