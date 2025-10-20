using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace WDBXEditor.Common
{
    /// <summary>
    /// Custom title bar control with integrated menu and app icon
    /// </summary>
    public partial class CustomTitleBar : UserControl
    {
        // Windows API constants and methods for proper window dragging
        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int HT_CAPTION = 0x2;

        [DllImport("user32.dll")]
        private static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        private Form _parentForm;
        private Image _appIcon;
        private string _appTitle = "WDBX Editor";
        private string _appSubtitle = "";

        // Hover states for window controls
        private bool _minimizeHovered = false;
        private bool _maximizeHovered = false;
        private bool _closeHovered = false;

        // Title bar colors
        private Color _titleBarColor = Color.FromArgb(45, 45, 48);
        private Color _titleTextColor = Color.White;
        private Color _subtitleTextColor = Color.FromArgb(150, 150, 150); // More grey
        private Color _iconBackgroundColor = Color.FromArgb(60, 60, 60);
        
        // Button colors
        private Color _buttonHoverColor = Color.FromArgb(70, 70, 70);
        private Color _buttonPressedColor = Color.FromArgb(50, 50, 50);
        private Color _closeHoverColor = Color.FromArgb(232, 17, 35);
        private Color _closePressedColor = Color.FromArgb(200, 15, 30);

        public CustomTitleBar()
        {
            InitializeComponent();
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.DoubleBuffer, true);
            BackColor = _titleBarColor;
            Height = 32;
            Dock = DockStyle.Top;
            Visible = true;
        }

        public string AppTitle
        {
            get => _appTitle;
            set
            {
                _appTitle = value;
                Invalidate();
            }
        }

        public string AppSubtitle
        {
            get => _appSubtitle;
            set
            {
                _appSubtitle = value;
                Invalidate();
            }
        }

        public Image AppIcon
        {
            get => _appIcon;
            set
            {
                _appIcon = value;
                Invalidate();
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _parentForm = FindForm();
            if (_parentForm != null)
            {
                _parentForm.FormBorderStyle = FormBorderStyle.None;
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate(); // Redraw when resized
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // Draw background
            using (SolidBrush brush = new SolidBrush(_titleBarColor))
            {
                g.FillRectangle(brush, ClientRectangle);
            }

            // Draw app icon
            int iconSize = 20;
            int iconX = 8;
            int iconY = (Height - iconSize) / 2;

            if (_appIcon != null)
            {
                // Draw icon background circle
                using (SolidBrush iconBrush = new SolidBrush(_iconBackgroundColor))
                {
                    g.FillEllipse(iconBrush, iconX, iconY, iconSize, iconSize);
                }

                // Draw the icon
                g.DrawImage(_appIcon, iconX + 2, iconY + 2, iconSize - 4, iconSize - 4);
            }
            else
            {
                // Draw default icon (WDBX logo)
                using (SolidBrush iconBrush = new SolidBrush(_iconBackgroundColor))
                {
                    g.FillEllipse(iconBrush, iconX, iconY, iconSize, iconSize);
                }

                // Draw "W" letter
                using (SolidBrush textBrush = new SolidBrush(_titleTextColor))
                {
                    Font iconFont = new Font("Segoe UI", 10, FontStyle.Bold);
                    StringFormat sf = new StringFormat
                    {
                        Alignment = StringAlignment.Center,
                        LineAlignment = StringAlignment.Center
                    };
                    g.DrawString("W", iconFont, textBrush, iconX + iconSize / 2, iconY + iconSize / 2, sf);
                }
            }

            // Draw title text
            int textX = iconX + iconSize + 12;
            int textY = Height / 2 - 8;

            using (SolidBrush titleBrush = new SolidBrush(_titleTextColor))
            {
                Font titleFont = new Font("Segoe UI", 9, FontStyle.Bold);
                g.DrawString(_appTitle, titleFont, titleBrush, textX, textY);
            }

            // Draw subtitle if available
            if (!string.IsNullOrEmpty(_appSubtitle))
            {
                using (SolidBrush subtitleBrush = new SolidBrush(_subtitleTextColor))
                {
                    Font subtitleFont = new Font("Segoe UI", 8); // Slightly bigger font
                    SizeF titleSize = g.MeasureString(_appTitle, new Font("Segoe UI", 9, FontStyle.Bold));
                    g.DrawString(_appSubtitle, subtitleFont, subtitleBrush, textX + titleSize.Width + 8, textY + 2);
                }
            }

            // Draw window controls
            DrawWindowControls(g);
        }

        private void DrawWindowControls(Graphics g)
        {
            int buttonSize = 30;
            int buttonY = 0;
            int buttonSpacing = 0;

            // Minimize button
            Rectangle minimizeRect = new Rectangle(Width - (buttonSize * 3) - buttonSpacing, buttonY, buttonSize, Height);
            DrawWindowButton(g, minimizeRect, "−", false);

            // Maximize/Restore button
            Rectangle maximizeRect = new Rectangle(Width - (buttonSize * 2) - buttonSpacing, buttonY, buttonSize, Height);
            string maximizeText = _parentForm?.WindowState == FormWindowState.Maximized ? "❐" : "□";
            DrawWindowButton(g, maximizeRect, maximizeText, false);

            // Close button
            Rectangle closeRect = new Rectangle(Width - buttonSize, buttonY, buttonSize, Height);
            DrawWindowButton(g, closeRect, "×", true);
        }

        private void DrawWindowButton(Graphics g, Rectangle rect, string text, bool isCloseButton)
        {
            Color buttonColor = _titleBarColor;
            Color textColor = _titleTextColor;

            // Determine hover state based on button position
            if (isCloseButton && _closeHovered)
            {
                buttonColor = _closeHoverColor;
                textColor = Color.White;
            }
            else if (!isCloseButton)
            {
                int buttonSize = 30;
                int buttonIndex = (Width - rect.X) / buttonSize;
                
                if (buttonIndex == 3 && _minimizeHovered) // Minimize button
                {
                    buttonColor = _buttonHoverColor;
                }
                else if (buttonIndex == 2 && _maximizeHovered) // Maximize button
                {
                    buttonColor = _buttonHoverColor;
                }
            }

            using (SolidBrush brush = new SolidBrush(buttonColor))
            {
                g.FillRectangle(brush, rect);
            }

            using (SolidBrush textBrush = new SolidBrush(textColor))
            {
                Font buttonFont = new Font("Segoe UI", 12, FontStyle.Bold);
                StringFormat sf = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                g.DrawString(text, buttonFont, textBrush, rect, sf);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                // Use Windows API to initiate dragging that works with Aero Snap
                if (_parentForm != null)
                {
                    ReleaseCapture();
                    SendMessage(_parentForm.Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            
            // Handle button hover states
            int buttonSize = 30;
            bool needsRedraw = false;
            
            // Check minimize button hover
            bool newMinimizeHover = e.X >= Width - (buttonSize * 3) && e.X < Width - (buttonSize * 2);
            if (newMinimizeHover != _minimizeHovered)
            {
                _minimizeHovered = newMinimizeHover;
                needsRedraw = true;
            }
            
            // Check maximize button hover
            bool newMaximizeHover = e.X >= Width - (buttonSize * 2) && e.X < Width - buttonSize;
            if (newMaximizeHover != _maximizeHovered)
            {
                _maximizeHovered = newMaximizeHover;
                needsRedraw = true;
            }
            
            // Check close button hover
            bool newCloseHover = e.X >= Width - buttonSize;
            if (newCloseHover != _closeHovered)
            {
                _closeHovered = newCloseHover;
                needsRedraw = true;
            }
            
            if (needsRedraw)
            {
                Invalidate();
            }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            
            // Reset all hover states
            bool needsRedraw = false;
            if (_minimizeHovered || _maximizeHovered || _closeHovered)
            {
                _minimizeHovered = false;
                _maximizeHovered = false;
                _closeHovered = false;
                needsRedraw = true;
            }
            
            if (needsRedraw)
            {
                Invalidate();
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            
            if (e.Button == MouseButtons.Left)
            {
                int buttonSize = 30;
                
                // Check if clicked on window controls
                if (e.X >= Width - (buttonSize * 3))
                {
                    if (e.X >= Width - buttonSize)
                    {
                        // Close button
                        System.Diagnostics.Debug.WriteLine("Close button clicked");
                        if (_parentForm != null)
                        {
                            _parentForm.Close();
                        }
                    }
                    else if (e.X >= Width - (buttonSize * 2))
                    {
                        // Maximize/Restore button
                        System.Diagnostics.Debug.WriteLine("Maximize/Restore button clicked");
                        if (_parentForm != null)
                        {
                            if (_parentForm.WindowState == FormWindowState.Maximized)
                            {
                                _parentForm.WindowState = FormWindowState.Normal;
                            }
                            else
                            {
                                _parentForm.WindowState = FormWindowState.Maximized;
                            }
                        }
                    }
                    else if (e.X >= Width - (buttonSize * 3))
                    {
                        // Minimize button
                        System.Diagnostics.Debug.WriteLine("Minimize button clicked");
                        if (_parentForm != null)
                        {
                            _parentForm.WindowState = FormWindowState.Minimized;
                        }
                    }
                }
            }
        }
    }
}
