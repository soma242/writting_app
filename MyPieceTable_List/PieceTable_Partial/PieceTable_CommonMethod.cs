using System;
using System.Collections.Generic;
using System.Text;
using writting_app.MyPieceTable;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace writting_app.MyPieceTable;

public partial class PieceTable
{
    //test
    //charの追加なので改行は考えなくてよい
    public void AddChar(Span<char> span, int currentPiece, int currentLine)
    {
        //addDataに追加
        addData.AddRangeSpan(span);

        int count = 0;
        lock (holderGate)
        {
            count = tempCharHolder.Count;
            var holderSpan = tempCharHolder.MustLockAsSliceSpanFromLast(span.Length);
            span.CopyTo(holderSpan);
        }
        if (slice)
        {
            pieceList.Add(new Piece(count, span.Length));
            //改行するタイミングで新しいlineを作っているはずなのでそこに入れればいい
            LineAddPiece(currentLine);

        }
        else
        {
            pieceList[currentPiece] = new Piece(pieceList[currentPiece], span.Length);

        }

        LogChecker.WriteLog("line: " + lineData.Count + "piece: " + pieceList.Count);
    }

    public void LineAddPiece(int currentLine)
    {
        var line = lineData[currentLine];
        lineData[currentLine] = new LineData(line.pieceCount + 1, line.foreStart, line.flap);
    }

    public void DataInitialize(string path)
    {
        slice = true;

        pieceList.Clear();
        lineData.Clear();

        addData.Clear();
        tempCharHolder.Clear();

        //test
        //instance.InstanceInitialize(path);

    }
}
