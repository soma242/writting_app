using System;
using System.Buffers;
using System.CodeDom;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using System.IO.Pipelines;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Forms;
using writting_app.CustomUI;
using writting_app.GlobalClass;
using writting_app.MyPieceTable_List;

namespace writting_app.MyPieceTable;

//screenに保持してもらって切り替え時に渡す

public interface IGetLineCount
{
    public int lineCount { get; }
}

public partial class PieceTable: IDisposable, IGetLineCount
{

    //PieceTableから保持するフィールド内のDisposeを呼び出すため、PieceTable自体のdispose重複を起こしても重大な問題にはつながらないはず
    //  => intを使用して厳密性を求める必要はないはず
    private bool disposed = false;


    //public string path;
    private MMF_Instance mmf;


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
    /*
    public object pieceGate => pieceList.gate;
    public object lineGate => lineData.gate;
    public object addGate => addData.gate;
    public object holderGate => tempCharHolder.gate;
    */



    public bool slice;

    //private Piece LengthEdit(Piece piece, int length) => new Piece(piece, length);



    public int lineCount => lineData.Count;

    //test
    string basePath;


    //ファイルのセーブを行う段階でキャパシティをLogとして書き出すようにする。
    public PieceTable()
    {



        slice = true;

        pieceList = new TempAllocateList<Piece>(StaticVariables.pieceListCapacity);
        lineData = new TempAllocateList<int>(StaticVariables.lineDataCapacity);

        addData = new SizeChangeableList<char>(StaticVariables.addDataCapacity);
        tempCharHolder = new SizeChangeableList<char>(StaticVariables.tempCharHolderCapacity);

        //test
        //MMFの展開テスト
        basePath = Path.Combine(GlobalFilePath.docPath, """test/TestMMF""");
        string instancePath = Path.Combine(basePath, "instance.txt");
        mmf = new MMF_Instance(instancePath);
        ReadMMF();

        /*
        addData.Add('あ');
        addData.Add('あ');
        addData.Add('い');
        addData.Add('あ');

        addData.Add('あ');
        addData.Add('い');
        addData.Add('う');
        addData.Add('え');

        addData.Add('お');
        addData.Add('か');
        addData.Add('き');
        addData.Add('く');
        addData.Add('け');
        addData.Add('こ');
        addData.Add('さ');


        lineData.Add(2);
        lineData.Add(2);
        lineData.Add(2);
        lineData.Add(2);
        lineData.Add(2);

        lineData.Add(2);
        lineData.Add(2);
        lineData.Add(2);
        lineData.Add(2);
        lineData.Add(2);
        lineData.Add(2);
        lineData.Add(2);

        lineData.Add(1);
        pieceList.Add(new Piece(0, 2));
        pieceList.Add(new Piece(true));
        pieceList.Add(new Piece(2, 2));
        pieceList.Add(new Piece(true));
        pieceList.Add(new Piece(4, 1));
        pieceList.Add(new Piece(true));
        pieceList.Add(new Piece(5, 1));
        pieceList.Add(new Piece(true));
        pieceList.Add(new Piece(6, 1));
        pieceList.Add(new Piece(true));

        pieceList.Add(new Piece(7, 1));
        pieceList.Add(new Piece(true));
        pieceList.Add(new Piece(8, 1));
        pieceList.Add(new Piece(true));
        pieceList.Add(new Piece(9, 1));
        pieceList.Add(new Piece(true));
        pieceList.Add(new Piece(10, 1));
        pieceList.Add(new Piece(true));
        pieceList.Add(new Piece(11, 1));
        pieceList.Add(new Piece(true));
        pieceList.Add(new Piece(12, 1));
        pieceList.Add(new Piece(true));
        pieceList.Add(new Piece(13, 1));
        pieceList.Add(new Piece(true));

        pieceList.Add(new Piece(14, 1));
        */

    }

