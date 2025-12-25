using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Formats.Tar;
using System.Text;
using Vortice.Direct2D1;
using Vortice.DXGI;
using Vortice.Mathematics;
using writting_app.GlobalClass;

namespace writting_app.CustomUI;

/*
public class TextBoxCaret : Control
{
    //ControlのHandleに紐づけているので
    //textBoxで保持してResizeに対応させる
    private ID2D1HwndRenderTarget _renderTarget;
    private ID2D1BitmapRenderTarget _bitTarget;
    //RenderTargetから生成しているので寿命を合わせる
    private ID2D1SolidColorBrush _brush;


    //点滅する操作位置示すやつ
    private System.Windows.Forms.Timer caretTimer;
    private bool caretVisible = true;
    private Rect caretRect;

    public TextBoxCaret()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
        DoubleBuffered = false;
        TabStop = false;

        caretVisible = false;

        caretTimer = new System.Windows.Forms.Timer { Interval = 500 };
        caretTimer.Tick += (s, e) => {
            
            caretVisible = !caretVisible;

            _bitTarget.BeginDraw();
            _bitTarget.Clear(new Color4(1f, 1f, 1f, 1f));



            if (caretVisible)
            {
                _bitTarget.FillRectangle(in caretRect, _brush);
            }

            _bitTarget.EndDraw();


            Invalidate();
        };

        caretRect = new Rect(0, 0, 2, 20);
        this.Size = new System.Drawing.Size(3, 28);



        this.HandleCreated += (_, __) => {
            CreateRenderTarget();


        };
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) {

            _renderTarget?.Dispose();
            _brush?.Dispose();
            caretTimer?.Dispose();
        }
        base.Dispose(disposing);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        _renderTarget.BeginDraw();

        _renderTarget.DrawBitmap(
             _bitTarget.Bitmap,
             1.0f,
            BitmapInterpolationMode.NearestNeighbor
            );

        var hr = _renderTarget.EndDraw();

        /*

        //base.OnPaint(e);
        _renderTarget.BeginDraw();
        _renderTarget.Clear(new Color4(1f, 1f, 1f, 1f));



        if (caretVisible)
        {
            _renderTarget.FillRectangle(in caretRect, _brush);
        }


        var hr = _renderTarget.EndDraw();
        */
/*
    }


    public void Start()
    {
        caretVisible = true;
        caretTimer.Start();
        Invalidate();

    }

    public void Stop()
    {
        caretTimer.Stop();
        caretVisible = false;
        Invalidate();
    }

    public void CreateRenderTarget()
    {
        //Controlの変数
        if (!IsHandleCreated) return;
        if (_renderTarget is not null)
        {
            _renderTarget.Dispose();
            _brush?.Dispose();
        }


        var hwndProps = new HwndRenderTargetProperties
        {
            Hwnd = this.Handle,
            PixelSize = new SizeI(this.ClientSize.Width, this.ClientSize.Height),
            PresentOptions = PresentOptions.None
        };
        var rtProps = new RenderTargetProperties(new Vortice.DCommon.PixelFormat(Format.B8G8R8A8_UNorm, Vortice.DCommon.AlphaMode.Premultiplied));
        _renderTarget = GlobalDirectWriteFactory.d2dFactory.CreateHwndRenderTarget(rtProps, hwndProps);

        _bitTarget = _renderTarget.CreateCompatibleRenderTarget();
        //全て0fだと透明
        _brush = _renderTarget.CreateSolidColorBrush(new Color4(0f, 0f, 0f, 1.0f));


    }

}
*/