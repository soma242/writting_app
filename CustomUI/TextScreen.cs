using PublishStructure;
using System;
using System.Collections.Generic;
using System.Net.Mime;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using writting_app.MessageInstance;
using writting_app.MyPieceTable;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace writting_app.CustomUI;

internal class TextScreen : SplitContainer
{
    private const int WM_EXITSIZEMOVE = 0x0232;



    private readonly int splitDistance = 40;

    private FlowLayoutPanel flow;

    public int screenIndex { get; private set; }

    private List<IDisposable> disposables;

    private Control? content;


    private System.Windows.Forms.Timer resizeTimer;



    //Pub先でint生成するよりこっちで一回判定するほうが安いはず
    private int pastWidth;
    private int pastHeight;

    public ScreenSetting screenSetting { get; private set; }

    public TextScreen()
    {
        //this.Resize += ResizeScreen;

        pastWidth = Width;
        pastHeight = Height;

        screenIndex = GlobalIndexList.GetScreenIndex();

        screenSetting = new ScreenSetting(GlobalFontSetting.GetGeneralFont(), screenIndex);

        InitializeSplitContainerSetting();

        flow = new FlowLayoutPanel();
        flow.Dock = DockStyle.Fill;
        Panel1.Controls.Add(flow);

        InitializeComboBox();

        //SubscribeScreenChange();

        resizeTimer = new System.Windows.Forms.Timer { Interval = 200 };
        resizeTimer.Tick += (s, e) => { ResizeScreen(); };

        SetStyle(ControlStyles.Selectable, false);




    }

    //現在使われていない
    private void SubscribeScreenChange()
    {
        disposables = new List<IDisposable>();
        /*
        var mainTextSub = GlobalMessagePipe.GetSubscriber<int, ScreenMainTextMessage>();
        var d = mainTextSub.Subscribe(screenIndex, get =>
        {
            Panel2.Controls.Remove(content);
            content?.Dispose();
            content = get.instance;
            Panel2.Controls.Add(content);
        });
        */
        //disposables.Add(d);
        
    }

    private void DisposeSubscribes()
    {
        var span = CollectionsMarshal.AsSpan(disposables);
        foreach (var disposable in span)
        {
            disposable?.Dispose();
        }
        disposables?.Clear();
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            //現在使用しているインデックスを解放
            GlobalIndexList.RemoveScreen(screenIndex);
            DisposeSubscribes();
        }

        base.Dispose(disposing);
    }
    private void InitializeSplitContainerSetting()
    {
        Orientation = Orientation.Horizontal;
        SplitterDistance = splitDistance;
        Panel1MinSize = splitDistance;
        FixedPanel = FixedPanel.Panel1;
        IsSplitterFixed = true;

    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        resizeTimer.Stop();
        resizeTimer.Start();
    }

    private void InitializeComboBox()
    {
        System.Windows.Forms.ComboBox cmbFontSize = new System.Windows.Forms.ComboBox
        {
            Location = new System.Drawing.Point(0, 0),
            Width = 60,
            DropDownStyle = ComboBoxStyle.DropDownList // 選択のみ
        };

        // 選択肢（フォントサイズの例）
        int[] fontSizes = { 8, 9, 10, 11, 12, 14, 16, 18, 20, 24, 28, 32, 36, 48 };
        foreach (var size in fontSizes)
        {
            cmbFontSize.Items.Add(size);
        }

        cmbFontSize.SelectedIndex = 5;

        // イベント登録
        cmbFontSize.SelectedIndexChanged += ComboBoxItemChanged;

        /*
        cmbFontSize.DropDownClosed += (_, __) =>
        {
            BeginInvoke((Action)(() =>
            {
                var pub = GlobalMessagePipe.GetPublisher<ScreenIndex, ReturnScreen>();
                pub.Publish(screenSetting.screenIndex, new ReturnScreen());
            }));
        };
        */

        flow.Controls.Add(cmbFontSize);
    }

    private void ComboBoxItemChanged(object? sender, EventArgs e)
    {
        System.Windows.Forms.ComboBox cmb = sender as System.Windows.Forms.ComboBox;
        if (cmb?.SelectedItem is int size)
        {
            screenSetting.FontSizeChange(size);
            //var pub = GlobalMessagePipe.GetPublisher<int, ChangeScreenFont>();
            //pub.Publish(screenIndex, new ChangeScreenFont(size));
        }

    }

    private void ResizeScreen()
    {


        if (pastWidth != Width)
        {
            var pub = GlobalMessagePipe.GetPublisher<ScreenIndex, ScreenWidth>();
            pub.Publish(screenSetting.screenIndex, new ScreenWidth(Width));
            pastWidth = Width;
        }

        if (pastHeight != Height)
        {
            var pub = GlobalMessagePipe.GetPublisher<ScreenIndex, ScreenHeight>();
            pub.Publish(screenSetting.screenIndex, new ScreenHeight());
            pastHeight = Height;

        }
    }




}


public class ScreenSetting
{
    public ScreenSetting(FontSetting fontSetting, int screenIndex) 
    {
        this.fontSetting = fontSetting;
        fontHeight = font.Height;
        this.screenIndex = new ScreenIndex(screenIndex);
    }


    public System.Drawing.Font font => fontSetting.font;

    public FontSetting fontSetting { get; private set; }
    public IDWriteTextFormat format => fontSetting.textFormat;

    //内部実装でfontHeightFと同じ数値を丸めている。
    public int fontHeight { get; private set; }
    public int halfFontHeight => fontHeight / 2;

    public float fontHeightF => font.GetHeight();
    public float halfFontHeightF => font.GetHeight() * 0.5f;

    public readonly ScreenIndex screenIndex;

    //public readonly ScreenIndex 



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