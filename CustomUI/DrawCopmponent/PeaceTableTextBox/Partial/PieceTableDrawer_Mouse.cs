using SharpGen.Runtime;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;
using System.Text;
using Vortice.DirectWrite;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{
    
    //click位置から操作位置を獲得して反映
    public void ClickSelectPoint(Vector2 mousePoint)
    {
        if (!selecting)
        {
            GetCurrentSelectingPoint();

        }

        LogChecker.WriteLog("mouseY" + mousePoint.Y);
        //Yは一番上が0で下に行くほど大きくなる
        //LayoutのhitTestも同じだったはず
        //return;

        //currentLine, charIndex, firstPieceの更新


        var span = layoutArray.AsUsedSpan();

        int count = 0;

        float layoutY = mousePoint.Y- paintLayoutsOrigin;
        
        //foreachの中でsetし、boolで成功を判断するが、foreachを抜けてしまった場合の警告がでるので一旦defaultに
        HitTestMetrics hit = default;
        RawBool isTrailingHit = default;
        int length = 0;

        bool succes = false;

        foreach (ref var item in span)
        {
            float temp = item.GetHeight();
            if (temp > layoutY)
            {
                mousePoint.Y = layoutY;
                //現在の座標から上の行がlayout内部に存在するか、存在する場合の文字位置を獲得
                hit = item.layoutInstance.HitTestPoint(
                    mousePoint,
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
            if (isTrailingHit)
                charIndex++;

            charIndex = Math.Min(length, charIndex);

            int newCurrent = layoutArray.GetUpperLineIndex() + count;

            //内部でcurrentLineを用いているので先に更新してしまうと不整合
            firstPiece = GetFirstPiece(newCurrent);
            currentLine = newCurrent;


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


    public void MouseUp()
    {
        //操作位置の確定
        var afterPoint = selectRange.selectEnd;
        int newCurrent = afterPoint.lineIndex;
        firstPiece = GetFirstPiece(newCurrent);
        currentLine = newCurrent;
        charIndex = afterPoint.charPoint;

        //SetSelectPoint();

        //LogChecker.WriteLog("_currentPiece"+currentPiece);
    }
}
