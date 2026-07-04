using PublishStructure;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Vortice.Direct2D1;
using Vortice.DXGI;
using Vortice.Mathematics;
using writting_app.CustomUI.PeaceTableTextBox;
using writting_app.GlobalClass;
using writting_app.MessageInstance;
using writting_app.MyPieceTable;


namespace writting_app.CustomUI;

public partial class PieceTableTextBox : Control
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
    private ID2D1SolidColorBrush _selecctBackBrush;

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

    //スクロールによる移動量
    //private float scrollSize;


    //スクロールの下部分のマージン
    private const float marginSize = 400f;

    //行(=改行で区切られた文章)の数(仮想化状態で計算して、出てきたindex番号をもとに描写するtextLayoutを構築する)
    //indexに使用する際int, 行数のプロパティもint 必要な時にfloatにキャストする。
    //private int lineCount => drawer.lineCount;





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
    private System.Windows.Forms.Timer caretTimer;
    private bool caretVisible = true;
    //paintで実際に使用する
    private Rect caretRect;

    private bool caretControl = false;

    private const float caretWidth = 2f;

    private bool caretInner;

    private float heightF;



    private ScreenSetting screenSetting;

    private IDisposable disposableChangeFont;
    private IDisposable disposableWidthChange;
    private IDisposable disposableHeightChange;
    private IDisposable disposableCaretControl;
    //private IDisposable disposableLayoutChange;


    public PieceTableTextBox(ScreenSetting screenSetting)
    {
        //Width = 500; Height= 500;

        //test
        //scrollY = 50;


        this.ImeMode = ImeMode.On;

        SetStyle(ControlStyles.Selectable | ControlStyles.UserMouse | ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint, true);
        SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
        DoubleBuffered = false;
        TabStop = true;

        caretVisible = false;

        caretTimer = new System.Windows.Forms.Timer { Interval = 500 };
        caretTimer.Tick += (s, e) => { caretVisible = !caretVisible; Invalidate(); };


        //test
        this.screenSetting = screenSetting;

        LogChecker.WriteLog("fontHeightF: " + screenSetting.halfFontHeightF);
        caretRect = new Rect(4, 4, caretWidth, screenSetting.halfFontHeightF);

        caretInner = true;


        renderData = new DirectRender();

        drawer = new PieceTableDrawer(screenSetting);

        this.HandleCreated += (_, __) =>
        {
            CreateRenderTarget();
            renderData.SetRenderTarget(_renderTarget, _brush, _backBrush, _selecctBackBrush);

            drawer.SetRenderData(renderData);

            //初期化なので後で変更。
            drawer.BuildTextLayouts(this.Size);

            float layoutOrigin = drawer.GetCurrentLayoutOrigin();
            UpdateLayoutOriginPosition(layoutOrigin);

            ReflectionCaretRect_Origin();




            SubscriberSubscribe();

        };


    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DisposeSubscribes();
            _renderTarget?.Dispose();
            _brush?.Dispose();
            _backBrush?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void SubscriberSubscribe()
    {
        disposableChangeFont?.Dispose();
        disposableChangeFont = GlobalMessagePipe.GetSubscriber<ScreenIndex, ChangeScreenFont>().Subscribe(screenSetting.screenIndex, get =>
        {
            //CalculateLineCount();
            drawer.ChangeFont((float)this.Width, this.Height);

            caretRect = new Rect(caretRect.X, caretRect.Y, caretWidth, screenSetting.fontSetting.fontSize);
            float layoutOrigin = drawer.GetCurrentLayoutOrigin();
            UpdateLayoutOriginPosition(layoutOrigin);
            UpdateLayoutInnerPosition(drawer.GetInnerPoint());

            //反映
            ReflectionCaretRect_Inner();

            Invalidate();
        });

        disposableWidthChange?.Dispose();
        disposableWidthChange = GlobalMessagePipe.GetSubscriber<ScreenIndex, ScreenWidth>().Subscribe(screenSetting.screenIndex, get =>
        {
            _renderTarget.Resize(new SizeI(ClientSize.Width, ClientSize.Height));

            //TextLayouyの折り返し長さを再設定
            drawer.SetWidthF(ClientSize.Width);
            //CalculateLineCount();

            UpdateLayoutInnerPosition(drawer.GetInnerPoint());
            ReflectionCaretRect_Inner();

        });

        disposableHeightChange?.Dispose();
        //TextBoxの親の縦のサイズ変更に反応。
        disposableHeightChange = GlobalMessagePipe.GetSubscriber<ScreenIndex, ScreenHeight>().Subscribe(screenSetting.screenIndex, get =>
        {
            _renderTarget.Resize(new SizeI(ClientSize.Width, ClientSize.Height));

            heightF = (float)ClientSize.Height;

            drawer.SetHeight(ClientSize.Height);
            Invalidate();
        });



        /*
        disposableLayoutChange = GlobalMessagePipe.GetSubscriber<int, TextLayoutHeightChange>().Subscribe(screenSetting.screenIndex, get =>
        {
            UpdateLayoutOriginPosition();
        });
        */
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
            drawer.PaintSelectingRange(paintLayoutsOrigin);
        }


        drawer.Paint(paintLayoutsOrigin);

        //未確定文字があるときのみ描画を行う。
        if (conversions.Count > 0)
        {

            //LogChecker.WriteLog("conversion Paint: " + conversions.Count);
            drawer.PaintConversion(caretPos);
        }




        //分離すると、点滅した部位が次のPaintまで欠落してしまうので改善が思いつくまでここで描写
        //TextLayoutの生成は外で行っているため、処理自体の重い部分を頻繁に呼び出すこと自体は避けられているはず
        if (caretVisible)
        {
            _renderTarget.FillRectangle(in caretRect, _brush);
        }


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
        _selecctBackBrush = _renderTarget.CreateSolidColorBrush(new Color4(0.3f, 0.6f, 1f, 1f));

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
            Vector2 point = drawer.AddChar(charSpan);
            UpdateLayoutInnerPosition(point);
            //反映
            ReflectionCaretRect_Inner();

            //LogChecker.WriteLog(charSpan.ToString());

            ArrayPool<byte>.Shared.Return(composition);


        }
        Invalidate();
    }

    private void ControlKeyDown(char c)
    {
        //LogChecker.WriteLog("okEnter");
        switch (c)
        {
            //改行
            //働いていない。
            case '\n':
                //if (_isImeComposing)
                //    break;
                drawer.LineBreak();
                break;

            //自環境ではこれが働いている
            case '\r':
                //if (_isImeComposing)
                //    break;
                LogChecker.Clear();
                LogChecker.WriteLog("Enter ");

                drawer.LineBreak();
                float layoutOrigin = drawer.GetCurrentLayoutOrigin();
                UpdateLayoutOriginPosition(layoutOrigin);
                UpdateLayoutInnerPosition(new Vector2(0f, 0f));
                //反映
                ReflectionCaretRect_Inner();
                break;
            //バックスペース
            case '\b':
                LogChecker.AddChara('b');
                break;

        }

    }







    private void ScrollPosition(bool upWheel)
    {
        //scrollY、virtualSumHeightは正の値であり、0-最大までのscrollYで描画位置を規定する場合、逆方向になってしまうので、大きい値となるscrollYで引いている
        //paintLayoutsOrigin = drawer.virtualSumHeight - scrollY;

        LogChecker.Clear();
        LogChecker.WriteLog("bool:" + upWheel + ", ");
        LogChecker.WriteLog(paintLayoutsOrigin.ToString());

        if (upWheel)
        {
            if (drawer.MoveUpChecker(paintLayoutsOrigin, out float offset))
            {
                scrollY += offset;
                //内部でlock
                //paintLayoutsOrigin = drawer.virtualSumHeight - scrollY;
            }
        }
        else
        {
            if (drawer.MoveDownChecker(paintLayoutsOrigin, out float offset))
            {
                //LogChecker.WriteLog("_offset:" + offset);
                scrollY -= offset;
                //内部でlock
                //paintLayoutsOrigin = drawer.virtualSumHeight - scrollY;
            }

        }

        //click継続中ならば
        if (mouseDown)
        {
            drawer.MouseMoveSelect(moveMousePoint);
        }

        //
        UpdateLayoutOriginPosition(drawer.GetCurrentLayoutOrigin());

        ReflectionCaretRect_Origin();

        Invalidate();
    }




    private bool HandleKey(Keys key)
    {


        switch (key)
        {
            case Keys.Up:
                int currentStandard = drawer.GetStandardIndex();
                if (drawer.UpKey(out bool lineMoveUp))
                {
                    //行内での行移動か行間移動が実行された。論理位置は既に更新済み
                    //Layoutの移動なども既に行っている。

                    //layoutArray基準でのlayoutの位置
                    float layoutOrigin = drawer.GetCurrentLayoutOrigin();
                    //layout内部での位置
                    Vector2 pointUp = drawer.GetInnerPoint();


                    if (lineMoveUp)
                    {
                        //行間移動が実行された場合

                        UpdateLayoutOriginPosition(layoutOrigin);

                        if(currentStandard != drawer.GetStandardIndex())
                        {
                            //基準行が変化していたなら

                            float offset = drawer.GetStandardLayoutHeightWithoutLast();
                            scrollY = offset;
                        }
                    }
                    else
                    {
                        //論理行内部での行移動
                        if (layoutOrigin + pointUp.Y + paintLayoutsOrigin < 0 )
                        {
                            //移動後の選択位置が
                            //論理行内での行移動を行って、かつ移動後の位置が画面内に表示されていない場合の移動。
                            //  paintLayoutsOrigin  =>  描画画面内のlayoutArrayの描画開始基準位置
                            //  layoutOrigin + pointUp.Y + paintLayoutsOrigin   =>  選択位置の描画画面基準での位置

                            //LogChecker.WriteLog($"___layoutOrigin: {layoutOrigin}, pointUpY: {pointUp.Y}, paintLayoutsOrigin: {paintLayoutsOrigin}");

                            // 以前の選択位置のyから移動後の選択位置のyを減算
                            float lineHeight = caretPos_LayoutInner.Y - pointUp.Y;
                            scrollY -= lineHeight;

                        }
                    }


                    //Layout内部位置
                    UpdateLayoutInnerPosition(pointUp);

                    //反映
                    ReflectionCaretRect_Inner();

                    caretVisible = false;
                    Invalidate();
                    return true;
                }


                return true;
            case Keys.Down:
                if (drawer.DownKey(out bool lineMoveDown))
                {

                    if (lineMoveDown)
                    {
                        //行間移動が実行された
                        //
                        float offset = drawer.GetCurrentLayoutHeight();
                        //scrollY += offset;
                        float layoutOrigin = drawer.GetCurrentLayoutOrigin();
                        UpdateLayoutOriginPosition(layoutOrigin);
                    }

                    Vector2 pointDown = drawer.GetInnerPoint();
                    UpdateLayoutInnerPosition(pointDown);

                    //反映
                    ReflectionCaretRect_Inner();

                    caretVisible = false;
                    Invalidate();
                    return true;
                }


                return true;
            case Keys.Right:
                if (drawer.RightKey())
                {
                    if (drawer.CheckDownLayout())
                    {
                        float offset = drawer.UpdateDownLayout();
                        scrollY += offset;
                    }

                    float layoutOrigin = drawer.GetCurrentLayoutOrigin();
                    UpdateLayoutOriginPosition(layoutOrigin);

                }
                //ここは操作位置が一番最初のとき以外は通る
                Vector2 pointRight = drawer.GetInnerPoint();
                UpdateLayoutInnerPosition(pointRight);

                //反映
                ReflectionCaretRect_Inner();

                caretVisible = false;
                Invalidate();
                return true;

            case Keys.Left:
                LogChecker.WriteLog("_leftKey");

                bool lineMove = true;

                //論理行の移動を行ったかどうか
                //  移動実行時は選択位置の移動のみを行う
                if (drawer.LeftKey())
                {
                    //行の移動を行った

                    if (drawer.CheckUpLayout())
                    {
                        //もともとの行が基準行だった

                        //layoutArrayの更新を行う
                        float offset = drawer.UpdateUpLayout();
                        //scrollY -= offset;
                        //paintLayoutsOrigin = drawer.virtualSumHeight - scrollY;

                        //新たに生成されたlayoutの最後の行を除いた高さをscrollYに代入
                        scrollY = offset;
                    } 

                    //caretのための処理
                    //layoutArray基準での現在行の位置
                    float layoutOrigin = drawer.GetCurrentLayoutOrigin();
                    UpdateLayoutOriginPosition(layoutOrigin);


                }
                else
                {
                    lineMove = false;
                }


                //ここは操作位置が一番最初のとき以外は通る
                //内部でcurrentLineを使用しているのでLeftKey()より先に動かせない。
                Vector2 point = drawer.GetInnerPoint();

                if (!lineMove)
                {
                    //行移動を実行していない。

                    float layoutOrigin = drawer.GetCurrentLayoutOrigin();


                    if (layoutOrigin + point.Y + paintLayoutsOrigin < 0)
                    {
                        //移動後の選択位置が
                        //論理行内での行移動を行って、移動後の位置が画面内に表示されていない場合の移動。

                        // point => layout内での現在位置
                        // 
                        float lineHeight = caretPos_LayoutInner.Y - point.Y;
                        scrollY -= lineHeight;

                    }
                }



                UpdateLayoutInnerPosition(point);

                //反映
                ReflectionCaretRect_Inner();

                caretVisible = false;
                Invalidate();

                return true;

            case Keys.Back:

                return true;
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
                drawer.CopyRangeAsync();
                return;
            case Keys.X:
                if (!drawer.CheckRangeSelecting())
                    return;
                LogChecker.WriteLog("Copy");
                drawer.CopyRangeAndDelete();

                //caret位置の変更
                float layoutOrigin_xKey = drawer.GetCurrentLayoutOrigin();
                UpdateLayoutOriginPosition(layoutOrigin_xKey);
                Vector2 point_xKey = drawer.GetInnerPoint();
                UpdateLayoutInnerPosition(point_xKey);

                //反映
                ReflectionCaretRect_Inner();

                caretVisible = false;
                Invalidate();


                return;
            case Keys.V:
                if (drawer.PasteFromClipboard(out bool lineBreak))
                {
                    if (lineBreak)
                    {
                        float layoutOrigin = drawer.GetCurrentLayoutOrigin();
                        UpdateLayoutOriginPosition(layoutOrigin);
                    }

                    Vector2 point = drawer.GetInnerPoint();
                    UpdateLayoutInnerPosition(point);

                    ReflectionCaretRect_Inner();

                    Invalidate();
                }


                return;

            case Keys.S:
                SaveTextRequest();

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

    private void SaveTextRequest()
    {
        //操作を不可能にする
        //saveを実行。
    }


}


public class DirectRender 
{
    public ID2D1HwndRenderTarget? renderTarget;
    // 以下はRenderTargetから生成しているので寿命を合わせる
    public ID2D1SolidColorBrush? brush;
    public ID2D1SolidColorBrush? backBrush;
    public ID2D1SolidColorBrush? selectBackBrush;

    public DirectRender()
    {

    }

    public void SetRenderTarget(ID2D1HwndRenderTarget renderTarget, ID2D1SolidColorBrush brush, ID2D1SolidColorBrush backBrush, ID2D1SolidColorBrush selectBackBrush)
    {
        this.renderTarget = renderTarget;
        this.brush = brush;
        this.backBrush = backBrush;
        this.selectBackBrush = selectBackBrush;
    }
}
