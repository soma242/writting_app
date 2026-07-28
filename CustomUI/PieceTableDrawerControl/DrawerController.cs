using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.DXGI;
using Vortice.Mathematics;
using static System.Net.WebRequestMethods;


namespace writting_app.CustomUI;

public class DrawerController: Control
{

    private ID2D1HwndRenderTarget _renderTarget;
    //RenderTargetから生成しているので寿命を合わせる
    private ID2D1SolidColorBrush _brush;
    private ID2D1SolidColorBrush _backBrush;
    private ID2D1SolidColorBrush _grayBrush;
    private ID2D1SolidColorBrush _purpleBrush;

    private System.Windows.Forms.Timer _resizeTimer;

    private FontSetting fontSetting;

    private int pastWidth;
    private int pastHeight;

    private IDWriteTextLayout heightLayout;
    private IDWriteTextLayout mainLayout;
    private IDWriteTextLayout subLayout;


    //mouseが上にある要素
    private int mainOverLayout = -1;
    private int subOverLayout = -1;

    private Vector2 moveMousePos = Vector2.Zero;

    //マウスがcontrol上にあるか否か
    private bool onMouseMove = false;

    private const float filter = 0.05f;


    private float lineHeight => heightLayout.Metrics.Height;


    private const float maxHeightF = 256f;

    private const float outRangeBarWidth = 10f;

    private float widthF;

    private bool clicking = false;

    private const float padding = 5f; 
    private const float halfPadding = 2.5f;

    private const float widthPadding = 5f;


    private float mainScrollY;
    private float subScrollY;

    private Rect mainRange = new Rect(widthPadding, 0f, 0f, 0f);
    private Rect subRange = new Rect(widthPadding, 0f, 0f, 0f);
    private float mainBottom => mainRange.Y + mainRange.Height;
    private float subBottom => subRange.Y + subRange.Height;

    private const float wheelValue = 5f;


