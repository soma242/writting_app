using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;

namespace writting_app.DirectWrite;

public partial class TextLayoutArray 
{
    //描写するTextLayoutの位置を獲得するため(仮想化した行の数を獲得するために使う)に使う。
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetVirtualCount()
    {
        //realStartUsingの場合は、切り取るspanがrealStartから開始する => realStartの位置の要素は最初の行となるので、仮想化分の行は計算しなくてよい      
        if (realStartUsing)
            return 0;


        //基準indexからmargineCapacity分引いたものが実際の上端index(行)になる
        // => 0から上端indexの一つ上の要素までの個数と等しいはず
        return standard_index - margineCapacity;
    }


    //上端index(行)の獲得
    //currentIndexに補正を入れて_array内でのindexに変換するために使う。
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetUpperLineIndex()
    {

        //基準indexからmargineCapacity分引いたものが実際の上端index(行)になる
        // => 0から上端indexの一つ上の要素までの個数と等しいはず
        return standard_index - margineCapacity;
    }



    public void GetLineIndex(float yPos)
    {
        //realStartを使っている場合 => virtualPartはマイナス。
        // スクロールはマイナス領域を描写させないように設計。
        //realStartの位置からspanを生成するので、序盤が見れなくなる。
        float virtualPart = GetVirtualCount() * virtualHeight;
        float y = virtualPart;

        var span = AsUsedSpan();

        int index = realStart;

        foreach (var textLayout in span)
        {
            yPos -= textLayout.GetHeight();

        }
    }


    //caret位置を
    public Vector2 GetRectPoint(int index, uint count)
    {
        //LogChecker.WriteLog("count" + count);
        Vector2 point;
        _array[index].layoutInstance.HitTestTextPosition(
            textPosition: count,
            isTrailingHit: false,   // ← 前側
            out point);
        //LogChecker.WriteLog("___x:" + point.X+ " y:"+ point.Y);

        return point;
    }

    public float GetVirtualHeight()
    {
        int upperIndex = GetUpperLineIndex();
        if (upperIndex < 0)
        {
            return 0f;
        }

        float value = upperIndex * virtualHeight;
        return value;
    }
    public float GetLayoutOrigin(int index)
    {
        if ((uint)index < (uint)realLast + 1)
        {
            //index+1-1
            var span = new Span<WrapperTextLayout>(_array, realStart, index - realStart);
            float value = 0;
            foreach (var item in span)
            {
                value += item.GetHeight();
            }
            return value;

        }
        else
        {
            return 0f;
        }
    }

    public Span<WrapperTextLayout> AsUsedSpan()
    {
        //行数がarrayの_sizeよりも小さい間は行数分だけ読み取る。
        //LogChecker.WriteLog("length: " + (realLast - realStart+1));
        return new Span<WrapperTextLayout>(_array, realStart, (realLast + 1) - realStart);

    }
}
