using System;
using System.Buffers;
using System.CodeDom;
using System.Collections.Generic;
using System.IO.Pipelines;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Forms;
using writting_app.CustomUI;
using writting_app.GlobalClass;
using writting_app.MyPieceTable_List;

namespace writting_app.MyPieceTable;

//screenに保持してもらって切り替え時に渡す

public partial class PieceTable
{
    //public string path;
    private MMF_Instance instance;

    //spanで切り出すときは必ずgateを受け取ってlockする。
    //structのList
    //実文章を構築するためのインデックス
    public TempAllocateList<Piece> pieceList;
    //ライン関係の計算量を軽減するためのキャッシュ
    public TempAllocateList<int> lineData;

    //追加データの保持
    public SizeChangeableList<char> addData;

    //行書き込みなどで複数spanを結合して扱いたい時に用いる
    //ファイルからDesirializeしたデータ読み込み先としても扱う
    public SizeChangeableList<char> tempCharHolder;


    //lock
    public object pieceGate => pieceList.gate;
    public object lineGate => lineData.gate;
    public object addGate => addData.gate;
    public object holderGate => tempCharHolder.gate;



    public bool slice;

    //private Piece LengthEdit(Piece piece, int length) => new Piece(piece, length);



    public int lineCount => lineData.Count;



    private int screenIndex;

    //ファイルのセーブを行う段階でキャパシティをLogとして書き出すようにする。
    public PieceTable(int screenIndex)
    {




        slice = true;

        pieceList = new TempAllocateList<Piece>(StaticVariables.pieceListCapacity);
        lineData = new TempAllocateList<int>(StaticVariables.lineDataCapacity);

        addData = new SizeChangeableList<char>(StaticVariables.addDataCapacity);
        tempCharHolder = new SizeChangeableList<char>(StaticVariables.tempCharHolderCapacity);

        //test
        this.screenIndex = screenIndex;
        lineData.Add(0);
    }

    public void AddChar(Span<char> content,ref int currentPiece, int currentLine) 
    {
        LogChecker.WriteLog("___currentPiece: " + currentPiece);
        if (slice)
        {
            pieceList.Add(new Piece(addData.Count, content.Length));
            currentPiece++;
            //LogChecker.WriteLog("___preLine: " + lineData[currentLine]);
            lineData[currentLine]++;
            //LogChecker.WriteLog("___afterLine: " + lineData[currentLine]);
            slice = false;
        }
        else
        {
            var piece = pieceList[currentPiece];
            pieceList[currentPiece] = piece.UpdateLength(content.Length);

        }
        addData.AddRangeSpan(content);

        LogChecker.WriteLog("___addData.contetn: " + content.ToString());
        LogChecker.WriteLog("___piece.Count: " + pieceList.Count);
        LogChecker.WriteLog("___Line.Count: " + lineData.Count);

    }
    public void AddChar(char c,ref int currentPiece, int currentLine) 
    {
        LogChecker.WriteLog("___currentPiece: " + currentPiece);
        if (slice)
        {
            pieceList.Add(new Piece(addData.Count, 1));
            currentPiece++;
            //LogChecker.WriteLog("___preLine: " + lineData[currentLine]);
            lineData[currentLine]++;
            //LogChecker.WriteLog("___afterLine: " + lineData[currentLine]);
            slice = false;
        }
        else
        {
            var piece = pieceList[currentPiece];
            pieceList[currentPiece] = piece.UpdateLength(1);

        }
        addData.Add(c);

    }

    //最初のPieceの位置とpieceの数から一行分のchar[]を一時的にTempHolderに書き込んでSpanで返す
    public Span<char> GetLineSpanFromPiece(int start, int length)
    {
        tempCharHolder.Clear();
        if (pieceList[start].length == 0)
        {
            return Span<char>.Empty;
        }
        var pieceSpan = pieceList.AsSliceSpan(start, length);

        foreach (var piece in pieceSpan)
        {
            LogChecker.WriteLog("GetLineSpanFromPiece Piece: start " + piece.start + " length: " + piece.length);
            //addDataは書き込まれている部分は不変なのでlock不要
            var contentPiece = addData.AsSliceSpan(piece.start, piece.length);
            tempCharHolder.AddRangeSpan(contentPiece);
        }

        //LogChecker.WriteLog("GetLineSpanFromPiece TempCharHolder: " + tempCharHolder.AsUsedSpan().ToString());

        return tempCharHolder.AsUsedSpan();

    }



}
