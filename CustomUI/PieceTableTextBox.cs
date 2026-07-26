using PublishStructure;
using System.Buffers;
using System.Numerics;
using System.Runtime.InteropServices;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.DXGI;
using Vortice.Mathematics;
using writting_app.CustomUI.PeaceTableTextBox;
using writting_app.MessageInstance;
using writting_app.MyPieceTable;


namespace writting_app.CustomUI;

public partial class PieceTableTextBox : Control, IScreenData
{
    //IME入力実装用
    private const int WM_IME_COMPOSITION = 0x010F;
    const int WM_KEYDOWN = 0x0100;
    const int WM_CHAR = 0x0102;


    [DllImport("Imm32.dll")]
    private static extern IntPtr ImmAssociateContext(IntPtr hWnd, IntPtr hIMC);

    [DllImport("Imm32.dll")]
    private static extern IntPtr ImmGetContext(IntPtr hWnd);
    [DllImport("Imm32.dll")]
    private static extern IntPtr ImmReleaseContext(IntPtr hWnd, IntPtr hIMC);



    [DllImport("imm32.dll", CharSet = CharSet.Unicode)]
    private static extern int ImmGetCompositionString(
        IntPtr hIMC, int dwIndex, byte[] lpBuf, int dwBufLen);

    //IMEに対して通知を送って確定を促す
    [DllImport("imm32.dll")]
    static extern bool ImmNotifyIME(
    IntPtr hIMC,
    int dwAction,
    int dwIndex,
    int dwValue
);
    const int NI_COMPOSITIONSTR = 0x0015;
    const int CPS_COMPLETE = 0x0001;

    const int WM_IME_STARTCOMPOSITION = 0x010D; // 269
    const int WM_IME_ENDCOMPOSITION = 0x010E;

    private IntPtr originalContext = IntPtr.Zero;


    private const int GCS_COMPSTR = 0x0008;    // 未確定文字列
    private const int GCS_RESULTSTR = 0x0800;  // 確定文字列

    //WM_CHARのキャンセル用
    private int compositionLength;

    /////////
    //Vortice2D1

    //ControlのHandleに紐づけているので
    //textBoxで保持してResizeに対応させる
    private ID2D1HwndRenderTarget _renderTarget;
    //RenderTargetから生成しているので寿命を合わせる
    private ID2D1SolidColorBrush _brush;
    private ID2D1SolidColorBrush _backBrush;
    private ID2D1SolidColorBrush _selectBackBrush;
    private ID2D1SolidColorBrush _scrollBrush;

    public ID2D1HwndRenderTarget RenderTarget => _renderTarget;
    public ID2D1SolidColorBrush Brush => _brush;
    public ID2D1SolidColorBrush BackBrush => _backBrush;
    public ID2D1SolidColorBrush SelectBackBrush => _selectBackBrush;
    public ID2D1SolidColorBrush ScrollBrush => _scrollBrush;


    private DirectRender renderData;

    /////////
    //Scroll
    const int WM_MOUSEWHEEL = 0x020A;


    //test
    private const float wheelValue = 5.0f;


    //private float lineHeight;

    //現在のスクロール位置
    //基準行が変わるごとに更新されてる
    private float scrollY;

    private float paintLayoutsOrigin
    {
        get { return -1f * scrollY; }
    }
    /*
{
    get;
    set
    {
        LogChecker.WriteLog("set_scrollY: " + value);
        field = value;
    } 
}
    */

    // textScreen移設
    private int pastWidth;
    private int pastHeight;
    private System.Windows.Forms.Timer resizeTimer;



    //行(=改行で区切られた文章)の数(仮想化状態で計算して、出てきたindex番号をもとに描写するtextLayoutを構築する)
    //indexに使用する際int, 行数のプロパティもint 必要な時にfloatにキャストする。
    //private int lineCount => drawer.lineCount;


    /// <summary>
    /// scroll bar
    /// </summary>
    /// 画面縦幅からスクロール領域を生成。
    /// 
    ///
    /// 縦幅と行数をもとにスクロールバーの縦幅を決定。
    /// 論理行をもとに切り下げでstandardIndexを調整する。

    private float barHeightF;

    //スクロールバーの横幅。
    //  描画上の横幅におけるスクロールバーのマージン
    const float scrollBarWidthF = 10f;


    ////////

    private const int proportion = 9;

    private PieceTableDrawer drawer;
    

    //private int lineCount;

    //int compLen = 0;

    string text;
    string preText;


    byte[] composition = null;
    private SizeChangeableList<char> conversions = new SizeChangeableList<char>(25);

    private bool onComposition = false;

    private bool _isImeComposing = false;

    /// <summary>
    /// caret
    /// </summary>
    /// 

