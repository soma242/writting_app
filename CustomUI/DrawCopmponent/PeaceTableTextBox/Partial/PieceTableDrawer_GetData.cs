using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{
    public bool CheckUpLayout()
    {
        return currentLine + 1 == standardIndex;
    }

    public bool CheckDownLayout()
    {
        return currentLine - 1 == layoutArray.RealLastLineIndex();
    }

    public bool CheckRangeSelecting()
    {
        if (rangeSelecting)
        {
            //範囲選択中
            if (!selectRange.same)
            {
                //選択範囲が存在しない、でない。
                return true;
            }
        }
        return false;
    }


    public int GetControlLineIndex()
    {
        return currentLine;
    }




    //選択している要素の位置
    public float GetCurrentLayoutOrigin()
    {
        if (!layoutArray.TryGetControlLayoutOrigin(layoutArray.ConvertIndex(currentLine), out float layoutOrigin))
        {
            //現在操作位置はlayout内部に存在しない。
            caretValid = false;
            return 0f;
        }
        caretValid = true;
        return layoutOrigin;
    }

    public Vector2 GetInnerPoint()
    {
        if (table.pieceList.Count == 0)
            return new Vector2(0f, 0f);

        //操作位置に対応するTextLayoutのindexを取得。
        //描画範囲までの要素数がわかっている。

        //これだと、操作位置の行が描画範囲外になったときにindex外に出てしまう

        if (selecting)
        {
            //操作位置移動中のInnerPoint
            int LayoutIndex = currentLine - layoutArray.GetUpperLineIndex();
            return layoutArray.GetRectPoint(LayoutIndex, (uint)charIndex);
        }

        int textLayoutIndex = currentLine - layoutArray.GetUpperLineIndex();


        //int pieceの数
        int count;
        if (firstPiece == currentPiece)
        {
            count = table.pieceList[firstPiece].length;
        }
        else
        {

            var pieces = table.pieceList.AsSliceSpan(firstPiece, currentPiece - firstPiece+1);
            count = 0;
            foreach (var piece in pieces)
            {
                count += piece.length;
            }
        }


        return layoutArray.GetRectPoint(textLayoutIndex, (uint)count);

    }

    public float GetCurrentLayoutHeight()
    {
        int textLayoutIndex = currentLine - layoutArray.GetUpperLineIndex();
        return layoutArray.GetLayoutHeight(textLayoutIndex);
    }

    public int GetStandardIndex()
    {
        return layoutArray.standard_index;
    }

    public float GetStandardLayoutHeightWithoutLast()
    {
        return layoutArray.GetLayoutHeightWithoutLast(0);
    }


    private int GetCharIndex_NotSelecting()
    {
        //LogChecker.Clear();
        //LogChecker.WriteLog($"firstPiece: {firstPiece}, currentPiece: {currentPiece}, currentLine: {currentLine}, firstPieceGet: {GetFirstPiece(currentLine)}");



        int i = 0;
        //firstPieceが0
        var pieceSpan = table.pieceList.AsSliceSpan(firstPiece, currentPiece - firstPiece + 1);

        //LogChecker.WriteLog($"fromArray_0: {table.pieceList[firstPiece].length}, fromSpan_0: {pieceSpan[0].length}");

        foreach (var piece in pieceSpan)
        {
            LogChecker.WriteLog($"i{piece.length}");
            i += piece.length;
        }
        return i;


    }

    //currentLineとの比較を用いるので、currentLineの変更後に使用しない
    public int GetFirstPiece(int lineIndex)
    {
        if (lineIndex == 0)
            return 0;
        else if (lineIndex == currentLine)
            return firstPiece;

        if (lineIndex <= Math.Abs(lineIndex - currentLine))
        {
            LogChecker.WriteLog("_fromFirst");
            var span = table.lineData.AsSliceSpanFromFirst(lineIndex);
            int pieceCount = 0;
            foreach (int i in span)
            {
                pieceCount += i;
            }
            return pieceCount;
        }
        else
        {
            LogChecker.WriteLog("_fromCurrent");

            //lineIndex(0からの距離)よりも(lineIndexからcurrentLineまでの距離)の方が小さい


            int temp = lineIndex - currentLine;
            if (temp > 0)
            {


                //currentLine < index
                var span = table.lineData.AsSliceSpan(currentLine, temp);

                int pieceIndex = firstPiece;
                foreach (int i in span)
                {
                    pieceIndex += i;
                }

                LogChecker.WriteLog("_pieceIndex" + pieceIndex);
                return pieceIndex;


            }
            else
            if (temp < 0)
            {
                var span = table.lineData.AsSliceSpan(lineIndex, Math.Abs(temp));
                //現在選択している行の最初のpiece
                int pieceIndex = firstPiece;
                foreach (int i in span)
                {
                    pieceIndex -= i;
                }
                LogChecker.WriteLog("_pieceIndex" + pieceIndex);

                return pieceIndex;

            }
            else
            {
                return firstPiece;
            }
        }
    }
}
