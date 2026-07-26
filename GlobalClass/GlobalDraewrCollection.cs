using System;
using System.Collections.Generic;
using System.Text;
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


internal static class GlobalDraewrCollection
{
    internal static Dictionary<string, PieceTableDrawer> drawerDict;

    private static DrawerCollectionInstance instance = new();



    internal static bool ContainDrawer(string key)
    {
        return drawerDict.ContainsKey(key);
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






    internal static void Initialize(Form mainForm)
    {
        instance.InitializeSubArray(mainForm);
    }

    //クラス定義
    private class DrawerCollectionInstance
    {
        const int mainArraySize = 15;
        const int subArraySize = 5;

        private PieceTableDrawer[] _mainArray;
        private int _mainSize;

        private SubForm[] _subArray;
        private int _subSize;


        internal DrawerCollectionInstance()
        {
            _mainArray = new PieceTableDrawer[mainArraySize];
            _mainSize = 0;

            _subArray = new SubForm[subArraySize];
            _subSize = 0;


        }

        internal void AddMainDrawer()
        {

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


    }


}


internal class SubForm : Form
{
    private CustomUI.PieceTableTextBox textBox;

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