    //public float heightF => (float)ClientSize.Height;


    //floatx,y 
    //TextLayout内部での位置(基準点からの位置)と、TextLayoutの位置(左上の基準点)をそれぞれ保持して、変更があるたびに実際の位置を算出。
    //LayoutOrigin + LayoutInner = caretPos
    //Layout内部の位置
    private Vector2 caretPos_LayoutInner;
    //Layoutの位置
    private float caretPos_LayoutOrigin;
    //実用位置
    private Vector2 caretPos;

    //caretと同じ場所から描画を開始するとめり込むので、Updateのタイミングで補正を入れる
    private const float caretOffset = 5f;

    // TextLayoutの表示位置を更にscrollに応じて描画するため、上記要素だけではscrollに対応できていない。
    //private float

    //点滅する操作位置示すやつ
    public System.Windows.Forms.Timer caretTimer { get; }
    private bool caretVisible = true;
    //paintで実際に使用する
    private Rect caretRect;

    private bool caretControl = false;

    private const float caretWidth = 2f;

    private bool caretInner;

    public int height => Height;

    public float heightF { get; private set; }
    public float widthF { get; private set; }



    private ScreenSetting screenSetting;

    private IDisposable disposableChangeFont;
    private IDisposable disposableWidthChange;
    private IDisposable disposableHeightChange;
    private IDisposable disposableCaretControl;
    //private IDisposable disposableLayoutChange;


    public PieceTableTextBox()
    {
        //Width = 500; Height= 500;

        //test
        //scrollY = 50;
        //this.Hide();

        this.SuspendLayout();

        this.ImeMode = ImeMode.On;

        SetStyle(ControlStyles.Selectable | ControlStyles.UserMouse | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
        DoubleBuffered = false;
        TabStop = true;

        caretVisible = false;

        caretTimer = new System.Windows.Forms.Timer { Interval = 500 };
        caretTimer.Tick += (s, e) => { caretVisible = !caretVisible; Invalidate(); };


        //test

        pastWidth = Width;
        pastHeight = Height;

        int screenIndex = GlobalIndexList.GetScreenIndex();

        this.screenSetting = new ScreenSetting(GlobalFontSetting.GetGeneralFont(), screenIndex, this);
        resizeTimer = new System.Windows.Forms.Timer { Interval = 200 };
        resizeTimer.Tick += (s, e) => { 
            ResizeScreen();
        };

        //this.screenSetting = screenSetting;

        LogChecker.WriteLog("fontHeightF: " + screenSetting.halfFontHeightF);
        caretRect = new Rect(4, 4, caretWidth, screenSetting.halfFontHeightF);

        caretInner = true;


        renderData = new DirectRender();

        drawer = new PieceTableDrawer(screenSetting);



        this.ResumeLayout();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);

        CreateRenderTarget();
        renderData.SetRenderTarget(_renderTarget, _brush, _backBrush, _selectBackBrush, _scrollBrush);

        drawer.SetRenderData(renderData);

        //初期化なので後で変更。
        drawer.BuildTextLayouts(this.Size);



        drawer.RequestUpdataPosition();


        SubscriberSubscribe();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        resizeTimer.Stop();
        resizeTimer.Start();
    }

    private void ResizeScreen()
    {
        if (pastWidth != Width)
        {
            _renderTarget.Resize(new SizeI(ClientSize.Width, ClientSize.Height));

            widthF = (float)ClientSize.Width - scrollBarWidthF;

            //TextLayouyの折り返し長さを再設定
            drawer.SetWidthF();

            drawer.RequestUpdataInner();

            pastWidth = Width;

            Invalidate();
        }

        if (pastHeight != Height)
        {
            _renderTarget.Resize(new SizeI(ClientSize.Width, ClientSize.Height));

            heightF = (float)ClientSize.Height;

            //drawer.SetHeight(ClientSize.Height);

            pastHeight = Height;

            Invalidate();

        }
    }


    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DisposeSubscribes();