    public void AddChar(Span<char> content,ref int currentPiece, int currentLine) 
    {
        //LogChecker.WriteLog("___currentPiece: " + currentPiece);
        if (slice)
        {
            pieceList.Add(new Piece(addData.Count, content.Length));
            currentPiece++;
            LogChecker.WriteLog("___preLine: " + lineData[currentLine]);
            lineData[currentLine]++;
            LogChecker.WriteLog("___afterLine: " + lineData[currentLine]);
            slice = false;
        }
        else
        {
            var piece = pieceList[currentPiece];
            pieceList[currentPiece] = piece.SumLength(content.Length);

        }
        addData.AddRangeSpan(content);

        //LogChecker.Clear();
        //LogChecker.WriteLog("___addData.content: " + content.ToString());
        //LogChecker.WriteLog("___addData.contentIndex: " + (addData.Count-1));
        LogChecker.WriteLog("___piece.Count: " + pieceList.Count);
        //LogChecker.WriteLog("___Line.Count: " + lineData.Count);
        //LogChecker.WriteLog("___currentLinePieceCount: " + lineData[currentLine]);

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
            pieceList[currentPiece] = piece.SumLength(1);

        }
        addData.Add(c);

    }

    
    //trueが帰ったらpieceが削除された。
    public bool Back()
    {

        //sliceはtrueになっている


        //現在のpieceのlengthを減らす
        //lengthが0になったなら
        //  RemoveLast(piece), 操作位置のlineDataを1減らす, 操作位置のlayout更新

        ref Piece currentPiece = ref pieceList.GetControlReference();

        if(currentPiece.length == 1)
        {
            //pieceが消える

            LogChecker.WriteLog($"pre line: {lineData.GetControlReference()}");
            lineData.GetControlReference()--;
            LogChecker.WriteLog($"after line: {lineData.GetControlReference()}");


            pieceList.RemoveLast();
            return true;


        }
        else
        {
            LogChecker.WriteLog($"pre length: {currentPiece.length}");
            currentPiece.length--;
            LogChecker.WriteLog($"after length: {currentPiece.length}");

            return false;
        }


    }

    public bool DeleteChar()
    {
        ref Piece nextPiece = ref pieceList.GetAllocateFirstReference();

        if(nextPiece.length == 1)
        {
            //pieceが消える
            LogChecker.WriteLog($"pre line: {lineData.GetControlReference()}");
            lineData.GetControlReference()--;
            LogChecker.WriteLog($"after line: {lineData.GetControlReference()}");

            pieceList.RemoveAllocateFirst();

            return true;

        }
        else
        {
            nextPiece.start++;
            nextPiece.length--;

            return false;
        }


    }

    public void BackIndention()
    {
        int beforeControl = lineData.GetControl();
        lineData.RemoveLast();

        ref int afterControl = ref lineData.GetControlReference();
        afterControl--;
        afterControl += beforeControl;


        pieceList.RemoveLast();


    }

    public void DeleteIndention()
    {
        int nextLine = lineData.GetAllocateFirst();
        lineData.RemoveAllocateFirst();

        LogChecker.WriteLog($"next: {nextLine}");

        ref int controlLine = ref lineData.GetControlReference();
        LogChecker.WriteLog($"control_before: {controlLine}");

        controlLine--;
        controlLine += nextLine;
        LogChecker.WriteLog($"control_after: {controlLine}");


        pieceList.RemoveAllocateFirst();

    }








    //最初のPieceの位置とpieceの数から一行分のchar[]を一時的にTempHolderに書き込んでSpanで返す
    public Span<char> GetLineSpanFromPiece(int start, int length)
    {
        /*
        if ((uint)(start + length) > (uint)pieceList.Count || (uint)start >= (uint)pieceList.Count)
        {
            LogChecker.Clear();
            LogChecker.WriteLog("pieceIndexOver");
            return Span<char>.Empty;
        }
        */

        
        /*
        LogChecker.WriteLog("_pieceStart:"+start);
        LogChecker.WriteLog("_pieceCount:"+length);
        LogChecker.WriteLog("pieceMax:" + pieceList.Count);
        //return Span<char>.Empty;
        */

        if(length == 0)
        {
            LogChecker.WriteLog("lengthEmpty");
            return Span<char>.Empty;
        }




        tempCharHolder.Clear();


        //LogChecker.WriteLog("startIndention"+pieceList[start].indention);
        //最初のpieceのみの場合
        if (pieceList[start].indention)
        {
            LogChecker.WriteLog("indentionEmpty");
            return Span<char>.Empty;

        }



        var pieceSpan = pieceList.AsSliceSpan(start, length);

        foreach (var piece in pieceSpan)
        {
            LogChecker.WriteLog("GetLineSpanFromPiece Piece: start " + piece.start + " length: " + piece.length);
            LogChecker.WriteLog("indention" + piece.indention);
            //addDataは書き込まれている部分は不変なのでlock不要
            Span<char> contentPiece;
            if (piece.edit)
            {
                contentPiece = addData.AsSliceSpan(piece.start, piece.length);
            }
            else
            {

                contentPiece = mmf.GetCharSpan().Slice(piece.start, piece.length);

            }
            tempCharHolder.AddRangeSpan(contentPiece);

        }

        /*
        //最後のpieceがindention出ないのなら
        var lastPiece = pieceList[start + length];
        if (!lastPiece.indention)
        {
            if (lastPiece.edit)
            {
                var contentPiece = addData.AsSliceSpan(lastPiece.start, lastPiece.length);
                tempCharHolder.AddRangeSpan(contentPiece);
            }
            else
            {
                var contentPiece = instance.GetCharSpan().Slice(lastPiece.start, lastPiece.length);
                tempCharHolder.AddRangeSpan(contentPiece);
            }
        }
        */

        //LogChecker.WriteLog("GetLineSpanFromPiece TempCharHolder: " + tempCharHolder.AsUsedSpan().ToString());

        return tempCharHolder.AsUsedSpan();

    }


    public Span<char> GetCharSpan(Piece piece)
    {
        if (piece.indention)
        {
            //出力の設定に応じて改行のコードを返す。
            return Global_IndentionData.IndentionSpan;
        }



        if (piece.edit)
        {
            //addData
            return addData.AsSliceSpan(piece.start, piece.length);
        }
        else
        {
            //fileData
            //////////////////////////////
            ///
            //　test
            return mmf.GetCharSpan().Slice(piece.start, piece.length);
        }
    }

    //disposing => Disposeがfinalizerから呼ばれている(false)かどうかの判定。


    public void SetSlice(bool slice) => this.slice = slice;

}
