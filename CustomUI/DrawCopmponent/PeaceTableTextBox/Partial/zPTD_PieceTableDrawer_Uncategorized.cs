using System;
using System.Collections.Generic;
using System.Text;
using writting_app.DirectWrite;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{
    //PieceTableTextBoxから呼び出し

    //操作の実行時画面内に操作位置がない場合に呼び出されて、操作位置をもとに描画範囲を再設定する。
    // => 判定をしてから呼び出される。

    // textbox内部での論理y及びlayoutArray内部のデータ変更を実行する。
    public void DrawRangeOffset()
    {
        //drawer.currentLineで現在の選択行を取得している
        int rangeStartIndex = GetControlLineIndex();

        //  standardIndexと確認して、同一なら (standardIndexが操作行である。) ばLayoutの変更はせずに位置だけ変える。

        //　=> layout内(実際に表示されている)とdrawer内(現在の選択行)を比較

        if(rangeStartIndex == layoutArray.standard_index)
        {
            //選択行が
            //layoutarrayの基準行と同一

            //位置の調整のみで済む
            //innerYを返して終了
            //layoutArrayには触れない

            //drawer.selectingを確認して現在の行内での選択位置がpiece基準か文字数基準かを確認し、layout内部での位置を取得。
            //  => drawer.GetInnerPointでやりたいことできるので流用。しいて言えば必要なのはfloatなのでちょい余分。内部実装的にはあまり意味ないはずだけど暇あれば整合性確認してy位置のみ取得するoverloadを作ってもいい
            float innerY = GetInnerPoint().Y;



        }
        else if (layoutArray.GetBoolContain(rangeStartIndex))
        {
            //layoutarray内のデータに含まれている
            //基準行ではない(else前で処理している。)

            //基準行を選択行に切り替えて位置の調整。

        }
        else
        {
            //選択行がlayoutArray内にない場合



        }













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
