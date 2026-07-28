using MemoryPack;
using PublishStructure;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO.Pipelines;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using writting_app.CustomUI;
using writting_app.CustomUI.PeaceTableTextBox;
using writting_app.DirectWrite;
using writting_app.MessageInstance;
using writting_app.Test;
using static System.Net.Mime.MediaTypeNames;


namespace writting_app;

public partial class Form1 : Form
{
    private readonly int expandWidth = 200;
    private readonly int mainMenuSplit = 36;

    //setting
    private AppSetting setting;

    private FileSelectControl fileSelector = new();
    private Form fileSelectorHolder;

    int leftMenuWidth;
    int splitPanelHeight = 20;

    private bool expandMenu = true;

    //private TextScreen mainScreen;
    //private TextScreen subScreen;

    IDisposable disposable;

    private IDisposable disposableSetWork;

    public Form1()
    {
        InitializeComponent();

        SetMessageContainer();


        //アプリ設定の読み込み
        InitializeSettings();


        leftMenuWidth = expandWidth;

        InitializeSubscribers();

        System.Windows.Forms.Application.ApplicationExit += OnAppExit;

        LogChecker.Init(this.textBox1);

        splitContainer2.FixedPanel = FixedPanel.Panel2;

        fileSelectorHolder = new Form
        {
            //FormBorderStyle = FormBorderStyle.None,
            Owner = this

        };
        fileSelectorHolder.Controls.Add(fileSelector);

        //test
        /*
        var popup = new Form
        {
            Owner = this,
            ShowInTaskbar = false,
            //FormBorderStyle = FormBorderStyle.None
        };


        var drawerController = new DrawerController();
        drawerController.Dock = DockStyle.Fill;
        popup.Controls.Add(drawerController);
        popup.Show();
        */

        //this.Hide();


        const int mainPTTBwidth = 200;
        const int outPaintWidth = 200;
        const int drawerControlWidth = 200;

        this.MinimumSize = new Size(mainPTTBwidth + outPaintWidth + drawerControlWidth, 300);



        CompSizeIni();


        //WorkNameをSetしてからでないとほとんどのFile読み込みが使えないので、ここが終わってから呼び出しを開始する   
        if (setting.openWithLastWork)
        {
            GlobalFilePath.SetWorkName(setting.lastWorkName);
        }
        else
        {
            SetWorkName();

        }



        //test
        /*
        foreach(char st in GlobalFilePath.fileInvalid){
            LogChecker.AddChara(st);
        }
        */

        /*
        char[] test1 = "testcharas".ToCharArray();
        char[] test2 = "over".ToCharArray();

        var span1 = new Span<char>(test1, 2, 4);
        var span2 = new Span<char>(test2);

        span2.CopyTo(span1);

        foreach(var testchar in test1)
        {
            LogChecker.AddChara(testchar);
        }
        LogChecker.AddChara('\n');
        foreach(var testchar in test2)
        {
            LogChecker.AddChara(testchar);
        }
        */

        /*
        var test = new TestMain();
        test.TestSerialize();
        char[] testChars = test.TestDesirialize();
        */

        /*

        foreach (var testchar in testChars)
        {
            LogChecker.AddChara(testchar);
        }

        */

        //int size = Unsafe.SizeOf<SizeWrapperTextLayout>();
        //LogChecker.WriteLog("WrapperTextLayout size: " + size.ToString() + " byte");

    }

    ~Form1()
    {
        disposable?.Dispose();
        disposableSetWork?.Dispose();
    }

    private async void MainForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        //e.Cancel = true;

        //必要なセーブを実行

        //進行中の非同期処理終了まで待機
        //await _taskTracker.DrainAsync();

        //await GlobalTaskTracker.tracker.DrainAsync();

