using System;
using System.Collections.Generic;
using System.Text;
using Vortice.Mathematics;

namespace writting_app;

public class FileSelectControl: Control
{
    private System.Windows.Forms.Timer _resizeTimer;

    private int pastWidth = 0;
    private int pastHeight = 0;

    public FileSelectControl()
    {
        this.SuspendLayout();

        SetStyle(ControlStyles.UserMouse | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        SetStyle(ControlStyles.Opaque, true);
        DoubleBuffered = false;
        TabStop = false;

        this.Dock = DockStyle.Fill;

        this.ResumeLayout();

        _resizeTimer = new System.Windows.Forms.Timer { Interval = 200 };
        _resizeTimer.Tick += (s, e) => {
            ResizeScreen();
        };
    }
    ////  override

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _resizeTimer.Stop();
        _resizeTimer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {

    }


    ////  private

    private void ResizeScreen()
    {
        if (pastWidth != this.Width)
        {

            Invalidate();

            pastWidth = Width;
        }

        if (pastHeight != this.Height)
        {

            Invalidate();

            pastHeight = Height;

        }
    }

}


