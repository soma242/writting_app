using System;
using System.Collections.Generic;
using System.Text;
using writting_app.MyPieceTable;

namespace writting_app.CustomUI.PeaceTableTextBox;

public class PieceTableDrawer
{
    private PieceTable table;

    private ScreenSetting screenSetting;

    //現在のキャッシュ
    ////操作位置に関係する値
    private int currentLine;
    //現在の行内の最初のpiece
    private int firstPiece;

    private int currentPiece;
    //pieceがさしているcharの何番目か
    private int currentPiecePos;



    private CancellationTokenSource? currentCts;

    public void AddChar(Span<char> span) => table.AddChar(span, currentPiece, currentLine);


    public PieceTableDrawer(ScreenSetting screenSetting)
    {
        this.screenSetting = screenSetting;
        table = screenSetting.GetPieceTable();


        //引数いらない部分
        currentLine = 0;
        currentPiece = 0;

        //test
        //table.pieceList.Add(new Piece());
        table.lineData.Add(new LineData(0, 0, LineFlap.notFlap));
        
    }

    public void Dispose()
    {
        currentCts?.Dispose();
    }

    public void Paint(PaintEventArgs e) 
    {

        //起点となる行のpiece数を確認する。
        //引数は後で変える
        int pieceIndex = GetLineFirstPieceIndex(0);

        //読むだけかつ呼ばれるタイミングがわからないので一旦lockなし
        //test
        for (int i = 0; i < table.lineData.Count; i++)
        {
            Span<char> span = table.LineCharCreate(i, pieceIndex);
            //test
            /*
            var charsTest = "TestChar".ToCharArray();
            var test = new Span<char>(charsTest);
            */

            TextRenderer.DrawText(e.Graphics, span, GlobalFontSetting.testFont, new Point(0, 0), Color.Black);

            //LogChecker.WriteLog(span.ToString());
            LogChecker.WriteLog("ok");
            LogChecker.WriteLog(" \n" +span.Length);
            LogChecker.WriteLog("\n" +span.ToString());
        }
    }

    //Spanで渡しているので、invalidiateのサイズが呼び出しに必要な分だけ。基本はPaintで上書きされるので問題ないはず
    public void PaintConversion(PaintEventArgs e, Span<char> span)
    {
        TextRenderer.DrawText(e.Graphics, span, GlobalFontSetting.testFont, new Point(0, 0), Color.Black);

    }

    public int GetLineFirstPieceIndex(int line)
    {

        int count = currentLine - line;
        //操作箇所と近いほうが呼ばれやすいのでそっちで初期化
        int pieceIndex = firstPiece;
        //現在の選択行の行番号がcurrentLine(現在操作箇所に選択されている行)との距離より小さいならそっちで計算する。
        //ifの中では渡された行の最初のpieceを確認しているだけ
        if (count <= line)
        {
            pieceIndex = 0;
            var span = table.lineData.AsSliceSpanFromFirst(line);
            foreach (var item in span)
            {
                pieceIndex += item.pieceCount;
            }
        }
        else
        {
            if (count < 0)
            {
                //渡された行から現在選択している行まで
                var foreSpan = table.lineData.MustLockAsSliceSpan(line, count - 1);
                foreach (var item in foreSpan)
                {
                    pieceIndex -= item.pieceCount;
                }
            }
            else if (count > 0)
            {
                var afterSpan = table.lineData.MustLockAsSliceSpan(currentLine, count - 1);
                foreach (var item in afterSpan)
                {
                    pieceIndex += item.pieceCount;
                }
            }
        }


        return pieceIndex;
    }

}
