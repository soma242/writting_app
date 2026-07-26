using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.Text;
using writting_app.DirectWrite;
using writting_app.MyPieceTable;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{
    public void RedoRequest()
    {
        if (awaiting == 1)
            return;


        IGetRedoKind redoKind = undoRedoStuck.PullRedo();


        if (redoKind is null)
            return;
        LogChecker.WriteLog($"kind: {redoKind.valueRedo}");


        switch (redoKind.valueRedo)
        {
            case RedoKind.addChar:
                if (redoKind is AddCharRedo)
                {
                    //一応確認
                    var addCharRedo = redoKind as AddCharRedo;
                    Redo_AddChar(addCharRedo);
                    return;
                }

                break;

            case RedoKind.back:
                if(redoKind is BackCharRedo)
                {
                    var backCharRedo = redoKind as BackCharRedo;
                    Redo_Back(backCharRedo);
                    return;
                }
                break;

            case RedoKind.delete:
                if(redoKind is DeleteCharRedo)
                {
                    var deleteCharRedo = redoKind as DeleteCharRedo;
                    Redo_Delete(deleteCharRedo);
                    return;
                }
                break;

            case RedoKind.lineBreak:
                if(redoKind is LineBreakRedo)
                {
                    var lineBreakRedo = redoKind as LineBreakRedo;
                    Redo_LineBreak(lineBreakRedo);
                    return;
                }
                
                break;

            case RedoKind.paste:
                if(redoKind is PasteRedo)
                {
                    var pasteRedo = redoKind as PasteRedo;
                    Redo_Paste(pasteRedo);
                    return;
                }
                break;

            case RedoKind.rangeRemove:
                if(redoKind is RangeRemoveRedo)
                {
                    var rangeRemoveRedo = redoKind as RangeRemoveRedo;
                    Redo_RangeRemove(rangeRemoveRedo);
                    return;
                }
                break;

            case RedoKind.rangeRemove_pieceInner:
                if(redoKind is RangeRemove_PieceInner_Redo)
                {
                    var pieceInnerRangeRemoveRedo = redoKind as RangeRemove_PieceInner_Redo;
                    Redo_RangeRemove_PieceInner(pieceInnerRangeRemoveRedo);
                    return;
                }
                break;

            case RedoKind.selectPoint:
                if(redoKind is SelectPointRedo)
                {
                    var selectPointRedo = redoKind as SelectPointRedo;
                    Redo_SelectPoint(selectPointRedo);

                    RedoRequest();
                    return;
                }
                break;

            default:
                return;
        }



    }


    private void Redo_AddChar(AddCharRedo redoData)
    {
        UndoRedoPrepare(redoData.line_control, redoData.piece_control);

        if (redoData.delete)
        {
            //pieceが削除されていた
            table.pieceList.Add(redoData.addPiece);
            currentPiece++;
            table.lineData.GetControlReference()++;
        }
        else
        {
            //pieceが削除されていない
            table.pieceList.GetControlReference() = redoData.addPiece;
        }

        //描画再構築
        RebuildCurrentLine();

        RequestUpdataPosition();
        DrawRangeOffset();

    }

    private void Redo_Back(BackCharRedo redoData)
    {
        UndoRedoPrepare(redoData.line_control, redoData.piece_control);

        BackRequest(false);
        RebuildCurrentLine();

        RequestUpdataPosition();
        DrawRangeOffset();
    }

    private void Redo_Delete(DeleteCharRedo redoData)
    {


        DeleteCharUndo pairData = redoData.undoInstance;


        //操作位置の設定
        //delete実行時の操作位置
        firstPiece = GetFirstPiece(pairData.line_control);

        currentLine = pairData.line_control;
        currentPiece = pairData.piece_Control;

        selecting = false;
        rangeSelecting = false;
        table.SetSlice(true);
        //


        int beforePieceControl = pairData.piece_Control;





        if (pairData.delete)
        {
            //deleteされたPieceをcontrol位置に合わせる。
            //  undoにおけるtempAllocateと位置を合わせるため。
            currentPiece++;
            table.pieceList.AllocateWithDispose(currentPiece);
            Piece deletePiece = table.pieceList.GetControl();

            if (deletePiece.indention)
            {
                firstPiece += table.lineData[currentLine] ;

                currentLine++;

                //改行の場合は同様にundoと合わせる
                table.lineData.AllocateWithDispose(currentLine);

            }
            else
            {
                table.lineData.AllocateWithDispose(currentLine);
            }

            BackRequest(false);


        }
        else
        {
            table.pieceList.AllocateWithDispose(currentPiece);
            table.lineData.AllocateWithDispose(currentLine);

            ref Piece targetPiece = ref table.pieceList.GetAllocateFirstReference();
            targetPiece.start++;
            targetPiece.length--;

            //当該行描画の再構築
            RebuildCurrentLine();

        }

        RequestUpdataPosition();
        DrawRangeOffset();

    }

    private void Redo_LineBreak(LineBreakRedo redoData)
    {
        UndoRedoPrepare(redoData.line_control, redoData.piece_control);

        LineBreak(false);

        RequestUpdataPosition();
        DrawRangeOffset();

    }

    private void Redo_Paste(PasteRedo redoData)
    {
        UndoRedoPrepare(redoData.line_control, redoData.piece_control);

        //piece追加のredoなので、前後のpieceは気にしなくてよい

        int beforeFirstPiece = firstPiece;

        if (redoData.removePiece.Length == 0)
            return;

        var pieceSpan = redoData.removePiece.AsSpan<Piece>();

        int lineCount = 1;

        int lastPiece = firstPiece + table.lineData.GetControl() - 1;
        //currentPieceを含まない個数なので+1が要らない
        int afterPieceCount = lastPiece - currentPiece;

        foreach (var piece in pieceSpan)
        {
            if (piece.indention)
            {
                //改行
                table.pieceList.Add(piece);
                currentPiece++;

                table.lineData.GetControlReference() += 1 - afterPieceCount;

                firstPiece += table.lineData.GetControl();

                table.lineData.Add(afterPieceCount);
                currentLine++;

                lineCount++;
            }
            else
            {
                table.pieceList.Add(piece);
                currentPiece++;

                table.lineData.GetControlReference()++;

            }
        }

        //再構築
        if (lineCount == 1)
        {
            //pieceのリストに改行無し
            if (layoutArray.CheckIndex(layoutArray.ConvertIndex(currentLine)))
            {
                var content = table.GetLineSpanFromPiece(firstPiece, table.lineData.GetControl());
                layoutArray.RebuildTextLayout(layoutArray.ConvertIndex(currentLine), content);
                RequestUpdataPosition();
            }
        }
        else
        {
            int beforeLine = redoData.line_control;



            if (layoutArray.CheckIndex(layoutArray.ConvertIndex(beforeLine)))
            {
                var content = table.GetLineSpanFromPiece(beforeFirstPiece, table.lineData[beforeLine]);
                layoutArray.RebuildTextLayout(layoutArray.ConvertIndex(beforeLine), content);
                UpdateLayoutInnerPosition(GetInnerPoint());
                ReflectionCaretRect_Inner();
            }


            RebuildRange range = new RebuildRange(beforeLine, lineCount);

            //LayoutArrayに反映
            if (layoutArray.TryGetRebuildRangeOffsetWithAdd(range, out RebuildRange correctRange))
            {
                LogChecker.WriteLog("_RebuildRange");
                int layoutIndex = correctRange.start - layoutArray.GetUpperLineIndex();
                int firstPieceIndex = beforeFirstPiece + table.lineData[beforeLine];

                //ここで
                var span = table.lineData.AsSliceSpan(correctRange.start, correctRange.length);


                foreach (int line in span)
                {
                    LogChecker.WriteLog($"line: {line}");
                    var content = table.GetLineSpanFromPiece(firstPieceIndex, line);
                    layoutArray.RebuildTextLayoutWithoutDispose(new(layoutIndex), content);

                    layoutIndex++;
                    firstPieceIndex += line;
                }

                RequestUpdataPosition();


            }



        }



        DrawRangeOffset();


    }

    private void Redo_RangeRemove(RangeRemoveRedo redoData)
    {
        //UndoRedoPrepare(redoData.line_control, redoData.piece_control);

        var pairData = redoData.undoData;


        //操作位置をrangeRemove終了後にset
        //  => pieceの追加後

        //redoData(実行前の位置)へ合わせる
        UndoRedoPrepare(redoData.line_control, redoData.piece_control);


        //pairデータの位置に変更を行う
        firstPiece = GetFirstPiece(pairData.line_control);

        LineData.RemoveRange(pairData.line_control);
        currentLine = pairData.line_control;

        PieceList.RemoveRange(pairData.piece_Control);
        currentPiece = pairData.piece_Control;

        /*
        //分離した
        if (pairData.afterPieceRemoveLength == -1)
        {
            //pieceの分割
        }
        */


        //前後のpieceを復元
        //前
        table.pieceList.GetControlReference().length -= pairData.prePieceRemoveLength;
        //後ろ
        if (pairData.afterPieceRemoveLength > 0)
        {
            //後ろ側のpieceに変更があったなら
            ref Piece afterPiece = ref table.pieceList.GetAllocateFirstReference();
            afterPiece.length -= pairData.afterPieceRemoveLength;
            afterPiece.start += pairData.afterPieceRemoveLength;
        }


        //再構築

        LayoutArrayIndex layoutIndex = layoutArray.ConvertIndex(currentLine);

        int rangeLength = redoData.line_control - currentLine + 1;
        RebuildRange range = new RebuildRange(currentLine, rangeLength);

        if (layoutArray.CheckIndex(layoutIndex))
        {
            var content = table.GetLineSpanFromPiece(firstPiece, table.lineData.GetControl());
            layoutArray.RebuildTextLayout(layoutIndex, content);

            RequestUpdataPosition();
        }

        //範囲と被りがあれば描画再構築
        //内部で補正されるので操作行も渡す
        if (layoutArray.TryGetRebuildRangeOffsetWithDelete(range, out RebuildRange correctRange))
        {
            LogChecker.Clear();
            LogChecker.WriteLog($"correctRangeStart: {correctRange.start}, correctRangeLength: {correctRange.length}, currentLine: {currentLine}, lineCount: {table.lineCount}");
            if (correctRange.length != 0)
            {
                //再構築する最初の行のfirstPiece
                int firstPieceIndex = GetFirstPiece(correctRange.start);
                int targetLayout = correctRange.start - layoutArray.GetUpperLineIndex();

                var span = table.lineData.AsSliceSpan(correctRange.start, correctRange.length);


                foreach (int line in span)
                {
                    var content = table.GetLineSpanFromPiece(firstPieceIndex, line);
                    layoutArray.RebuildTextLayoutWithoutDispose(new(targetLayout), content);

                    targetLayout++;
                    firstPieceIndex += line;
                }



            }


        }


        DrawRangeOffset();



    }

    private void Redo_RangeRemove_PieceInner(RangeRemove_PieceInner_Redo redoData)
    {
        //RangeRemoveにおいてpieceの分割のみだった。

        //操作位置の設定
        //delete実行時の操作位置
        firstPiece = GetFirstPiece(redoData.line_control);

        currentLine = redoData.line_control;
        currentPiece = redoData.piece_control;

        selecting = false;
        rangeSelecting = false;
        table.SetSlice(true);

        table.lineData.TempAllocate(currentLine);

        table.lineData.GetControlReference()++;

        table.pieceList.TempAllocate(currentPiece, redoData.backPiece);
        table.pieceList.GetControlReference() = redoData.prePiece;

        RebuildCurrentLine();
        RequestUpdataPosition();
        DrawRangeOffset();

    }


    private void Redo_SelectPoint(SelectPointRedo redoData)
    {


        //操作位置の設定
        firstPiece = GetFirstPiece(redoData.line_control);

        currentLine = redoData.line_control;
        currentPiece = redoData.piece_control;

        selecting = false;
        rangeSelecting = false;
        table.SetSlice(true);


        int length = redoData.backPiece.length;


        //line
        table.lineData.TempAllocate(currentLine);
        table.lineData.GetControlReference()++;

        //piece
        table.pieceList.TempAllocate(currentPiece, redoData.backPiece);
        table.lineData.TempAllocate(currentLine);

        table.pieceList.GetControlReference().length -= length;



    }

}