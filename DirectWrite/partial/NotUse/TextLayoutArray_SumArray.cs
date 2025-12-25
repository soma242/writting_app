using System;
using System.Collections.Generic;
using System.Text;

namespace writting_app.DirectWrite;

public partial class TextLayoutArray
{
    /*
    //累積和
    //同じindexの要素までの高さの合計
    //ほしいデータはその要素が始まる位置。
    //　=>　indexが0　の場合はfloatの0f。
    public float[] cumulativeSumArray;

    
    public float GetCumulativeSumAt(int index)
    {
        return cumulativeSumArray[index];
    }

    private void BuildCumulative()
    {
        var span = AsUsedSpan();
        if(span.Length == 0)
        {
            return;
        }

        int i = realStart;
        float value = 0f;
        foreach (var item in span)
        {
            cumulativeSumArray[i] = value;
            value += item.GetHeight();
            i++;
        }
    }

    // indexの位置のTextLayoutの高さが変動した場合に呼び出される
    // index位置の論理左上位置は変化しないので、それ以降

    //Rebuildが行われるタイミングは基本的に
    private void RebuildCumulative(int index)
    {
        LogChecker.WriteLog("RebuildCumulative");

        // realLastとindex+1が等しい場合(以下)で通る => indexの後ろに有効な要素がある
        int temp = index + 2;
        if(temp > realLast)
        {
            return;
        }

        //indexの一つ後ろの要素から、
        var span = new Span<WrapperTextLayout>(_array, index+1, realLast - index);

        float value = cumulativeSumArray[index];
        int i = index +1;
        foreach (var item in span)
        {
            value += item.GetHeight();
            cumulativeSumArray[i] = value;
            i++;
        }

    }

    private void InitializeCumulativeSumArray(int capacity)
    {
        cumulativeSumArray = new float[capacity];
    }

    private bool CheckFloatChange(float a, float b)
    {
        //TextLayoutの生成失敗などでNaNになることがあるらしい
        if (!float.IsFinite(a) || !float.IsFinite(b))
            return true; 
        return MathF.Abs(a - b) > 0.1f;
    }
    */
}