using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;

namespace writting_app.MyPieceTable;

public partial class SizeChangeableList<T>
    where T : struct
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> MustLockAsSpan()
    {
        return new Span<T>(_items);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> MustLockAsSliceSpanFromLast(int length)
    {
        return new Span<T>(_items, Count, length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> MustLockAsSliceSpan(int start, int length)
    {
        return new Span<T>(_items, start, length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> AsSpan()
    {
        return new Span<T>(_items);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> AsUsedSpan()
    {
        return new Span<T>(_items, 0, Count);
    }


    //長さで切り出し
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> AsSliceSpanFromLast(int length)
    {
        return new Span<T>(_items, Count, length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> AsSliceSpanFromFirst(int length)
    {
        return new Span<T>(_items, 0, length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> AsSliceSpan(int start, int length)
    {
        return new Span<T>(_items, start, length);
    }
}