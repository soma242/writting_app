using SharpGen.Runtime;
using System;
using System.Collections.Generic;
using System.IO.Pipelines;
using System.Runtime.InteropServices;
using System.Text;
using writting_app.IBufferWriter;
using writting_app.MyPieceTable;
using static System.Net.Mime.MediaTypeNames;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{


    //クリップボードから貼り付け
    //貼り付けに成功したらtrueを返す
    public bool PasteFromClipboard(out bool lineBreak)
    {
        //PieceControlPrepare();

        //TextLayoutArrayの再構築の重複を防ぎたい。
        //RebuildRangeを受け取って、buildFromPasteから生成したRebuildRangeと結合する。
        //bool need = PieceControlPrepareWithoutRebuild(out RebuildRange prepareRange);
        PieceControlPrepare();

        int beforeLine = currentLine;
        int beforePiece = currentPiece;
        int beforeLineValue = table.lineData.GetControl();

        //LogChecker.Clear();

        lineBreak = false;

        try
        {
            if (!Clipboard.ContainsText())
            {
                return false;
            }


            //追加処理なので、firstPieceは変わらないはず。
            //BuildFromPasteでfirstPieceが変更される前にキャッシュ
            int firstPieceIndex = firstPiece;

            //table操作
            RebuildRange buildRange = BuildFromPaste(Clipboard.GetText());

            IGetUndoKind pasteUndo = new PasteUndo(currentLine, currentPiece, beforeLine, beforePiece, beforeLineValue);
            undoRedoStuck.PushUndoRequest(pasteUndo);

            //LogChecker.WriteLog("_prepareRangeStart:" + prepareRange.start + "_prepareRangeLength:" + prepareRange.length);
            //LogChecker.WriteLog("_buildRangeStart:" + buildRange.start + "_buildRangeLength:" + buildRange.length);

            //RebuildRangeの開始位置はどちらも同じはず。
            /*
            if (need)
            {

                buildRange = new RebuildRange(buildRange.start, Math.Max(prepareRange.length, buildRange.length));
            }
            */

            LogChecker.WriteLog("_buildRangeStart:" + buildRange.start + "_buildRangeLength:" + buildRange.length);

            //outで返す
            if(buildRange.length > 1)
            {
                lineBreak = true;
            }

            int beforePieceCount = table.lineData[beforeLine];


            if (layoutArray.CheckIndex(layoutArray.ConvertIndex(beforeLine)))
            {
                var content = table.GetLineSpanFromPiece(firstPieceIndex, beforePieceCount);
                layoutArray.RebuildTextLayout(layoutArray.ConvertIndex(beforeLine), content);

                RequestUpdataPosition();
            }

            //LayoutArrayに反映
            if (layoutArray.TryGetRebuildRangeOffsetWithAdd(buildRange, out RebuildRange correctRange))
            {
                LogChecker.WriteLog("_RebuildRange");
                int layoutIndex = correctRange.start - layoutArray.GetUpperLineIndex();
                firstPieceIndex += beforePieceCount;

                //ここで
                var span = table.lineData.AsSliceSpan(correctRange.start, correctRange.length);


                foreach (int line in span)
                {
                    LogChecker.WriteLog("_lineLength:" + line);
                    var content = table.GetLineSpanFromPiece(firstPieceIndex, line);
                    layoutArray.RebuildTextLayoutWithoutDispose(new(layoutIndex), content);

                    layoutIndex++;
                    firstPieceIndex += line;
                }

            }



            return true;

        }
        catch (ExternalException)
        {
            //他アプリがクリップボードを使用中にアクセスした場合の例外処理

            /*
            if (need)
            {
                //LayoutArrayに反映する必要がある
                if (layoutArray.TryGetRebuildRangeOffsetWithAdd(prepareRange, out RebuildRange correctRange))
                {
                    LogChecker.WriteLog("_RebuildRange");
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
            */
            return false;
        }
    }


    public void CopyRangeRequest()
    {


        if (Interlocked.CompareExchange(ref awaiting, 1, 0) == 0)
        {
            //awaitingの値が0であり、1に変更した。

            var wrapper = new TrackTask(CopyRangeAsync(), FinishAsync);
            GlobalTaskTracker.tracker.Track(wrapper, "test");



        }
    }


    //アプリ内部の文字列をclipboardにコピーする。
    public async Task CopyRangeAsync()
    {
        //範囲選択中かの確認は済んでいる。

        //PrePointに選択範囲を



        int preLine = selectRange.PrePoint.lineIndex;
        int preCharPoint = selectRange.PrePoint.charPoint;

        int afterLine = selectRange.AfterPoint.lineIndex;
        int afterCharPoint = selectRange.AfterPoint.charPoint;

        bool onlyLine = preLine == afterLine;

        LogChecker.WriteLog("_copyPreLine:" + preLine + "_copyAfterLine:" + afterLine);

        //文字列としてキャッシュしてstringを構築するためのクラス。
        StringBufferWriter sbw = new StringBufferWriter();

        //最初と最後のPieceが途中から選択されている場合に特別扱いして生成して間をspanで処理する


        //preLineの最初のpiece
        int preFirstPiece = GetFirstPiece(preLine);

        //preLineの最後のpiece
        //-1が無いと次の行の最初のpieceになってしまう
        int preLastPiece = preFirstPiece + table.lineData[preLine] - 1;

        //特別処理した次のpieceのindex
        //最初のpieceから始まって、foreach内のpieceのindex
        int rangeFirstPiece = preFirstPiece;

        int preCharPointOriginal = preCharPoint;

        var preLineSpan = table.pieceList.AsSliceSpan(preFirstPiece, table.lineData[preLine]);
        foreach (var piece in preLineSpan)
        {
            //最初のpieceの後ろ側を切り取って文字列だけ取り出し、行内の残りのpieceはすべてforeach

            if (preCharPoint == 0)
            {
                //pieceの始まり(前のpieceがちょうど終わった)なら
                // 特別扱いの処理は要らない。
                break;
            }

            else if (preCharPoint < piece.length)
            {
                //preCharPointの属するpieceなら
                //pieceの選択部分を取り出す。

                int newStart = piece.start + preCharPoint;
                int newLength = piece.length - preCharPoint;

                Piece prePiece = new Piece(newStart, newLength, piece.edit);


                //sbw.StoreDataの前にやる
                if (onlyLine)
                {
                    int gapLength = afterCharPoint - preCharPointOriginal;
                    if(gapLength < (piece.length - preCharPoint))
                    {
                        //pieceの長さから選択していない部分を引いた長さよりも選択範囲の方が短い場合
                        //同じ行で、選択範囲が一つのpiece内に収まる場合
                        newLength = gapLength;
                        Piece onlyPiece = new Piece(newStart, newLength, piece.edit);
                        var content = table.GetCharSpan(onlyPiece);
                        sbw.StoreData(content);

                        string onlyResult = await Task.Run(() => sbw.WriteToAndResetAsync());
                        try
                        {
                            //test
                            //Clipboard.Clear();

                            Clipboard.SetText(onlyResult);

                        }
                        catch (ExternalException)
                        {
                            //他アプリがクリップボードを使用中にアクセスした場合の例外処理
                        }
                        return;
                    }

                }



                //indentionの場合はifの方に入るはず。
                var preContent = table.GetCharSpan(prePiece);
                sbw.StoreData(preContent);

                /*
                if (rangeFirstPiece != preLastPiece)
                {
                    //rangeFirstPieeがpreLineの最後のpieceでないなら

                    //処理したので一つ進める
                    rangeFirstPiece++;

                    if(!onlyLine)
                    {
                        //preLineとafterLineが違うならpreの残ったpieceをすべて処理する
                        var remainPrePieceSpan = preLineSpan.Slice(rangeFirstPiece);
                        foreach (var remainPiece in remainPrePieceSpan)
                        {
                            var content = table.GetCharSpan(remainPiece);
                            sbw.StoreData(content);
                        }
                    }



                }
                */
                rangeFirstPiece++;

                break;
            }

            preCharPoint -= piece.length;
            rangeFirstPiece++;

        }

        int preRemainPieces = preLastPiece - rangeFirstPiece;



        //afterLineの処理でも使うので先にgapLineの処理を挟みこむ。

        int afterFirstPiece;

        int gapSize = (afterLine - preLine) - 1;
        if (gapSize > 0)
        {
            int gapPiece = 0;

            var gapLines = table.lineData.AsSliceSpan(preLine + 1, (afterLine - preLine) - 1);

            foreach (int line in gapLines)
            {
                gapPiece += line;
            }
            //gapLineの最初のpieceからgapLineに含まれるpieceの数を足す
            afterFirstPiece = (preLastPiece + 1) + gapPiece;
        }
        else if(gapSize ==0)
        {
            //隣の行
            afterFirstPiece = (preLastPiece + 1);

        }
        else
        {


            //行が一つ
            afterFirstPiece = preFirstPiece;

        }


        //LogChecker.WriteLog("_gapPieceCount:" + gapPiece);
        ////////////////////afterPoint

        //gapLineの最初のpieceからgapLineに含まれるpieceの数を足す

        //上の方式だと
        //同じ行の時にダメになる。
        //nt afterFirstPiece = GetFirstPiece(afterLine);

        //gapのspanの最後のpieceを確定させる。
        //この後確定するafterPieceの一つ前
        int rangeLastPiece = afterFirstPiece - 1;


        //更新されない場合は処理を飛ばす。
        Piece afterPiece = default;
        bool setAfterPiece = false;

        var afterLineSpan = table.pieceList.AsSliceSpan(afterFirstPiece, table.lineData[afterLine]);
        foreach (var piece in afterLineSpan)
        {
            if (afterCharPoint == 0)
            {
                //pieceの始まり(前のpieceがちょうど終わった)なら (行の最初含む)
                // 特別扱いの処理は要らない。 gapLineのspanに含まれる
                break;
            }
            else if (afterCharPoint < piece.length)
            {
                //afterCharPointの属するpieceなら

                //storeDataは順番通りに行う必要があるので、

                int newStart = piece.start;
                int newLength = afterCharPoint;
                afterPiece = new Piece(newStart, newLength, piece.edit);
                setAfterPiece = true;

                break;

            }

            LogChecker.WriteLog("_afterCharPoint:" + afterCharPoint);
            LogChecker.WriteLog("_pieceLength:" + piece.length);



            afterCharPoint -= piece.length;
            rangeLastPiece++;
        }





        LogChecker.WriteLog($"_rangeFirstPiece{rangeFirstPiece} + rangeLastPiece {rangeLastPiece}");
        var gapPieceSpan = table.pieceList.AsSliceSpan(rangeFirstPiece, (rangeLastPiece - rangeFirstPiece) + 1);
        foreach (var piece in gapPieceSpan)
        {
            var content = table.GetCharSpan(piece);
            sbw.StoreData(content);
        }




        if (setAfterPiece)
        {
            LogChecker.WriteLog("_afterPieceSet");
            var afterContent = table.GetCharSpan(afterPiece);
            sbw.StoreData(afterContent);
        }

        string result = await Task.Run(() => sbw.WriteToAndResetAsync());




        //afterPieceのindex

        //Piece prePiece = 


        try
        {
            //test
            //Clipboard.Clear();

            Clipboard.SetText(result);

        }
        catch (ExternalException)
        {
            //他アプリがクリップボードを使用中にアクセスした場合の例外処理
        }


    }

    public void CopyRangeAndDeleteRequest()
    {



        if (Interlocked.CompareExchange(ref awaiting, 1, 0) == 0)
        {
            //awaitingの値が0であり、1に変更した。

            var wrapper = new TrackTask(CopyRangeAsync(), DeleteAfterCopy);
            GlobalTaskTracker.tracker.Track(wrapper, "test");



        }
    }

    private void DeleteAfterCopy()
    {
        PieceControlPrepare();
        FinishAsync();
    }


}