    public DrawerController()
    {
        this.SuspendLayout();


        SetStyle(ControlStyles.UserMouse | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        SetStyle(ControlStyles.Opaque, true);
        DoubleBuffered = false;
        TabStop = false;

        this.ResumeLayout();

        fontSetting = GlobalFontSetting.GetGeneralFont();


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

            float width = (float)this.Width - 2f * widthPadding;

            widthF = width - (padding);

            GlobalDrawerCollection.ResizeWidth(widthF);

            mainRange.Width = width;
            subRange.Width = width;

            Invalidate();

            pastWidth = Width;
        }

        if (pastHeight != this.Height)
        {
            _renderTarget.Resize(new SizeI(ClientSize.Width, ClientSize.Height));


            mainRange.Height = (float)(Height * 2 / 3);

            subRange.Y = mainBottom + subLayout.Metrics.Height;
            subRange.Height = (float)Height - subRange.Y - padding;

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



        _renderTarget.DrawRectangle(mainRange, _brush, 1f);
        _renderTarget.DrawRectangle(subRange, _brush, 1f);


        //var rect = new Rect(0f, 0f, widthF - 50f, 400f);

        //_renderTarget.FillRectangle(in rect , _brush);


        _renderTarget.DrawTextLayout(new Vector2(widthPadding, 0f), mainLayout, _brush);
        _renderTarget.DrawTextLayout(new Vector2(widthPadding, mainBottom), subLayout, _brush);


        //main部分の描画
        _renderTarget.PushAxisAlignedClip(
            mainRange,
            AntialiasMode.PerPrimitive
        );

        MainArrayPaint();

        _renderTarget.PopAxisAlignedClip();

        //sub部分の描画
        _renderTarget.PushAxisAlignedClip(
            subRange,
            AntialiasMode.PerPrimitive
        );

        SubArrayPaint();

        _renderTarget.PopAxisAlignedClip();




        var hr = _renderTarget.EndDraw();

    }

    private void MainArrayPaint()
    {
        var span = GlobalDrawerCollection.GetMainSpanRequest();

        float start = mainRange.Y + mainScrollY;
        float y = start;

        foreach (var drawer in span)
        {
            var layout = drawer.pathLayout;

            if (layout is null)
            {
                return;
            }

            //LogChecker.WriteLog("text Height: " + layout.GetHeight());

            _renderTarget.DrawTextLayout(new Vector2(padding + widthPadding, y), layout, _brush);
            y += layout.Metrics.Height;

            if (mainBottom < y)
                break;

            //
            //
        }

        int selectingDrawer = GlobalDrawerCollection.GetSelectingMain();
        if(selectingDrawer != -1)
        {
            float ypos = start + (float)selectingDrawer * lineHeight;
            if (mainBottom > ypos)
            {
                var rect = new Rect(halfPadding + widthPadding, ypos, widthF, lineHeight);

                var roundRect = new RoundedRectangle(new RectangleF(rect.ToVector4()), 5f, 5f);

                _renderTarget.FillRectangle(in rect, _grayBrush);
                _renderTarget.DrawRoundedRectangle(roundRect, _purpleBrush, 2f);
            }




        }

        //マウスが上にある要素を強調表示
        if ((uint)mainOverLayout < (uint) GlobalDrawerCollection.GetMainSize())
        {
            float ypos = start + (float)mainOverLayout * lineHeight;
            if (mainBottom > ypos)
            {
                var rect = new Rect(halfPadding + widthPadding, ypos, widthF, lineHeight);
                _renderTarget.FillRectangle(in rect, _grayBrush);

                var roundRect = new RoundedRectangle(new RectangleF(rect.ToVector4()), 5f, 5f);
                _renderTarget.DrawRoundedRectangle(roundRect, _brush, 2f);
            }



        }

    }

    private void SubArrayPaint()
    {
        float start = subRange.Y + subScrollY;
        float y = start;
        var span = GlobalDrawerCollection.gettestSpan();

        foreach (var layout in span)
        {

            if (layout is null)
            {
                return;
            }

            //LogChecker.WriteLog("text Height: " + layout.GetHeight());

            _renderTarget.DrawTextLayout(new Vector2(padding + widthPadding, y), layout, _brush);
            y += layout.Metrics.Height;

            if (subBottom < y)
                break;

            //
            //
        }

        //マウスが上にある要素を強調表示
        if ((uint)subOverLayout < (uint)GlobalDrawerCollection.GetSubSize())
        {
            float ypos = start + (float)subOverLayout * lineHeight;
            if (subBottom > ypos)
            {
                var rect = new Rect(halfPadding + widthPadding, ypos, widthF, lineHeight);
                _renderTarget.FillRectangle(in rect, _grayBrush);

                var roundRect = new RoundedRectangle(new RectangleF(rect.ToVector4()), 5f, 5f);
                _renderTarget.DrawRoundedRectangle(roundRect, _brush, 2f);
            }



        }
    }


    
    /*
    protected override void OnMouseDown(MouseEventArgs e)
    {


    }
    */

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        Vector2 mousePos = new Vector2(e.X / GlobalUseful.dpiScaleX, (e.Y / GlobalUseful.dpiScaleY));

        float moveX = moveMousePos.X - mousePos.X;
        float moveY = moveMousePos.Y - mousePos.Y;

        if (moveX * moveX + moveY * moveY < filter * filter)
        {
            return;
        }
        moveMousePos = mousePos;

        onMouseMove = true;


        if (clicking)
        {
            //クリック中
            //順序移動
        }
        else
        {
            //非クリック中
            //マウスが上にある要素の強調表示

            if(mousePos.Y > mainRange.Y && mousePos.Y < mainBottom)
            {
                ////main内部
                UpdataMainOverLayout(mousePos.Y);

            }else if(mousePos.Y > subRange.Y && mousePos.Y < subBottom)
            {
                UpdataSubOverLayout(mousePos.Y);

            }




        }

    }

