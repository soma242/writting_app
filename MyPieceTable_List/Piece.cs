
using System;
using System.Collections.Generic;
using System.IO.Pipelines;
using System.Text;

namespace writting_app.MyPieceTable;


//アライメント(丸め)込みで12byte
public struct Piece
{
    //char[]から参照する部分のindexとそこからの長さ
    //spanに切り取って扱う
    public int start;
    public int length;

    //追加と元のchar　どっちを参照するか
    public bool edit;

    //改行が含まれているか。　含まれている場合は必ず最後
    //  indentionがtrueの場合は内部データなし。改行情報だけを持ったPieceとする。
    public bool indention;

    //Pieceの作成時なので、indentionはfalse
    //改行はKeyDownから別のコンストラクタかpieceに追加の場合は直接操作


    public Piece(int start, int length)
    {
        this.start = start;
        this.length = length;
        edit = true;
        this.indention = false;

    }

    public Piece(Piece piece, int size)
    {
        this.start = piece.start;
        this.length = piece.length + size;
        edit = true;
        this.indention = false;
    }


    public Piece(int start, int length, bool edit)
    {
        this.start = start;
        this.length = length;
        this.edit = edit;
        this.indention = false;
    }

    public Piece(bool indention)
    {
        this.start = 0;
        this.length = 0;
        this.edit = true;
        this.indention = indention;
    }



    public Piece SumLength(int expandSize)
    {
        this.length += expandSize;
        return this;
    }
    public Piece SubtractionLength(int shrinkSize)
    {
        this.length -= shrinkSize;
        return this;
    }
    
    public Piece Subtraction()
    {
        this.length --;
        return this;
    }

    public bool CheckEmpty()
    {
        return !indention && length == 0;
    }

}

//アライメント(丸め)込みで12byte
/*
public struct LineData
{
    // よく考えたらこれindexのキャッシュになっている。操作する場所はあらかじめ手に入って頻繁に変わるわけじゃないんだから変更が入ったタイミングで
    // foreach計算してキャッシュすればいい。
    //public int startPiece;


    //その行に含まれる最初のピースからの個数(折り返しはカウントしない)
    public int pieceCount;


    //前の行から折り返ししている場合、この行はstartPieceの何番目から開始するのか


    //折り返しの状態

    //test
    //行内の文字数
    //public int count;

    //新規作成
    public LineData(int pieceCount)
    {
        this.pieceCount = pieceCount;
    }





}
*/


//select中 => clickかKey移動。pieceのデータが変動することはない
/*
public struct SelectingPoint 
{
    //どの行か
    public int lineIndex;
    //その行の何文字目か
    public int charIndex;

    public SelectingPoint(int lineIndex, int charIndex)
    {
        this.lineIndex = lineIndex;
        this.charIndex = charIndex;
    }
}
*/