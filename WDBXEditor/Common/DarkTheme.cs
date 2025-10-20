using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WDBXEditor.Common
{
    public static class DarkTheme
    {
        public static readonly Color Background = Color.FromArgb(32, 32, 32);
        public static readonly Color Surface = Color.FromArgb(45, 45, 45);
        public static readonly Color SurfaceVariant = Color.FromArgb(55, 55, 55);
        public static readonly Color Primary = Color.FromArgb(0, 120, 215);
        public static readonly Color PrimaryVariant = Color.FromArgb(0, 100, 180);
        public static readonly Color Secondary = Color.FromArgb(107, 107, 107);
        public static readonly Color Accent = Color.FromArgb(255, 185, 0);
        public static readonly Color Text = Color.FromArgb(255, 255, 255);
        public static readonly Color TextSecondary = Color.FromArgb(200, 200, 200);
        public static readonly Color TextDisabled = Color.FromArgb(120, 120, 120);
        public static readonly Color Border = Color.FromArgb(70, 70, 70);
        public static readonly Color BorderFocus = Color.FromArgb(0, 120, 215);
        public static readonly Color Error = Color.FromArgb(232, 17, 35);
        public static readonly Color Warning = Color.FromArgb(255, 185, 0);
        public static readonly Color Success = Color.FromArgb(16, 124, 16);
        public static readonly Color Info = Color.FromArgb(0, 120, 215);

        public static readonly Color GridBackground = Color.FromArgb(40, 40, 40);
        public static readonly Color GridHeader = Color.FromArgb(50, 50, 50);
        public static readonly Color GridRow = Color.FromArgb(45, 45, 45);
        public static readonly Color GridRowAlt = Color.FromArgb(50, 50, 50);
        public static readonly Color GridSelection = Color.FromArgb(0, 120, 215);
        public static readonly Color GridSelectionText = Color.White;

        public static readonly Color MenuBackground = Color.FromArgb(45, 45, 45);
        public static readonly Color MenuBorder = Color.FromArgb(70, 70, 70);
        public static readonly Color MenuHover = Color.FromArgb(70, 70, 70);
        public static readonly Color MenuSelected = Color.FromArgb(80, 80, 80);
        public static readonly Color MenuPressed = Color.FromArgb(60, 60, 60);

        public static readonly Color IconBackground = Color.FromArgb(60, 60, 60);
        public static readonly Color IconForeground = Color.FromArgb(255, 255, 255);
        public static readonly Color IconHover = Color.FromArgb(80, 80, 80);
        public static readonly Color IconSelected = Color.FromArgb(0, 120, 215);

        public static void ApplyTheme(UserControl control)
        {
            control.BackColor = Background;
            control.ForeColor = Text;
            ApplyThemeToControls(control.Controls);
        }

        public static void ApplyTheme(Form form)
        {
            form.BackColor = Background;
            form.ForeColor = Text;

            ApplyThemeToControl(form);
        }

        public static void ApplyThemeToControls(Control.ControlCollection controls)
        {
            foreach (Control control in controls)
            {
                ApplyThemeToControl(control);
            }
        }

        public static void ApplyThemeToIcons(Control control)
        {
            if (control is PictureBox pictureBox)
            {
                pictureBox.BackColor = IconBackground;
                if (pictureBox.Image != null)
                {
                }
            }
            else if (control is Button button)
            {
                if (button.Image != null)
                {
                    button.BackColor = IconBackground;
                    button.FlatStyle = FlatStyle.Flat;
                    button.FlatAppearance.BorderColor = Border;
                }
            }
        }

        public static Image CreateAppIcon(int size = 32)
        {
            Bitmap icon = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(icon))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                
                using (SolidBrush bgBrush = new SolidBrush(IconBackground))
                {
                    g.FillEllipse(bgBrush, 2, 2, size - 4, size - 4);
                }
                
                using (SolidBrush textBrush = new SolidBrush(IconForeground))
                {
                    Font iconFont = new Font("Segoe UI", size / 2, FontStyle.Bold);
                    StringFormat sf = new StringFormat
                    {
                        Alignment = StringAlignment.Center,
                        LineAlignment = StringAlignment.Center
                    };
                    g.DrawString("W", iconFont, textBrush, size / 2, size / 2, sf);
                }
            }
            return icon;
        }

        public static void ApplyThemeToControl(Control control)
        {
            control.BackColor = GetControlBackgroundColor(control);
            control.ForeColor = Text;

            switch (control)
            {
                case Button button:
                    ApplyButtonTheme(button);
                    break;
                case TextBox textBox:
                    ApplyTextBoxTheme(textBox);
                    break;
                case ComboBox comboBox:
                    ApplyComboBoxTheme(comboBox);
                    break;
                case CheckBox checkBox:
                    ApplyCheckBoxTheme(checkBox);
                    break;
                case RadioButton radioButton:
                    ApplyRadioButtonTheme(radioButton);
                    break;
                case GroupBox groupBox:
                    ApplyGroupBoxTheme(groupBox);
                    break;
                case Label label:
                    ApplyLabelTheme(label);
                    break;
                case ListBox listBox:
                    ApplyListBoxTheme(listBox);
                    break;
                case DataGridView dataGrid:
                    ApplyDataGridViewTheme(dataGrid);
                    break;
                case MenuStrip menuStrip:
                    ApplyMenuStripTheme(menuStrip);
                    break;
                case ToolStrip toolStrip:
                    ApplyToolStripTheme(toolStrip);
                    break;
                case ProgressBar progressBar:
                    ApplyProgressBarTheme(progressBar);
                    break;
                case Panel panel:
                    ApplyPanelTheme(panel);
                    break;
                case TabControl tabControl:
                    ApplyTabControlTheme(tabControl);
                    break;
            }

            foreach (Control child in control.Controls)
            {
                ApplyThemeToControl(child);
            }
        }

        private static Color GetControlBackgroundColor(Control control)
        {
            if (control is Form || control is GroupBox || control is Panel)
                return Background;
            if (control is TextBox || control is ComboBox || control is ListBox)
                return Surface;
            return Background;
        }

        private static void ApplyButtonTheme(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = Border;
            button.FlatAppearance.MouseOverBackColor = SurfaceVariant;
            button.FlatAppearance.MouseDownBackColor = PrimaryVariant;
            button.BackColor = Surface;
            button.ForeColor = Text;
            button.UseVisualStyleBackColor = false;
            button.Invalidate();
        }

        private static void ApplyTextBoxTheme(TextBox textBox)
        {
            textBox.BackColor = Surface;
            textBox.ForeColor = Text;
            textBox.BorderStyle = BorderStyle.FixedSingle;
        }

        private static void ApplyComboBoxTheme(ComboBox comboBox)
        {
            comboBox.BackColor = Surface;
            comboBox.ForeColor = Text;
            comboBox.FlatStyle = FlatStyle.Flat;
        }

        private static void ApplyCheckBoxTheme(CheckBox checkBox)
        {
            checkBox.BackColor = Background;
            checkBox.ForeColor = Text;
            checkBox.FlatStyle = FlatStyle.Flat;
        }

        private static void ApplyRadioButtonTheme(RadioButton radioButton)
        {
            radioButton.BackColor = Background;
            radioButton.ForeColor = Text;
            radioButton.FlatStyle = FlatStyle.Flat;
        }

        private static void ApplyGroupBoxTheme(GroupBox groupBox)
        {
            groupBox.BackColor = Background;
            groupBox.ForeColor = Text;
        }

        private static void ApplyLabelTheme(Label label)
        {
            label.BackColor = Background;
            label.ForeColor = Text;
        }

        private static void ApplyListBoxTheme(ListBox listBox)
        {
            listBox.BackColor = Surface;
            listBox.ForeColor = Text;
            listBox.BorderStyle = BorderStyle.FixedSingle;
        }

        private static void ApplyDataGridViewTheme(DataGridView dataGrid)
        {
            dataGrid.BackgroundColor = GridBackground;
            dataGrid.GridColor = Border;
            dataGrid.BorderStyle = BorderStyle.FixedSingle;
            dataGrid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dataGrid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dataGrid.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;

            dataGrid.ColumnHeadersDefaultCellStyle.BackColor = GridHeader;
            dataGrid.ColumnHeadersDefaultCellStyle.ForeColor = Text;
            dataGrid.ColumnHeadersDefaultCellStyle.SelectionBackColor = GridHeader;
            dataGrid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Text;

            dataGrid.RowHeadersDefaultCellStyle.BackColor = GridHeader;
            dataGrid.RowHeadersDefaultCellStyle.ForeColor = Text;
            dataGrid.RowHeadersDefaultCellStyle.SelectionBackColor = GridSelection;
            dataGrid.RowHeadersDefaultCellStyle.SelectionForeColor = GridSelectionText;

            dataGrid.DefaultCellStyle.BackColor = GridRow;
            dataGrid.DefaultCellStyle.ForeColor = Text;
            dataGrid.DefaultCellStyle.SelectionBackColor = GridSelection;
            dataGrid.DefaultCellStyle.SelectionForeColor = GridSelectionText;

            dataGrid.AlternatingRowsDefaultCellStyle.BackColor = GridRowAlt;
            dataGrid.AlternatingRowsDefaultCellStyle.ForeColor = Text;
            dataGrid.AlternatingRowsDefaultCellStyle.SelectionBackColor = GridSelection;
            dataGrid.AlternatingRowsDefaultCellStyle.SelectionForeColor = GridSelectionText;

            dataGrid.EnableHeadersVisualStyles = false;
        }

        private static void ApplyMenuStripTheme(MenuStrip menuStrip)
        {
            menuStrip.BackColor = MenuBackground;
            menuStrip.ForeColor = Text;
            menuStrip.Renderer = new DarkMenuStripRenderer();
        }

        private static void ApplyToolStripTheme(ToolStrip toolStrip)
        {
            toolStrip.BackColor = MenuBackground;
            toolStrip.ForeColor = Text;
            toolStrip.Renderer = new DarkToolStripRenderer();
        }

        private static void ApplyProgressBarTheme(ProgressBar progressBar)
        {
            progressBar.BackColor = Surface;
            progressBar.ForeColor = Primary;
        }

        private static void ApplyPanelTheme(Panel panel)
        {
            panel.BackColor = Background;
            panel.ForeColor = Text;
        }

        private static void ApplyTabControlTheme(TabControl tabControl)
        {
            tabControl.BackColor = Background;
            tabControl.ForeColor = Text;
        }

        public static void ForceWhiteText(Control control)
        {
            if (control == null) return;

            control.ForeColor = Color.White;
            
            if (control is ButtonBase buttonBase)
            {
                buttonBase.UseVisualStyleBackColor = false;
            }

            if (control is Label label)
            {
                label.ForeColor = Color.White;
                label.BackColor = Background;
            }
            else if (control is TextBox textBox)
            {
                textBox.ForeColor = Color.White;
                textBox.BackColor = Surface;
            }
            else if (control is ComboBox comboBox)
            {
                comboBox.ForeColor = Color.White;
                comboBox.BackColor = Surface;
            }
            else if (control is RadioButton radioButton)
            {
                radioButton.ForeColor = Color.White;
                radioButton.BackColor = Background;
                radioButton.UseVisualStyleBackColor = false;
                radioButton.Invalidate();
            }
            else if (control is CheckBox checkBox)
            {
                checkBox.ForeColor = Color.White;
                checkBox.BackColor = Background;
                checkBox.UseVisualStyleBackColor = false;
                checkBox.Invalidate();
            }
            else if (control is Button button)
            {
                button.ForeColor = Color.White;
                button.BackColor = Surface;
                button.UseVisualStyleBackColor = false;
                button.Invalidate();
            }
            else if (control is DataGridView dataGridView)
            {
                dataGridView.ForeColor = Color.White;
                dataGridView.BackgroundColor = Background;
                dataGridView.GridColor = Border;
            }
            else if (control is ListBox listBox)
            {
                listBox.ForeColor = Color.White;
                listBox.BackColor = Surface;
            }
            else if (control is RichTextBox richTextBox)
            {
                richTextBox.ForeColor = Color.White;
                richTextBox.BackColor = Surface;
            }

            foreach (Control child in control.Controls)
            {
                ForceWhiteText(child);
            }
        }
    }

    public class DarkMenuStripRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuStripRenderer() : base(new DarkColorTable()) { }
    }

    public class DarkToolStripRenderer : ToolStripProfessionalRenderer
    {
        public DarkToolStripRenderer() : base(new DarkColorTable()) { }
    }

    public class DarkColorTable : ProfessionalColorTable
    {
        public override Color MenuBorder => DarkTheme.Border;
        public override Color MenuItemBorder => DarkTheme.Border;
        public override Color MenuItemSelected => DarkTheme.MenuSelected;
        public override Color MenuItemSelectedGradientBegin => DarkTheme.MenuSelected;
        public override Color MenuItemSelectedGradientEnd => DarkTheme.MenuSelected;
        public override Color MenuStripGradientBegin => DarkTheme.MenuBackground;
        public override Color MenuStripGradientEnd => DarkTheme.MenuBackground;
        public override Color MenuItemPressedGradientBegin => DarkTheme.SurfaceVariant;
        public override Color MenuItemPressedGradientEnd => DarkTheme.SurfaceVariant;
        public override Color ToolStripDropDownBackground => DarkTheme.Surface;
        public override Color ToolStripBorder => DarkTheme.Border;
        public override Color ToolStripGradientBegin => DarkTheme.MenuBackground;
        public override Color ToolStripGradientEnd => DarkTheme.MenuBackground;
        public override Color ToolStripGradientMiddle => DarkTheme.MenuBackground;
        public override Color ToolStripContentPanelGradientBegin => DarkTheme.MenuBackground;
        public override Color ToolStripContentPanelGradientEnd => DarkTheme.MenuBackground;
        public override Color ToolStripPanelGradientBegin => DarkTheme.MenuBackground;
        public override Color ToolStripPanelGradientEnd => DarkTheme.MenuBackground;
    }
}
