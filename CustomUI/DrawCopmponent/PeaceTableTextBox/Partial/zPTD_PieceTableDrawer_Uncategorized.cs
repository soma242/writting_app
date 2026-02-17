using System;
using System.Collections.Generic;
using System.Text;
using writting_app.DirectWrite;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{
    //PieceTableTextBoxから呼び出し

    public void DrawRangeOffset()
    {
        //drawer.currentLineで現在の選択行を取得

        int rangeStartIndex = GetControlLineIndex();

        //  standardIndexと確認して、同一なら (standardIndexが操作行である。) ばLayoutの変更はせずに位置だけ変える。





        //drawer.selectingを確認して現在の行内での選択位置がpiece基準か文字数基準かを確認
        //  => drawer.GetInnerPointでやりたいことできるので流用。しいて言えば必要なのはfloatなのでちょい余分。あまり意味ないはずだけど暇あれば整合性確認してy位置のみ取得するoverloadを作ってもいい

        float innerY = GetInnerPoint().Y;





        //生成するtextLayoutと現在キャッシュしているものに重複があるなら使いまわす。
        // layoutArrayに基準indexを渡し、その値をもとにlayoutArray内で構築範囲を決定、realLastの調整(Dispose含む)
        // 渡された範囲をもとにtextLayout構築を実行

        //　範囲の開始: controlLine, 終了: Math.Min(controlLine + (_size-1), table.pieceList.Count -1), 長さ: 終了-開始 + 1

        int rangeEndIndex = Math.Min(rangeStartIndex + (layoutArray.GetArraySize() - 1), table.pieceList.Count - 1);
        int rangeLength = rangeEndIndex - rangeStartIndex + 1;

        if(layoutArray.TryGetCrossRangeWithDispose(new LayoutRange(rangeStartIndex, rangeLength), out LayoutRange crossRange))
        {
            //使いまわせるlayoutがある
            //使いまわせる部分の範囲を受け取っている。(layoutArray次元)

            if (rangeStartIndex == crossRange.start)
            {
                //開始が同じ
                if (rangeLength == crossRange.length) 
                {
                    //完全に同一の範囲
                    // => 位置の調整のみすればよい

                    //innerYを返して終了
                }

                //開始が同じで終わりが違う

                //使いまわせない部分のlayoutを破棄(Dispose)する
                //使いまわせる部分のlayoutをずらす
                //使いまわせない部分のlayoutを新規生成する

            }
            else
            {
                //開始が等しくない => 終わりが同じ
            }
        }

        // 範囲の交差を確認、交差位置は上端か下端を含んでいるはずなのでlayoutの再配置と生成に分けて実行する。
        //　=> rangeのstartとrangeStartIndexを比較

    
        //交差範囲を受け取り、それ以外のlayoutをDispose、realLastの反映を先に行い、交差範囲の位置をずらし、残りのlayoutをただ生成する。
        //  => 交差範囲をDisposeしないため


        // controlLine の基準index及び内部位置をもとにscroll位置に反映するための座標を作って返す
    }
}
