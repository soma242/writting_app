using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using writting_app.MyPieceTable;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{


    public Vector2 AddChar(Span<char> span)
    {

        table.AddChar(span, ref currentPiece, currentLine);

        //操作位置に対応するTextLayoutのindexを取得。
        //描画範囲までの要素数がわかっている。

        //これだと、操作位置の行が描画範囲外になったときにindex外に出てしまう
        int textLayoutIndex = currentLine - layoutArray.GetUpperLineIndex();

        //int pieceの数
        var line = table.lineData[currentLine];

        //LogChecker.WriteLog("firstPiece:" + firstPiece);

        var content = table.GetLineSpanFromPiece(firstPiece, line);

        layoutArray.RebuildTextLayout(textLayoutIndex, content, widthF);

        int count;
        if (firstPiece == currentPiece)
        {
            count = table.pieceList[firstPiece].length;
        }
        else
        {
            var pieces = table.pieceList.AsSliceSpan(firstPiece, currentPiece - firstPiece);
            count = 0;
            foreach (var piece in pieces)
            {
                count += piece.length;
            }
        }


        return layoutArray.GetRectPoint(textLayoutIndex, (uint)count);

    }
    public Vector2 AddChar(char c)
    {

        table.AddChar(c, ref currentPiece, currentLine);

        //描画範囲までの要素数がわかっている。
        int textLayoutIndex = currentLine - layoutArray.GetUpperLineIndex();

        //int。 pieceの数
        var line = table.lineData[currentLine];

        //LogChecker.WriteLog("firstPiece:" + firstPiece);

        var content = table.GetLineSpanFromPiece(firstPiece, line);

        layoutArray.RebuildTextLayout(textLayoutIndex, content, widthF);

        int count;
        if (firstPiece == currentPiece)
        {
            count = table.pieceList[firstPiece].length;
        }
        else
        {
            var pieces = table.pieceList.AsSliceSpan(firstPiece, currentPiece - firstPiece);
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
        //
        var piece = table.pieceList[currentPiece];

        if (table.lineData[currentLine] - 1 > currentPiece - firstPiece)
        {
            //途中改行(開業後の文に文章が存在する)
            return;
        }

        if (table.slice)
        {
            //\nを固定位置に書き込んでそれを参照する形でもいいが、同じSizeChangeList(class)を使っている側にclearの影響が出るので
            //影響の大きくない現状一旦追加する形にする

            //改行情報だけを持たせて\nは書き出しタイミングで追加する
            table.pieceList.Add(new Piece(true));
            //line内のpieceを1増やす
            table.lineData[currentLine]++;

            currentPiece++;
            firstPiece = currentPiece;

        }
        else
        {
            //現在のpieceを拡張
            table.pieceList[currentPiece] = piece.AddIndention();

            table.pieceList.Add(new Piece(table.addData.Count, 0));

            currentPiece++;
            firstPiece = currentPiece;
        }
        //
        //table.addData.Add('\n');


        //LogChecker.WriteLog("LineBreak firstPiece:" + firstPiece);


        //必ずスライスされるので、lineとpieceの位置を更新する
        table.lineData.Add(1);
        currentLine++;

        //改行のみの行はTextLayoutを作成していなかったのでDirectWrite内部で演算が壊れて居たっぽい
        int textLayoutIndex = currentLine - layoutArray.GetUpperLineIndex();

        //int。 pieceの数
        var line = table.lineData[currentLine];

        layoutArray.RebuildTextLayout(textLayoutIndex, widthF);
        //layoutArray.GetCumulativeSumAt(textLayoutIndex);
    }
}
