
using System;
using System.Collections.Generic;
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

}

//アライメント(丸め)込みで12byte
public struct LineData
{
    // よく考えたらこれindexのキャッシュになっている。操作する場所はあらかじめ手に入って頻繁に変わるわけじゃないんだから変更が入ったタイミングで
    // foreach計算してキャッシュすればいい。
    //public int startPiece;


    //その行に含まれる最初のピースからの個数(折り返しはカウントしない)
    public int pieceCount;


    //前の行から折り返ししている場合、この行はstartPieceの何番目から開始するのか
    public int foreStart;


    //折り返しの状態
    public LineFlap flap;

    //test
    //行内の文字数
    //public int count;

    //新規作成
    public LineData(int pieceCount, int foreStart, LineFlap flap)
    {
        this.pieceCount = pieceCount;
        this.foreStart = foreStart;
        this.flap = flap;
    }

    //flap関連だけ変更したい
    public LineData(LineData line, int foreStart, LineFlap flap) 
    {
        this.pieceCount = line.pieceCount;
        this.foreStart = foreStart;
        this.flap = flap;
    }

    /*
    public LineData(LineData line, int pieceCount, LineFlap flap)
    {

    }
    */



    //


    ////　ラインの形成
    //fore
    // => startPieceからPieceCount個のPieccをPieceTableからSpanで切り取る。foreachで各pieceの

}

public enum LineFlap 
{
    notFlap = 0,
    foreFlap = 1,
    afterFlap = 2,
    bothFlap = 3,
    nonePiece = 4
}
