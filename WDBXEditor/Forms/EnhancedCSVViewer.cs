using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using WDBXEditor.Common;

namespace WDBXEditor.Forms
{
    /// <summary>
    /// Enhanced CSV viewer with dark theme and improved functionality
    /// </summary>
    public partial class EnhancedCSVViewer : Form
    {
        private DataTable csvData;
        private string filePath;
        private bool hasHeader;
        private char delimiter;

        public EnhancedCSVViewer()
        {
            InitializeComponent();
            
            // Apply dark theme
            DarkTheme.ApplyTheme(this);
            DarkTheme.ForceWhiteText(this);
            
            // Initialize with default settings
            hasHeader = true;
            delimiter = ',';
        }

        public void LoadCSVFile(string filePath)
        {
            this.filePath = filePath;
            this.Text = $"CSV Viewer - {Path.GetFileName(filePath)}";
            
            // Auto-detect delimiter
            delimiter = DetectDelimiter(filePath);
            
            // Load the CSV data
            LoadCSVData();
        }

        private char DetectDelimiter(string filePath)
        {
            using (var reader = new StreamReader(filePath))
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

        private void LoadCSVData()
        {
            try
            {
                csvData = new DataTable();
                
                using (var reader = new StreamReader(filePath, Encoding.UTF8))
                {
                    string line;
                    bool isFirstLine = true;
                    
                    while ((line = reader.ReadLine()) != null)
                    {
                        string[] values = ParseCSVLine(line);
                        
                        if (isFirstLine)
                        {
                            if (hasHeader)
                            {
                                // Create columns from header
                                for (int i = 0; i < values.Length; i++)
                                {
                                    string columnName = values[i].Trim();
                                    if (string.IsNullOrEmpty(columnName))
                                        columnName = $"Column{i + 1}";
                                    
                                    csvData.Columns.Add(columnName, typeof(string));
                                }
                            }
                            else
                            {
                                // Create generic column names
                                for (int i = 0; i < values.Length; i++)
                                {
                                    csvData.Columns.Add($"Column{i + 1}", typeof(string));
                                }
                                
                                // Add the first row
                                csvData.Rows.Add(values);
                            }
                            isFirstLine = false;
                        }
                        else
                        {
                            csvData.Rows.Add(values);
                        }
                    }
                }
                
                // Bind to DataGridView
                dataGridView.DataSource = csvData;
                
                // Update statistics
                UpdateStatistics();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading CSV file: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string[] ParseCSVLine(string line)
        {
            var result = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;
            
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        // Escaped quote
                        current.Append('"');
                        i++; // Skip next quote
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == delimiter && !inQuotes)
                {
                    result.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.Append(c);
                }
            }
            
            result.Add(current.ToString());
            return result.ToArray();
        }

        private void UpdateStatistics()
        {
            if (csvData != null)
            {
                lblRowCount.Text = $"Rows: {csvData.Rows.Count:N0}";
                lblColumnCount.Text = $"Columns: {csvData.Columns.Count}";
                lblDelimiter.Text = $"Delimiter: '{delimiter}'";
            }
        }

        private void btnExport_Click(object sender, EventArgs e)
        {
            using (var saveDialog = new SaveFileDialog())
            {
                saveDialog.Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*";
                saveDialog.FileName = Path.GetFileNameWithoutExtension(filePath) + "_exported.csv";
                
                if (saveDialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        ExportToCSV(saveDialog.FileName);
                        MessageBox.Show("CSV exported successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error exporting CSV: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void ExportToCSV(string filePath)
        {
            using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
            {
                // Write header
                if (hasHeader)
                {
                    writer.WriteLine(string.Join(delimiter.ToString(), csvData.Columns.Cast<DataColumn>().Select(c => $"\"{c.ColumnName}\"")));
                }
                
                // Write data rows
                foreach (DataRow row in csvData.Rows)
                {
                    var values = row.ItemArray.Select(v => $"\"{v}\"");
                    writer.WriteLine(string.Join(delimiter.ToString(), values));
                }
            }
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
            {
                LoadCSVData();
            }
        }

        private void btnSettings_Click(object sender, EventArgs e)
        {
            using (var settingsForm = new CSVSettingsForm())
            {
                settingsForm.Delimiter = delimiter;
                settingsForm.HasHeader = hasHeader;
                
                if (settingsForm.ShowDialog() == DialogResult.OK)
                {
                    delimiter = settingsForm.Delimiter;
                    hasHeader = settingsForm.HasHeader;
                    LoadCSVData();
                }
            }
        }

        private void dataGridView_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            // Mark as modified
            this.Text = this.Text.TrimEnd('*') + "*";
        }

        private void EnhancedCSVViewer_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (this.Text.EndsWith("*"))
            {
                var result = MessageBox.Show("You have unsaved changes. Do you want to save before closing?", 
                    "Unsaved Changes", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
                
                if (result == DialogResult.Yes)
                {
                    btnExport_Click(null, null);
                }
                else if (result == DialogResult.Cancel)
                {
                    e.Cancel = true;
                }
            }
        }
    }
}
