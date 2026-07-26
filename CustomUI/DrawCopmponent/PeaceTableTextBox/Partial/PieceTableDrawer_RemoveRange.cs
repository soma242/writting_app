using System;
using System.Collections.Generic;
using System.Text;
using writting_app.MyPieceTable;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{
    internal bool SetSelectAfterPoint_OnlyLineSelecting(ref int charGap, SelectPoint afterPoint, out int afterRemoved)
    {
        LogChecker.WriteLog($"__charGapInit: {charGap}");

        afterRemoved = 0;

        int afterLine = afterPoint.lineIndex;
        int afterCharPoint = afterPoint.charPoint;

        int pieceIndex = firstPiece;

        //選択範囲は単一行の内部なので、このタイミグでlineDataも扱ってよい
        AllocateDispose();
        if (currentLine != table.lineCount)
            AllocateLineData();

        //afterCharPoint==0　を考える必要はない
        // sameの場合は呼ばれないため

        //当該行の全てのpiece
        var pieceSpan = table.pieceList.AsSliceSpan(firstPiece, table.lineData[afterLine]);
        foreach (var piece in pieceSpan)
        {
            if (piece.length > afterCharPoint)
            {
                //現在のpieceが
                //afterPointの位置が含まれるpieceである
                //ループはここで終わる

                //piece内でのafterPointの位置を取得
                //pieceを二つに分ける
                //pieceの前の部分を削除する

                //
                int newLength = piece.length - afterCharPoint;

                int newStart = piece.start + afterCharPoint;

                if (afterCharPoint <= charGap)
                {
                    //afterCharPoint(現在のpiece内でのindex)がpreとafterの間の文字数以下である
                    //  =>  等しい場合以外はpieceの前側を削除して、falseを返す

                    //前半後半に分けられるpieceの前半が削除する文字数よりも小さいならば

                    //afterCharPoint => 前半のpieceの文字数

                    //後半のpieceに差し替えるだけでいい

                    LogChecker.WriteLog("_charGap" + charGap + "afterCharPoint" + afterCharPoint);
                    //LogChecker.WriteLog("__pieceIndex"+ pieceIndex+"__pieceCount"+table.pieceList.Count);

                    charGap -= afterCharPoint;


                    table.pieceList[pieceIndex] = new Piece(newStart, newLength, piece.edit);

                    //後半のpiece存在しているのでpieceListをallocateしてよい
                    //置き換えたpieceの前のpiece
                    currentPiece = pieceIndex - 1;
                    table.pieceList.TempAllocate(currentPiece);

                    //afterCharPoint == charGapの時
                    //削除する文字数がなくなっているならここで終わり
                    if (charGap == 0)
                    {
                        //pieceの前側部分を削除してちょうど完了


                        List<Piece> removedPiece = new List<Piece>(0);
                        IGetUndoKind undo = new RangeRemoveUndo(currentLine, currentPiece, 0, afterCharPoint, removedPiece);
                        undoRedoStuck.PushUndoRequest(undo);

                        return true;
                    }
                    else
                    {
                        //afterCharPointよりもGapが大きい
                        //  => 現在のpieceの前側の部分を削ってもまだgapが残っている
                        afterRemoved = afterCharPoint;
                        return false;
                    }

                }
                else
                {
                    //afterCharPoint(現在のpiece内での位置)がcharGapより大きい
                    //afterCharPointからcharGapの分前を消してしまう必要があり、前側と後ろ側のpieceが残る

                    //そうでない => 前半のpieceを消しきれない
                    //前半のpieceを削って、lineを1増加させ、後半のpieceを追加する必要がある。

                    //firstPieceとcurrentLineは問題ない。処理行と同じ行が操作位置として選択されている。
                    //Allocateまで実行して操作位置の決定まで済ませてしまう

                    //後半のpieceの中身がない場合は　piece.length == afterCharPoint　の分岐で処理している

                    //currentPieceを前半のpieceに設定。
                    currentPiece = pieceIndex;

                    // allocateを実行。




                    //これが働いていない(setがなんらかの不具合を起こしている。
                    //set自体は働いている。




                    //charGap(削除する文字数を入れ忘れていた。分割しかしていない。)
                    //table.pieceList[currentPiece] = piece.SubtractionLength(newLength);
                    table.pieceList[currentPiece] = piece.SubtractionLength(newLength + charGap);
                    //LogChecker.WriteLog($"_afterLengthTest{piece.SubtractionLength(newLength).length}");

                    var newPiece = new Piece(newStart, newLength, piece.edit);
                    table.pieceList.TempAllocate(currentPiece, newPiece);

                    //piece分割したので増やす
                    table.lineData[currentLine]++;

                    //LogChecker.WriteLog($"___newLength:{newLength}, prePieceLength:{piece.length}, pieceLength: {table.pieceList[currentPiece].length}");

                    List<Piece> removedPiece = new List<Piece>(0);
                    // charGapは削除した文字数のはずなのでこの分だけ前側のpieceを伸ばしてやればいい。(選択位置でもあるので結合は必要ない)
                    //  =>これだと以前のUndo(addCharなど)に不整合が発生するので、countをもとに結合を実行
                    IGetUndoKind undo = new RangeRemoveUndo(currentLine, currentPiece, charGap, -1, removedPiece);
                    undoRedoStuck.PushUndoRequest(undo);

                    //ここで終わり
                    return true;
                }


                //break;


            }
            else if (piece.length == afterCharPoint)
            {
                // pieceの終わりの位置

                // pieceの切り分けは必要ない

                currentPiece = pieceIndex;
                table.pieceList.TempAllocate(currentPiece);


                //charGap = RemoveSelectingChar(charGap);
                break;
            }

            afterCharPoint -= piece.length;
            pieceIndex++;


        }

        return false;
    }

    //preとafterだけ処理すればよい
    internal void SetSelectAfterPoint_PreAndAfter()
    {
        //それぞれの行を処理すればよい
        //currentLineをafterPointに直す

        //preの後ろ、afterの前

        //afterPointに位置を合わせる。

        int afterLine = selectRange.AfterPoint.lineIndex;
        int afterCharPoint = selectRange.AfterPoint.charPoint;

        //呼び出しもとで既に行っている
        //firstPiece = GetFirstPiece(afterLine);
        //currentLine = afterLine;


        //redo用変数
        int removeCount = 0;
        int afterRemoveLength = 0;
        int preRemoveLength = 0;

        //範囲削除後のmain側の最終index
        int newCurrentPiece;



        //選択範囲は単一行の内部なので、このタイミグでlineDataも扱ってよい
        AllocateDispose();
        if (currentLine != table.lineCount)
            AllocateLineData();

        int remainLineData = 0;

        //pieceの操作位置をafterPointの位置に決定
        //lineDataだけ先に処理しておく

        table.pieceList.DisposeAllocate();

        if (afterCharPoint == 0)
        {
            //preのindentionまでが削除範囲。afterのpieceは削除しない
            //これを処理しておかないとforeachの一回目で入って不整合するはず


            //行の統合を行うので値を記録して削除する。
            remainLineData = table.lineData[currentLine];
            table.lineData.RemoveLast();

            currentPiece = firstPiece - 1;
            table.pieceList.TempAllocate(currentPiece);

            

        }
        else
        {
            //afterPointの削除を実行

            //remainLineDataが一つ多く残っていた()
            //table.lineData[currentLine] -= ((afterPieceIndex - 1) - firstPiece)+1;
            //+1忘れていた


            int afterPieceIndex = firstPiece;
            var afterSpan = table.pieceList.AsSliceSpan(firstPiece, table.lineData[afterLine]);
            foreach (var piece in afterSpan)
            {
                if (piece.length > afterCharPoint)
                {
                    //afterPointの位置が現在のpiece内部

                    //分割を行い、後半のpieceだけ残す。
                    //allocateでpieceを渡す。
                    int newLength = piece.length - afterCharPoint;
                    int newStart = piece.start + afterCharPoint;

                    //ここで追加したpieceはredoにおいて、存在するpieceを用いて復元するため、配列内部に保持しない
                    removeCount--;
                    afterRemoveLength = afterCharPoint;

                                        //allocate
                    table.pieceList.TempAllocate(afterPieceIndex, new Piece(newStart, newLength, piece.edit));

                    //firstPieceまで削除する => firstPiece-1(残すindex)までRemoveする
                    //  一括で削除するようにしたので、ここではafterLineの削除するpieceの個数を記録するだけ
                    //table.pieceList.RemoveRange(firstPiece - 1);

                    //一つ置き換えているので-1
                    table.lineData[currentLine] -= ((afterPieceIndex - 1) - firstPiece) + 1;



                    break;
                }
                else if (piece.length == afterCharPoint)
                {
                    //位置がpieceの区切りと等しいので、まるごと消せる。

                    //allocateする前に、次のpieceが改行であるかを記録しておく。
                    //trueなら、改行だけが残る
                    //bool indention = table.pieceList[pieceIndex + 1].indention;

                    table.pieceList.TempAllocate(afterPieceIndex);
                    //table.pieceList.RemoveRange(firstPiece - 1);

                    table.lineData[currentLine] -= (afterPieceIndex - firstPiece) +1;

                    break;
                }

                afterCharPoint -= piece.length;
                afterPieceIndex++;
            }

            currentPiece = afterPieceIndex;


            //行の統合を行うので値を記録して削除する。
            remainLineData = table.lineData[currentLine];
            table.lineData.RemoveLast();
        }







        ///////////prePointの削除

        int preLine = selectRange.PrePoint.lineIndex;
        int preCharPoint = selectRange.PrePoint.charPoint;

        currentLine--;
        //afterのfirstPieceからpreのpieceの個数を引いた
        firstPiece -= table.lineData[preLine];

        //改行pieceの削除
        //table.pieceList.RemoveLast();
        //table.lineData[currentLine]--;



        //currentPieceを決定とprePointの削除。



        if (preCharPoint == 0)
        {
            //pre行の最初
            //これを処理しておかないとforeachの一回目で入って不整合するはず

            LogChecker.WriteLog($"__prePieceCount:{table.pieceList.Count}");


            //行内のpieceを全部削除する
            //table.pieceList.RemoveRange(firstPiece - 1);
            table.lineData[currentLine] = remainLineData;

            newCurrentPiece = firstPiece - 1;

            LogChecker.WriteLog($"__afterPieceCount:{table.pieceList.Count}");

            //LogChecker.WriteLog($"0, __line{table.lineData[currentLine]}");

        }
        else
        {

            int line = table.lineData[preLine];

            //累積位置
            int point = 0;

            int prePieceIndex = firstPiece;

            var preSpan = table.pieceList.AsSliceSpan(firstPiece, line);
            foreach (var piece in preSpan)
            {
                point += piece.length;
                if (point >= preCharPoint)
                {
                    //pieceの内部にpreCharPoint
                    if (point == preCharPoint)
                    {
                        //pieceの終わりがpreCharPoint

                        break;
                    }



                    //preCharPointの位置まで縮小
                    int shrink = point - preCharPoint;

                    preRemoveLength = shrink;

                    //pieceの更新
                    table.pieceList[prePieceIndex] = piece.SubtractionLength(shrink);

                    //LogChecker.WriteLog($"shirnk:{shrink}, afterLength: {table.pieceList[prePieceIndex].length}, point: {point}, afterCharPoint{preCharPoint}");

                    break;


                }


                prePieceIndex++;


            }

            LogChecker.WriteLog($"_prelineData : {table.lineData[currentLine]}");

            //remainはあっている。　どこかでtable.lineData[currentLine]を1多く減らしている
            LogChecker.WriteLog($"remain : {remainLineData}");
            //pieceまるごと削除
            //table.pieceList.RemoveRange(prePieceIndex);
            //ここで、prePieceIndex自体は削除しないので+1はいらない
            table.lineData[currentLine] -= ((firstPiece + line - 1) - prePieceIndex);
            table.lineData[currentLine] += remainLineData;

            LogChecker.WriteLog($"_afterlineData : {table.lineData[currentLine]}");

            newCurrentPiece = prePieceIndex;
        }


        //redoを簡便にするためにpieceの削除はまとめて行いたい

        //currentPieceの位置まで
        removeCount += currentPiece - newCurrentPiece;
        //LogChecker.Clear();
        LogChecker.WriteLog($"removeCount: {removeCount}");

        List<Piece> removePiece;

        if (removeCount > 0)
        {
            removePiece = new List<Piece>(removeCount);

            //消えるinexの一番最初
            int removeFirst = newCurrentPiece + 1;

            //消えるpieceのコピー
            var content = table.pieceList.AsSliceSpan(removeFirst, removeCount);
            removePiece.AddRange(content);


            table.pieceList.RemoveRange(newCurrentPiece);
        }
        else
        {
            removePiece = new List<Piece>(0);

        }

        currentPiece = newCurrentPiece;

        IGetUndoKind getUndo = new RangeRemoveUndo(currentLine, currentPiece, preRemoveLength, afterRemoveLength, removePiece);
        undoRedoStuck.PushUndoRequest(getUndo);
        


    }

    internal void SetSelectAfterPoint_All()
    {
        //LogChecker.Clear();

        ////////afterLineの処理
        
        int afterLine = selectRange.AfterPoint.lineIndex;
        int afterCharPoint = selectRange.AfterPoint.charPoint;

        int preLine = selectRange.PrePoint.lineIndex;
        int preCharPoint = selectRange.PrePoint.charPoint;

        //呼び出しもとで既に行っている
        //firstPiece = GetFirstPiece(afterLine);
        //currentLine = afterLine;


        //redo用変数
        int removeCount = 0;
        int afterRemoveLength = 0;
        int preRemoveLength = 0;

            //範囲削除後のmain側の最終index
        int newCurrentPiece;


        //選択範囲は単一行の内部なので、このタイミグでlineDataも扱ってよい
        AllocateDispose();
        if (currentLine != table.lineCount)
            AllocateLineData();

        table.pieceList.DisposeAllocate();

        int remainLineData = 0;


        if (afterCharPoint == 0)
        {
            //これを処理しておかないとforeachの一回目で入って不整合するはず

            //行の統合を行うので値を記録して削除する。


            remainLineData = table.lineData[currentLine];
            table.lineData.RemoveLast();

            table.pieceList.TempAllocate(firstPiece - 1);

            currentPiece = firstPiece - 1;

        }
        else
        {
            //afterPointの削除を実行

            //remainLineDataが一つ多く残っていた()
            //table.lineData[currentLine] -= ((afterPieceIndex - 1) - firstPiece)+1;
            //+1忘れていた


            int afterPieceIndex = firstPiece;
            var afterSpan = table.pieceList.AsSliceSpan(firstPiece, table.lineData[afterLine]);
            foreach (var piece in afterSpan)
            {
                if (piece.length > afterCharPoint)
                {


                    //分割を行い、後半のpieceだけ残す。
                    //allocateでpieceを渡す。
                    int newLength = piece.length - afterCharPoint;
                    int newStart = piece.start + afterCharPoint;

                    //ここで追加したpieceはredoにおいて、存在するpieceを用いて復元するため、配列内部に保持しない
                    removeCount--;
                    afterRemoveLength = afterCharPoint;

                    //allocate
                    table.pieceList.TempAllocate(afterPieceIndex, new Piece(newStart, newLength, piece.edit));

                    //firstPieceまで削除する => firstPiece-1(残すindex)までRemoveする
                    //table.pieceList.RemoveRange(firstPiece - 1);

                    //一つ置き換えているので-1
                    table.lineData[currentLine] -= ((afterPieceIndex - 1) - firstPiece) + 1;



                    break;
                }
                else if (piece.length == afterCharPoint)
                {
                    //位置がpieceの区切りと等しいので、まるごと消せる。

                    //allocateする前に、次のpieceが改行であるかを記録しておく。
                    //trueなら、改行だけが残る
                    //bool indention = table.pieceList[pieceIndex + 1].indention;

                    table.pieceList.TempAllocate(afterPieceIndex);
                    //table.pieceList.RemoveRange(firstPiece - 1);

                    table.lineData[currentLine] -= (afterPieceIndex - firstPiece) + 1;

                    break;
                }

                afterCharPoint -= piece.length;
                afterPieceIndex++;
            }

            currentPiece = afterPieceIndex;


            //行の統合を行うので値を記録して削除する。
            remainLineData = table.lineData[currentLine];
            table.lineData.RemoveLast();
        }

        //////////gapLineの処理
        firstPiece = GetFirstPiece(preLine);

        //gapLine内で一番上の行の最初のpiece
        int gapFirstPiece = firstPiece + table.lineData[preLine];
        //preLineの最後のpieceを最後にする。
        //table.pieceList.RemoveRange(gapFirstPiece - 1);

        //preLineを最後にする
        table.lineData.RemoveRange(preLine);



        //////////prePointの削除

        currentLine = preLine;

        //改行pieceの削除
        //table.pieceList.RemoveLast();
        //table.lineData[currentLine]--;



        //currentPieceを決定とprePointの削除。



        int line = table.lineData[preLine];

        //累積位置
        int point = 0;

        int prePieceIndex = firstPiece;

        var preSpan = table.pieceList.AsSliceSpan(firstPiece, line);
        foreach (var piece in preSpan)
        {
            point += piece.length;
            if (point >= preCharPoint)
            {
                if (point == preCharPoint)
                {
                    //pieceの終わりがafterCharPoint

                    break;
                }

                //LogChecker.Clear();
                //LogChecker.WriteLog($"preLength{piece.length}, ");


                //afterCharPointの位置がpiece内部
                //afterCharPointの位置まで縮小
                int shrink = point - preCharPoint;

                preRemoveLength = shrink;


                //pieceの更新
                table.pieceList[prePieceIndex] = piece.SubtractionLength(shrink);

                //LogChecker.WriteLog($"shirnk:{shrink}, afterLength: {table.pieceList[prePieceIndex].length}, point: {point}, afterCharPoint{preCharPoint}");

                break;


            }


            prePieceIndex++;


        }

        LogChecker.WriteLog($"_prelineData : {table.lineData[currentLine]}");

        //remainはあっている。　どこかでtable.lineData[currentLine]を1多く減らしている
        LogChecker.WriteLog($"remain : {remainLineData}");
        //pieceまるごと削除
        //table.pieceList.RemoveRange(prePieceIndex);
        //ここで、prePieceIndex自体は削除しないので+1はいらない
        table.lineData[currentLine] -= ((firstPiece + line - 1) - prePieceIndex);
        table.lineData[currentLine] += remainLineData;

        LogChecker.WriteLog($"_afterlineData : {table.lineData[currentLine]}");


        removeCount += currentPiece - prePieceIndex;
        LogChecker.Clear();
        //LogChecker.WriteLog($"removeCount: {removeCount}");

        List<Piece> removePiece;

        if (removeCount > 0)
        {
            removePiece = new List<Piece>(removeCount);

            //消えるinexの一番最初
            int removeFirst = prePieceIndex + 1;

            LogChecker.WriteLog($"currentPiece: {currentPiece}, afterCurrentPiece: {prePieceIndex}, removeCount:{removeCount}");

            //消えるpieceのコピー
            var content = table.pieceList.AsSliceSpan(removeFirst, removeCount);
            removePiece.AddRange(content);


            table.pieceList.RemoveRange(prePieceIndex);
        }
        else
        {
            removePiece = new List<Piece>(0);

        }

        currentPiece = prePieceIndex;

        IGetUndoKind getUndo = new RangeRemoveUndo(currentLine, currentPiece, preRemoveLength, afterRemoveLength, removePiece);
        undoRedoStuck.PushUndoRequest(getUndo);

        

    }

}
