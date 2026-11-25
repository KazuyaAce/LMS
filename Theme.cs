using System;
using System.Drawing;
using System.Windows.Forms;

namespace LMS
{
    /// <summary>
    /// The look itself (colors, fonts, buttons, grids) now lives in each form's Designer file,
    /// so it shows up in the Visual Studio Designer too.
    /// This class only adds the few things the Designer can't express:
    ///   - the green menu bar's hover colors
    ///   - disabled-button appearance (e.g. Borrow / Details before a book is selected)
    ///   - the tinted background of read-only text boxes
    /// Palette stays in sync with the Designer files: ivory, library green, brass.
    /// </summary>
    internal static class Theme
    {
        static readonly Color Surface = Color.White;
        static readonly Color Ink = Color.FromArgb(43, 38, 32);
        public static readonly Color Line = Color.FromArgb(221, 211, 191);
        static readonly Color Green = Color.FromArgb(47, 79, 67);
        static readonly Color GreenHover = Color.FromArgb(59, 99, 84);
        static readonly Color GreenDown = Color.FromArgb(36, 62, 52);
        static readonly Color Brass = Color.FromArgb(176, 141, 87);
        static readonly Color Paper = Color.FromArgb(247, 243, 234);
        static readonly Color HeaderBg = Color.FromArgb(239, 233, 221);
        static readonly Color Disabled = Color.FromArgb(236, 230, 216);
        static readonly Color DisabledText = Color.FromArgb(168, 159, 142);

        public static void Apply(Form form)
        {
            Walk(form.Controls);
        }

        private static void Walk(Control.ControlCollection controls)
        {
            foreach (Control c in controls)
            {
                if (c is MenuStrip)
                {
                    MenuStrip m = (MenuStrip)c;
                    m.Padding = new Padding(8, 4, 8, 4);
                    m.Renderer = new ToolStripProfessionalRenderer(new MenuColors()) { RoundedEdges = false };
                }
                else if (c is Button) HandleDisabled((Button)c);
                else if (c is TextBox) HandleReadOnly((TextBox)c);

                if (c.HasChildren && !(c is MenuStrip)) Walk(c.Controls);
            }
        }

        private static void HandleReadOnly(TextBox t)
        {
            Action tint = delegate { t.BackColor = t.ReadOnly ? HeaderBg : Surface; };
            tint();
            t.ReadOnlyChanged += delegate { tint(); };
        }

        private static void HandleDisabled(Button b)
        {
            Color bg = b.BackColor, fg = b.ForeColor, border = b.FlatAppearance.BorderColor;
            Action paint = delegate
            {
                if (b.Enabled)
                {
                    b.BackColor = bg; b.ForeColor = fg;
                    b.FlatAppearance.BorderColor = border;
                    b.Cursor = Cursors.Hand;
                }
                else
                {
                    b.BackColor = Disabled; b.ForeColor = DisabledText;
                    b.FlatAppearance.BorderColor = Disabled;
                    b.Cursor = Cursors.Default;
                }
            };
            paint();
            b.EnabledChanged += delegate { paint(); };
        }

        private sealed class MenuColors : ProfessionalColorTable
        {
            public override Color MenuStripGradientBegin { get { return Green; } }
            public override Color MenuStripGradientEnd { get { return Green; } }
            public override Color MenuItemSelected { get { return GreenHover; } }
            public override Color MenuItemSelectedGradientBegin { get { return GreenHover; } }
            public override Color MenuItemSelectedGradientEnd { get { return GreenHover; } }
            public override Color MenuItemPressedGradientBegin { get { return GreenDown; } }
            public override Color MenuItemPressedGradientEnd { get { return GreenDown; } }
            public override Color MenuItemBorder { get { return Brass; } }
            public override Color MenuBorder { get { return Brass; } }
            public override Color ToolStripDropDownBackground { get { return Paper; } }
        }
    }
}
