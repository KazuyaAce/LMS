using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LMS
{
    internal class RoundButton
    {
        
            public static void roundbutton(Form targetForm, int radius = 20)
            {
                foreach (Control ctrl in targetForm.Controls)
                {
                    if (ctrl is Button btn)
                    {
                        btn.FlatStyle = FlatStyle.Flat;
                        btn.FlatAppearance.BorderSize = 0;

                        GraphicsPath path = new GraphicsPath();
                        float curveSize = radius * 2F;

                        path.StartFigure();
                        path.AddArc(0, 0, curveSize, curveSize, 180, 90);
                        path.AddArc(btn.Width - curveSize, 0, curveSize, curveSize, 270, 90);
                        path.AddArc(btn.Width - curveSize, btn.Height - curveSize, curveSize, curveSize, 0, 90);
                        path.AddArc(0, btn.Height - curveSize, curveSize, curveSize, 90, 90);
                        path.CloseFigure();

                        btn.Region = new Region(path);
                    }
                }
            }
        }
    }