            renderData.Dispose();
        }
        base.Dispose(disposing);
    }

    private void SubscriberSubscribe()
    {
        disposableChangeFont?.Dispose();
        disposableChangeFont = GlobalMessagePipe.GetSubscriber<ScreenIndex, ChangeScreenFont>().Subscribe(screenSetting.screenIndex, get =>
        {
            //CalculateLineCount();
            drawer.ChangeFont(widthF, this.Height);

            caretRect = new Rect(caretRect.X, caretRect.Y, caretWidth, screenSetting.fontSetting.fontSize);

            drawer.RequestUpdataPosition();
        });



    }

    private void DisposeSubscribes()
    {
        disposableChangeFont?.Dispose();
        disposableWidthChange?.Dispose();
        disposableHeightChange?.Dispose();
        disposableCaretControl?.Dispose();
        //disposableLayoutChange?.Dispose();

    }
    protected override bool IsInputKey(Keys keyData)
    {
        switch (keyData & Keys.KeyCode)
        {
            case Keys.Left:
            case Keys.Right:
            case Keys.Up:
            case Keys.Down:
                return true;
        }
        return base.IsInputKey(keyData);
    }


    protected override void OnPaint(PaintEventArgs e)
    {



        //base.OnPaint(e);
        _renderTarget.BeginDraw();
        _renderTarget.Clear(new Color4(1f, 1f, 1f, 1f));

        if (rangeSelecting)
        {
            drawer.PaintSelectingRange();
        }


        drawer.Paint();

        //未確定文字があるときのみ描画を行う。
        if (conversions.Count > 0)
        {

            //LogChecker.WriteLog("conversion Paint: " + conversions.Count);
            drawer.PaintConversion();
        }




        //分離すると、点滅した部位が次のPaintまで欠落してしまうので改善が思いつくまでここで描写
        //TextLayoutの生成は外で行っているため、処理自体の重い部分を頻繁に呼び出すこと自体は避けられているはず
        if (caretVisible)
        {
            drawer.PaintCaret();

        }


        drawer.PaintScrollBar();

        drawer.PaintAsyncMessage();

        var hr = _renderTarget.EndDraw();

    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        return;
        // ここで上書きしないとかなりちらつく
    }

    //screenへの追加後に手動で呼ぶ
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
        //青
        _selectBackBrush = _renderTarget.CreateSolidColorBrush(new Color4(0.3f, 0.6f, 1f, 1f));

        _scrollBrush = _renderTarget.CreateSolidColorBrush(new Color4(0.5f, 0.5f, 0.5f, 0.5f)); 


    }



    private void HandleComposition()
    {

        IntPtr hIMC = ImmGetContext(this.Handle);


        // 未確定文字
        int compLen = ImmGetCompositionString(hIMC, GCS_COMPSTR, null, 0);
        if (compLen > 0)
        {
            //LogChecker.WriteLog("compLen: " + compLen );
            composition = ArrayPool<byte>.Shared.Rent(compLen);
            _ = ImmGetCompositionString(hIMC, GCS_COMPSTR, composition, compLen);
            //preText = System.Text.Encoding.Unicode.GetString(composition, 0, compLen);

            //ArrayPoolで借りた配列なので、2の乗数のサイズで確保されている。 => 切り取らないと、以前の文字が表示される
            var span = new Span<byte>(composition, 0, compLen);
            var charSpan = MemoryMarshal.Cast<byte, char>(span);

            conversions.OverWriteWithSpan(charSpan);

            LogChecker.WriteLog("compSpan: " + charSpan.Length + " :");

            //未確定文字の内容を更新
            float maxWidth = Width - caretRect.X;
            drawer.ChangeConversionLayout(conversions.AsUsedSpan(), maxWidth);


            ArrayPool<byte>.Shared.Return(composition);

        }

        // 確定文字
        int resLen = ImmGetCompositionString(hIMC, GCS_RESULTSTR, null, 0);
        if (resLen > 0)
        {
            conversions.Clear();

            //LogChecker.WriteLog("resLen: " + resLen + " :");

            composition = ArrayPool<byte>.Shared.Rent(resLen);
            _ = ImmGetCompositionString(hIMC, GCS_RESULTSTR, composition, resLen);


            var span = new Span<byte>(composition, 0, resLen);
            var charSpan = MemoryMarshal.Cast<byte, char>(span);

            compositionLength += charSpan.Length;

            //text = System.Text.Encoding.Unicode.GetString(composition, 0, resLen);


            drawer.AddChar(charSpan);


            ArrayPool<byte>.Shared.Return(composition);


        }
        Invalidate();
    }

    private void ControlKeyDown(char c)
    {
        //LogChecker.WriteLog($"input: {c}");
        switch (c)
        {
            //改行
            //働いていない。
            case '\n':
                //if (_isImeComposing)
                //    break;
                //drawer.LineBreak();
                break;

            //自環境ではこれが働いている
            case '\r':
                //if (_isImeComposing)
                //    break;
                LogChecker.Clear();
                LogChecker.WriteLog("Enter ");

                drawer.LineBreak();
                //float layoutOrigin = drawer.GetCurrentLayoutOrigin();
                Invalidate();
                break;
            //バックスペース
            case '\b':
                LogChecker.Clear();
                LogChecker.AddChara('b');
                drawer.BackRequest();
                Invalidate();
                break;

        }

    }











    private bool HandleKey(Keys key)
    {


        switch (key)
        {
            case Keys.Up:
                drawer.UpKeyRequest();
                Invalidate();

                return true;
            case Keys.Down:
                drawer.DownKeyRequest();
                Invalidate();

                return true;
            case Keys.Right:
                drawer.RigthKeyRequest();
                Invalidate();
                return true;

            case Keys.Left:
                drawer.LeftKeyRequest();
                Invalidate();

                return true;

           // case Keys.Back:

                //return true;
            //case Keys.Delete:

              //  return true;
        }

        return false;
    }

    internal void HandleControlKey(Keys key)
    {
        switch (key)
        {
            case Keys.C:
                if (!drawer.CheckRangeSelecting())
                    return;
                LogChecker.WriteLog("Copy");
                drawer.CopyRangeRequest();

                return;
            case Keys.X:
                if (!drawer.CheckRangeSelecting())
                    return;
                LogChecker.WriteLog("Copy");
                drawer.CopyRangeAndDeleteRequest();

                //caret位置の変更
                drawer.RequestUpdataPosition();

                Invalidate();

                return;
            case Keys.V:

                drawer.PasteRequest();
                Invalidate();
                return;

            case Keys.S:
                drawer.SaveRequest();
                Invalidate();

                return;
            case Keys.Z:
                drawer.UndoRequest();
                Invalidate();
                return;
            case Keys.Y:
                drawer.RedoRequest();
                Invalidate();
                return;
            default:
                return;
        }


        //描画Layoutの基準位置
        //呼び出しもとでlayoutsOriginを決定してから呼び出す。
        /*
        private void UpdataLayoutsPosition()
        {

            caretPos.Y = caretPos_LayoutOrigin + caretPos_LayoutInner.Y + layoutsOrigin;
            caretRect.Y = caretPos.Y + caretOffset;


            Invalidate();
        }
        */
    }




}


