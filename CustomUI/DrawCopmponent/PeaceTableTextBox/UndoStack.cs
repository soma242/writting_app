using System;
using System.Collections.Generic;
using System.Text;
using writting_app.MyPieceTable;

namespace writting_app;



//undoの命令を格納する要素
// FILOすればいいだけなので、collection[Count-1]でもいい

//UndoとRedoの要素の追加と提出を一括クラスで管理

//Undo要素
//  pieceの位置、複製、操作位置、変化のある範囲を保持
//　操作位置の決定によるpieceの分割も記録して、変更するべき

//pieceの分割は2箇所のpieceを削除して一つのpiecceに変更する
//  処理の内容としてはpieceの分割位置を選択位置としてset, controlとallocateFirstを削除して分割前のpieceをset



/////////// Undo実操作
///
//addChara
//  slice   新しいpieceを作成
//      pieceの削除、対応するlineDataを1減らす、当該行描画の再構築
//      !sliceと纏めて処理後のlengthで分岐でもいい
//  !slice  既存のpieceを延長
//      pieceのlengthをいじるだけでいい、当該行描画の再構築
//      操作位置、追加したchar文字数
//
//      一旦length比較で実装
//
//LinBreak
//  操作位置を設定(selecting, rangeSelectingをfalseにすることを忘れない)してからbackを実行で良いかも
//      実行後の操作位置
//
//     a
//
//paste, rangeRemoveのUndo
//  複数のpieceを操作することになる
//  
//  rangeRemove範囲削除
//      実行後の操作位置を設定、control及びallocateFirstのpieceが部分削除されているならもとに戻す、消えたpiceを追加してlineDataにも反映していくだけ
//      実行後の操作位置、削除の前後pieceを部分削除したか、削除した場合の長さ、消えたpieceの配列
//  paste
//      操作位置を確定、追加したpieceを消していく
//      実行後の操作位置、実行前のcontrol位置、lineData実行前のcontrol要素の値
//
//      q
//
//piece分割
//  操作位置の後ろのpiceを削除、操作位置のlengthを指定した値に変更、lineDataを1減らす、Undoをもう一度、描画再構築無し
//
//
//back, delete
//  backとdeleteで分けるべきか否か
//  分けることにする。最序盤に分岐すること、分岐が多くなりそうであること
//  back
//      対象のpieceをコピー、pieceの削除か否かを確認して、削除なら追加、そうでないなら置き換え
//  delete
//      対象のpieceをコピー、pieceの削除か否かを確認、削除ならtempAllocateを用いて追加、そうでないなら置き換え
//
//  a
//対象のpieceをコピー。pieceの削除か否か
//
//a
// 

////////////////Undo, Redoの実行位置について
//  既存操作などを使いやすいdrawerとしておく。スタック自体の管理は別クラスに任せてIGetUndoKindを受け取る形にするかも
//  その場合、スタックへのデータ挿入も一括にしたほうがいいかも
//
//
//a




//////////Undo保持要素

//undoの種類によって保持しているべきデータにブレがある
//  classの予定なのでinterface　enum{get;}で種類を確認してキャストする方式はありかも
//  1000回実行して4-500ns程度のロス。人操作によって実行されるため支配的になるのは実際の操作だろうこと、個別要素のデータを必要分のみに圧縮、複数の操作を持つ一つのUndoを纏められる。一旦これで進める



///////////////////UndoElement

public interface IGetUndoKind
{
    public UndoKind undoKind { get; }
}

public enum UndoKind 
{
    addChar,
    lineBreak,
    paste,
    rangeRemove,
    selectPoint,
    deleteChar,
    backChar,

}


public class AddCharUndo: IGetUndoKind
{
    public UndoKind undoKind { get; init; }

    public int line_control;
    public int piece_Control;

    public int removeLength;


    public AddCharUndo(int currentLine, int currentPiece, int length)
    {
        this.undoKind = UndoKind.addChar;

        line_control = currentLine;
        piece_Control = currentPiece;
        removeLength = length;
    }
}

public class BackCharUndo : IGetUndoKind 
{
    public UndoKind undoKind { get; init; }

    public int line_control;
    public int piece_Control;

    public bool delete;

    public Piece beforePiece;


    public BackCharUndo(int currentLine, int currentPiece, Piece targetPiece, bool pieceDelete)
    {
        undoKind = UndoKind.backChar;

        line_control = currentLine;
        piece_Control = currentPiece;
        beforePiece = targetPiece;

        delete = pieceDelete;
    }
}
public class DeleteCharUndo : IGetUndoKind 
{
    public UndoKind undoKind { get; init; }

