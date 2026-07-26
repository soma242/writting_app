using SharpGen.Runtime;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using Vortice.DirectWrite;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{
    public void MouseMoveSelect(Vector2 mousePos)
    {
        if (!rangeSelecting)
        {
            rangeSelecting = true;

            /*
            if (!selecting)
                charIndex = GetCharIndex_NotSelecting();
            */
            //クリックされてから操作が入らないはずなので常にselectingでありcharIndexが有効のはず
            selectRange.SetStartPoint(new SelectPoint(currentLine, charIndex));
        }


        var layoutSpan = layoutArray.AsUsedSpan();

        int count = 0;

        float layoutY = mousePos.Y - paintLayoutsOrigin;

        //foreachの中でsetし、boolで成功を判断するが、foreachを抜けてしまった場合の警告がでるので一旦defaultに
        HitTestMetrics hit = default;
        RawBool isTrailingHit = default;
        int length = 0;

        bool succes = false;

        //LayoutArrayのspanでforeach
        foreach (ref var item in layoutSpan)
        {
            //layout自体の高さを獲得
            //AsUsedで獲得したspanなので一番上から順に
            float temp = item.GetHeight();
            if (temp > layoutY)
            {
                mousePos.Y = layoutY;
                //現在の座標から上の行がlayout内部に存在するか、存在する場合の文字位置を獲得
                hit = item.layoutInstance.HitTestPoint(
                    mousePos,
                    out isTrailingHit,
                    out RawBool isInside
                );

                length = item.textLength;

                succes = true;

                break;
            }

            layoutY -= temp;
            count++;

        }
        if (succes)
        {

            charIndex = (int)hit.TextPosition;

            //mouse移動時の処理がこちらのほうが自然に感じたので
            //これをなくすと上から下に選択するときにrealLastの行の最後の文字が選択出来なくなる
            
            if (isTrailingHit)
                charIndex++;
            

            charIndex = Math.Min(length, charIndex);

            int newCurrent = layoutArray.GetUpperLineIndex() + count;

            //内部でcurrentLineを用いているので先に更新してしまうと不整合
            //firstPiece = GetFirstPiece(newCurrent);
            //currentLine = newCurrent;

            selectRange.SetEndPoint(new SelectPoint(newCurrent, charIndex));


            //LogChecker.WriteLog("_charIndex" + charIndex);
            //LogChecker.WriteLog("_currentLine" + currentLine);
            //LogChecker.WriteLog("_firstPiece" + firstPiece);


        }
        else
        {
            //一旦保留

            //textLayoutの最下行よりも下をクリックしている場合
            //  LayoutArrayのrealLastが働いている(下側の行が存在しない)
            //  or LayoutArrayが画面を埋めつくせていない(_sizeの設定不備)

            return;
        }


    }
}

public struct GapLine
{
    //preとafterに挟まれた最初の行と行数
    public int firstIndex;
    public int length;

    public GapLine(int firstIndex, int length)
    {
        this.firstIndex = firstIndex;
        this.length = length;
    }
}


public struct SelectPoint
{
    public SelectPoint(int lineIndex, int charPoint)
    {
        this.lineIndex = lineIndex;
        this.charPoint = charPoint;
    }

    //選択行のindex
    public int lineIndex;

    //行内での選択位置の左側にあるcharの数
    public int charPoint;
}

public class SelectPointHolder
{
    public SelectPoint selectStart;
    public SelectPoint selectEnd;



    //trueなら　start => end
    //falseなら　end => start
    private bool Order
    {
        get;
        set
        {
            //ここに触る時点で
            //　same = true　ではない
            same = false;

            //set
            field = value;
        }
    }

    public bool orderValue  => Order;

    //startとendが完全一致する => true
    public bool same;

    public SelectPoint PrePoint 
    { 
        get
        {
            if (Order)
            {
                return selectStart;
            }
            else
            {
                return selectEnd;
            }
        }
    }
    public SelectPoint AfterPoint
    {
        get
        {
            if (Order)
            {
                return selectEnd;
            }
            else
            {
                return selectStart;
            }
        }
    }


    public SelectPointHolder()
    {
        selectStart = new();
        selectEnd = new();
        same = false;
    }


    public void SetStartPoint(SelectPoint startPoint)
    {
        this.selectStart = startPoint;
        same = true;
    }

    public void SetEndPoint(SelectPoint endPoint)
    {
        this.selectEnd = endPoint;
        SetOrder();
    }

    public void SetOrder()
    {
        int lineGap = selectStart.lineIndex - selectEnd.lineIndex;
        //行の比較
        if (lineGap < 0)
        {
            //start < end
            Order = true;
        }
        else if (lineGap > 0)
        {
            //start > end
            Order = false;
        }
        else
        {
            //同じ行
            // => 文字数での比較を行う
            int charGap = selectStart.charPoint - selectEnd.charPoint;

            if (charGap < 0)
            {
                //start < end
                Order = true;
            }
            else if (charGap > 0)
            {
                //start > end
                Order = false;
            }else
            {
                same = true;
            }
        }
    }

    public bool TryGetGapLine(out GapLine gapLine)
    {
        gapLine = default;
        if (same)
        {
            return false;
            
        }

        //preとafterを除いた選択行の数
        int lineCount = (AfterPoint.lineIndex - PrePoint.lineIndex) - 1;

        if(lineCount <= 0)
        {
            return false;
        }
        else
        {
            gapLine = new GapLine(PrePoint.lineIndex+1, lineCount);
            return true;
        }
    }

}