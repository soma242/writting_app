using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;
using System.Reflection.Metadata;
using System.Security.Policy;
using System.Text;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.DXGI;
using Vortice.Mathematics;
using writting_app.GlobalClass;
using writting_app.Test;
using static System.Net.Mime.MediaTypeNames;

namespace writting_app;

//DirectWriteの非折り返しをTest
//  MMFの文字列読み込みのテストに流用
public class TestTabFiles: Control
{

    //ControlのHandleに紐づけているので
    //textBoxで保持してResizeに対応させる
    private ID2D1HwndRenderTarget _renderTarget;

    //RenderTargetから生成しているので寿命を合わせる
    private ID2D1SolidColorBrush _brush;

    //おそらく使いまわせるのでfontSettingに保持しておく
    private IDWriteTextFormat _textFormat;

    //都度生成して自作リストに格納
    //ArrayCopyによる位置ずらし、配列サイズのResize、Countをもっておく、取り除くときはDisposeと位置調整
    private IDWriteTextLayout _textLayout;

    private System.Drawing.Font font;

    private char[] testArray = "test_Text_OnDirectWrite, aaaaaaaaaaaaiiiiii星の空".ToCharArray();


    private EventHandler? _handleCreatedHandler;


    public TestTabFiles()
    {
        //| ControlStyles.Opaque
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
        DoubleBuffered = false;

        font = GlobalFontSetting.testFont;

        Width = 400; Height = 400;


        CreateTextFormat();
        CreateTextLayout();

        _handleCreatedHandler = (_, __) =>
        {
            CreateRenderTarget();
            LogChecker.WriteLog("_________testCreatedHandler________");
            //this.HandleCreated -= _handleCreatedHandler;
        };

        this.HandleCreated += _handleCreatedHandler;


    }

    protected override void OnPaint(PaintEventArgs e)
    {
        //LogChecker.WriteLog("paint");

        //CreateRenderTarget();
        if (_renderTarget == null) return;

        //Sizeを合わせないと文字が引き延ばされる。
        _renderTarget.Resize(new SizeI(ClientSize.Width, ClientSize.Height));



        _renderTarget.BeginDraw();
        _renderTarget.Clear(new Color4(1f, 1f, 1f, 1f));

        //e.Graphics.DrawRectangle(Pens.White, new Rectangle(new Point(0, 0), new System.Drawing.Size(400, 400)));



        if (_textLayout != null)
        {
            _textLayout.MaxWidth = Width - 10;
            _textLayout.MaxHeight = Height;
            _renderTarget.DrawTextLayout(new Vector2(4, 4), _textLayout, _brush);
        }


        var hr = _renderTarget.EndDraw();
        if (hr.Failure)
        {
            _renderTarget.Dispose();
            _renderTarget = null;
        }
    }

    private void CreateTextFormat()
    {
        _textFormat?.Dispose();
        _textFormat = GlobalDirectWriteFactory.dwFactory_AllowSpan.CreateTextFormat(GlobalFontSetting.fontName, null, FontWeight.Normal, Vortice.DirectWrite.FontStyle.Normal, FontStretch.Normal, font.Size);
    }


    //何度も行う
    //ここで必要なデータはキャッシュの有無を考えるべき
    private void CreateTextLayout()
    {

        _textLayout?.Dispose();
        //最大値のWidth, Height

        ////MMF
        /*
        var tmmf = new TestMemoryMappedFile();
        var charSpan = tmmf.ReadFile();
        unsafe
        {
            fixed (char* p = charSpan)
            {
                _textLayout = GlobalDirectWriteFactory.dwFactory_AllowSpan.CreateTextLayout(
                    p,
                    (uint)charSpan.Length,
                    _textFormat,
                    200,
                    Height
                );
            }
        }
        */
        ////

        ////

        var testSpan = new Span<char>(testArray);
        unsafe
        {
            fixed (char* p = testSpan)
            {
                _textLayout = GlobalDirectWriteFactory.dwFactory_AllowSpan.CreateTextLayout(
                    p,
                    (uint)testSpan.Length,
                    _textFormat,
                    200,
                    Height
                );
            }
        }
        
        ////

        //_textLayout = _dwFactory.CreateTextLayout(, _textFormat, Width, Height);
        _textLayout.TextAlignment = TextAlignment.Leading;
        _textLayout.ParagraphAlignment = ParagraphAlignment.Near;

        //改行を行わないように設定
        _textLayout.WordWrapping = WordWrapping.NoWrap;

        //IDWriteInlineObject(interface)の生成。
        //省略した際に...を表示するために使用。生成されるのは
        //ポインタのラッパークラス
        //SetTrimmingの引数として用いられ、必要なタイミングまでの生存を担保するためにその内部でGC.KeepAlive()を用いられている。
        //  => そのタイミングまで活きていればいいという設計ことのはずなので、SetTrimmingの際にのみ必要でそのあと(設定の変更後)に生存している必要はなさそう。
        //
        var ellipsis = GlobalDirectWriteFactory.dwFactory_AllowSpan.CreateEllipsisTrimmingSign(_textFormat);

        _textLayout.SetTrimming(
            new Trimming()
            {
                Granularity = TrimmingGranularity.Character
            },
            ellipsis);

        LogChecker.WriteLog("layoutCreated");
    }

    private void CreateRenderTarget()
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
        _brush = _renderTarget.CreateSolidColorBrush(new Color4(0f, 0f, 0f, 1f));
    }
}

