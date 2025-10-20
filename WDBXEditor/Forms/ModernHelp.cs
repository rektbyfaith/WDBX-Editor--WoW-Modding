using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using WDBXEditor.Common;

namespace WDBXEditor.Forms
{
    public partial class ModernHelp : Form
    {
        public ModernHelp()
        {
            InitializeComponent();
            ApplyModernTheme();
        }

        private void ApplyModernTheme()
        {
            // Apply dark theme to the form
            DarkTheme.ApplyTheme(this);
            
            // Apply modern styling to all panels
            ApplyPanelTheme(panelMain);
            ApplyPanelTheme(panelHeader);
            ApplyPanelTheme(panelContent);
            ApplyPanelTheme(panelFooter);
            
            // Apply modern styling to labels
            ApplyLabelTheme(lblTitle);
            ApplyLabelTheme(lblSubtitle);
            
            // Apply modern styling to buttons
            ApplyButtonTheme(btnClose);
            ApplyButtonTheme(btnOpenCHM);
            
            // Apply modern styling to listbox
            ApplyListBoxTheme(lstHelpTopics);
        }

        private void ApplyPanelTheme(Panel panel)
        {
            if (panel == null) return;
            
            panel.BackColor = panel == panelHeader || panel == panelFooter 
                ? DarkTheme.MenuBackground 
                : DarkTheme.Background;
        }

        private void ApplyLabelTheme(Label label)
        {
            if (label == null) return;
            
            label.ForeColor = label == lblTitle 
                ? Color.White 
                : Color.FromArgb(200, 200, 200);
        }

        private void ApplyButtonTheme(Button button)
        {
            if (button == null) return;
            
            button.BackColor = Color.FromArgb(100, 100, 100);
            button.ForeColor = Color.White;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.UseVisualStyleBackColor = false;
            
            // Add hover effects
            button.MouseEnter += (s, e) => {
                button.BackColor = Color.FromArgb(120, 120, 120);
            };
            
            button.MouseLeave += (s, e) => {
                button.BackColor = Color.FromArgb(100, 100, 100);
            };
        }

        private void ApplyListBoxTheme(ListBox listBox)
        {
            if (listBox == null) return;
            
            listBox.BackColor = DarkTheme.Surface;
            listBox.ForeColor = DarkTheme.Text;
            listBox.BorderStyle = BorderStyle.FixedSingle;
        }

        private void ModernHelp_Load(object sender, EventArgs e)
        {
            // Ensure all theming is applied
            ApplyModernTheme();
            
            // Populate help topics
            PopulateHelpTopics();
        }

        private void PopulateHelpTopics()
        {
            lstHelpTopics.Items.Clear();
            
            // Add help topics
            lstHelpTopics.Items.Add("📖 Getting Started");
            lstHelpTopics.Items.Add("🗂️ File Operations");
            lstHelpTopics.Items.Add("✏️ Data Editing");
            lstHelpTopics.Items.Add("🔍 Find & Replace");
            lstHelpTopics.Items.Add("📊 Data Grid Features");
            lstHelpTopics.Items.Add("📤 Import/Export");
            lstHelpTopics.Items.Add("🛠️ Tools & Utilities");
            lstHelpTopics.Items.Add("⚙️ Settings & Configuration");
            lstHelpTopics.Items.Add("❓ Troubleshooting");
            lstHelpTopics.Items.Add("📋 Keyboard Shortcuts");
        }