    public int line_control;
    public int piece_Control;

    public bool delete;

    public Piece beforePiece;


    public DeleteCharUndo(int currentLine, int currentPiece, Piece targetPiece, bool pieceDelete)
    {
        undoKind = UndoKind.deleteChar;

        line_control = currentLine;
        piece_Control = currentPiece;
        beforePiece = targetPiece;

        delete = pieceDelete;
    }
}



public class LineBreakUndo: IGetUndoKind
{
    public UndoKind undoKind { get; init; }

    public int line_control;
    public int piece_Control;


    public LineBreakUndo(int currentLine, int currentPiece)
    {
        undoKind = UndoKind.lineBreak;

        line_control = currentLine;
        piece_Control = currentPiece;
    }
}

public class PasteUndo : IGetUndoKind 
{
    public UndoKind undoKind { get; init; }

    public int line_control;
    public int piece_Control;

    public int Before_line;
    public int Before_piece;

    public int Before_lineValue;

    public PasteUndo(int currentLine, int currentPiece, int before_line, int before_piece, int before_lineValue)
    {
        undoKind = UndoKind.paste;

        line_control = currentLine;
        piece_Control = currentPiece;

        Before_line = before_line;
        Before_piece = before_piece;
        Before_lineValue = before_lineValue;

    }


}

public class RangeRemoveUndo : IGetUndoKind 
{
    public UndoKind undoKind { get; init; }

    //      実行後の操作位置を設定、control及びallocateFirstのpieceが部分削除されているならもとに戻す、消えたpiceを追加してlineDataにも反映していくだけ
    //      実行後の操作位置、削除の前後pieceを部分削除したか、削除した場合の長さ、消えたpieceの配列

    //RemoveRangeの時に範囲を指定してコピーを取る

    public int line_control;
    public int piece_Control;

    public List<Piece> removedPieceList;

    //lengthに+
    public int prePieceRemoveLength;
    //startに-, lengthに+
    public int afterPieceRemoveLength;

    public RangeRemoveUndo(int currentLine, int currentPiece, int preRemoveLength, int afterRemoveLength, List<Piece> removedPiece)
    {
        undoKind = UndoKind.rangeRemove;

        this.line_control = currentLine;
        this.piece_Control = currentPiece;
        this.prePieceRemoveLength = preRemoveLength;
        this.afterPieceRemoveLength = afterRemoveLength;

        this.removedPieceList = removedPiece;
    }
}


//操作位置確定タイミングのpiece分割をundo
public class SelectPointUndo : IGetUndoKind
{
    public UndoKind undoKind { get; init; }

    public int line_control;
    public int piece_Control;


    public SelectPointUndo(int currentLine, int currentPiece)
    {
        undoKind = UndoKind.selectPoint;

        line_control = currentLine;
        piece_Control = currentPiece;
    }

}


////////////////////////////////////////////Redo

public enum RedoKind
{
    addChar,
    lineBreak,
    paste,
    rangeRemove,
    rangeRemove_pieceInner,
    selectPoint,
    delete,
    back,
}

public interface IGetRedoKind 
{
    public RedoKind valueRedo { get; init; }
    public IGetUndoKind pairUndo { get;  }

}


public class AddCharRedo: IGetRedoKind
{
    public RedoKind valueRedo { get; init; }

    public IGetUndoKind pairUndo { get; init; }

    public int line_control;
    public int piece_control;

    public bool delete;

    public Piece addPiece;

    public AddCharRedo(IGetUndoKind pair, int currentLine, int currentPiece, bool delete, Piece copy_targetPiece)
    {
        valueRedo = RedoKind.addChar;

        this.pairUndo = pair;

        this.line_control = currentLine;
        this.piece_control = currentPiece;
        this.delete = delete;
        this.addPiece = copy_targetPiece;
    }
}

public class BackCharRedo: IGetRedoKind
{
    public RedoKind valueRedo { get; init; }

    public IGetUndoKind pairUndo { get; init; }

    public int line_control;
    public int piece_control;

    public BackCharRedo(IGetUndoKind undoData, int currentLine, int currentPiece)
    {
        valueRedo = RedoKind.back;
        this.pairUndo = undoData;


        this.line_control = currentLine;
        this.piece_control = currentPiece;

    }
}

public class DeleteCharRedo: IGetRedoKind
{
    public RedoKind valueRedo { get; init; }

    public IGetUndoKind pairUndo
    {
        get { return undoInstance; }
    }

    public DeleteCharUndo undoInstance;

    //public int line_control;
    //public int piece_control;


