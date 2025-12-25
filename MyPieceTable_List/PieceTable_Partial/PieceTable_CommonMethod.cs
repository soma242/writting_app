using System;
using System.Collections.Generic;
using System.Text;
using writting_app.MyPieceTable;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace writting_app.MyPieceTable;

public partial class PieceTable
{


    public void LineAddPiece(int currentLine)
    {
        lineData[currentLine] ++;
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