        private void lstHelpTopics_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lstHelpTopics.SelectedIndex >= 0)
            {
                string selectedTopic = lstHelpTopics.SelectedItem.ToString();
                DisplayHelpContent(selectedTopic);
            }
        }

        private void DisplayHelpContent(string topic)
        {
            // Clear previous content
            txtHelpContent.Clear();
            
            // Display content based on selected topic
            switch (topic)
            {
                case "📖 Getting Started":
                    txtHelpContent.Text = @"Welcome to WDBX Editor!

WDBX Editor is a powerful tool for viewing and editing World of Warcraft database files (DBC/DB2).

Getting Started:
• Use File > Open to load DBC/DB2 files
• Use the data grid to view and edit data
• Right-click for context menu options
• Use Ctrl+F to find specific data
• Use Ctrl+S to save your changes

The interface is designed to be intuitive and user-friendly while providing powerful database editing capabilities.";
                    break;
                    
                case "🗂️ File Operations":
                    txtHelpContent.Text = @"File Operations

Opening Files:
• File > Open File(s) - Load DBC/DB2 files
• File > Open from MPQ - Load from MPQ archives
• File > Open from CASC - Load from CASC archives

Saving Files:
• File > Save - Save current file
• File > Save As - Save with new name
• File > Save All - Save all open files

Recent Files:
• File > Recent Files - Quick access to recently opened files
• Automatically tracks last 10 files";
                    break;
                    
                case "✏️ Data Editing":
                    txtHelpContent.Text = @"Data Editing Features

Basic Editing:
• Click any cell to edit its value
• Press Enter to confirm changes
• Press Escape to cancel editing

Advanced Editing:
• Select multiple rows with Ctrl+Click
• Select ranges with Shift+Click
• Copy/Paste with Ctrl+C/Ctrl+V
• Delete rows with Delete key

Context Menu:
• Right-click for editing options
• Insert new rows
• Duplicate existing rows
• Delete selected rows";
                    break;
                    
                case "🔍 Find & Replace":
                    txtHelpContent.Text = @"Find & Replace

Finding Data:
• Press Ctrl+F to open Find dialog
• Search across all columns or specific columns
• Use case-sensitive or regex options

Replacing Data:
• Use Find & Replace dialog
• Replace single or multiple occurrences
• Preview changes before applying

Advanced Search:
• Use regular expressions for complex patterns
• Search in specific data types
• Filter results by column values";
                    break;
                    
                case "📊 Data Grid Features":
                    txtHelpContent.Text = @"Data Grid Features

Column Management:
• Use 'Columns Mode' dropdown to change view
• Use 'Columns' dropdown to filter columns
• Drag column headers to reorder
• Right-click headers for more options

Sorting & Filtering:
• Click column headers to sort
• Use filter controls to narrow results
• Save filter presets for reuse

Selection:
• Click to select single cells
• Drag to select ranges
• Ctrl+Click for multiple selections
• Shift+Click for range selections";
                    break;
                    
                case "📤 Import/Export":
                    txtHelpContent.Text = @"Import/Export Options

Export Formats:
• CSV - Comma-separated values
• SQL - Database scripts
• JSON - JavaScript Object Notation
• MPQ - MPQ archive format

Import Formats:
• CSV files with proper formatting
• SQL scripts from database
• Other DBC/DB2 files

Settings:
• Configure delimiter for CSV
• Set encoding for text files
• Choose compression for archives";
                    break;
                    
                case "🛠️ Tools & Utilities":
                    txtHelpContent.Text = @"Tools & Utilities

Definition Editor:
• Edit database definitions
• Modify column properties
• Create custom definitions

WotLK Item Fix:
• Fix item data for Wrath of the Lich King
• Automatically correct common issues

Player Location Recorder:
• Record player positions
• Export location data

Color Picker:
• Choose colors for data visualization
• Customize interface colors";
                    break;
                    
                case "⚙️ Settings & Configuration":
                    txtHelpContent.Text = @"Settings & Configuration

General Settings:
• Configure default file paths
• Set auto-save intervals
• Choose default file formats

Display Settings:
• Adjust grid appearance
• Configure column widths
• Set font preferences

Advanced Settings:
• Database connection settings
• Performance optimizations
• Debug options";
                    break;
                    
                case "❓ Troubleshooting":
                    txtHelpContent.Text = @"Troubleshooting

Common Issues:
• File won't open - Check file format and permissions
• Data not saving - Ensure file isn't read-only
• Slow performance - Try reducing data size

Error Messages:
• 'File not found' - Verify file path
• 'Access denied' - Run as administrator
• 'Invalid format' - Check file type

Getting Help:
• Check this help system
• Visit the project repository
• Contact the community";
                    break;
                    
                case "📋 Keyboard Shortcuts":
                    txtHelpContent.Text = @"Keyboard Shortcuts

File Operations:
• Ctrl+O - Open files
• Ctrl+S - Save file
• Ctrl+Shift+S - Save As
• Ctrl+W - Close file

Editing:
• Ctrl+C - Copy
• Ctrl+V - Paste
• Ctrl+X - Cut
• Delete - Delete selection
• Ctrl+A - Select All

Navigation:
• Ctrl+F - Find
• Ctrl+H - Find & Replace
• F3 - Find Next
• Escape - Cancel operation

General:
• F1 - Help
• Ctrl+Z - Undo (if available)
• Ctrl+Y - Redo (if available)";
                    break;
            }
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnOpenCHM_Click(object sender, EventArgs e)
        {
            // Open the original CHM help file
            try
            {
                string helpPath = System.IO.Path.Combine(
                    System.IO.Path.GetDirectoryName(Application.ExecutablePath), 
                    "Help.chm");
                
                if (System.IO.File.Exists(helpPath))
                {
                    System.Diagnostics.Process.Start(helpPath);
                }
                else
                {
                    MessageBox.Show("Help file not found. Please ensure Help.chm is in the application directory.", 
                        "Help File Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error opening help file: {ex.Message}", 
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}