public class DirectRender 
{
    public ID2D1HwndRenderTarget? renderTarget;
    // 以下はRenderTargetから生成しているので寿命を合わせる
    public ID2D1SolidColorBrush? brush;
    public ID2D1SolidColorBrush? backBrush;
    public ID2D1SolidColorBrush? selectBackBrush;
    public ID2D1SolidColorBrush? scrollBrush;

    public DirectRender()
    {

    }

    public void Dispose()
    {
        renderTarget.Dispose();
        brush.Dispose();
        backBrush.Dispose();
        selectBackBrush.Dispose();
        scrollBrush.Dispose();

    }

    public void SetRenderTarget(ID2D1HwndRenderTarget renderTarget, ID2D1SolidColorBrush brush, ID2D1SolidColorBrush backBrush, ID2D1SolidColorBrush selectBackBrush, ID2D1SolidColorBrush scrollBrush)
    {
        this.renderTarget = renderTarget;
        this.brush = brush;
        this.backBrush = backBrush;
        this.selectBackBrush = selectBackBrush;
        this.scrollBrush = scrollBrush;
    }
}

public class ScreenSetting
{
    public ScreenSetting(FontSetting fontSetting, int screenIndex, IScreenData screenData)
    {
        this.fontSetting = fontSetting;
        fontHeight = font.Height;
        this.screenIndex = new ScreenIndex(screenIndex);

        this.screenData = screenData;
    }


    public System.Drawing.Font font => fontSetting.font;


    public FontSetting fontSetting { get; private set; }
    public IDWriteTextFormat format => fontSetting.textFormat;

    //内部実装でfontHeightFと同じ数値を丸めており、繰り返し使うのでキャッシュ
    public int fontHeight { get; private set; }
    public int halfFontHeight => fontHeight / 2;

    public float fontHeightF => font.GetHeight();
    public float halfFontHeightF => font.GetHeight() * 0.5f;

    public readonly ScreenIndex screenIndex;

    //public readonly ScreenIndex 


    //temp
    public IScreenData screenData;



    public void FontSizeChange(int fontSize)
    {
        if (fontSize == fontSetting.fontSize)
            return;

        this.fontSetting = GlobalFontSetting.GetFont(fontSize);
        fontHeight = font.Height;

        var pub = GlobalMessagePipe.GetPublisher<ScreenIndex, ChangeScreenFont>();
        pub.Publish(screenIndex, new ChangeScreenFont(fontHeight));

    }


}





public readonly struct ScreenIndex : IEquatable<ScreenIndex>
{
    public readonly int index;

    public ScreenIndex(int index)
    {
        this.index = index;
    }

    public bool Equals(ScreenIndex other) => other.index == index;

    public override int GetHashCode() => index.GetHashCode();

}



public interface IScreenInstanse
{
    public Control view { get; }


}
