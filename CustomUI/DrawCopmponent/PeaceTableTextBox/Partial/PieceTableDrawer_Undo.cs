using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection.Metadata;
using System.Runtime.InteropServices;
using System.Text;
using writting_app.DirectWrite;
using writting_app.MyPieceTable;
using static System.Windows.Forms.LinkLabel;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{
    private UndoRedoStuck undoRedoStuck = new();

    public void UndoRequest()
    {
        if (awaiting == 1)
            return;

        LogChecker.WriteLog("undo request");

        IGetUndoKind undoKind = undoRedoStuck.PullUndo();


        if (undoKind is null)
            return;
        LogChecker.WriteLog($"kind: {undoKind.undoKind}");


        switch (undoKind.undoKind)
        {
            case UndoKind.addChar:

                if (undoKind is AddCharUndo)
                {
                    //一応確認
                    var addCharUndo = undoKind as AddCharUndo;
                    Undo_AddChar(addCharUndo);
                    return;
                }
                ThrowHelper.ThrowArgumentCastException_Undo("addChar");
                break;

            case UndoKind.backChar:
                if (undoKind is BackCharUndo)
                {
                    var backCharUndo = undoKind as BackCharUndo;
                    Undo_BackChar(backCharUndo);
                    return;
                }
                break;

            case UndoKind.deleteChar:
                if(undoKind is DeleteCharUndo)
                {
                    var deleteCharUndo = undoKind as DeleteCharUndo;
                    Undo_DeleteChar(deleteCharUndo);
                    return;
                }
                
                break;

            case UndoKind.lineBreak:
                if (undoKind is LineBreakUndo)
                {
                    var lineBreakUndo = undoKind as LineBreakUndo;
                    Undo_LineBreak(lineBreakUndo);
                    return;
                }

                break;

            case UndoKind.paste:
                if(undoKind is PasteUndo)
                {
                    var pasteUndo = undoKind as PasteUndo;
                    Undo_Paste(pasteUndo);
                    return;
                }
                break;

            case UndoKind.rangeRemove:
                if (undoKind is RangeRemoveUndo)
                {
                    var rangeRemoveUndo = undoKind as RangeRemoveUndo;
                    Undo_RangeRemove(rangeRemoveUndo);
                    return;
                }
                break;

            case UndoKind.selectPoint:
                if(undoKind is SelectPointUndo)
                {
                    var selectPointUndo = undoKind as SelectPointUndo;
                    Undo_SelectPoint(selectPointUndo);

                    //Undoの整合性のためのpieceの復元
                    //もう一度Undo

                    UndoRequest();

                    return;
                }
                break;


            default:
                return;
        }



    }


    private void Undo_AddChar(AddCharUndo undoData)
    {
        //  slice   新しいpieceを作成
        //      pieceの削除、対応するlineDataを1減らす、当該行描画の再構築
        //      !sliceと纏めて処理後のlengthで分岐でもいい
        //  !slice  既存のpieceを延長
        //      pieceのlengthをいじるだけでいい、当該行描画の再構築
        //      操作位置、追加したchar文字数

        int removeLength = undoData.removeLength;

        UndoRedoPrepare(undoData.line_control, undoData.piece_Control);


        bool delete = false;
        Piece redoPiece = table.pieceList.GetControl();

        //undo
        ref Piece target = ref table.pieceList.GetControlReference();
        
        if (target.length == removeLength)
        {
            //piece自体の削除
            table.pieceList.RemoveLast();
            table.lineData.GetControlReference()--;

            currentPiece--;

            delete = true;
        }
        else
        {
            //pieceのlengthを小さく
            target.length -= removeLength;
        }


        //redoの生成
        undoRedoStuck.PushRedoRequest(new AddCharRedo(undoData, currentLine, currentPiece, delete, redoPiece));


        //当該行描画の再構築

        LayoutArrayIndex layoutIndex = layoutArray.ConvertIndex(currentLine);

        if (layoutArray.CheckIndex(layoutIndex))
        {
            //int。 pieceの数
            var line = table.lineData[currentLine];

            //LogChecker.WriteLog("firstPiece:" + firstPiece);

            var content = table.GetLineSpanFromPiece(firstPiece, line);

            layoutArray.RebuildTextLayout(layoutIndex, content);


        }


        RequestUpdataPosition();
        DrawRangeOffset();
    }

    private void Undo_BackChar(BackCharUndo undoData)
    {
        UndoRedoPrepare(undoData.line_control, undoData.piece_Control);

        Piece beforePiece = undoData.beforePiece;

        if (!undoData.delete)
        {
            //pieceの削除が行われていない

            //操作pieceを置き換えるだけ

            //LogChecker.Clear();
            LogChecker.WriteLog($"pieceLength: {table.pieceList.GetControl().length}");
            table.pieceList.GetControlReference() = beforePiece;
            LogChecker.WriteLog($"pieceLength: {table.pieceList.GetControl().length}");

            //当該行描画の再構築
            RebuildCurrentLine();

        }
        else
        {
            //削除されている
            if (beforePiece.indention)
            {
                //改行である。

                //内部でundoを生成してループを発生させないためにfalseを渡す
                LineBreak(false);
            }
            else
            {
                table.pieceList.Add(beforePiece);
                table.lineData.GetControlReference()++;

                RebuildCurrentLine();


            }
        }

        undoRedoStuck.PushRedoRequest(new BackCharRedo(undoData, currentLine, currentPiece));


        RequestUpdataPosition();
        DrawRangeOffset();
    }

    private void Undo_DeleteChar(DeleteCharUndo undoData)
    {
        //操作位置の設定
        firstPiece = GetFirstPiece(undoData.line_control);

        currentLine = undoData.line_control;
        currentPiece = undoData.piece_Control;

        int beforeFirstPiece = firstPiece;

        selecting = false;
        rangeSelecting = false;
        table.SetSlice(true);

        Piece beforePiece = undoData.beforePiece;

        //allocate
        table.pieceList.AllocateWithDispose(currentPiece);
        table.lineData.AllocateWithDispose(currentLine);


        undoRedoStuck.PushRedoRequest(new DeleteCharRedo(undoData));

        if (undoData.delete)
        {
            //piece削除を実行

            //deleteの場合のundoがallocate方式だと重い処理になりそう
            //考えてみたが、良い方法が思いつくまではallocate後に、選択位置を設定する方式で実装
            //毎回実際の操作位置を計算する必要があるが、都度allocateよりはかなり軽いはず。
            //問題になるとしたら1論理行が肥大化した上でのdelete、undoであるが、1論理行が肥大化した時点でlayoutの再生成がかなり重い上にdelete, undoの流れがレアケースのはず

            //要するにcontrolから普通にaddをすることでallocateを回避して、操作位置選択状態にする特殊処理を挟むことで不整合回避している

            //_allocateの位置は変更されているが論理位置は変更されていない形になる


            if (beforePiece.indention)
            {
                //改行である

                //操作自体が前からやっても後ろからやっても操作後の操作位置は同じ。
                // allocateを実行して、lineBreak、実行後に、linBreak前の位置に操作位置を戻す。



                //改行
                LineBreak(false);

                //deleteを実行した際の操作位置にselecting(true)の位置(firstPiece, currentLine, charIndex)を合わせる。

                SetLogicControlPoint(undoData.line_control, undoData.piece_Control, beforeFirstPiece);



            }
            else
            {
                //改行でない



                table.pieceList.Add(beforePiece);
                table.lineData.GetControlReference()++;


                RebuildCurrentLine();

                SetLogicControlPoint(undoData.line_control, undoData.piece_Control, beforeFirstPiece);


            }
        }
        else
        {
            //削除していない

            //後ろのpieceの状態を戻すだけ

            table.pieceList.GetAllocateFirstReference() = beforePiece;
            //LogChecker.WriteLog($"pieceLength: {table.pieceList.GetControl().length}");

            //当該行描画の再構築
            RebuildCurrentLine();

        }

        RequestUpdataPosition();
        DrawRangeOffset();

        //LogChecker.Clear();
        //LogChecker.WriteLog($"linCOunt: {lineCount}");

    }

    //redoなどの処理を行った際に、パフォーマンスのために設定した操作位置を、本来そうであって欲しい操作位置にsetする
    private void SetLogicControlPoint(int line_control, int piece_control, int beforeFirstPiece)
    {
        selecting = true;

        currentLine = line_control;
        //行内最後である場合などに
        currentPiece = piece_control;
        firstPiece = beforeFirstPiece;
        //charIndexをcurrentPieceの最後に設定
        charIndex = 0;

        int spanLength = piece_control - firstPiece + 1;
        var pieceSpan = table.pieceList.AsSliceSpan(firstPiece, spanLength);

        foreach (var piece in pieceSpan)
        {
            charIndex += piece.length;
        }

    }


    private void Undo_LineBreak(LineBreakUndo undoData)
    {
        UndoRedoPrepare(undoData.line_control, undoData.piece_Control);

        //内部でundoを生成してループを発生させないためにfalseを渡す
        BackRequest(false);

        undoRedoStuck.PushRedoRequest(new LineBreakRedo(undoData, currentLine, currentPiece));

        RequestUpdataPosition();
        DrawRangeOffset();
    }

    private void Undo_Paste(PasteUndo undoData)
    {
        UndoRedoPrepare(undoData.line_control, undoData.piece_Control);

        //firstPieceを取得
        //lineDataに触る前にGetFirstPiece
        int afterFirstPiece = GetFirstPiece(undoData.Before_line);

        //redo用
        int removeCount = currentPiece - undoData.Before_piece;

        Piece[] removePiece;

        if (removeCount > 0)
        {
            removePiece = new Piece[removeCount];

            //消えるinexの一番最初
            int removeFirst = undoData.Before_piece + 1;

           // LogChecker.WriteLog($"currentPiece: {currentPiece}, afterCurrentPiece: {removeFirst}, removeCount:{removeCount}");

            //消えるpieceのコピー
            var content = table.pieceList.AsSliceSpan(removeFirst, removeCount);
            var target = removePiece.AsSpan<Piece>();

            content.CopyTo(target);

        }
        else
        {
            removePiece = new Piece[0];

        }



        //増やした分のpieceを全て取り除く
        table.pieceList.RemoveRange(undoData.Before_piece);
        table.lineData.RemoveRange(undoData.Before_line);

        currentLine = undoData.Before_line;
        currentPiece = undoData.Before_piece;
        firstPiece = afterFirstPiece;

        undoRedoStuck.PushRedoRequest(new PasteRedo(undoData, currentLine, currentPiece, removePiece));



        //lineDataを元に戻す
        table.lineData.GetControlReference() = undoData.Before_lineValue;

        //描画の再構築
        int rangeStart = undoData.Before_line;
        int rangeLength = undoData.line_control - undoData.Before_line + 1;

        LayoutArrayIndex layoutIndex = layoutArray.ConvertIndex(currentLine);

        RebuildRange range = new RebuildRange(rangeStart, rangeLength);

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
            if(correctRange.length != 0)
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

    private void Undo_RangeRemove(RangeRemoveUndo undoData)
    {
        UndoRedoPrepare(undoData.line_control, undoData.piece_Control);

        //lineBreakの数だけ増やす
        int lineCount = 1;

        int beforeLine = currentLine;
        int beforeFirstPiece = firstPiece;

        //pieceの復元をしてreturn
        if (undoData.removedPieceList.Count == 0 && undoData.prePieceRemoveLength > 0 && undoData.afterPieceRemoveLength == -1)
        {
            //単一行でpieceの部分削除
            //pieceの結合のみが必要

            //Redo用のデータ
            Piece prePiece = table.pieceList.GetControl();
            Piece backPiece = table.pieceList.GetAllocateFirst();


            //元のpieceの分割された先頭部分を除いた長さ
            int sumLength = undoData.prePieceRemoveLength + table.pieceList.GetAllocateFirst().length;

            //LogChecker.Clear();
            //LogChecker.WriteLog($"length: {table.pieceList.GetControlReference().length}");
            table.pieceList.GetControlReference().length += sumLength;
            //LogChecker.WriteLog($"length: {table.pieceList.GetControlReference().length}");


            table.pieceList.RemoveAllocateFirst();
            table.lineData.GetControlReference()--;

            //操作位置を消えていた部分の終わりに設定
            //現在の選択piece
            selecting = true;
            charIndex = 0;
            int innerSpanLength = currentPiece - firstPiece + 1;
            var innerPieceSpan = table.pieceList.AsSliceSpan(firstPiece, innerSpanLength);

            foreach (var piece in innerPieceSpan)
            {
                charIndex += piece.length;
            }
            //piece内部での位置に補正
            charIndex -= backPiece.length;



            //描画再構築
            if (layoutArray.CheckIndex(layoutArray.ConvertIndex(currentLine)))
            {
                //LogChecker.Clear();
                var content = table.GetLineSpanFromPiece(firstPiece, table.lineData.GetControl());
                layoutArray.RebuildTextLayout(layoutArray.ConvertIndex(currentLine), content);

                RequestUpdataPosition();
            }

            DrawRangeOffset();

            undoRedoStuck.PushRedoRequest(new RangeRemove_PieceInner_Redo(undoData, currentLine, currentPiece, prePiece, backPiece));



            //  return
            return;

        }


        //前後のpieceを復元
        //前
        table.pieceList.GetControlReference().length += undoData.prePieceRemoveLength;
        //後ろ

        bool afterCut = undoData.afterPieceRemoveLength > 0;

        if (afterCut)
        {
            //後ろ側のpieceに変更があったなら
            ref Piece afterPiece = ref table.pieceList.GetAllocateFirstReference();
            afterPiece.length += undoData.afterPieceRemoveLength;
            afterPiece.start -= undoData.afterPieceRemoveLength;
        }
        

        if (undoData.removedPieceList.Count != 0)
        {
            //消されたpieceが空
            //pieceの挿入も実行する。
            var pieceSpan = CollectionsMarshal.AsSpan(undoData.removedPieceList);

            LogChecker.Clear();

            LogChecker.WriteLog($"spanLenggth: {pieceSpan.Length}");

            //操作行を選択位置に対して前半と後半に分ける
            // indentionで後半のpiece数をlineに引いて足す

            int lastPiece = firstPiece + table.lineData.GetControl() - 1;
            //currentPieceを含まない個数なので+1が要らない
            int afterPieceCount = lastPiece - currentPiece;

            foreach (var piece in pieceSpan)
            {
                LogChecker.WriteLog($"indention: {piece.indention}");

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

        }

        //操作位置を消えていた部分の終わりに設定
        //現在の選択piece
        selecting = true;
        charIndex = 0;
        int spanLength = (currentPiece - firstPiece + 1) - 1;
        var linePieceSpan = table.pieceList.AsSliceSpan(firstPiece, spanLength);

        foreach (var piece in linePieceSpan)
        {
            charIndex += piece.length;
        }
        //piece内部での位置に補正
        charIndex += undoData.afterPieceRemoveLength;

        undoRedoStuck.PushRedoRequest(new RangeRemoveRedo(undoData, currentLine, currentPiece));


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

    private void Undo_SelectPoint(SelectPointUndo undoData)
    {
        LogChecker.Clear();
        LogChecker.WriteLog("undoSelect");


        UndoRedoPrepare(undoData.line_control, undoData.piece_Control);

        LogChecker.WriteLog($"currentLine: {currentLine}, line_control: {undoData.line_control}");


        //単一行のpiece分割のredo

        Piece backPiece = table.pieceList.GetAllocateFirst();

        undoRedoStuck.PushRedoRequest(new SelectPointRedo(undoData, currentLine, currentPiece, backPiece));

        //line
        table.lineData.GetControlReference()--;

        //piece
        table.pieceList.GetControlReference().length += table.pieceList.GetAllocateFirst().length;
        table.pieceList.RemoveAllocateFirst();


        //再構築の必要はない
        //RequestUpdataOrigin();
    }


    private void UndoRedoPrepare(int controlLine, int controlPiece)
    {
        //操作位置の設定
        firstPiece = GetFirstPiece(controlLine);

        currentLine = controlLine;
        currentPiece = controlPiece;

        selecting = false;
        rangeSelecting = false;
        table.SetSlice(true);

        //allocateを合わせる
        table.pieceList.AllocateWithDispose(currentPiece);
        table.lineData.AllocateWithDispose(currentLine);
    }



    private void RebuildCurrentLine()
    {
        LayoutArrayIndex layoutIndex = layoutArray.ConvertIndex(currentLine);

        if (layoutArray.CheckIndex(layoutIndex))
        {
            //int。 pieceの数
            var line = table.lineData[currentLine];

            //LogChecker.WriteLog("firstPiece:" + firstPiece);

            var content = table.GetLineSpanFromPiece(firstPiece, line);

            layoutArray.RebuildTextLayout(layoutIndex, content);

            //RequestUpdataPosition();
        }

        //DrawRangeOffset();
    }


}

internal class ThrowHelper
{
    [DoesNotReturn]
    internal static void ThrowArgumentCastException_Undo(string castKind)
    {
        throw new InvalidCastException($"CastException of {castKind}");
    }

    internal static void ThrowArgumentCastException_test(string castKind)
    {
        throw new InvalidCastException($"CastException of {castKind}");
    }

}