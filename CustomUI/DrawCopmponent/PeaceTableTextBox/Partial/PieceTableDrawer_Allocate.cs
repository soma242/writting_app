using System;
using System.Collections.Generic;
using System.Text;
using writting_app.DirectWrite;
using writting_app.MyPieceTable;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{

    private void SetSelectPoint()
    {
        //selectingの終了
        table.SetSlice(true);


        if (currentLine == table.lineData.Count - 1)
        {
            //最後の行であるなら

            //その行の文字数を獲得
            LayoutArrayIndex layoutIndex = layoutArray.ConvertIndex(currentLine);
            //shareされているlayout(blank)の場合は0が返ってくる
            int lineCharCount = layoutArray.GetCharCount(layoutIndex);



            if (charIndex == lineCharCount)
            {
                //最後の文字であるなら

                //currentPieceの位置だけ残す

                //最後のpieceが改行の場合も考える
                //
                /*
                if (table.pieceList[table.pieceList.Count - 1].indention && )
                {
                    //table.pieceList.RemoveLast();
                }
                */
                //AllocatePieceList();

                currentPiece = table.pieceList.Count - 1;

                return;
            }
            else
            {
                //最後の行であり、最後の文字では無いのなら、
                AllocatePieceList();
            }
        }
        else
        {
            //最後の行でないのなら
            //当然pieceも最後ではないはず(最後の行のpieceが0の場合もあるのでtempAllocate側で確認)

            //基本はこっち

            AllocatePieceList();
            AllocateLineData();
        }
    }




    //Pieceとlineは分けて呼び出しもとで使い分ける
    //lineだけが呼ばれないことがあるはず
    private void AllocatePieceList()
    {
        //addData上で連続していないのでsliceは確定

        if (charIndex == 0)
        {
            //行の始まりが操作位置

            LogChecker.WriteLog("__charCountが0");



            //切り取る位置をfirstPieceの一つ前にset。操作を行った場合にfirstPieceが生成される。
            currentPiece = firstPiece - 1;
            //currentPieceの次のindexから先がallocateされるため0行目0文字でも問題ない
            table.pieceList.TempAllocate(currentPiece);

            return;
        }



        var pieceSpan = table.pieceList.AsSliceSpan(firstPiece, table.lineData[currentLine]);
        int remain = charIndex;
        int count = 0;

        Piece targetPiece = default;

        //allocateListでは接続点またいだspanのindex呼び出しでエラーを吐くことがあるのでキャッシュ
        //int targetLength = 0;

        //操作位置に対応するpieceと、その位置で切り離した場合に後ろに残る文字数。
        foreach (var piece in pieceSpan)
        {
            if (remain <= piece.length)
            {
                remain = piece.length - remain;

                targetPiece = piece;
                break;
            }

            remain -= piece.length;
            LogChecker.WriteLog("__remain" + remain);


            count++;
        }

        //currentPieceの更新、selectPoint更新のタイミングでは行わず、ここで行う
        //操作位置の前の最後のpieceのindex

        currentPiece = firstPiece + count;

        if (remain == 0)
        {
            //操作位置がpiece自体の終わりと等しい
            // Pieceを分割する必要はない

            LogChecker.WriteLog("_onlyAllocate");

            table.pieceList.TempAllocate(currentPiece);
        }
        else
        {
            LogChecker.WriteLog("_notOnlyAllocate");

            //pieceの分割実行
            if (undoRedoStuck.dirty)
            {
                //最初のundo要素にはならない
                LogChecker.Clear();
                LogChecker.WriteLog($"currentLine: {currentLine}");
                IGetUndoKind undo = new SelectPointUndo(currentLine, currentPiece);
                undoRedoStuck.PushUndoRequest(undo);
            }



            //var targetPiece = pieceSpan[count];
            //targetPieceの最後尾からcharCountだけ前に戻す
            int newStart = targetPiece.start + (targetPiece.length - remain);
            int newLength = remain;

            //pieceの分割

            //前
            ////最後になる
            table.pieceList[currentPiece] = targetPiece.SubtractionLength(remain);
            LogChecker.WriteLog("_forePieceLength" + table.pieceList[currentPiece].length);
            LogChecker.WriteLog("_afterPieceLength" + remain);
            //後ろ
            ////_tempAllocateの最初の要素に入れる。
            var newPiece = new Piece(newStart, newLength, targetPiece.edit);
            table.pieceList.TempAllocate(currentPiece, newPiece);

            //分割によってpieceが増加したのでその分増やす
            table.lineData[currentLine]++;
        }



    }

    private void AllocateLineData()
    {
        table.lineData.TempAllocate(currentLine);
    }




    private void AllocateDispose()
    {
        table.pieceList.DisposeAllocate();
        table.lineData.DisposeAllocate();
    }
}