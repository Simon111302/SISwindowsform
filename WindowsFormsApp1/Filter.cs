using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;

using System.Threading.Tasks;
using System.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class Filter : Form
    {
        private DataTable studentsData;
        public int SelectedSubjectId { get; private set; }
        public string SelectedSubjectName { get; private set; }
        private static int lastSelectedSubjectId = -1;
        private static string lastSelectedSubjectName = string.Empty;
        private bool isSubjectMode = false;
        public string SelectedGender { get; private set; }
        public int SelectedTeacherId { get; private set; }
        public string SelectedTeacherName { get; private set; }
        private static int lastSelectedTeacherId = -1;
        private static string lastSelectedTeacherName = string.Empty;
        private bool isTeacherMode = false;
        public Filter()
        {
            InitializeComponent();
            SetupForGenderSelection();
            this.DialogResult = DialogResult.None;
            SelectedSubjectId = 0;
            SelectedSubjectName = string.Empty;
            SelectedTeacherId = 0;        // ✅ Add this
            SelectedTeacherName = string.Empty;
            SelectedGender = string.Empty;
        }
        public Filter(DataTable data = null, string mode = "student")
        {
            InitializeComponent();
            // Reset form state
            this.DialogResult = DialogResult.None;
            SelectedSubjectId = 0;
            SelectedSubjectName = string.Empty;
            SelectedTeacherId = 0;        // ✅ Add this
            SelectedTeacherName = string.Empty;
            SelectedGender = string.Empty;

            if (button3 != null)
                button3.DialogResult = DialogResult.None;

            if (mode == "subject")
            {
                SetupForSubjectSelection(data);
                this.AcceptButton = button3;  // Enter key triggers save
                                              // FIX: Set focus properly using timer to avoid focus conflicts
                Timer focusTimer = new Timer();
                focusTimer.Interval = 100;
                focusTimer.Tick += (s, e) =>
                {
                    ComboBox comboBox2 = FindControlInContainer(toolStripContainer2, "comboBox2") as ComboBox;
                    if (comboBox2 != null)
                    {
                        this.ActiveControl = comboBox2;
                        comboBox2.Focus();
                    }
                    focusTimer.Stop();
                    focusTimer.Dispose();
                };
                focusTimer.Start();
            }
            else if (mode == "teacher") 
            {
                SetupForTeacherSelection(data);
                this.AcceptButton = button3;
                Timer focusTimer = new Timer();
                focusTimer.Interval = 100;
                focusTimer.Tick += (s, e) =>
                {
                    ComboBox comboBox1 = FindControlInContainer(toolStripContainer2, "comboBox2") as ComboBox;
                    if (comboBox1 != null)
                    {
                        this.ActiveControl = comboBox1;
                        comboBox1.Focus();
                    }
                    focusTimer.Stop();
                    focusTimer.Dispose();
                };
                focusTimer.Start();
            }
            else if (mode == "gender")
            {
                SetupForGenderSelection();
                this.AcceptButton = button1;
            }
            this.CancelButton = button2;
        }

        private void SetupForSubjectSelection(DataTable data)
        {
            if (toolStripContainer1 != null) toolStripContainer1.Visible = false;
            if (toolStripContainer2 != null) toolStripContainer2.Visible = true;

            if (data != null)
            {
                studentsData = data;
                isSubjectMode = true;
                isTeacherMode = false;

                ComboBox comboBox1 = FindControlInContainer(toolStripContainer2, "comboBox1") as ComboBox;
                ComboBox comboBox2 = FindControlInContainer(toolStripContainer2, "comboBox2") as ComboBox;

                if (comboBox1 != null) comboBox1.Visible = false;  // Hide teacher comboBox

                if (comboBox2 != null)
                {
                    comboBox2.SelectionChangeCommitted -= ComboBox2_SelectionChangeCommitted_Subject;
                    comboBox2.KeyDown -= ComboBox2_KeyDown_Subject;
                    comboBox2.Visible = true;  // Show subject comboBox
                    comboBox2.DisplayMember = "subject_name";
                    comboBox2.ValueMember = "subject_id";
                    comboBox2.DataSource = data;
                    comboBox2.DropDownStyle = ComboBoxStyle.DropDownList;

                    if (lastSelectedSubjectId > -1)
                    {
                        comboBox2.SelectedValue = lastSelectedSubjectId;
                    }

                    comboBox2.SelectionChangeCommitted += ComboBox2_SelectionChangeCommitted_Subject;
                    comboBox2.KeyDown += ComboBox2_KeyDown_Subject;
                }
            }
            else
            {
                isSubjectMode = true;
                isTeacherMode = false;
                this.AcceptButton = button3;
            }
        }
        private void SetupForTeacherSelection(DataTable data)
        {
            if (toolStripContainer1 != null) toolStripContainer1.Visible = false;
            if (toolStripContainer2 != null) toolStripContainer2.Visible = true;

            if (data != null)
            {
                studentsData = data;
                isSubjectMode = false;
                isTeacherMode = true;

                // ✅ Hide comboBox2, show comboBox1 for teachers
                ComboBox comboBox1 = FindControlInContainer(toolStripContainer2, "comboBox1") as ComboBox;
                ComboBox comboBox2 = FindControlInContainer(toolStripContainer2, "comboBox2") as ComboBox;

                if (comboBox2 != null) comboBox2.Visible = false;  // Hide subject comboBox

                if (comboBox1 != null)
                {
                    comboBox1.SelectionChangeCommitted -= ComboBox1_SelectionChangeCommitted_Teacher;
                    comboBox1.KeyDown -= ComboBox1_KeyDown_Teacher;
                    comboBox1.Visible = true;  // Show teacher comboBox
                    comboBox1.DisplayMember = "teacher_name";
                    comboBox1.ValueMember = "teacher_id";
                    comboBox1.DataSource = data;
                    comboBox1.DropDownStyle = ComboBoxStyle.DropDownList;

                    if (lastSelectedTeacherId > -1)
                    {
                        comboBox1.SelectedValue = lastSelectedTeacherId;
                    }

                    comboBox1.SelectionChangeCommitted += ComboBox1_SelectionChangeCommitted_Teacher;
                    comboBox1.KeyDown += ComboBox1_KeyDown_Teacher;
                }
            }
            else
            {
                isSubjectMode = false;
                isTeacherMode = true;
                this.AcceptButton = button3;
            }
        }
        private void ComboBox2_SelectionChangeCommitted_Subject(object sender, EventArgs e)
        {
            ComboBox comboBox2 = sender as ComboBox;
            if (comboBox2?.SelectedItem is DataRowView selectedRow)
            {
                // Check which columns exist in the DataTable
                if (selectedRow.Row.Table.Columns.Contains("subject_id"))
                {
                    // Real subject data
                    SelectedSubjectId = Convert.ToInt32(selectedRow["subject_id"]);
                    SelectedSubjectName = selectedRow["subject_name"].ToString();
                }
                else if (selectedRow.Row.Table.Columns.Contains("student_id"))
                {
                    // Student data disguised as subject (for course assignment)
                    SelectedSubjectId = Convert.ToInt32(selectedRow["student_id"]);
                    SelectedSubjectName = selectedRow["subject_name"].ToString();
                }
            }
        }


        private void ComboBox2_KeyDown_Subject(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                button3_Click(sender, e);
                e.Handled = true;
            }
        }
        private void ComboBox1_SelectionChangeCommitted_Teacher(object sender, EventArgs e)
        {
            ComboBox comboBox1 = sender as ComboBox;
            if (comboBox1?.SelectedItem is DataRowView selectedRow)
            {
                SelectedTeacherId = Convert.ToInt32(selectedRow["teacher_id"]);
                SelectedTeacherName = selectedRow["teacher_name"].ToString();
            }
        }

        private void ComboBox1_KeyDown_Teacher(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                button3_Click(sender, e);
                e.Handled = true;
            }
        }
        private void SetupForGenderSelection()
        {
            // Show gender container - hide student container
            if (toolStripContainer2 != null) toolStripContainer2.Visible = false;  // Hide CHOOSE STUDENT
            if (toolStripContainer1 != null) toolStripContainer1.Visible = true;   // Show CHOOSE GENDER

            // Make sure radio buttons in toolStripContainer1 are visible
            RadioButton rb1 = FindControlInContainer(toolStripContainer1, "radioButton1") as RadioButton;
            RadioButton rb2 = FindControlInContainer(toolStripContainer1, "radioButton2") as RadioButton;
            RadioButton rb3 = FindControlInContainer(toolStripContainer1, "radioButton3") as RadioButton;

            if (rb1 != null) rb1.Visible = true;  // ALL
            if (rb2 != null) rb2.Visible = true;  // MALE  
            if (rb3 != null) rb3.Visible = true;  // FEMALE
        }
        private Control FindControlInContainer(ToolStripContainer container, string controlName)
        {
            if (container == null) return null;
            return FindControlRecursive(container.ContentPanel, controlName);
        }

        private Control FindControlRecursive(Control parent, string controlName)
        {
            if (parent.Name == controlName)
                return parent;
            foreach (Control child in parent.Controls)
            {
                Control found = FindControlRecursive(child, controlName);
                if (found != null)
                    return found;
            }
            return null;
        }



        private void radioButton2_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void button2_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (radioButton1.Checked) // ALL
            {
                SelectedGender = "All";
            }
            else if (radioButton2.Checked) // MALE
            {
                SelectedGender = "M";
            }
            else if (radioButton3.Checked) // FEMALE
            {
                SelectedGender = "F";
            }
            else
            {
                MessageBox.Show("Please select a gender option.");
                return;
            }

            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            if (isSubjectMode)
            {
                ComboBox comboBox2 = FindControlInContainer(toolStripContainer2, "comboBox2") as ComboBox;
                if (comboBox2 != null && comboBox2.SelectedItem != null)
                {
                    if (comboBox2.SelectedItem is DataRowView selectedRow)
                    {
                        // Check which columns exist
                        if (selectedRow.Row.Table.Columns.Contains("subject_id"))
                        {
                            SelectedSubjectId = Convert.ToInt32(selectedRow["subject_id"]);
                            SelectedSubjectName = selectedRow["subject_name"].ToString();
                        }
                        else if (selectedRow.Row.Table.Columns.Contains("student_id"))
                        {
                            SelectedSubjectId = Convert.ToInt32(selectedRow["student_id"]);
                            SelectedSubjectName = selectedRow["subject_name"].ToString();
                        }

                        lastSelectedSubjectId = SelectedSubjectId;
                        lastSelectedSubjectName = SelectedSubjectName;
                    }
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                    return;
                }
                else
                {
                    MessageBox.Show("Please select a subject from the dropdown.");
                    return;
                }
            }
            else if (isTeacherMode)
            {
                // Keep existing teacher code
                ComboBox comboBox1 = FindControlInContainer(toolStripContainer2, "comboBox1") as ComboBox;
                if (comboBox1 != null && comboBox1.SelectedItem != null)
                {
                    if (comboBox1.SelectedItem is DataRowView selectedRow)
                    {
                        SelectedTeacherId = Convert.ToInt32(selectedRow["teacher_id"]);
                        SelectedTeacherName = selectedRow["teacher_name"].ToString();
                        lastSelectedTeacherId = SelectedTeacherId;
                        lastSelectedTeacherName = SelectedTeacherName;
                    }
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                    return;
                }
                else
                {
                    MessageBox.Show("Please select a teacher from the dropdown.");
                    return;
                }
            }
            else
            {
                MessageBox.Show("This button is for subject/teacher selection only.");
            }
        }
        private void toolStripContainer2_ContentPanel_Load(object sender, EventArgs e)
        {

        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {

        }
    }
}
