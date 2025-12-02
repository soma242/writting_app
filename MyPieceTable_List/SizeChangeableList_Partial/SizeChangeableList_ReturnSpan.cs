using System;
using System.Collections.Generic;
using System.Text;

namespace writting_app.MyPieceTable;

public partial class SizeChangeableList<T>
    where T : struct
{
    public Span<T> MustLockAsSpan()
    {
        return new Span<T>(_items);
    }

    public Span<T> MustLockAsSliceSpanFromLast(int length)
    {
        return new Span<T>(_items).Slice(Count + 1, length);
    }

    public Span<T> MustLockAsSliceSpan(int start, int length)
    {
        return new Span<T>(_items).Slice(start, length);
    }
    public Span<T> AsSpan()
    {
        return new Span<T>(_items);
    }

    public Span<T> AsUsedSpan()
    {
        return new Span<T>(_items, 0, Count);
    }

    //長さで切り出し
    public Span<T> AsSliceSpanFromLast(int length)
    {
        return new Span<T>(_items).Slice(Count + 1, length);
    }
    public Span<T> AsSliceSpanFromFirst(int length)
    {
        return new Span<T>(_items).Slice(0, length);
    }

    public Span<T> AsSliceSpan(int start, int length)
    {
        return new Span<T>(_items).Slice(start, length);
    }
}