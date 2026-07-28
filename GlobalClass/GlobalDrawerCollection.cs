using System;
using System.Collections.Generic;
using System.Text;
using Vortice.DirectWrite;
using writting_app.CustomUI;
using writting_app.CustomUI.PeaceTableTextBox;

namespace writting_app;
//
//  
//  展開されているDrawerの探索
//      新しくdrawerを開く際などに同じstringのdrawerが開かれていないか確認を行う。mainとsub双方をもつ
//      main, subの情報を持たせる可能性もあり
//
//  layoutの描画、順序並び替えのためにmain, subそれぞれに展開されているdrawerの配列が欲しい
//      マウス操作でmainのdrawer切り替え、subの表示非表示、drawerの開放を実行。
//
//  main, subの配列は開いておけるdrawer数の制限をつけるつもり
//      main > sub
//
//  手動並び替えでいい
//
//
//
//
//
//

//  総括コレクション
//      展開されているDrawerの探索
//      
//
//a

//  実描画
//      mainとsubで描画範囲を分ける
//      単一行の描画で超過分は折り返さない         _textLayout.WordWrapping = WordWrapping.NoWrap;
//      dirtyの場合は対応する画像を描画
//      subの場合はそのformが表示されているか、表示されていない場合は対応する画像を描画
//
//      textLayoutの生成において、DrawerControllerの画面プロパティと、pathのstringが必要となる。これをどこに置くか
//          =>  drawer内部
//              この場合、drawerControllerへの参照をGlobal内部に置いて生成の際に引き出し、変更があった場合にはGlobal越しにinstance内部のdrawer全てに反映を実行
//          drawerController
//              この場合、GLobal内部の配列をもとにtextLayoutの配列を生成することになるかも
//          あ
//
//a

//
//  main => sub
//      subのformに空きがあるかを確認
//      drawerをmainから削除、
//      現在の最後尾の次のformにdrawerをset
//
//
//  sub => main
//      mainに空きがあるかを確認
//      drawerをsubのformから取り外して最後尾に回して最後尾を戻す
//
//
//
//a

//  mainコレクション
//      要素数に制限
//
//      処理
//          drawerのsaveに触れる必要がある
//          mainPTTBのdrawerを切り替えられる必要がある
//          subへのdrawer打ち上げを実行できる必要がある
//
//      描画
//          ファイル名のTextLayoutを返せる、drawrのdirtyフラグを返せる
//          * mouseドラッグで要素順序入れ替え
//
// 
//
//a
//  subコレクション
//      要素数に制限
//
//      処理
//          formのShow, Hide, Controlsに触れられる必要がある
//          drawerのsaveに触れる必要がある
//          mainへのdrawer移動を実行出来る必要がある
//
//      描画
//          ファイル名のTextLayoutを返せる、drawrのdirtyフラグを返せる、formのvisibleを返せる
//          * mouseドラッグで要素順序入れ替え
//
//      
//
//
//
//
//      a

internal class TestSpanHolder
{
    internal IDWriteTextLayout[] _array;

    internal TestSpanHolder()
    {
        _array = new IDWriteTextLayout[5];

    }
}


internal static class GlobalDrawerCollection
{
    internal static Dictionary<string, PieceTableDrawer> drawerDict = new Dictionary<string, PieceTableDrawer>();

    private static DrawerCollectionInstance instance = new();

    internal static DrawerController controller = new();

    private static TestSpanHolder testInstance = new();
    internal static void TestSetup()
    {
        for(int i = 0; i< 5; i++)
        {
            testInstance._array[i] = controller.CreatePathLayout($"id: {i}");
        }
    }


    // falseの理由を表示する処理追加するかも
    internal static bool CheckDrawerOpenable(string key)
    {
        if (!(instance.CheckOpenable()))
        {
            return false;
        }

        return drawerDict.ContainsKey(key);
    }

    //drawerを開くことが可能な場合にのみ呼ばれる
    internal static PieceTableDrawer OpenDrawer(string path)
    {
        var drawer = new PieceTableDrawer(path);

        //drawerをinstanceに登録する
        if(instance.AddDrawer(drawer))


        drawerDict.Add(path, drawer);

        

        return drawer;

    }

