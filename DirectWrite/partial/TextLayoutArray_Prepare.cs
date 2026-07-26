using System;
using System.Collections.Generic;
using System.Text;

namespace writting_app.DirectWrite;

public partial class TextLayoutArray
{

    //layoutArray内部の後ろ側が新しい範囲と被っている。
    public void OverlapAfter(LayoutRange overlap, int newLast)
    {

        //必要の無い前側をDispose

        int disposeLength = (realLast + 1) - overlap.length;

       // LogChecker.Clear();
        LogChecker.WriteLog($"after, __realLast:{realLast}, disposeLength: {disposeLength}, overlapLength: {overlap.length}");

        var disposeSpan = AsUsedSpan().Slice(0, disposeLength);

        foreach(var item in disposeSpan)
        {
            item.Dispose();
        }

        Array.Copy(_array, overlap.start, _array, 0, overlap.length);

        realLast = newLast;

    }

    //layoutArray内部の前側が新しい範囲と被っている。
    //lengthは重複部分の長さ
    public void OverlapPre(int length, int newLast)
    {
        //必要のない後ろ側をDispose

        int disposeLength = (realLast + 1) - length;

        int disposeStart = realLast - disposeLength + 1;

        //LogChecker.Clear();
        LogChecker.WriteLog($"pre, __realLast:{realLast}, disposeLength: {disposeLength}, disposeStart: {disposeStart}, overlapLength: {length}");

        var disposeSpan = AsUsedSpan().Slice(disposeStart, disposeLength);

        foreach (var item in disposeSpan)
        {
            item.Dispose();
        }

        realLast = newLast;
        int moveStart = realLast - length + 1;

        Array.Copy(_array, 0, _array, moveStart, length);


    }

    public void NothingOverlap(int newLast)
    {
        var disposeSpan = AsUsedSpan();
        foreach (var item in disposeSpan)
        {
            item.Dispose();
        }

        realLast = newLast;
    }
}
