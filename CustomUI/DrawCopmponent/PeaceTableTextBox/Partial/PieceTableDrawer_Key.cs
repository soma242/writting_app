using SharpGen.Runtime;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;
using System.Reflection;
using System.Text;
using Vortice.DirectWrite;
using writting_app.DirectWrite;
using writting_app.MyPieceTable;
using static System.Windows.Forms.LinkLabel;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{
    //private Object keyGate = new();


    public float UpdateUpLayout()
    {

        //現在の選択している行がLayoutArrayの一番上と同じ

        lock (layoutArray.gate)
        {
            //LayoutArrayを一つずらす
            layoutArray.MoveUpWithControl(1);

            //データ自体の移動は済ませているのでここでいい。
            var content = table.GetLineSpanFromPiece(firstPiece, table.lineData[currentLine]);
            //ここでDIsposeしない
            layoutArray.RebuildTextLayoutWithoutDispose(new(0), content);

            return layoutArray.GetLayoutHeightWithoutLast(0);
        }


    }

    public void UpdateDownLayout()
    {
        lock (layoutArray.gate)
        {
            layoutArray.MoveDownWithControl(1);

            //データ自体の移動は上で済ませている。1なので更新後のrealLast位置に生成。
            var content = table.GetLineSpanFromPiece(firstPiece, table.lineData[currentLine]);
            layoutArray.RebuildTextLayoutWithoutDispose(new(layoutArray.realLast), content);

        }
    }

    //FirstPieceとcurrentLineの更新を行う。
    //currentPieceについては、入力のタイミングで更新する。


    public bool RightKey()
    {
        LogChecker.WriteLog("_preCharIndex"+charIndex);

        if (!selecting)
        {
            GetCurrentSelectingPoint();

        }

        LayoutArrayIndex layoutIndex = layoutArray.ConvertIndex(currentLine);
        int lineCharCount = layoutArray.GetCharCount(layoutIndex);

        if (charIndex == lineCharCount)
        {
            //現在の選択位置が行の最後
            //行の移動

            if (currentLine == table.lineCount - 1)
            {
                //現在の行が最後
                //LineBreakを呼び出すかも

                //内部処理無しでreturn trueだと不整合
                //無しだとtrueだけ変えるので
                return false;

                //LineBreak();


            }
            else
            {
                //まだ下に行がある

                int line = table.lineData[currentLine];
                //firstPieceの調整
                firstPiece += line;

                //currentLineはfirstPiece更新してから動かす
                currentLine++;



                charIndex = 0;

            }

            return true;
        }
        else
        {
            charIndex++;
            return false;
        }
    }

    //行が移動したかを返す。
    private bool LeftKey()
    {

        //lock (keyGate)
        //{
            if (!selecting)
            {
                GetCurrentSelectingPoint();
            }

            if (charIndex == 0)
            {
                //現在の選択位置が行の最初(左(とLayout内の上の行)無し)
                //行を移動する
                if (currentLine == 0)
                {
                    //現在の選択している行が最初の行ならば、キャンセル
                    return false;
                }
                else
                {
                    //現在の選択している行が0でない

                    //先にcurrentLineを動かす
                    currentLine--;
                    int line = table.lineData[currentLine];
                    //firstPieceの調整
                    firstPiece -= line;

                    //一つ上の行の最後に移る。
                    int count = 0;
                    var span = table.pieceList.AsSliceSpan(firstPiece, line);
                    foreach (var item in span)
                    {
                        count += item.length;
                    }

                    charIndex = count;


                    //追加の実行 (elseは必要ない)
                    /*
                    if (currentLine == layoutArray.standard_index)
                    {
                        //現在の選択している行がLayoutArrayの一番上と同じ

                        //LayoutArrayを一つずらす
                        layoutArray.MoveUpWithControl(1);

                        var content = table.GetLineSpanFromPiece(firstPiece, line);
                        layoutArray.RebuildTextLayout(0, content);

                    }
                    */

                    return true;

                }



            }
            else
            {
                //行内での移動
                charIndex--;
                return false;
            }
        //}


    }

    private bool UpKey(out bool lineMove)
    {
        if (!selecting)
        {
            GetCurrentSelectingPoint();
        }

        lineMove = false;


        //移動前の行n内における現在位置をVector2で取得
        int preLayoutIndex = currentLine - layoutArray.GetUpperLineIndex();
        LayoutArrayIndex preIndex = new(preLayoutIndex);

        //現在のlayout内部での移動であるかの確認などに使用する。
        IDWriteTextLayout preLayout;
        //後でcharIndexの最大値として使用する。
        int preLength;

        if (layoutArray.CheckIndex(preIndex))
        {
            (preLayout, preLength) = layoutArray.GetTextLayoutWithTextLength(preLayoutIndex);
        }
        else
        {
            //Layoutが現在の描画範囲に存在していない。　後で追加する処理で発動しなくなるはず
            return false;
        }

        //現在の文字位置からlayout内部での座標を獲得
        Vector2 point;
        var preHit = preLayout.HitTestTextPosition(
            textPosition: (uint)charIndex,
            isTrailingHit: false,   // ← 前側
            out point
        );

        //LogChecker.WriteLog("_preY" + point.Y);
        point.Y -= preHit.Height / 2.0f;
        //LogChecker.WriteLog("_afterY" + point.Y);


        //現在の座標から上の行がlayout内部に存在するか、存在する場合の文字位置を獲得
        HitTestMetrics hit = preLayout.HitTestPoint(
            point,
            out RawBool isTrailingHit,
            out RawBool isInside
        );

        if (isInside)
        {
            //行内移動なので、行内での位置を文字数としてうけとればよい
            charIndex = (int)hit.TextPosition;
            if(isTrailingHit)
                charIndex++;

            charIndex = Math.Min(preLength, charIndex);
            return true;
        }
        else
        {
            if(currentLine == 0)
            {
                //行の移動が発生し、かつ現在の行が最上なのでなにもしない
                return false;
            }
            else
            {
                lineMove = true;
                //行の移動が発生し、可能である

                //先にcurrentLineを動かす
                currentLine--;
                int line = table.lineData[currentLine];
                //firstPieceの調整
                firstPiece -= line;

                int afterLayoutIndex;
                if(preLayoutIndex == 0)
                {
                    //現在の描画レイアウトの一番上(移動先のレイアウトが生成されていない)なら移動と再構成を行う
                    lock (layoutArray.gate)
                    {
                        layoutArray.MoveUpWithControl(1);
                        var content = table.GetLineSpanFromPiece(firstPiece, line);
                        layoutArray.RebuildTextLayoutWithoutDispose(new(0), content);
                    }

                    afterLayoutIndex = 0;
                }
                else
                {
                    //描画レイアウトが既に存在するなら

                    afterLayoutIndex = preLayoutIndex - 1;
                }

                //TextLayoutとその内部の文字数を獲得
                (IDWriteTextLayout afterLayout, int afterLength) = layoutArray.GetTextLayoutWithTextLength(afterLayoutIndex);



                //移動後の行の文字数から最下行の位置を獲得(最下行)
                //HitTestは必要ない
                Vector2 afterPoint;
                _ = afterLayout.HitTestTextPosition(
                    textPosition: (uint)afterLength,
                    isTrailingHit: false,   // ← 前側
                    out afterPoint
                );
                LogChecker.WriteLog("afterPointY" + afterPoint.Y);

                HitTestMetrics afterHit = afterLayout.HitTestPoint(
                    point.X,
                    afterPoint.Y,
                    out RawBool isTrailingHitAfter,
                    out RawBool isInsideAfter
                );

                charIndex = (int)afterHit.TextPosition;
                if (isTrailingHitAfter)
                    charIndex++;

                charIndex = Math.Min(afterLength, charIndex);

                return true;

            }
        }
    }


    //論理行移動の有無を返す
    private bool DownKey()
    {
        if (!selecting)
        {
            GetCurrentSelectingPoint();
        }



        //現在の選択位置のlayoutArray次元
        int preLayoutIndex = currentLine - layoutArray.GetUpperLineIndex();
        LayoutArrayIndex preIndex = new(preLayoutIndex);

        IDWriteTextLayout preLayout;
        //後でcharIndexの最大値として使用する。
        int preLength;

        if (layoutArray.CheckIndex(preIndex))
        {
            //preLayoutIndexに対応するLayoutが存在する
            (preLayout, preLength) = layoutArray.GetTextLayoutWithTextLength(preLayoutIndex);
        }
        else
        {
            //Layoutが現在の描画範囲に存在していない。
            return false;
        }

        //現在の文字位置からlayout内部での座標を獲得
        Vector2 point;
        var preHit = preLayout.HitTestTextPosition(
            textPosition: (uint)charIndex,
            isTrailingHit: false,   // ← 前側
            out point
        );

        //hitTextのHeightは行内の高さでいいはず
        //得られるpointが左上位置なので、上を狙う場合と異なり、高さの1.5倍を足す

        LogChecker.WriteLog("_preY" + point.Y);
        point.Y += preHit.Height * 1.5f;
        LogChecker.WriteLog("_afterY" + point.Y);

        //現在の座標から下の行がlayout内部に存在するか、存在する場合の文字位置を獲得
        HitTestMetrics hit = preLayout.HitTestPoint(
            point,
            out RawBool isTrailingHit,
            out RawBool isInside
        );

        LogChecker.WriteLog("_isInside" + isInside);

        if (isInside)
        {
            //行内移動なので、行内での位置を文字数としてうけとればよい
            charIndex = (int)hit.TextPosition;
            if (isTrailingHit)
                charIndex++;

            charIndex = Math.Min(preLength, charIndex);
            return false;
        }
        else
        {
            //論理行移動
            if(currentLine == (table.lineCount - 1))
            {
                //あとでlineBreak追加してreturn true;　に変えるかも
                //lineMove = true;
                //return true;

                return false;
            }
            else
            {
                //行の移動が発生し、可能である


                int line = table.lineData[currentLine];
                //firstPieceの調整
                firstPiece += line;

                //後からcurrentLineを動かす
                currentLine++;

                int afterLayoutIndex;

                int lastIndex = layoutArray.realLast;
                if (preLayoutIndex ==  lastIndex)
                {
                    //変更前の操作位置がlayout内部の最後の要素
                    //HitTestPointを使用するためにここで実行。

                    lock (layoutArray.gate)
                    {
                        layoutArray.MoveDownWithControl(1);
                        var content = table.GetLineSpanFromPiece(firstPiece, line);
                        layoutArray.RebuildTextLayoutWithoutDispose(new(lastIndex), content);
                    }

                    afterLayoutIndex = lastIndex;
                }
                else
                {
                    //描画レイアウトが既に存在するなら

                    afterLayoutIndex = preLayoutIndex + 1;
                }

                //TextLayoutとその内部の文字数を獲得
                (IDWriteTextLayout afterLayout, int afterLength) = layoutArray.GetTextLayoutWithTextLength(afterLayoutIndex);



                //移動後の行の文字数から最下行の位置を獲得(最下行)
                //HitTestは必要ない
                Vector2 afterPoint;
                _ = afterLayout.HitTestTextPosition(
                    textPosition: (uint)afterLength,
                    isTrailingHit: false,   // ← 前側
                    out afterPoint
                );
                //LogChecker.WriteLog("afterPointY" + afterPoint.Y);

                HitTestMetrics afterHit = afterLayout.HitTestPoint(
                    point.X,
                    afterPoint.Y,
                    out RawBool isTrailingHitAfter,
                    out RawBool isInsideAfter
                );

                charIndex = (int)afterHit.TextPosition;
                if (isTrailingHitAfter)
                    charIndex++;

                charIndex = Math.Min(afterLength, charIndex);

                return true;
            }
        }

    }



    internal void GetCurrentSelectingPoint()
    {


        AllocateDispose();

        int lineIndex = currentLine;
        //選択位置の左にある文字数
        int charIndex = 0;

        //if (firstPiece == currentPiece)
        //    charIndex = table.pieceList[firstPiece].length;

        var span = table.pieceList.AsSliceSpan(firstPiece, (currentPiece - firstPiece) + 1);
        foreach (var piece in span)
        {
            charIndex += piece.length;
        }

        this.charIndex = charIndex;
        this.currentLine = lineIndex;

        selecting = true;


        //LogChecker.WriteLog("_spanLength" + span.Length);
        //LogChecker.WriteLog("_firstPiece" + firstPiece + "_currentPiece" + currentPiece);
    }
}
