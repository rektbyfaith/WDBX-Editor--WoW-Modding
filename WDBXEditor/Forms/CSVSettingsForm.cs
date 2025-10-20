using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using WDBXEditor.Common;

namespace WDBXEditor.Forms
{
    /// <summary>
    /// Settings form for CSV viewer configuration
    /// </summary>
    public partial class CSVSettingsForm : Form
    {
        public char Delimiter { get; set; } = ',';
        public bool HasHeader { get; set; } = true;

        public CSVSettingsForm()
        {
            InitializeComponent();
            
            // Apply dark theme
            DarkTheme.ApplyTheme(this);
            DarkTheme.ForceWhiteText(this);
            
            // Initialize controls
            InitializeControls();
        }

        private void InitializeControls()
        {
            // Set default values
            txtDelimiter.Text = Delimiter.ToString();
            chkHasHeader.Checked = HasHeader;
            
            // Update delimiter description
            UpdateDelimiterDescription();
        }

        private void UpdateDelimiterDescription()
        {
            string description = Delimiter switch
            {
                ',' => "Comma (,) - Standard CSV format",
                ';' => "Semicolon (;) - European CSV format",
                '\t' => "Tab - Tab-separated values (TSV)",
                '|' => "Pipe (|) - Pipe-separated values",
                _ => "Custom delimiter"
            };
            
            lblDelimiterDescription.Text = description;
        }

        private void txtDelimiter_TextChanged(object sender, EventArgs e)
        {
            if (txtDelimiter.Text.Length > 0)
            {
                Delimiter = txtDelimiter.Text[0];
                UpdateDelimiterDescription();
            }
        }

        private void chkHasHeader_CheckedChanged(object sender, EventArgs e)
        {
            HasHeader = chkHasHeader.Checked;
        }

        private void btnOK_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtDelimiter.Text))
            {
                MessageBox.Show("Please enter a delimiter character.", "Invalid Input", 
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtDelimiter.Focus();
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void btnDetect_Click(object sender, EventArgs e)
        {
            using (var openDialog = new OpenFileDialog())
            {
                openDialog.Filter = "CSV files (*.csv)|*.csv|Text files (*.txt)|*.txt|All files (*.*)|*.*";
                openDialog.Title = "Select CSV file to detect delimiter";
                
                if (openDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        char detectedDelimiter = DetectDelimiter(openDialog.FileName);
                        txtDelimiter.Text = detectedDelimiter.ToString();
                        UpdateDelimiterDescription();
                        
                        MessageBox.Show($"Detected delimiter: '{detectedDelimiter}'", "Delimiter Detection", 
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error detecting delimiter: {ex.Message}", "Error", 
                            MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private char DetectDelimiter(string filePath)
        {
            using (var reader = new System.IO.StreamReader(filePath))
            {
                string firstLine = reader.ReadLine();
                if (string.IsNullOrEmpty(firstLine))
                    return ',';

                // Count occurrences of common delimiters
                var delimiterCounts = new[]
                {
                    new { Delimiter = ',', Count = firstLine.Count(c => c == ',') },
                    new { Delimiter = ';', Count = firstLine.Count(c => c == ';') },
                    new { Delimiter = '\t', Count = firstLine.Count(c => c == '\t') },
                    new { Delimiter = '|', Count = firstLine.Count(c => c == '|') }
                };

                return delimiterCounts.OrderByDescending(d => d.Count).First().Delimiter;
            }
        }
    }
}
