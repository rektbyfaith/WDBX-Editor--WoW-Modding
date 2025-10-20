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

namespace WDBXEditor
{
    public partial class About : Form
    {
        public About()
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
            ApplyLabelTheme(lblVersion);
            ApplyLabelTheme(lblCreator);
            ApplyLabelTheme(lblCredits);
            ApplyLabelTheme(lblThanks);
            ApplyLabelTheme(lblContribution);
            
            // Apply modern styling to button
            ApplyButtonTheme(btnClose);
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
            
            label.ForeColor = label == lblTitle || label == lblCreator 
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

        private void About_Load(object sender, EventArgs e)
        {
            // Ensure all theming is applied
            ApplyModernTheme();
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