    private void UpdataMainOverLayout(float mouseY)
    {
        float layoutHeight = lineHeight;

        float mainPos = (mouseY - mainScrollY) - mainRange.Y;

        //切り捨て
        int layout = (int)(mainPos / layoutHeight);
        if (layout != mainOverLayout)
        {
            subOverLayout = -1;
            mainOverLayout = layout;

            LogChecker.Clear();
            LogChecker.WriteLog($"layout: {mainOverLayout}");

            Invalidate();
        }
    }

    private void UpdataSubOverLayout(float mouseY)
    {
        float layoutHeight = lineHeight;
        float subPos = (mouseY - subScrollY) - subRange.Y;

        int layout = (int)(subPos / layoutHeight);
        if (layout != subOverLayout)
        {
            mainOverLayout = -1;
            subOverLayout = layout;

            LogChecker.Clear();
            LogChecker.WriteLog($"layout: {subOverLayout}");

            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);

        onMouseMove = false;

        mainOverLayout = -1;
        Invalidate();
        //moveMousePos = Vector2.Zero;
    }
    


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

        //半透明な灰色
        _grayBrush = _renderTarget.CreateSolidColorBrush(new Color4(0.5f, 0.5f, 0.5f, 0.25f));

        _purpleBrush = _renderTarget.CreateSolidColorBrush(new Color4(0.5f, 0f, 0.5f, 1f));

        heightLayout = GlobalDirectWriteFactory.dwFactory.CreateTextLayout(" ", fontSetting.textFormat, 256f, 256f);
        mainLayout = GlobalDirectWriteFactory.dwFactory.CreateTextLayout("MainFile", fontSetting.textFormat, 256f, 256f);
        mainRange.Y = mainLayout.Metrics.Height;

        subLayout = GlobalDirectWriteFactory.dwFactory.CreateTextLayout("SubFile", fontSetting.textFormat, 256f, 256f);


    }

    public bool HandleMouseWheel(int delta)
    {
        if (!onMouseMove)
            return false;

        if(mainOverLayout != -1)
        {
            float deltaF = (float)delta * wheelValue;
            mainScrollY += deltaF;

            //float bottom = (float)GlobalDrawerCollection.GetMainSize() * heightLayout.Metrics.Height;

            if (mainScrollY > 0f)
            {
                //最上位要素より上へ以降としているなら
                mainScrollY = 0f;
            }

            UpdataMainOverLayout(moveMousePos.Y);


            Invalidate();
        }
        else if(subOverLayout != -1)
        {
            float deltaF = (float)delta * wheelValue;
            subScrollY += deltaF;

            float bottom = (float)(GlobalDrawerCollection.GetSubSize()-1) * -1f * heightLayout.Metrics.Height;

            if (subScrollY > 0f)
            {
                //最上位要素より上へ以降としているなら
                subScrollY = 0f;
            }else if(subScrollY < bottom)
            {
                //LogChecker.WriteLog($"subScroll: {subScrollY}, bottom: {bottom}");
                subScrollY = bottom;
            }

            UpdataSubOverLayout(moveMousePos.Y);

            Invalidate();
        }




        return true;
    }


    //表示するlayoutを生成して返す
    public IDWriteTextLayout CreatePathLayout(string path)
    {
        var layout = GlobalDirectWriteFactory.dwFactory.CreateTextLayout(path, fontSetting.textFormat, widthF, maxHeightF);
        layout.WordWrapping = WordWrapping.NoWrap;


        return layout;
    }

    protected override void WndProc(ref Message m)
    {

        base.WndProc(ref m);
    }
}




public class MouseWheelFilter : IMessageFilter
{
    private const int WM_MOUSEWHEEL = 0x020A;

    private DrawerController _target;

    public MouseWheelFilter()
    {
        _target = GlobalDrawerCollection.controller;
    }

    public bool PreFilterMessage(ref Message m)
    {
        if (m.Msg == WM_MOUSEWHEEL)
        {
            int delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF) / 120;
            if (_target.HandleMouseWheel(delta))
            {
                return true;
            }
        }

        return false;
    }
}
