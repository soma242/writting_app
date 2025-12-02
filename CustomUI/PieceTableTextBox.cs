using PublishStructure;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using writting_app.CustomUI.PeaceTableTextBox;
using writting_app.MessageInstance;
using writting_app.MyPieceTable;


namespace writting_app.CustomUI;

public class PieceTableTextBox : Control
{
    private const int WM_IME_COMPOSITION = 0x010F;
    const int WM_KEYDOWN = 0x0100;
    const int WM_CHAR = 0x0102;


    [DllImport("Imm32.dll")]
    private static extern IntPtr ImmAssociateContext(IntPtr hWnd, IntPtr hIMC);

    [DllImport("Imm32.dll")]
    private static extern IntPtr ImmGetContext(IntPtr hWnd);



    [DllImport("imm32.dll", CharSet = CharSet.Unicode)]
    private static extern int ImmGetCompositionString(
        IntPtr hIMC, int dwIndex, byte[] lpBuf, int dwBufLen);

    private IntPtr originalContext = IntPtr.Zero;


    private const int GCS_COMPSTR = 0x0008;    // 未確定文字列
    private const int GCS_RESULTSTR = 0x0800;  // 確定文字列

    private const int proportion = 9;

    private PieceTableDrawer drawer;


    //private int lineCount;

    //int compLen = 0;

    string text;
    string preText;

    
    byte[] composition = null;
    private SizeChangeableList<char> conversions = new SizeChangeableList<char>(25);

    private bool onComposition = true;

    //点滅する操作位置示すやつ
    private System.Windows.Forms.Timer caretTimer;
    private bool caretVisible = true;
    private Rectangle caretRect;



    private ScreenSetting screenSetting;

    private IDisposable disposableChangeFont;
    private IDisposable disposableWidthChange;


    public PieceTableTextBox(ScreenSetting screenSetting)
    {
        Width = 500; Height= 500;

        this.ImeMode = ImeMode.On;

        SetStyle(ControlStyles.Selectable | ControlStyles.UserMouse | ControlStyles.UserPaint  , true);
        TabStop = true;

        caretVisible = false;

        caretTimer = new System.Windows.Forms.Timer { Interval = 500 };
        caretTimer.Tick += (s, e) => { caretVisible = !caretVisible; Invalidate(caretRect); };

        caretRect = new Rectangle(0, 0, 5, 10);

        //test
        this.screenSetting = screenSetting;
        drawer = new PieceTableDrawer(screenSetting);

        disposableChangeFont = GlobalMessagePipe.GetSubscriber<int, ChangeScreenFont>().Subscribe(screenSetting.screenIndex, get =>
        {
            CalculateLineCount();
        });
        disposableChangeFont = GlobalMessagePipe.GetSubscriber<int, ScreenWidth>().Subscribe(screenSetting.screenIndex, get =>
        {
            CalculateLineCount();
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DisposeSubscribes();
        }
        base.Dispose(disposing);
    }

    private void DisposeSubscribes()
    {
        disposableChangeFont?.Dispose();
        disposableWidthChange?.Dispose();

    }

    protected override void WndProc(ref Message m)
    {
        const int WM_SETFOCUS = 0x0007;
        const int WM_KILLFOCUS = 0x0008;

        switch (m.Msg)
        {
            //選択されたとき
            case WM_SETFOCUS:
                caretTimer.Start();

                originalContext = ImmGetContext(this.Handle);
                ImmAssociateContext(this.Handle, originalContext);
                break;
            //選択が外れた時
            case WM_KILLFOCUS:
                caretVisible = false;
                caretTimer.Stop();

                ImmAssociateContext(this.Handle, IntPtr.Zero);
                break;
            //control系の入力を処理する
            case WM_KEYDOWN:
                //HandleKeyDownRaw((int)m.WParam);
                break;
            //IME入力を受け取る
            case WM_IME_COMPOSITION:
                HandleComposition();
                break;
            //半角入力を受け取るために WM_CHAR　で WM_KEYDOWN以外のcharを扱う。
            //boolで処理
            case WM_CHAR:
                //Composition(IME)との重複入力を避ける
                if (onComposition)
                {
                    break;
                }
                char c = (char)m.WParam;
                if (char.IsControl(c))
                {
                    // Backspace などは無視する
                    base.WndProc(ref m);
                    break;
                }
                text += c;    // 半角英数字を追加
                Invalidate();
                break ;

        }

        base.WndProc(ref m);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        if (conversions.Count > 0) 
        {
            drawer.PaintConversion(e, conversions.AsUsedSpan());
        }

        drawer.Paint(e);

        


        if (caretVisible)
        {
            e.Graphics.FillRectangle(Brushes.Black, caretRect);
        }
    }

    private void HandleComposition()
    {

        IntPtr hIMC = ImmGetContext(this.Handle);


        // 未確定文字
        int compLen = ImmGetCompositionString(hIMC, GCS_COMPSTR, null, 0);
        if (compLen > 0)
        {
            composition = ArrayPool<byte>.Shared.Rent(compLen);
            _ = ImmGetCompositionString(hIMC, GCS_COMPSTR, composition, compLen);
            preText = System.Text.Encoding.Unicode.GetString(composition, 0, compLen);

            var span = new Span<byte>(composition);
            var charSpan = MemoryMarshal.Cast<byte, char>(span);

            conversions.OverWriteWithSpan(charSpan);

            ArrayPool<byte>.Shared.Return(composition);

        }

        // 確定文字
        int resLen = ImmGetCompositionString(hIMC, GCS_RESULTSTR, null, 0);
        if (resLen > 0)
        {
            LogChecker.WriteLog("resLen: " + resLen + " :");
            onComposition = true;

            composition = ArrayPool<byte>.Shared.Rent(resLen);
            _ = ImmGetCompositionString(hIMC, GCS_RESULTSTR, composition, resLen);


            var span = new Span<byte>(composition).Slice(0, resLen);
            var charSpan = MemoryMarshal.Cast<byte, char>(span);
            //text = System.Text.Encoding.Unicode.GetString(composition, 0, resLen);
            drawer.AddChar(charSpan);
            LogChecker.WriteLog("addSpan: " + charSpan.Length + " :");

            ArrayPool<byte>.Shared.Return(composition);

        }
        Invalidate();
    }

    private async Task CalculateLineCount()
    {
        /*
        currentCts.Cancel();

        var cts = new CancellationTokenSource();
        currentCts = cts;
        var token = cts.Token;

        int width = Width * proportion / 10;

        //だいぶ重い。フォントの変更や画面サイズの変更で呼ばれる。
        await table.ChangeLineCount(width / screenSetting.fontHeight, token);
        */


    }
}
