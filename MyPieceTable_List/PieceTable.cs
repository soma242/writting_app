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
    public SizeChangeableList<Piece> pieceList;
    //ライン関係の計算量を軽減するためのキャッシュ
    public SizeChangeableList<LineData> lineData;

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



    private bool slice;

    //private Piece LengthEdit(Piece piece, int length) => new Piece(piece, length);


    //lineCountの変更が大きくなった(true)かどうか
    private bool expand;
    public int lineCount;



    private int screenIndex;

    //ファイルのセーブを行う段階でキャパシティをLogとして書き出すようにする。
    public PieceTable(int screenIndex)
    {




        slice = true;

        pieceList = new SizeChangeableList<Piece>(StaticVariables.pieceListCapacity);
        lineData = new SizeChangeableList<LineData>(StaticVariables.lineDataCapacity);

        addData = new SizeChangeableList<char>(StaticVariables.addDataCapacity);
        tempCharHolder = new SizeChangeableList<char>(StaticVariables.tempCharHolderCapacity);

        //test
        this.screenIndex = screenIndex;
    }






    public async Task ChangeLineCount(int lineCount, CancellationToken token)
    {
        if (lineCount == this.lineCount)
        {
            return;
        }
        else if (lineCount < this.lineCount)
        {
             expand = false;
        }
        else if (lineCount > this.lineCount)
        {
             expand = true;
        }



        //全てのpiceをforeachして、ラインの配列を生成する。

        lineData.Clear();
        var span = pieceList.AsSpan();

         this.lineCount = lineCount;

        int pieceIndex = 0;

        //前のピースが折り返しているならこの中身に入っている。
        Piece forePiece = new Piece();
        //前のピースの折り返した部分の文字数(残っている文字数)
        int foreFlap_remained = 0;
        //前の行は折り返したか
        bool flap = false;
        bool flapping = false;

        /*
        lock (lineGate)
        {
            //挿入処理など行うので一旦データを隔離する。
            LineData[] temp = ArrayPool<LineData>.Shared.Rent(lineData.Count);
            try
            {
                var span = new Span<LineData>(temp);
                lineData.Clear();
                //int lineIndex = 0;

                //この回のループで使用済みになったpieceの数。
                // pieceIndex + usedPieceで使用済みのpieceがわかり、pieceの場所もわかる。
                int usedPiece = 0;



            }
            finally
            {
                ArrayPool<LineData>.Shared.Return(temp);
            }

        }
        */
    }

    //折り返しているか(indenting)を返す
    private bool CheckNextPiece(ref int usePiece, int pieceIndex, ref int tempRemained, ref bool flapping, Piece forePiece)
    {
        usePiece++;
        //次のピースが無いのなら終わらせる
        if (pieceIndex + usePiece > pieceList.Count - 1)
            return false;
        var tempPiece = pieceList[pieceIndex + usePiece];
        //lineDataの生成は返した後に行う

        //次のpieceのサイズを足したときに行の文字数制限を超えるか
        int lineSize = tempPiece.length + tempRemained;
        if (lineSize >= lineCount)
        {
            //超えているなら
            flapping = true;
            forePiece = tempPiece;
            //foreFlapを変更しているのでcontinueしないようになったら一時的な変数を作って次の集会で反映
            tempRemained = lineSize - lineCount;
            //改行で終わっていない
            return false;
            //continue;
        }
        //ここに入る時点で、tempRemainedは変化していない
        else
        {
            //超えていないなら。
            //もし改行で終わっているなら
            if (tempPiece.indention)
            {
                flapping = false;
                tempRemained = 0;
                return true;
            }
            else
            {
                //もし改行で終わっていないなら
                //再帰的に渡して最終的に変更する値はtempRemainedであってほしいが、使用する値はlineSize(pieceのサイズを加算したもの)を渡したい
                tempRemained = lineSize;
                return CheckNextPiece(ref usePiece, pieceIndex, ref tempRemained, ref flapping, forePiece);
            }
        }

    }




    public Span<char> LineCharCreate(int line, int firstPiece)
    {

        //AddRangeSpanと競合している説
        //lock (holderGate) {
            //sizeを0に
            tempCharHolder.Clear();

            int count = 0;
            //折り返しをしているならその分を除いて返す
            bool after = false;

            LineData thisLine = lineData[line];

            switch (lineData[line].flap)
            {
                case LineFlap.notFlap:
                    break;
                case LineFlap.foreFlap:
                    //前の列からの折り返し分の受け入れ領域をspanに
                    count += MustLockCopyToTempHolder(pieceList[firstPiece - 1], thisLine.foreStart, count);

                    break;
                case LineFlap.bothFlap:
                    after = true;
                    //前の列からの折り返し分の受け入れ領域をspanに
                    count += MustLockCopyToTempHolder(pieceList[firstPiece - 1], thisLine.foreStart, count);

                    break;
                case LineFlap.afterFlap:
                    after = true;
                    break;
                default:
                    break;
            }
            //switch終わり
            if (after)
            {
                //LineFlapで下があることを確認している
                int afterStart = lineData[line + 1].foreStart;
                var span = pieceList.AsSliceSpan(firstPiece, thisLine.pieceCount - 1);

                foreach (var piece in span)
                {
                    count += MustLockCopyToTempHolder(piece);
                }
                count += MustLockCopyToTempHolder(pieceList[firstPiece + thisLine.pieceCount - 1], -1 * lineData[line + 1].foreStart, count);
            }
            else
            {
                //firstPieceから この行のpieceの数
                var span = pieceList.AsSliceSpan(firstPiece, thisLine.pieceCount);
                foreach (var piece in span)
                {
                    count += MustLockCopyToTempHolder(piece);
                }
            }

           // LogChecker.WriteLog("\n" + tempCharHolder.Count);

            return tempCharHolder.AsUsedSpan();


        //}
    }

    //LineCharCreateから呼ばれている
    //Lineを纏めて一つのchar配列(TempHolder)としてTextRendererに渡すために使っている。
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int  MustLockCopyToTempHolder(Piece piece, int fore, int count)
    {
        int value = piece.length - fore;
        var content = addData.AsSliceSpan(piece.start + fore, value);
        tempCharHolder.AddRangeSpan(content);
        return value;
    }

    //count => sliceの始まり
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int MustLockCopyToTempHolder(Piece piece)
    {
        var content = addData.AsSliceSpan(piece.start, piece.length);
        tempCharHolder.AddRangeSpan(content);

        LogChecker.WriteLog(" \n spanSize: " + content.Length);
        
        return piece.length;
    }
}
