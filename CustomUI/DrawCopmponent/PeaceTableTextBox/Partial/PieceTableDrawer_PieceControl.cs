using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Numerics;
using System.Reflection.Metadata;
using System.Text;
using writting_app.DirectWrite;
using writting_app.IBufferWriter;
using writting_app.MyPieceTable;
using static System.Windows.Forms.LinkLabel;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{


    public void AddChar(Span<char> span)
    {
        if (awaiting == 1)
            return;

        PieceControlPrepare();

        LogChecker.Clear();
        LogChecker.WriteLog($"caretValid: {caretValid}");
        //LogChecker.WriteLog("_pre" + currentPiece);

        table.AddChar(span, ref currentPiece, currentLine);

        //操作位置に対応するTextLayoutのindexを取得。
        //描画範囲までの要素数がわかっている。

        //  描画への反映

        //これだと、操作位置の行が描画範囲外になったときにindex外に出てしまう
        //int textLayoutIndex = currentLine - standardIndex;
        LayoutArrayIndex layoutIndex = layoutArray.ConvertIndex(currentLine);

        //indexが無効の場合はCaretも表示されないので画面外に移す
        if (layoutArray.CheckIndex(layoutIndex))
        {
            //int pieceの数
            var line = table.lineData[currentLine];

            //LogChecker.WriteLog("firstPiece:" + firstPiece);

            var content = table.GetLineSpanFromPiece(firstPiece, line);

            layoutArray.RebuildTextLayout(layoutIndex, content);
        }



        LogChecker.WriteLog("_first:" + firstPiece + "_current:" + currentPiece);


        //caretの内部位置を更新して反映
        UpdateLayoutInnerPosition(GetInnerPoint());
        ReflectionCaretRect_Inner();

        LogChecker.WriteLog($"caretValid: {caretValid}");

        DrawRangeOffset();

        AddCharUndo undo = new AddCharUndo(currentLine, currentPiece, span.Length);
        undoRedoStuck.PushUndoRequest(undo as IGetUndoKind);


    }
    public void AddChar(char c)
    {
        if (awaiting == 1)
            return;

        PieceControlPrepare();


        table.AddChar(c, ref currentPiece, currentLine);

        //描画範囲までの要素数がわかっている。
        //int textLayoutIndex = currentLine - layoutArray.GetUpperLineIndex();
        LayoutArrayIndex layoutIndex = layoutArray.ConvertIndex(currentLine);

        if (layoutArray.CheckIndex(layoutIndex))
        {
            //int。 pieceの数
            var line = table.lineData[currentLine];

            //LogChecker.WriteLog("firstPiece:" + firstPiece);

            var content = table.GetLineSpanFromPiece(firstPiece, line);

            layoutArray.RebuildTextLayout(layoutIndex, content);
        }





        UpdateLayoutInnerPosition(GetInnerPoint());
        ReflectionCaretRect_Inner();

        DrawRangeOffset();

        var undo = new AddCharUndo(currentLine, currentPiece, 1);
        undoRedoStuck.PushUndoRequest(undo as IGetUndoKind);
    }

    public void LineBreak(bool pushUndo = true)
    {
        if (awaiting == 1)
            return;

        PieceControlPrepare();

                //
        var piece = table.pieceList[currentPiece];

        LogChecker.Clear();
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

        //firstPiece = GetFirstPiece(currentLine);

        //改行のみの行はTextLayoutを作成していなかったのでDirectWrite内部で演算が壊れて居たっぽい

        //改行後の行のtextLayoutのindex
        int textLayoutIndex = currentLine - layoutArray.GetUpperLineIndex();
        LayoutArrayIndex currentIndex = new(textLayoutIndex);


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

            if (remainPiece != 0)
            {
                //変更前のcurrentPieceが行内最後出ない場合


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

                LayoutArrayIndex beforeIndex = new(textLayoutIndex - 1);
                if (layoutArray.CheckIndex(beforeIndex))
                {
                    //改行操作実行前の操作位置が描画範囲内
                    int lastLine = table.lineData[currentLine - 1];
                    int lastFirst = firstPiece - lastLine;

                    var lastContent = table.GetLineSpanFromPiece(lastFirst, lastLine);
                    layoutArray.RebuildTextLayout(beforeIndex, lastContent);
                }




                if (layoutArray.CheckIndex(currentIndex))
                {
                    var content = table.GetLineSpanFromPiece(firstPiece, table.lineData[currentLine]);


                    //textLayoutIndexが「(Layout内の最後の行(realLastでなく_size)を含む)index外」でない場合に必要分の要素ずらしを行う
                    //改行を行ったときに下のTextLayoutをずらす必要がある
                    //改行後の行
                    //現在の操作行から下の描画行を一番下をDisposeして、一つ下にずらす
                    //  realLastの数値を渡した場合にreturnされている。  => 境界チェックが_sizeでなくrealLastになっていた
                    if (layoutArray.MoveWithLineBreak(textLayoutIndex))
                    {
                        //選択位置がtextLayoutArrayの内部でかつ、最後の要素ではない。
                        //MoveWithLineBreakで要素の移動とあぶれた要素のDisposeまでは行っている。

                        //呼び出し先でpieceのSpanを切り出すときにlengthがマイナスになっている
                        //現在の行がLayoutArrayの(_size-1)の場合にMoveWIthLineBreakによるDispose漏れが発生するはず。   => boolを返してtrueの場合のみ行う
                        layoutArray.RebuildTextLayoutWithoutDispose(currentIndex, content);
                    }
                    else
                    {

                        layoutArray.RebuildTextLayout(new(textLayoutIndex), content);

                    }
                }


                    




            }
            else
            {
                //行内最後のPiece

                if (layoutArray.CheckIndex(currentIndex))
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
                        layoutArray.RebuildTextLayout(currentIndex);

                    }
                }



            }



        }


        //layoutArray.GetCumulativeSumAt(textLayoutIndex);

        LogChecker.WriteLog("__lineCOunt" + table.lineCount);

        RequestUpdataPosition();
        DrawRangeOffset();

        if (pushUndo)
        {
            IGetUndoKind undo = new LineBreakUndo(currentLine, currentPiece);
            undoRedoStuck.PushUndoRequest(undo);
        }


    }



    //選択位置の前、あるいは選択範囲を削除
    public void BackRequest(bool pushUndo = true)
    {
        //drawerが非同期処理中
        if(awaiting == 1)
        {
            return;
        }


        // 範囲選択中であるならその範囲だけを削除してreturn
        // sameの場合は通常処理
        else if (DeletePrepare())
        {
            return;
        }

        else if (currentPiece == -1)
        {
            //0行目行頭が選択位置
            LogChecker.WriteLog("none back");
            return;

        }


        //削除処理
        if (table.pieceList[currentPiece].indention)
        {
            //選択位置が行の一番前(前の行のindentionが操作piece)

            //indention(curretPieceがfirstPieceのひとつ前)なら
            //  currentLineのlineDataをひとつ前の行に足してRemoveLast(line), 操作位置のひとつ前とそれ以降の全てのlayout更新。操作行をひとつ前に

            //table操作の実行前に取得

            //firstPieceの位置は前行のindentionを消す前に取得された位置なので、-1でindentionが消える分を考慮してしまうと不整合になった
            int preLinePieceCount = table.lineData[currentLine - 1];

            int beforeCurrentLine = currentLine;

            ////    table操作
            LogChecker.WriteLog($"pre: {preLinePieceCount}");
            table.BackIndention();
            LogChecker.WriteLog($"after: {preLinePieceCount}");


            ////    操作位置の更新
            currentLine--;
            firstPiece -= preLinePieceCount;
            currentPiece--;


            if (pushUndo)
            {
                //undoのset
                undoRedoStuck.PushUndoRequest(new BackCharUndo(currentLine, currentPiece, new Piece(true), true));
            }




            ////    layoutの更新

            //操作位置がstandardIndex
            //  基準要素を再生成してstandrdIndexを-1

            //操作位置がstandardIndexより前。
            //  standardIndexを-1

            //操作位置がstandardIndexより後ろで内部
            //  基準要素を再生成してそれ以降のlayoutの位置をずらす

            if (beforeCurrentLine == standardIndex)
            {
                //操作位置が基準要素
                layoutArray.SetStandardIndex(standardIndex - 1);
                var content = table.GetLineSpanFromPiece(firstPiece, table.lineData[currentLine]);
                layoutArray.RebuildTextLayout(new(0), content);


            }
            else if (beforeCurrentLine < standardIndex)
            {
                //操作位置が基準要素より上
                layoutArray.SetStandardIndex(standardIndex - 1);
            }
            else if(layoutArray.CheckIndex(layoutArray.ConvertIndex(currentLine)))
            {
                //操作位置が基準要素より下
                //内部である場合だけ処理

                //移動後の選択行
                //int layoutIndex = currentLine - standardIndex;

                LogChecker.WriteLog($"firstPiece: {firstPiece}, currentLine: {currentLine}");

                var content = table.GetLineSpanFromPiece(firstPiece, table.lineData[currentLine]);
                layoutArray.RebuildTextLayout(layoutArray.ConvertIndex(currentLine), content);


                //変更前の選択位置を渡す
                if (layoutArray.MoveWithDelete(layoutArray.ConvertIndex(beforeCurrentLine)))
                {
                    //移動が生じ、layoutArray最下行要素の生成が必要


                    int newLastLine = layoutArray.RealLastLineIndex();

                    var lastContent = table.GetLineSpanFromPiece(GetFirstPiece(newLastLine), table.lineData[newLastLine]);
                    layoutArray.RebuildTextLayout(new(layoutArray.realLast), lastContent);

                }
            }
            else
            {
                //操作位置が最下要素より下
                DrawRangeOffset();
                return;
            }







            RequestUpdataPosition();
            DrawRangeOffset();

        }
        else
        {
            //indentionでないpieceを選択中

            Piece targetPiece = table.pieceList.GetControl();

            bool deletePiece = table.Back();

            //table操作
            if (deletePiece)
            {
                currentPiece--;
            }

            if (pushUndo)
            {
                //undoのset
                undoRedoStuck.PushUndoRequest(new BackCharUndo(currentLine, currentPiece, targetPiece, deletePiece));
            }


            //操作行が範囲内なら再構築する。
            if (layoutArray.CheckIndex(layoutArray.ConvertIndex(currentLine)))
            {
                //範囲内である
                var content = table.GetLineSpanFromPiece(firstPiece, table.lineData[currentLine]);
                layoutArray.RebuildTextLayoutWithoutDispose(layoutArray.ConvertIndex(currentLine), content);

                RequestUpdataInner();

            }

            DrawRangeOffset();

        }
    }

    public void DeleteRequest()
    {


        //drawerが非同期処理中
        if (awaiting == 1)
        {
            return;
        }

        // 範囲選択中であるならその範囲だけを削除してreturn
        // sameの場合は通常処理
        else if (DeletePrepare())
        {
            return;
        }

        else if (currentPiece == table.pieceList.Count-1)
        {
            //最終行行末

            //LogChecker.WriteLog("none delete");
            return;

        }
        //LogChecker.WriteLog($"count: {table.pieceList.Count}, current: {currentPiece}");
        //LogChecker.WriteLog("delete");


        LogChecker.Clear();
        LogChecker.WriteLog($"line: {table.lineData.GetControl()}");

        if (table.pieceList.GetAllocateFirst().indention)
        {
            //deleteの対象がindentionである

            //LogChecker.Clear();
            //LogChecker.WriteLog($"line: {table.lineData.GetAllocateFirst()}");

            undoRedoStuck.PushUndoRequest(new DeleteCharUndo(currentLine, currentPiece, new Piece(true), true));

            LogChecker.WriteLog($"firstPiece: {firstPiece}, lineCOunt: {lineCount}");

            //table操作
            table.DeleteIndention();


            //操作位置の更新
            //必要なし

            //layoutの更新
            //選択行、消えた行(currentLine+1)以下の移動、最終要素の構築

            int nextLine = currentLine + 1;


            if (nextLine == standardIndex)
            {
                //消えた行がstandardIndex
                //  基準行のみを再構築。standardIndexの変更

                layoutArray.SetStandardIndex(currentLine);

                var content = table.GetLineSpanFromPiece(firstPiece, table.lineData[currentLine]);
                layoutArray.RebuildTextLayout(new(0), content);

            } else if (nextLine < standardIndex)
            {
                //消えた行がstandardIndexより前。
                //  standardIndexを-1

                layoutArray.SetStandardIndex(standardIndex - 1);
            }
            else if (layoutArray.CheckIndex(layoutArray.ConvertIndex(currentLine)))
            {
                //操作行がlayoutArray内部
                //  操作行の再構築、消えた行のDispose、消えた行の下にある行の移動、最下要素の構築

                var content = table.GetLineSpanFromPiece(firstPiece, table.lineData[currentLine]);
                layoutArray.RebuildTextLayout(layoutArray.ConvertIndex(currentLine), content);

                LogChecker.WriteLog("content: ");
                foreach (char c in content)
                {
                    LogChecker.AddChara(c);
                }

                //backと同じ
                if (layoutArray.MoveWithDelete(layoutArray.ConvertIndex(nextLine)))
                {
                    int newLastLine = layoutArray.RealLastLineIndex();

                    //LogChecker.Clear();
                    //LogChecker.WriteLog($"newLastLine: {newLastLine}, lineCount: {table.lineCount}");

                    var lastContent = table.GetLineSpanFromPiece(GetFirstPiece(newLastLine), table.lineData[newLastLine]);
                    layoutArray.RebuildTextLayoutWithoutDispose(new(layoutArray.realLast), lastContent);
                }


            }
            else
            {
                //操作位置が最下要素より下
                DrawRangeOffset();
                return;
            }

            RequestUpdataPosition();
            DrawRangeOffset();

        }
        else
        {
            //deleteの対象がindentionでない

            Piece targetPiece = table.pieceList.GetAllocateFirst();


            bool deletePiece = table.DeleteChar();

            undoRedoStuck.PushUndoRequest(new DeleteCharUndo(currentLine, currentPiece, targetPiece, deletePiece));

            //操作行が範囲内なら再構築する。
            if (layoutArray.CheckIndex(layoutArray.ConvertIndex(currentLine)))
            {
                //範囲内である
                var content = table.GetLineSpanFromPiece(firstPiece, table.lineData[currentLine]);
                layoutArray.RebuildTextLayout(layoutArray.ConvertIndex(currentLine), content);

                RequestUpdataInner();

            }

            DrawRangeOffset();

        }

        LogChecker.WriteLog($"line: {table.lineData.GetControl()}");

    }





    internal void PieceControlPrepare()
    {
        if (rangeSelecting)
        {
            if (selectRange.same)
            {
                selecting = false;
                rangeSelecting = false;
                SetSelectPoint();
                return;
            }


            //LogChecker.WriteLog("_TryGetRebuildRangeOffset");

            //LayoutArrayに反映する必要がある
            // 削除の実行とそれをもとにRebuildRangeを取得する
            RebuildRange range = SelectRangeRemove();

            if (layoutArray.CheckIndex(layoutArray.ConvertIndex(currentLine)))
            {
                var content = table.GetLineSpanFromPiece(firstPiece, table.lineData.GetControl());
                layoutArray.RebuildTextLayout(layoutArray.ConvertIndex(currentLine), content);
                RequestUpdataPosition();

            }



            if (layoutArray.TryGetRebuildRangeOffsetWithDelete(range, out RebuildRange correctRange))
            {
                LogChecker.WriteLog("_RebuildRange");
                LogChecker.WriteLog("_start:" + correctRange.start + "_length" + correctRange.length);

                if (correctRange.length > 0)
                {
                    int firstPieceIndex = GetFirstPiece(correctRange.start);
                    int layoutIndex = correctRange.start - layoutArray.GetUpperLineIndex();

                    var span = table.lineData.AsSliceSpan(correctRange.start, correctRange.length);

                    foreach (int line in span)
                    {
                        var content = table.GetLineSpanFromPiece(firstPieceIndex, line);
                        layoutArray.RebuildTextLayoutWithoutDispose(new(layoutIndex), content);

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


    //削除処理を続行するかを返す
    //範囲選択していたならtrueを返してそのまま終了
    //全経路でsliceをtrueに
    private bool DeletePrepare()
    {
        if (rangeSelecting)
        {
            if (selectRange.same)
            {
                selecting = false;
                rangeSelecting = false;
                SetSelectPoint();
                return false;
            }


            //LogChecker.WriteLog("_TryGetRebuildRangeOffset");

            //LayoutArrayに反映する必要がある
            // 削除の実行とそれをもとにRebuildRangeを取得する
            RebuildRange range = SelectRangeRemove();

            //currentLine及びcurrentPieceの読み取り
            //LogChecker.Clear();
            LogChecker.WriteLog($"______currentLien: {currentLine}");

            if (layoutArray.CheckIndex(layoutArray.ConvertIndex(currentLine)))
            {
                LogChecker.WriteLog("checkSuccess");
                var content = table.GetLineSpanFromPiece(firstPiece, table.lineData.GetControl());
                layoutArray.RebuildTextLayout(layoutArray.ConvertIndex(currentLine), content);
                RequestUpdataPosition();

            }

            if (layoutArray.TryGetRebuildRangeOffsetWithDelete(range, out RebuildRange correctRange))
            {
                LogChecker.WriteLog("_RebuildRange");
                LogChecker.WriteLog("_start:" + correctRange.start + "_length" + correctRange.length);

                if (correctRange.length > 0)
                {
                    int firstPieceIndex = GetFirstPiece(correctRange.start);
                    int layoutIndex = correctRange.start - layoutArray.GetUpperLineIndex();

                    var span = table.lineData.AsSliceSpan(correctRange.start, correctRange.length);

                    foreach (int line in span)
                    {
                        var content = table.GetLineSpanFromPiece(firstPieceIndex, line);
                        layoutArray.RebuildTextLayoutWithoutDispose(new(layoutIndex), content);

                        layoutIndex++;
                        firstPieceIndex += line;
                    }
                }
            }

            return true;

        }
        else
        {
            if (selecting)
            {
                selecting = false;
                SetSelectPoint();
            }
            else
            {
                table.SetSlice(true);
            }
            return false;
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

        LogChecker.Clear();
        LogChecker.WriteLog($"preLine: {preLine}, lineGap: {lineGap}");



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


            //*
            //操作位置をafterPoint(startPoint)に合わせる
            if (SetSelectAfterPoint_OnlyLineSelecting(ref charGap, afterPoint, out int afterRemoved))
            {
                //afterPointが所属するpieceを分解するだけでよかった。
                //Undoは生成してある
                return new RebuildRange(afterLine, 1);

            }


            //foreachが終了
            // allocateが終了し、後はcharCountが0になるまで削除していくだけ

            int removeCount = 0;

            int preRemoved = 0;

            while (charGap != 0)
            {
                //charGapが0になるまで、pieceの削除とpiece.lengthの減少を行う
                //charGap = RemoveSelectingChar(charGap);
                var piece = table.pieceList[currentPiece];
                //int shrinkSize = Math.Min(charGap, piece.length);

                if(charGap >= piece.length)
                {
                    //削除する文字数がpieceの文字数以上
                    //等しい場合はwhileが止まる
                    removeCount++;
                    charGap -= piece.length;
                }
                else
                {
                    //最後に余った分のgap分pieceのlengthを減少させる
                    preRemoved = charGap;
                    table.pieceList[currentPiece - removeCount] = piece.SubtractionLength(charGap);

                    break;
                }
            }

            List<Piece> removePiece;

            if (removeCount > 0)
            {
                removePiece = new List<Piece>(removeCount);

                //消えるinexの一番最初
                int removeFirst = currentPiece - removeCount + 1;

                //消えるpieceのコピー
                var content = table.pieceList.AsSliceSpan(removeFirst, removeCount);
                removePiece.AddRange(content);


                table.pieceList.RemoveRange(removeFirst - 1);
                table.lineData.GetControlReference() -= removeCount;
            }
            else
            {
                removePiece = new List<Piece>(0);

            }

            IGetUndoKind undo = new RangeRemoveUndo(currentLine, currentPiece, preRemoved, afterRemoved, removePiece);
            undoRedoStuck.PushUndoRequest(undo);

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

            ////////////////////////////////////////////////////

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
    private int RemoveSelectingChar(int charCount)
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