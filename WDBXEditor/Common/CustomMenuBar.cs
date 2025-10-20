using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WDBXEditor.Common
{
    /// <summary>
    /// Custom menu bar control with dark theme styling
    /// </summary>
    public partial class CustomMenuBar : UserControl
    {
        private Color _menuBarColor = Color.FromArgb(45, 45, 48);
        private Color _menuTextColor = Color.White;
        private Color _menuHoverColor = Color.FromArgb(60, 60, 60);
        private Color _menuSelectedColor = Color.FromArgb(0, 120, 215);
        private Color _borderColor = Color.FromArgb(70, 70, 70);

        private string[] _menuItems = { "File", "Edit", "Export", "Import", "Tools", "Help" };
        private int _hoveredIndex = -1;
        private int _selectedIndex = -1;

        public event EventHandler<string> MenuItemClicked;

        public CustomMenuBar()
        {
            InitializeComponent();
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer, true);
            BackColor = _menuBarColor;
            Height = 28;
            Dock = DockStyle.Top;
            Cursor = Cursors.Hand;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Draw background
            using (SolidBrush brush = new SolidBrush(_menuBarColor))
            {
                g.FillRectangle(brush, ClientRectangle);
            }

            // Draw border
            using (Pen pen = new Pen(_borderColor, 1))
            {
                g.DrawLine(pen, 0, Height - 1, Width, Height - 1);
            }

            // Draw menu items
            Font menuFont = new Font("Segoe UI", 9);
            int x = 8;
            int y = (Height - (int)g.MeasureString("A", menuFont).Height) / 2;

            for (int i = 0; i < _menuItems.Length; i++)
            {
                string menuItem = _menuItems[i];
                SizeF textSize = g.MeasureString(menuItem, menuFont);
                Rectangle itemRect = new Rectangle(x, 0, (int)textSize.Width + 16, Height);

                // Draw hover/selected background
                if (i == _hoveredIndex || i == _selectedIndex)
                {
                    Color bgColor = i == _selectedIndex ? _menuSelectedColor : _menuHoverColor;
                    using (SolidBrush bgBrush = new SolidBrush(bgColor))
                    {
                        g.FillRectangle(bgBrush, itemRect);
                    }
                }

                // Draw text
                Color textColor = (i == _selectedIndex) ? Color.White : _menuTextColor;
                using (SolidBrush textBrush = new SolidBrush(textColor))
                {
                    g.DrawString(menuItem, menuFont, textBrush, x + 8, y);
                }

                x += (int)textSize.Width + 16;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            
            Font menuFont = new Font("Segoe UI", 9);
            int x = 8;
            int newHoveredIndex = -1;

            for (int i = 0; i < _menuItems.Length; i++)
            {
                string menuItem = _menuItems[i];
                SizeF textSize = CreateGraphics().MeasureString(menuItem, menuFont);
                Rectangle itemRect = new Rectangle(x, 0, (int)textSize.Width + 16, Height);

                if (itemRect.Contains(e.Location))
                {
                    newHoveredIndex = i;
                    break;
                }

                x += (int)textSize.Width + 16;
            }

            if (newHoveredIndex != _hoveredIndex)
            {
                _hoveredIndex = newHoveredIndex;
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoveredIndex != -1)
            {
                _hoveredIndex = -1;
                Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            
            if (e.Button == MouseButtons.Left)
            {
                Font menuFont = new Font("Segoe UI", 9);
                int x = 8;

                for (int i = 0; i < _menuItems.Length; i++)
                {
                    string menuItem = _menuItems[i];
                    SizeF textSize = CreateGraphics().MeasureString(menuItem, menuFont);
                    Rectangle itemRect = new Rectangle(x, 0, (int)textSize.Width + 16, Height);

                    if (itemRect.Contains(e.Location))
                    {
                        _selectedIndex = i;
                        MenuItemClicked?.Invoke(this, menuItem);
                        Invalidate();
                        break;
                    }

                    x += (int)textSize.Width + 16;
                }
            }
        }

        public void SetSelectedItem(string menuItem)
        {
            for (int i = 0; i < _menuItems.Length; i++)
            {
                if (_menuItems[i] == menuItem)
                {
                    _selectedIndex = i;
                    Invalidate();
                    break;
                }
            }
        }

        public void ClearSelection()
        {
            _selectedIndex = -1;
            Invalidate();
        }
    }
}