    public DeleteCharRedo(DeleteCharUndo undoData)
    {
        valueRedo = RedoKind.delete;
        undoInstance = undoData;

        //this.line_control = currentLine;
        //this.piece_control = currentPiece;

    }
}

public class LineBreakRedo: IGetRedoKind
{
    public RedoKind valueRedo { get; init; }

    public IGetUndoKind pairUndo { get; init; }

    public int line_control;
    public int piece_control;

    public LineBreakRedo(IGetUndoKind undoData, int currentLine, int currentPiece)
    {
        valueRedo = RedoKind.lineBreak;

        this.pairUndo = undoData;

        this.line_control = currentLine;
        this.piece_control = currentPiece;
    }
}

public class PasteRedo : IGetRedoKind 
{
    public RedoKind valueRedo { get; init; }

    public IGetUndoKind pairUndo { get; init; }

    public Piece[] removePiece;

    public int line_control;
    public int piece_control;

    public PasteRedo(IGetUndoKind undoData, int currentLine, int currentPiece, Piece[] removePiece)
    {
        valueRedo = RedoKind.paste;

        pairUndo = undoData;

        line_control = currentLine;
        piece_control = currentPiece;

        this.removePiece = removePiece;
    }
}


public class RangeRemoveRedo: IGetRedoKind
{
    public RedoKind valueRedo { get; init; }

    public IGetUndoKind pairUndo
    {
        get
        {
            return undoData;
        }
    }

    public RangeRemoveUndo undoData;

    public int line_control;
    public int piece_control;

    public RangeRemoveRedo(RangeRemoveUndo undoData, int currentLine, int currentPiece)
    {
        valueRedo = RedoKind.rangeRemove;

        this.undoData = undoData;

        this.line_control = currentLine;
        this.piece_control = currentPiece;
    }
}

public class RangeRemove_PieceInner_Redo: IGetRedoKind
{
    public RedoKind valueRedo { get; init; }

    public IGetUndoKind pairUndo { get; init; }

    public int line_control;
    public int piece_control;

    public Piece prePiece;
    public Piece backPiece;

    public RangeRemove_PieceInner_Redo(IGetUndoKind undoData, int currentLine, int currentPiece, Piece prePiece, Piece backPiece)
    {
        valueRedo = RedoKind.rangeRemove_pieceInner;

        pairUndo = undoData;

        this.line_control = currentLine;
        this.piece_control = currentPiece;

        this.prePiece = prePiece;
        this.backPiece = backPiece;
    }


}

public class SelectPointRedo: IGetRedoKind
{
    public RedoKind valueRedo { get; init; }

    public IGetUndoKind pairUndo { get; init; }

    public int line_control;
    public int piece_control;

    public Piece backPiece;

    public SelectPointRedo(IGetUndoKind undoData, int currentLine, int currentPiece, Piece backPiece)
    {
        valueRedo = RedoKind.selectPoint;

        this.pairUndo = undoData;
        this.backPiece = backPiece;

        this.line_control = currentLine;
        this.piece_control = currentPiece;
    }
}


////////////////////////////////////////////Instance

public class UndoRedoStuck 
{
    private List<IGetUndoKind> undoStuck = new List<IGetUndoKind>(2048);

    private List<IGetRedoKind> redoStuck = new();

    //undoの貯蓄が0ではないときにtrue
    public bool dirty => undoStuck.Count != 0;


    private void PushUndo(IGetUndoKind undoInstance)
    {
        //LogChecker.Clear();
        LogChecker.WriteLog($"push undo kind: {undoInstance.undoKind}, count: {undoStuck.Count}");

        //Undoの登録
        undoStuck.Add(undoInstance);
    }

    public void PushUndoRequest(IGetUndoKind　undoInstance)
    {
        //外部からのundo処理
        redoStuck.Clear();
        PushUndo(undoInstance);
    }

    public IGetUndoKind PullUndo()
    {
        //Undoの取り出し
        int lastIndex = undoStuck.Count - 1;

        //中身がない場合はnullを返して is nullで処理
        if (lastIndex == -1)
            //ThrowHelper.ThrowArgumentOutOfRange_IndexMustBeLessException();
            return null;

        var value = undoStuck[lastIndex];
        undoStuck.RemoveAt(lastIndex);
        return value;

    }


    public void PushRedoRequest(IGetRedoKind redoInstance)
    {
        
        redoStuck.Add(redoInstance);
    }

    public IGetRedoKind PullRedo()
    {
        int lastIndex = redoStuck.Count - 1;

        if (lastIndex == -1)
            return null;

        var value = redoStuck[lastIndex];
        redoStuck.RemoveAt(lastIndex);

        PushUndo(value.pairUndo);
        return value;
    }



}







