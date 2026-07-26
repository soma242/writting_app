using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using Vortice.Direct2D1;
using Vortice.DXGI;
using Vortice.Mathematics;


namespace writting_app.CustomUI;

public class DrawerController: Control
{

    private ID2D1HwndRenderTarget _renderTarget;
    //RenderTargetから生成しているので寿命を合わせる
    private ID2D1SolidColorBrush _brush;
    private ID2D1SolidColorBrush _backBrush;

    private System.Windows.Forms.Timer _resizeTimer;

    private int pastWidth;
    private int pastHeight;




    private const float outRangeBarWidth = 10f;

    private float widthF;


    public DrawerController()
    {
        //SetStyle(ControlStyles.Selectable | ControlStyles.UserMouse | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        SetStyle(ControlStyles.UserMouse | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
        DoubleBuffered = false;
        TabStop = false;


        _resizeTimer = new System.Windows.Forms.Timer { Interval = 200 };
        _resizeTimer.Tick += (s, e) => {
            ResizeScreen();
        };

    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        CreateRenderTarget();

        // HWND が作成された後の処理
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        _resizeTimer.Stop();
        _resizeTimer.Start();
    }

    private void ResizeScreen()
    {
        if (pastWidth != this.Width)
        {
            _renderTarget.Resize(new SizeI(ClientSize.Width, ClientSize.Height));

            widthF = (float)this.Width;

            Invalidate();

            pastWidth = Width;
        }

        if (pastHeight != this.Height)
        {
            _renderTarget.Resize(new SizeI(ClientSize.Width, ClientSize.Height));


            //drawer.SetHeight(ClientSize.Height);
            Invalidate();

            pastHeight = Height;

        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {



        //base.OnPaint(e);
        _renderTarget.BeginDraw();
        _renderTarget.Clear(new Color4(1f, 1f, 1f, 1f));

        float widthF = this.widthF;





        var rect = new Rect(0f, 0f, widthF - 50f, 400f);

        _renderTarget.FillRectangle(in rect , _brush);




        var hr = _renderTarget.EndDraw();

    }

    
    /*
    protected override void OnMouseDown(MouseEventArgs e)
    {


    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);


    }
    */


    public void CreateRenderTarget()
    {
        //Controlの変数
        if (!IsHandleCreated) return;
        if (_renderTarget is not null) return;


        var hwndProps = new HwndRenderTargetProperties
        {
            Hwnd = this.Handle,
            PixelSize = new SizeI(this.ClientSize.Width, this.ClientSize.Height),
            PresentOptions = PresentOptions.None
        };
        var rtProps = new RenderTargetProperties(new Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied));
        _renderTarget = GlobalDirectWriteFactory.d2dFactory.CreateHwndRenderTarget(rtProps, hwndProps);
        //全て0fだと透明
        //黒
        _brush = _renderTarget.CreateSolidColorBrush(new Color4(0f, 0f, 0f, 1f));
        //白
        _backBrush = _renderTarget.CreateSolidColorBrush(new Color4(1f, 1f, 1f, 1f));


    }

    protected override void WndProc(ref Message m)
    {

        base.WndProc(ref m);
    }
}
