using PublishStructure;
using System;
using System.Windows.Forms;
using writting_app.MessageInstance;

namespace writting_app.CustomUI;

public class AlignmentPanel: Panel
{


    //GlobalFilePathのFastQueueから空いているインデックスをもらい、MessagePipeのKeyに用いる。
    //disposeもここから行う
    //public int alignmentIndex {  get; private set; }

    //自分の属するTextScreenControlのインデックス
    private ScreenSetting screenSetting;

    public AlignmentData alignmentData { get; private set; }



    //public System.Drawing.Font font { get; private set; }


    //IPublisher<int, AlignmentWidth> widthPub;

    private IAlignable[]? alignables;

    private IDisposable disposableChangeFont;
    private IDisposable disposableAligneCall;
    private IDisposable disposableListChanged;
    private IDisposable disposableWidthChanged;

    public AlignmentPanel(ScreenSetting screenSetting, DrawKind kind)
    {

        //Dock化されてwidthが変更された後に描写される(この時点のwidthはこのあと変更される)ので、各コンポーネントの初期化においてwidthは使用せず、変更時に受け取るための準備だけする。

        //this.Scroll += ScrollPointChange;
        //test用

        //
        
        this.screenSetting = screenSetting;
        //alignmentIndex = GlobalFilePath.alignmentIndex

        this.alignmentData = new AlignmentData(screenSetting);


        //widthPub = GlobalMessagePipe.GetPublisher<int, AlignmentWidth>();

        var fontSub = GlobalMessagePipe.GetSubscriber<ScreenIndex, ChangeScreenFont>();
        disposableChangeFont = fontSub.Subscribe(screenSetting.screenIndex, get =>
        {
            AligneAlignables();
        });
        var callSub = GlobalMessagePipe.GetSubscriber<ScreenIndex, AlignCall>();
        disposableAligneCall = callSub.Subscribe(screenSetting.screenIndex, get =>
        {
            AligneAlignables();
        });
        var listChangedSub = GlobalMessagePipe.GetSubscriber<AligneListChanged>();
        disposableListChanged = listChangedSub.Subscribe(get =>
        {
            AligneAlignables();
        });

        disposableWidthChanged = GlobalMessagePipe.GetSubscriber<ScreenIndex, ScreenWidth>().Subscribe(screenSetting.screenIndex, get =>
        {
            ResizeAlignment();
        });

        this.Scroll += (_, _) =>
        {
            Invalidate();
        };
        



        this.SuspendLayout();
        switch (kind) { 
            case DrawKind.all:
                SetAllAlignment();
                break;

            case DrawKind.mainText:

                alignables = new IAlignable[2];

                var mainTextButton = new UserPaintButton(ControlButtonKind.maintext, alignmentData);
                mainTextButton.Location = new Point(0, 0);
                mainTextButton.Height = 500;
                    //this.Width;
                this.Controls.Add(mainTextButton);
                alignables[0] = mainTextButton;

                var panel = new TreePaintPanel(DrawKind.mainText, alignmentData, true);
                panel.Location = new Point(0, 0);
                panel.Height = 500;


                alignables[1] = panel;

               this.Controls.Add(panel);

                AligneAlignables();
                break;

            default:
                break;
        }
        this.ResumeLayout();
    }

    private void SetAllAlignment()
    {
        alignables = new IAlignable[2];

        var mainTextButton = new UserPaintButton(ControlButtonKind.maintext, alignmentData);
        //mainTextButton.Location = new Point(0, 0);
        //mainTextButton.Height = 500;
        //this.Width;
        this.Controls.Add(mainTextButton);
        alignables[0] = mainTextButton;

        var panel = new TreePaintPanel(DrawKind.mainText, alignmentData, true);
        //panel.Location = new Point(0, 0);
        // panel.Height = 500;


        alignables[1] = panel;

        this.Controls.Add(panel);

        //test
        /*
        var button2 = new UserPaintButton(alignmentIndex, ControlButtonKind.maintext, alignmentData);
        this.Controls.Add(button2);
        alignables[2] = button2;
        */

        AligneAlignables();
    }

    private void DisposeSubscribes()
    {
        disposableChangeFont?.Dispose();
        disposableAligneCall?.Dispose();
        disposableListChanged?.Dispose();
        disposableWidthChanged?.Dispose();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) {
            //現在使用しているインデックスを解放
            DisposeSubscribes();
        }

        base.Dispose(disposing);
    }

    private void ResizeAlignment()
    {


        var resizePub = GlobalMessagePipe.GetPublisher<string>();
        resizePub.Publish("resize");

        int width = this.Width - 20;
        foreach(var alignable in alignables)
        {
            alignable.IResizeWidth(width);
        }

        //無いと前の描画が残る
        this.Refresh();
        //widthPub.Publish(alignmentIndex, new AlignmentWidth(this.Width - 20));
    }

    protected override void OnScroll(ScrollEventArgs se)
    {
        base.OnScroll(se);
        alignmentData.ChangescrollPoint(this.AutoScrollPosition);
        // ここで再描画や処理可能
    }



    private void AligneAlignables()
    {
        this.AutoScrollPosition = new Point(0, 0);
        int y = 0;
        //UIスレッド外なので必要ない？
        //this.SuspendLayout();
        foreach (var alignable in alignables)
        {
            y += alignable.IAligne(y);
        }
        //this.ResumeLayout();


        //Invalidiateでは振る舞いがおかしかった。
        this.Refresh();
    }

    private void AligneAlignables(int index)
    {

    }



}



public class AlignmentData
{
    public AlignmentData(ScreenSetting screenSetting)
    {
        this.screenSetting = screenSetting;
    }

    public ScreenSetting screenSetting;
    public Font font => screenSetting.font;
    public int fontHeight => screenSetting.fontHeight;

    public ScreenIndex screenIndex => screenSetting.screenIndex;


    public Point scrollPoint = new Point(0, 0);





    public void ChangescrollPoint(Point scrollPoint)
    {
        this.scrollPoint = new Point(-1 * scrollPoint.X, -1 * scrollPoint.Y);
    }


    public void FontSizeChange(int fontSize)
    {
        screenSetting.FontSizeChange(fontSize);

    }
}
