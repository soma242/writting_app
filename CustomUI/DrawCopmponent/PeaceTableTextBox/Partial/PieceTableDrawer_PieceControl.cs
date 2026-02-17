using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Numerics;
using System.Text;
using writting_app.IBufferWriter;
using writting_app.MyPieceTable;
using static System.Windows.Forms.LinkLabel;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{


    public Vector2 AddChar(Span<char> span)
    {
        PieceControlPrepare();


        LogChecker.WriteLog("_pre" + currentPiece);

        table.AddChar(span, ref currentPiece, currentLine);

        //操作位置に対応するTextLayoutのindexを取得。
        //描画範囲までの要素数がわかっている。

        //これだと、操作位置の行が描画範囲外になったときにindex外に出てしまう
        int textLayoutIndex = currentLine - layoutArray.GetUpperLineIndex();

        //indexが無効の場合はCaretも表示されないので画面外に移す
        if(!layoutArray.CheckIndex(textLayoutIndex))
            return new Vector2(-20f, 0f);

        //int pieceの数
        var line = table.lineData[currentLine];

        //LogChecker.WriteLog("firstPiece:" + firstPiece);

        var content = table.GetLineSpanFromPiece(firstPiece, line);

        layoutArray.RebuildTextLayout(textLayoutIndex, content);

        LogChecker.WriteLog("_first:" + firstPiece + "_current:" + currentPiece);
        
        int count;
        if (firstPiece == currentPiece)
        {
            count = table.pieceList[firstPiece].length;
        }
        else
        {
            //indexから長さに変更忘れずに
            var pieces = table.pieceList.AsSliceSpan(firstPiece, (currentPiece - firstPiece)+1);
            count = 0;
            foreach (var piece in pieces)
            {
                count += piece.length;
            }
        }

        LogChecker.WriteLog("_after" + currentPiece);
        LogChecker.WriteLog("_CharCount:" + count);
        return layoutArray.GetRectPoint(textLayoutIndex, (uint)count);

    }
    public Vector2 AddChar(char c)
    {

        PieceControlPrepare();


        table.AddChar(c, ref currentPiece, currentLine);

        //描画範囲までの要素数がわかっている。
        int textLayoutIndex = currentLine - layoutArray.GetUpperLineIndex();

        //int。 pieceの数
        var line = table.lineData[currentLine];

        //LogChecker.WriteLog("firstPiece:" + firstPiece);

        var content = table.GetLineSpanFromPiece(firstPiece, line);

        layoutArray.RebuildTextLayout(textLayoutIndex, content);

        int count;
        if (firstPiece == currentPiece)
        {
            count = table.pieceList[firstPiece].length;
        }
        else
        {
            var pieces = table.pieceList.AsSliceSpan(firstPiece, (currentPiece - firstPiece)+1);
            count = 0;
            foreach (var piece in pieces)
            {
                count += piece.length;
            }
        }


        return layoutArray.GetRectPoint(textLayoutIndex, (uint)count);

    }

    public void LineBreak()
    {

        PieceControlPrepare();

                //
        var piece = table.pieceList[currentPiece];

        LogChecker.WriteLog("_preFirstPiece:" + firstPiece);
        LogChecker.WriteLog("_preCurrentPiece:" + currentPiece);
        LogChecker.WriteLog("_prePieceCount:" + table.pieceList.Count);
        LogChecker.WriteLog("prePieceAllocateCount:" + table.pieceList._tempSize);
        LogChecker.WriteLog("prePieceAllocate:" + table.pieceList._allocating);


        //TextLayoutの更新に関連して、現在のpieceが行の最後であるかどうか確認するためにここで記憶。currentPieceと論理を合わせるために-1
        int lastPiece = firstPiece + table.lineData[currentLine] -1;
        //currentPieceは操作位置のひとつ前のpiece
        int pastPiece = currentPiece;

        //改行情報だけを持たせて\nは書き出しタイミングで追加する
        table.pieceList.Add(new Piece(true));
        currentPiece++;

        //line内のpieceを1増やす
        table.lineData[currentLine]++;

        //この時点ではpieceの実体は存在しない。
        //改行かAddCharしたタイミングで実体が生成される。
        firstPiece = currentPiece + 1;



        //必ずスライスされるのでlineとpieceの位置を更新する
        table.slice = true;
        table.lineData.Add(0);
        currentLine++;

        //改行のみの行はTextLayoutを作成していなかったのでDirectWrite内部で演算が壊れて居たっぽい

        //改行後の行のtextLayoutのindex
        int textLayoutIndex = currentLine - layoutArray.GetUpperLineIndex();

        LogChecker.WriteLog("_afterFirstPiece:" + firstPiece);
        LogChecker.WriteLog("_afterPieceCount:" + table.pieceList.Count);


        //int。 pieceの数
        //var line = table.lineData[currentLine];

        lock (layoutArray.gate)
        {
            //先に最後の行かを確認する場合、最後の行でlineのallocateが行われていない場合に不整合
            // 行内最後のpieceであるか　=> 最後の行であるかの順で分岐
            //allocatingを使用するのも移動 => 入力後に改行した場合に不整合


            int remainPiece = (lastPiece) - pastPiece;
            //LogChecker.WriteLog("reaminPiece" + remainPiece);
            //LogChecker.WriteLog("lastPiece" + lastPiece);
            //LogChecker.WriteLog("pastPiece" + pastPiece);

            //変更前のcurrentPieceが行内最後出ない場合
            if (remainPiece != 0)
            {

                //textLayoutIndexが0の場合の処理は、この後選択位置に移動する処理を追加するため一旦必要ないはず



                //操作位置が行内の最後のpieceでなかった場合
                //次の行のTextLayoutはblankLayoutではなく形成しなければならない

                //行内のpiece数の更新
                table.lineData[currentLine] = remainPiece;
                //改行のpieceが増えている

                //LogChecker.WriteLog("_lastLine" + table.lineData[currentLine - 1]);
                table.lineData[currentLine - 1] = table.lineData[currentLine - 1] - (remainPiece);
                //LogChecker.WriteLog("_lastLine" + table.lineData[currentLine - 1]);


                //改行前後のline
                int lastLine = table.lineData[currentLine - 1];
                int lastFirst = firstPiece - lastLine;

                var lastContent = table.GetLineSpanFromPiece(lastFirst, lastLine);
                layoutArray.RebuildTextLayout(textLayoutIndex - 1, lastContent);





                var content = table.GetLineSpanFromPiece(firstPiece, table.lineData[currentLine]);


                //textLayoutIndexが「(Layout内の最後の行(realLastでなく_size)を含む)index外」でない場合に必要分の要素ずらしを行う
                //改行を行ったときに下のTextLayoutをずらす必要がある
                //改行後の行
                //現在の操作行から下の描画行を一番下をDisposeして、一つ下にずらす
                //  realLastの数値を渡した場合にreturnされている。  => 境界チェックが_sizeでなくrealLastになっていた
                if (layoutArray.MoveWithLineBreak(textLayoutIndex))
                {
                    //呼び出し先でpieceのSpanを切り出すときにlengthがマイナスになっている
                    //現在の行がLayoutArrayの(_size-1)の場合にMoveWIthLineBreakによるDispose漏れが発生するはず。   => boolを返してtrueの場合のみ行う
                    layoutArray.RebuildTextLayoutWithoutDispose(textLayoutIndex, content);
                }
                else
                {
                    layoutArray.RebuildTextLayout(textLayoutIndex, content);

                }




            }
            else
            {
                //textLayoutIndexが「(Layout内の最後の行を含む)index外」でない場合に必要分の要素ずらしを行う
                if (layoutArray.MoveWithLineBreak(textLayoutIndex))
                {
                    //普通にblankを借りればよい
                    layoutArray.RebuildTextLayoutWithoutDispose(textLayoutIndex);
                }
                else
                {
                    //textLayoutIndexが_size-1と等しいときに移動は生じずにこっちでDispose
                    layoutArray.RebuildTextLayout(textLayoutIndex);

                }



            }



        }

        //layoutArray.GetCumulativeSumAt(textLayoutIndex);

        LogChecker.WriteLog("__lineCOunt" + table.lineCount);
    }



    internal void PieceControlPrepare()
    {
        if (rangeSelecting)
        {
            if (selectRange.same)
            {
                selecting = false;
                SetSelectPoint();
                return;
            }


            //LogChecker.WriteLog("_TryGetRebuildRangeOffset");

            //LayoutArrayに反映する必要がある
            // 削除の実行とそれをもとにRebuildRangeを取得する
            RebuildRange range = SelectRangeRemove();

            if (layoutArray.TryGetRebuildRangeOffsetWithDelete(range, out RebuildRange correctRange))
            {
                LogChecker.WriteLog("_RebuildRange");
                LogChecker.WriteLog("_start:" + correctRange.start + "_length" + correctRange.length);
                int firstPieceIndex = firstPiece;
                int layoutIndex = correctRange.start - layoutArray.GetUpperLineIndex();

                var span = table.lineData.AsSliceSpan(correctRange.start, correctRange.length);

                lock (layoutArray.gate)
                {
                    foreach (int line in span)
                    {
                        var content = table.GetLineSpanFromPiece(firstPieceIndex, line);
                        layoutArray.RebuildTextLayout(layoutIndex, content);

                        layoutIndex++;
                        firstPieceIndex += line;
                    }
                }
            }

        }
        else
        {
            if (selecting)
            {
                selecting = false;
                SetSelectPoint();
            }
        }


    }

    //　呼び出しもとで範囲Rebuildを行う場合に、重複Rebuildを避けるためのPieceControlPrepare
    internal bool PieceControlPrepareWithoutRebuild(out RebuildRange prepareRange)
    {
        prepareRange = default;

        if (rangeSelecting)
        {
            if (selectRange.same)
            {
                selecting = false;
                SetSelectPoint();
                return false;
            }

            prepareRange = SelectRangeRemove();

            return true;


        }
        else
        {
            if (selecting)
            {
                selecting = false;
                SetSelectPoint();
            }
        }

        return false;
    }




    //rangeSelecting中にpiece操作が行われた場合に、選択中の文字を削除する。
    //操作位置確定処理を内部で行い、変更を行った範囲を返す。その範囲をもとにLayoutのRebuild範囲を決定する。
    //(start, lengthを返す)
    internal RebuildRange SelectRangeRemove()
    {
        table.SetSlice(true);
        rangeSelecting = false;
        selecting = false;

        SelectPoint prePoint = selectRange.PrePoint;
        SelectPoint afterPoint = selectRange.AfterPoint;

        int preLine = prePoint.lineIndex;
        int afterLine = afterPoint.lineIndex;

        int preCharPoint = prePoint.charPoint;
        int afterCharPoint = afterPoint.charPoint;

        int lineGap = (afterLine - preLine) - 1;

        //前から消すと補正が必要になるので後ろから消していく。
        //操作位置はendPointの位置になっているはず

        //int firstPiece_lastLine = GetFirstPiece(afterLine);


        //afterLineに操作位置を合わせる。
        firstPiece = GetFirstPiece(afterLine);
        currentLine = afterLine;



        //pieceのallocateは分岐内で行う


        if (lineGap == -1)
        {
            //lineGapが-1　=> prePointとafterPointが同じ行
            //行内の特定範囲だけ処理すればよい

            LogChecker.WriteLog("__sameLine");

            //afterLine以前のみ処理する
            //削除の過程で要素削除を行い、この処理の後操作位置確定処理も行うので先にやって操作位置確定処理はスキップしてしまう


            //単一行なので削除する文字数で決定。
            int charGap = afterCharPoint - preCharPoint;



            //操作位置をafterPoint(startPoint)に合わせなければならない。
            if (SetSelectAfterPoint_OnlyLineSelecting(ref charGap, afterPoint))
            {
                return new RebuildRange(afterLine, 1);

            }


            //foreachが終了
            // allocateが終了し、後はcharCountが0になるまで削除していくだけ

            while (charGap != 0)
            {
                charGap = RemoveSelectingChar(charGap);
            }

            return new RebuildRange(afterLine, 1);


        }
        else if(lineGap == 0)
        {
            //lineGapが0 => prePointとafterPointの行しか存在しない
            //それぞれの行を処理すればよい
            //currentLineをafterPointに直す

            SetSelectAfterPoint_PreAndAfter();

            //afterの処理が行の初めから文字数で探索する方式なので改行が残るはず。
            //LogChecker.WriteLog($"__remainPiece{table.lineData[preLine]}");

            return new RebuildRange(preLine, 2);

        }
        else
        {
            //lineGapの処理も行う

            SetSelectAfterPoint_All();

            return new RebuildRange(preLine, afterLine - preLine+1);
        }


    }





    //pieceのindex、lineのindex、削除する文字数を受け取って削除する文字数の残りを返す
    //先に操作位置確定処理を必ずすること。
    internal int RemoveSelectingChar(int charCount)
    {
        var piece = table.pieceList[currentPiece];

        int shrinkSize = Math.Min(charCount, piece.length);

        table.pieceList[currentPiece] = piece.SubtractionLength(shrinkSize);

        if (table.pieceList[currentPiece].length == 0)
        {
            table.pieceList.RemoveLast();
            currentPiece--;
            table.lineData[currentLine]--;
        }

        charCount -= shrinkSize;
        


        return charCount;
    }

    



}


public struct RebuildRange
{
    public int start;
    public int length;

    public RebuildRange(int start, int length)
    {
        this.start = start;
        this.length = length;
    }



}