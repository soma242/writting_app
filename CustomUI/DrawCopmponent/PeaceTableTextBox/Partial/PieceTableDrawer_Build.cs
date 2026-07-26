using System;
using System.Collections.Generic;
using System.Text;

using writting_app.MyPieceTable;


namespace writting_app.CustomUI.PeaceTableTextBox;


//fileからのpieceTable構築と、ペーストの際のpieceTable変換

public partial class PieceTableDrawer
{




    //呼び出しもとで pieceControlPrepare を呼び出してある
    public RebuildRange BuildFromPaste(string pasteText)
    {
        //RebuildRangeの開始位置(index)と長さ。
        //改行した場合、以下の全ての行をRebuildする必要がある。
        int rebuildStart = table.lineData.MainLastIndex;
        //int rebuildLength = table.lineData.TempCount+1;

        int newCurrentLine = currentLine;

        int lineCount = 1;

        //pieceTableの構築

        int size = pasteText.Length;
        ReadOnlySpan<char> content = pasteText.AsSpan();

        //都度切り取ってpieceに追加していく。
        int indentionIndex = 0;

        //改行の内部的なサイズ
        int indentionSize = 0;

        char indentionChar;

        //改行の種別を獲得(indexOfを各種の改行で一回ずつ行って合致したもののchar数をセットする。)
        indentionIndex = pasteText.IndexOf(Global_IndentionData.indention_LineFeed_CarriageReturn, StringComparison.Ordinal);
        if(indentionIndex ==-1)
        {
            //crlnがない
            indentionIndex = pasteText.IndexOf('\n', StringComparison.Ordinal);
            if (indentionIndex == -1)
            {
                //lfもない
                indentionIndex = pasteText.IndexOf("\r", StringComparison.Ordinal);
                if (indentionIndex == -1)
                {
                    //crもない。改行なしテキスト

                    var newPiece = new Piece(table.addData.Count, size);
                    table.addData.AddRangeReadOnlySpan(content);

                    table.pieceList.Add(newPiece);
                    table.lineData[table.lineData.MainLastIndex]++;

                    currentPiece++;

                    //最初の一行のみ
                    return new RebuildRange(rebuildStart, 1);
                }
                else
                {
                    // \rが見つかった
                    indentionChar = '\r';
                    indentionSize = 1;
                }
            }
            else
            {
                // \rが見つかった
                indentionChar = '\n';
                indentionSize = 1;
            }

        }
        else
        {
            //　sizeがわかっているので\r探してしまえばよい。
            indentionChar = '\r';
            indentionSize = 2;
        }

        //indentionIndexには最初の改行のindexが入っている。

        //改行が存在するので
        //途中位置を選択している場合に、改行先に渡すために後ろのpieceの数をキャッシュして元から引く
        int remainPieceCount = (firstPiece + table.lineData[table.lineData.MainLastIndex] - 1) - currentPiece;
        table.lineData[table.lineData.MainLastIndex] -= remainPieceCount;


        //改行が見つかっている
        lineCount++;
        if (indentionIndex == 0)
        {
            //最初が改行の場合

            //改行だけ行う。
            table.pieceList.Add(new Piece(true));
            table.lineData[table.lineData.MainLastIndex]++;

            table.lineData.Add(0);

        }
        else
        {
            // 長さ:(indentionIndex - 0)
            var firstContent = content.Slice(0, indentionIndex);

            //文章piece
            var newPiece = new Piece(table.addData.Count, firstContent.Length);
            table.addData.AddRangeReadOnlySpan(firstContent);

            LogChecker.WriteLog($"__preLine{table.lineData[newCurrentLine]}");

            table.pieceList.Add(newPiece);
            table.lineData[newCurrentLine]++;

            //改行piece
            table.pieceList.Add(new Piece(true));
            table.lineData[newCurrentLine]++;

            LogChecker.WriteLog($"__afterLine{table.lineData[newCurrentLine]}");


            table.lineData.Add(0);
        }

        newCurrentLine++;


        //次のsearch開始位置。
        int nextStartIndex = indentionIndex + indentionSize;


        do
        {
            // 内部でlengthも指定するindexOfを呼んでおり、そこからさらに
            //       SpanHelpers.IndexOfChar(ref Unsafe.Add(ref _firstChar, startIndex), value, count)
            //
            // StringComparison.Ordinalの場合の処理は次のようになる。
            //        public int IndexOf(char value) => SpanHelpers.IndexOfChar(ref _firstChar, value, Length);
            //  =>　charのポインタを第一引数に取って　内部的に同じものを呼んでいるはず

            indentionIndex = pasteText.IndexOf(indentionChar , nextStartIndex);

            if(indentionIndex == -1)
            {
                //もう改行はないので最後の文章を追加する
                var lastContent = content.Slice(nextStartIndex, size - nextStartIndex);

                if (lastContent.Length == 0)
                    break;

                //文章piece
                var lastPiece = new Piece(table.addData.Count, lastContent.Length);
                table.addData.AddRangeReadOnlySpan(lastContent);

                table.pieceList.Add(lastPiece);
                table.lineData[table.lineData.MainLastIndex]++;

                break;
            }

            var whileContent = content.Slice(nextStartIndex, indentionIndex - nextStartIndex);

            //文章piece
            var newPiece = new Piece(table.addData.Count, whileContent.Length);
            table.addData.AddRangeReadOnlySpan(whileContent);

            table.pieceList.Add(newPiece);
            table.lineData[table.lineData.MainLastIndex]++;

            //改行piece
            table.pieceList.Add(new Piece(true));
            table.lineData[table.lineData.MainLastIndex]++;

            table.lineData.Add(0);
            newCurrentLine++;

            lineCount++;


            nextStartIndex = indentionIndex + indentionSize;



        } while (true);


        //開始位置から最後まで
        //int rebuildLength = table.lineCount - rebuildStart;
        
        currentPiece = table.pieceList.MainLastIndex;
        firstPiece = GetFirstPiece(newCurrentLine);
        currentLine = newCurrentLine;

        table.lineData[currentLine] += remainPieceCount;

        
        return new RebuildRange(rebuildStart, lineCount);
        



    }
}
