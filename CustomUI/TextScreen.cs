using PublishStructure;
using System;
using System.Collections.Generic;
using System.Net.Mime;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using writting_app.MessageInstance;
using writting_app.MyPieceTable;

namespace writting_app.CustomUI;

internal class TextScreen : SplitContainer
{
    private readonly int splitDistance = 40;

    private FlowLayoutPanel flow;

    public int screenIndex { get; private set; }

    private List<IDisposable> disposables;

    private Control? content;

    private System.Windows.Forms.Timer resizeTimer;
    private bool resized;


    //Pub先でint生成するよりこっちで一回判定するほうが安いはず
    private int pastWidth;

    public ScreenSetting screenSetting { get; private set; }

    public TextScreen()
    {
        this.Resize += ResizeScreen;

        pastWidth = Width;

        screenIndex = GlobalScreenIndex.GetScreenIndex();

        screenSetting = new ScreenSetting(GlobalFontSetting.GetGeneralFont(), screenIndex);

        InitializeSplitContainerSetting();

        flow = new FlowLayoutPanel();
        flow.Dock = DockStyle.Fill;
        Panel1.Controls.Add(flow);

        InitializeComboBox();

        SubscribeScreenChange();

        resizeTimer = new System.Windows.Forms.Timer { Interval = 500 };
        resizeTimer.Tick += (s, e) => { resized = false; resizeTimer.Stop(); };


    }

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
        disposables.Clear();
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            //現在使用しているインデックスを解放
            GlobalScreenIndex.RemoveScreen(screenIndex);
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

    private void InitializeComboBox()
    {
        ComboBox cmbFontSize = new ComboBox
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

        flow.Controls.Add(cmbFontSize);
    }

    private void ComboBoxItemChanged(object? sender, EventArgs e)
    {
        ComboBox cmb = sender as ComboBox;
        if (cmb?.SelectedItem is int size)
        {
            var pub = GlobalMessagePipe.GetPublisher<int, ChangeScreenFont>();
            pub.Publish(screenIndex, new ChangeScreenFont(size));
        }
    }

    private void ResizeScreen(object? sender, EventArgs e)
    {
        if (resized)
            return;

        if (pastWidth != Width)
        {
            resizeTimer.Start();
            resized = true;
            var pub = GlobalMessagePipe.GetPublisher<int, ScreenWidth>();
            pub.Publish(screenIndex, new ScreenWidth(Width));
            pastWidth = Width;
        }
    }

}


public class ScreenSetting
{
    public ScreenSetting(System.Drawing.Font font, int screenIndex) 
    {
        this.font = font;
        fontHeight = font.Height;
        this.screenIndex = screenIndex;
        pieceTable = new PieceTable(screenIndex);
    }

    private PieceTable pieceTable;

    public System.Drawing.Font font { get; private set; }

    public int fontHeight { get; private set; }

    public readonly int screenIndex;

    public void FontSizeChange(int fontSize)
    {
        this.font = GlobalFontSetting.GetFont(fontSize);
        fontHeight = font.Height;

        var pub = GlobalMessagePipe.GetPublisher<int, ChangeScreenFont>();
        pub.Publish(screenIndex, new ChangeScreenFont(fontHeight));

    }

    public PieceTable GetPieceTable()
    {
        return pieceTable;
    }
}