    //存在を確認済みの場合に使用するメソッド
    internal static PieceTableDrawer GetDrawer(string key)
    {
        return drawerDict[key];
    }



    internal static PieceTableDrawer TryGetDrawer(string key)
    {
        bool tryGet = drawerDict.TryGetValue(key, out var value);

        if (!tryGet)
            ThrowHelper.ThrowArgumentNotExistValue();

        return value;
    }






    internal static PieceTableTextBox Initialize(Form mainForm)
    {
        TestSetup();

        instance.InitializeSubArray(mainForm);
        return instance.CreateMainTextBox();
    }


    internal static Span<PieceTableDrawer> GetMainSpanRequest()
    {
        return instance.GetMainSpan();
    }

    internal static Span<SubForm> GetSubSpanRequest()
    {

        return instance.GetSubSpan();
    }
    internal static Span<IDWriteTextLayout> gettestSpan()
    {
        return testInstance._array.AsSpan<IDWriteTextLayout>();

    }



    //controller

    internal static IDWriteTextLayout CreatePathLayoutRequest(string path)
    {
        return controller.CreatePathLayout(path);
    }

    internal static void ResizeWidth(float widthF)
    {
        var mainSpan = instance.GetMainSpan();
        foreach(var drawer in mainSpan)
        {
            var layout = drawer.pathLayout;
            layout.MaxWidth = widthF;
        }

        var subSpan = instance.GetSubSpan();
        foreach (var subForm in subSpan)
        {
            var layout = subForm.drawer.pathLayout;
            layout.MaxWidth = widthF;
        }
    }

    internal static int GetSelectingMain()
    {
        return instance.mainSelecting;
    }

    internal static int GetMainSize()
    {
        return instance._mainSize;
    }

    internal static int GetSubSize()
    {
        return testInstance._array.Length;

        return instance._subSize;
    }


    //クラス定義
    private class DrawerCollectionInstance
    {
        const int mainArraySize = 15;
        const int subArraySize = 5;

        private PieceTableDrawer[] _mainArray;
        public int _mainSize { get; private set; }
        public int mainSelecting { get; private set; }

        private SubForm[] _subArray;
        public int _subSize { get; private set; }

        private PieceTableTextBox _mainTextBox;


        internal DrawerCollectionInstance()
        {
            _mainArray = new PieceTableDrawer[mainArraySize];
            _mainSize = 0;

            _subArray = new SubForm[subArraySize];
            _subSize = 0;


        }



        internal void InitializeSubArray(Form mainForm)
        {

            for (int i = 0; i < subArraySize; i++)
            {
                var popup = new SubForm
                {
                    Owner = mainForm,
                    ShowInTaskbar = false,
                    Visible = false
                };

                _subArray[i] = popup;
            }


        }

        internal PieceTableTextBox CreateMainTextBox()
        {
            _mainTextBox = new PieceTableTextBox();
            return _mainTextBox;
        }

        //追加可能な場合に呼び出し
        internal bool AddDrawer(PieceTableDrawer drawer)
        {
            if(_mainSize >= mainArraySize)
            {
                //subに追加
            }
            else
            {
                //mainに追加
                _mainArray[_mainSize] = drawer;
                mainSelecting = _mainSize;
                _mainSize++;

                _mainTextBox.SetDrawer(drawer);
            }

            return false;
        }


        internal bool CheckOpenable()
        {
            //mainSubどちらもいっぱい
            if (_mainSize == mainArraySize && _subSize == subArraySize)
                return false;

            return true;
        }

        internal Span<PieceTableDrawer> GetMainSpan()
        {
            return _mainArray.AsSpan(0, _mainSize);
        }



        internal Span<SubForm> GetSubSpan()
        {
            return _subArray.AsSpan(0, _subSize);
        }


    }


}


internal class SubForm : Form
{
    private CustomUI.PieceTableTextBox textBox;

    public PieceTableDrawer drawer => textBox.drawer;

    private void SetTextBox(PieceTableTextBox textBox)
    {
        if (Controls.Count != 0)
            return;
        this.textBox = textBox;
        Controls.Add(textBox);
    }

    private void ResetTextBox()
    {
        this.textBox = null;
        Controls.Clear();
    }
}