        e.Cancel = false;
        Close();
    }


    private void SetMessageContainer()
    {
        var builder = new BuiltinContainerBuilder();

        builder.AddMessagePipe(/* configure option */);

        // AddMessageBroker: Register for IPublisher<T>/ISubscriber<T>, includes async and buffered.
        builder.AddMessageBroker<int, int>();
        //builder.AddMessageBroker<DisposeWorkNameSelecter>(); 
        builder.AddMessageBroker<string>();

        builder.AddMessageBroker<int, string>();

        builder.AddMessageBroker<WorkChangedMessage>();

        builder.AddMessageBroker<AligneListChanged>();

        //screenのFontが変更された(=screenSettingからのPub)であるためScreenIndex
        builder.AddMessageBroker<ScreenIndex, ChangeScreenFont>();
        //builder.AddMessageBroker<int, ScreenMainTextMessage>();

        //Screenのサイズ変更なのでScreenIndex
        builder.AddMessageBroker<ScreenIndex, ScreenWidth>();
        builder.AddMessageBroker<ScreenIndex, ScreenHeight>();

        builder.AddMessageBroker<ScreenIndex, ExpandMainTexts>();
        builder.AddMessageBroker<ScreenIndex, AlignCall>();

        //使われていない
        //builder.AddMessageBroker<int, TextLayoutHeightChange>();
        builder.AddMessageBroker<ScreenIndex, ReturnScreen>();

        //送り先がTextBoxであるためScreenIndexをKeyとして用いる。
        builder.AddMessageBroker<ScreenIndex, CaretControl>();

        var provider = builder.BuildServiceProvider();
        GlobalMessagePipe.SetProvider(provider);

    }

    private void InitializeSubscribers()
    {
        disposable = GlobalMessagePipe.GetSubscriber<string>().Subscribe(get =>
        {

            LogChecker.WriteLog(get);
        });

        disposableSetWork = GlobalMessagePipe.GetSubscriber<WorkChangedMessage>().Subscribe(get =>
        {
            LogChecker.WriteLog("sub　workChange");


            //mainScreen = new TextScreen();
            //subScreen = new TextScreen();


            //splitContainer3.Panel2.Controls.Add(mainScreen);
            //mainScreen.Dock = DockStyle.Fill;
            //subScreen.Dock = DockStyle.Fill;

            //test


            //workNameが空のままだと開けなくなる


            //var flow = new AlignmentPanel(mainScreen.screenSetting, DrawKind.all);
            //flow.Dock = DockStyle.Fill;
            //flow.AutoScroll = true;
            //mainScreen.Panel2.Controls.Add(flow);

            var testTab = new TestTabFiles();
            testTab.Dock = DockStyle.Fill;
            LogChecker.WriteLog("firstAdd");
            //mainScreen.Panel2.Controls.Add(testTab);

            /*
            subScreen.Panel2.Controls.Remove(testTab);
            LogChecker.WriteLog("thirdAdd");
            mainScreen.Panel2.Controls.Add(testTab);


            /*
            var direct = new TestDirectWrite();
            direct.Dock = DockStyle.Fill;
            //このタイミングでHndleが生成されている
            mainScreen.Panel2.Controls.Add(direct);
            */

            
            //mainPTTBの受け取り
            var test = GlobalDrawerCollection.Initialize(this);
            test.SuspendLayout();

            string path = "instance.txt";

            string basePath = Path.Combine(GlobalFilePath.docPath, """test/TestMMF""");
            string instancePath = Path.Combine(basePath, path);


            PieceTableDrawer drawer;

            if (GlobalDrawerCollection.CheckDrawerOpenable(path))
            {
                return;
                //drawer = GlobalDrawerCollection.GetDrawer(instancePath);
            }
            else
            {
                drawer = GlobalDrawerCollection.OpenDrawer(path);
            }

            test.Dock = DockStyle.Fill;
            //subScreen.Panel2.Controls.Add(test);
            splitContainer2.Panel1.Controls.Add(test);

            test.ResumeLayout();

            //test.SetDrawer(drawer);


            var drawerController = GlobalDrawerCollection.controller;
            drawerController.Dock = DockStyle.Fill;
            //splitContainer2.Panel2.Controls.Add(drawerController);

            var splitContainer3 = new SplitContainer();

            splitContainer3.SuspendLayout();

            splitContainer3.FixedPanel = FixedPanel.Panel2;
            splitContainer3.Dock = DockStyle.Fill;





            splitContainer2.Panel2.Controls.Add(splitContainer3);
            splitContainer3.Panel2.Controls.Add(drawerController);

            //minサイズは追加してから変更したほうがいいかも
            splitContainer3.Panel2MinSize = 200;
            splitContainer3.MinimumSize = new Size(400, 100);

            splitContainer3.ResumeLayout();




            //最初の一回のみscreenの初期化、終了したら解放する。
            disposableSetWork?.Dispose();
        });

    }

    /*
    private void Form1_Resize(object? sender, EventArgs e)
    {


        splitContainer1.SplitterDistance = leftMenuWidth;
        splitContainer3.SplitterDistance = splitPanelHeight;
        splitContainer4.SplitterDistance = splitPanelHeight;
        splitContainer_mainMenu.SplitterDistance = mainMenuSplit;


    }
    */

    private void OnAppExit(object? sender, EventArgs e)
    {
        //setting.openWithLastWork = true;
        GlobalWorkNames.SaveInstance();
        SaveSettings();
        //開かれている作品のcasheをセーブ。作品切り替え時と同一
        var pub = GlobalMessagePipe.GetPublisher<WorkChangedMessage>();
        pub.Publish(new WorkChangedMessage());
    }


    private void toolStripMenuItem1_Click(object sender, EventArgs e)
    {
        // richTextBox1.Text = "aaa";
        LogChecker.Clear();

        fileSelectorHolder.ShowDialog();

    }

    private void menuStrip1_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
    {
        //LogChecker.Clear();
        //GlobalIndexList.screenIndexList.Test();


    }

    private void contextMenuStrip1_Opening(object sender, CancelEventArgs e)
    {

    }







    private void CompSizeIni()
    {

        splitContainer1.SplitterDistance = leftMenuWidth;

        splitContainer1.Panel1MinSize = leftMenuWidth;
        //splitContainer3.Panel1MinSize = splitPanelHeight;
        //splitContainer4.Panel1MinSize = splitPanelHeight;
        splitContainer_mainMenu.Panel1MinSize = mainMenuSplit;
    }



    private void button1_Click(object sender, EventArgs e)
    {

        SetWorkName();

    }

    private void expand_button_Click_1(object sender, EventArgs e)
    {
        if (expandMenu)
        {
            expandMenu = false;
            leftMenuWidth = 36;
            splitContainer1.Panel1MinSize = leftMenuWidth;
            splitContainer1.SplitterDistance = leftMenuWidth;
            flowLayoutPanel1.Visible = false;

        }
        else
        {
            expandMenu = true;
            leftMenuWidth = expandWidth;
            splitContainer1.Panel1MinSize = leftMenuWidth;
            splitContainer1.SplitterDistance = leftMenuWidth;
            flowLayoutPanel1.Visible = true;
        }
    }

    private void Form1_Load(object sender, EventArgs e)
    {
        //
    }



    private void SetWorkName()
    {
        //余裕出来たら考え直す
        using (var uc = new WorkNameSelecter())
        {
            //workNameが空の場合呼ばれ続ける
            //uc自体はusing抜けるまでDisposeせずに使いまわす
            do
            {
                using (var form = new DialogForm(uc))
                {
                    //ShowDialogを待ってからreflectionしないといけない
                    //Dialogの結果にかかわらずreflectionする
                    var result = form.ShowDialog();
                    uc.ReflectListBoxItems();


                    if (result == DialogResult.OK)
                    {
                        int index = uc.returnValue;
                        //次のWhileへ
                        if (index == -1)
                            continue;

                        string value = GlobalWorkNames.ReturnValue(index);


                        //list内のデータを読み込む前にデータの反映が保証されている必要がある。

                        if (!string.IsNullOrWhiteSpace(value))
                        {
                            GlobalFilePath.SetWorkName(value);
                        }


                    }
                }
            } while (string.IsNullOrWhiteSpace(GlobalFilePath.workName));

        }
    }

    private void InitializeSettings()
    {
        string tempPath = Path.Combine(GlobalFilePath.docPath, "settings.bin");
        if (!File.Exists(tempPath))
        {
            //ファイルがなければ作成する。
            using (var fs = File.Create(tempPath))
            {
                //空のファイルを作成

            }

        }
        else if (new FileInfo(tempPath).Length < 1)
        {
            var pub = GlobalMessagePipe.GetPublisher<string>();
            pub.Publish("Error, ファイル内にデータが存在しない");
            return;
        }

        byte[] bytes = File.ReadAllBytes(tempPath);
        setting = MemoryPackSerializer.Deserialize<AppSetting>(bytes);
    }

    private void SaveSettings()
    {
        setting.lastWorkName = GlobalFilePath.workName;

        string tempPath = Path.Combine(GlobalFilePath.docPath, "settings.bin");
        using (var fs = File.OpenWrite(tempPath))
        {
            byte[] bytes = MemoryPackSerializer.Serialize<AppSetting>(setting);
            fs.Write(bytes, 0, bytes.Length);
        }



    }


}



//追加は可能、削除は別class作ってデータを掬った後このクラスに整えてSerialize
[MemoryPackable]
public partial class AppSetting 
{
    //最後に開かれたWorkで開くようにする
    [SuppressDefaultInitialization]
    public bool openWithLastWork = true;
    public string lastWorkName = "";

    //public 
}

