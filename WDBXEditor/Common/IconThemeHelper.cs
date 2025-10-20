using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace WDBXEditor.Common
{
    /// <summary>
    /// Helper class for theming icons and images for dark mode
    /// </summary>
    public static class IconThemeHelper
    {
        /// <summary>
        /// Apply dark theme to an existing image/icon - makes the icon white with grey background
        /// </summary>
        public static Image ApplyDarkTheme(Image originalImage, int targetSize = 16)
        {
            if (originalImage == null) return null;

            // Create a new bitmap with the target size
            Bitmap themedImage = new Bitmap(targetSize, targetSize);
            
            using (Graphics g = Graphics.FromImage(themedImage))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                
                // Fill background with grey
                using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(60, 60, 60)))
                {
                    g.FillRectangle(bgBrush, 0, 0, targetSize, targetSize);
                }
                
                // Draw the original image with white color overlay
                using (ImageAttributes attributes = new ImageAttributes())
                {
                    // Create a color matrix to make the image white while preserving alpha
                    ColorMatrix colorMatrix = new ColorMatrix(new float[][]
                    {
                        new float[] {0, 0, 0, 0, 1}, // Red - set to white
                        new float[] {0, 0, 0, 0, 1}, // Green - set to white  
                        new float[] {0, 0, 0, 0, 1}, // Blue - set to white
                        new float[] {0, 0, 0, 1, 0}, // Alpha - preserve original
                        new float[] {0, 0, 0, 0, 1}  // Additional
                    });
                    
                    attributes.SetColorMatrix(colorMatrix);
                    
                    // Draw the image with the color matrix - white icon on grey background
                    g.DrawImage(originalImage, 
                        new Rectangle(1, 1, targetSize - 2, targetSize - 2),
                        0, 0, originalImage.Width, originalImage.Height,
                        GraphicsUnit.Pixel, attributes);
                }
            }
            
            return themedImage;
        }

        /// <summary>
        /// Create a themed icon from a simple shape or symbol
        /// </summary>
        public static Image CreateThemedIcon(string symbol, int size = 16, Color? backgroundColor = null, Color? foregroundColor = null)
        {
            Bitmap icon = new Bitmap(size, size);
            
            using (Graphics g = Graphics.FromImage(icon))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                
                // Draw grey background
                Color bgColor = backgroundColor ?? Color.FromArgb(60, 60, 60);
                using (SolidBrush bgBrush = new SolidBrush(bgColor))
                {
                    g.FillRectangle(bgBrush, 0, 0, size, size);
                }
                
                // Draw symbol in white
                Color fgColor = foregroundColor ?? Color.White;
                using (SolidBrush fgBrush = new SolidBrush(fgColor))
                {
                    Font iconFont = new Font("Segoe UI", size * 0.6f, FontStyle.Bold);
                    StringFormat sf = new StringFormat
                    {
                        Alignment = StringAlignment.Center,
                        LineAlignment = StringAlignment.Center
                    };
                    g.DrawString(symbol, iconFont, fgBrush, size / 2, size / 2, sf);
                }
            }
            
            return icon;
        }

        /// <summary>
        /// Apply dark theme to all icons in a control and its children
        /// </summary>
        public static void ApplyDarkThemeToIcons(Control control)
        {
            if (control is Button button && button.Image != null)
            {
                button.Image = ApplyDarkTheme(button.Image, 16);
            }
            else if (control is PictureBox pictureBox && pictureBox.Image != null)
            {
                pictureBox.Image = ApplyDarkTheme(pictureBox.Image, 16);
            }
            else if (control is ToolStrip toolStrip)
            {
                ApplyDarkThemeToToolStrip(toolStrip);
            }
            
            // Recursively apply to child controls
            foreach (Control child in control.Controls)
            {
                ApplyDarkThemeToIcons(child);
            }
        }
        
        /// <summary>
        /// Apply dark theme to ToolStrip and its items
        /// </summary>
        private static void ApplyDarkThemeToToolStrip(ToolStrip toolStrip)
        {
            foreach (ToolStripItem item in toolStrip.Items)
            {
                if (item.Image != null)
                {
                    item.Image = ApplyDarkTheme(item.Image, 16);
                }
                
                if (item is ToolStripMenuItem menuItem)
                {
                    ApplyDarkThemeToToolStripItem(menuItem);
                }
            }
        }
        
        /// <summary>
        /// Apply dark theme to ToolStripMenuItem and its sub-items
        /// </summary>
        private static void ApplyDarkThemeToToolStripItem(ToolStripMenuItem menuItem)
        {
            if (menuItem.Image != null)
            {
                menuItem.Image = ApplyDarkTheme(menuItem.Image, 16);
            }
            
            foreach (ToolStripItem subItem in menuItem.DropDownItems)
            {
                if (subItem.Image != null)
                {
                    subItem.Image = ApplyDarkTheme(subItem.Image, 16);
                }
                
                if (subItem is ToolStripMenuItem subMenuItem)
                {
                    ApplyDarkThemeToToolStripItem(subMenuItem);
                }
            }
        }

        /// <summary>
        /// Create common themed icons for the application
        /// </summary>
        public static class ThemedIcons
        {
            public static Image Filter => CreateThemedIcon("🔍", 16);
            public static Image Clear => CreateThemedIcon("✕", 16);
            public static Image Save => CreateThemedIcon("💾", 16);
            public static Image Open => CreateThemedIcon("📁", 16);
            public static Image Settings => CreateThemedIcon("⚙", 16);
            public static Image Help => CreateThemedIcon("?", 16);
            public static Image Close => CreateThemedIcon("✕", 16);
            public static Image Minimize => CreateThemedIcon("−", 16);
            public static Image Maximize => CreateThemedIcon("□", 16);
        }
    }
}
