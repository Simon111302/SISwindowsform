using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using CrystalDecisions.CrystalReports.Engine;
using CrystalDecisions.Windows.Forms;

namespace WindowsFormsApp1
{
    public partial class rpt : Form
    {
        public rpt()
        {
            InitializeComponent();
        }

        // Keep this method exactly as you have it
        public static void ShowReport(string reportFileName, DataTable data, string reportTitle)
        {
            try
            {
                ReportDocument crystalReport = new ReportDocument();
                string reportPath = System.IO.Path.Combine(Application.StartupPath, reportFileName);

                if (!System.IO.File.Exists(reportPath))
                {
                    MessageBox.Show($"Crystal Report file not found: {reportFileName}");
                    return;
                }

                crystalReport.Load(reportPath);
                crystalReport.SetDataSource(data);

                Form reportForm = new Form();
                CrystalReportViewer reportViewer = new CrystalReportViewer();

                reportViewer.ReportSource = crystalReport;
                reportViewer.Dock = DockStyle.Fill;
                reportViewer.ShowRefreshButton = true;
                reportViewer.ShowPrintButton = true;
                reportViewer.ShowExportButton = true;

                reportForm.Text = reportTitle;
                reportForm.WindowState = FormWindowState.Maximized;
                reportForm.Controls.Add(reportViewer);
                reportForm.StartPosition = FormStartPosition.CenterScreen;

                reportForm.ShowDialog();

                crystalReport.Close();
                crystalReport.Dispose();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error displaying Crystal Report: {ex.Message}", "Report Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

        }
    }
}
