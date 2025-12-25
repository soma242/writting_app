using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;


namespace writting_app.MyPieceTable;


//piece(とlistData)のものなので範囲外のspanを要求されたなら、範囲内に補正

public partial class TempAllocateList<T>
    where T : struct
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal Span<T> TempAllocateSpan(int start, int length)
    {
        //tempAllocateから指定した範囲を受け取る。基本的にstartは_tempStart
        return new Span<T>(_tempAllocate, start, length);
    }

    //linkPos => Count(最大index+1なのでそのままでいい)
    //要求範囲が接続点を跨いでいるかどうか
    internal bool LinkContains(int start, int length)
    {
        return (uint)(Count - start) < (uint)length;
    }

    //_tempAllcateから切り取ったspanを_itemsにコピーして、一つのspanとして返すための準備をする。
    //Countなどには触っていない
    internal void CopyTempToMain(Span<T> content)
    {
        int length = content.Length;
        if (length > 0)
        {
            //もしも(配列サイズ-現在の要素数を引いたものよりlengthがおおきければ)配列の拡大を行う
            if ((uint)(_items.Length - _size) < (uint)length)
            {
                //オーバーフローチェック。オーバーフローしていたら例外が発生する
                CopyTempToMainWithResize(length);
            }
        }
        var target = new Span<T>(_items, Count, length);
        content.CopyTo(target);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void CopyTempToMainWithResize(int length)
    {
        Grow(checked(_size + length));
    }

    private Span<T> SlicceSpanWithAllocating(int spanStart, int length)
    {
        //spanStart => 呼び出しもとで要求されたSpanの開始位置。
        if (LinkContains(spanStart, length))
        {
            //spanの長さから、元データのspanStartから最後の要素までの距離を引いたもの
            int spanLength = length - (Count - spanStart);
            var content = TempAllocateSpan(_tempStart, spanLength);
            CopyTempToMain(content);

            //最後に元配列から切り取って返す
            return AsSliceSpan(spanStart, length);
        }
        else if (spanStart < Count)
        {
            return AsSliceSpan(spanStart, length);
        }
        else
        {
            //tempから切り取って返す
            return TempAllocateSpan(spanStart - Count, length);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> MustLockAsSpan()
    {
        if (!_allocating)
        {
            return new Span<T>(_items, 0, Count);
        }
        else
        {
            //全体のspan化なので境界が含まれているかは判定しなくてよい

            //NonInlining
            var content = TempAllocateSpan(_tempStart, _tempSize);
            CopyTempToMain(content);
            return new Span<T>(_items, 0, Count + content.Length);
           
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> MustLockAsSliceSpanFromLast(int length)
    {
        //範囲追加のためのspanなので、allocatingは関係ない

        //配列の残り要素数の確認
        if ((uint)(_items.Length - _size) < (uint)length)
        {
            Grow(_size + length);
        }
        return new Span<T>(_items, Count, length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> MustLockAsSliceSpan(int start, int length)
    {
        //0以前の開始位置は受け入れない
        int realStart = Math.Max(start, 0);

        //開始位置から最後までの距離より大きくは返さない
        if (!_allocating)
            return new Span<T>(_items, realStart, Math.Min(length, Count - realStart));
        else
        {
            return SlicceSpanWithAllocating(realStart, Math.Min(length, Count+TempCount - realStart));
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> AsSpan()
    {
        if (!_allocating)
        {
            return new Span<T>(_items, 0, Count);
        }
        else
        {
            //全体のspan化なので境界が含まれているかは判定しなくてよい

            //NonInlining
            var content = TempAllocateSpan(_tempStart, _tempSize);
            CopyTempToMain(content);
            return new Span<T>(_items, 0, Count + content.Length);

        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> AsUsedSpan()
    {
        if (!_allocating)
        {
            return new Span<T>(_items, 0, Count);
        }
        else
        {
            return SlicceSpanWithAllocating(0, Count+TempCount);
        }
    }


    //長さで切り出し
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> AsSliceSpanFromLast(int length)
    {

        //配列の残り要素数の確認
        if ((uint)(_items.Length - _size) < (uint)length)
        {
            Grow(_size + length);
        }

        //Count => 最後のインデックス+1
        return new Span<T>(_items, Count, length);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> AsSliceSpanFromFirst(int length)
    {
        if (!_allocating)
        {
            return new Span<T>(_items, 0, length);
        }
        else
        {
            //NonInlining
            return SlicceSpanWithAllocating(0, length);

        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> AsSliceSpan(int start, int length)
    {
        if (!_allocating)
            return new Span<T>(_items, start, length);
        else
        {
            return SlicceSpanWithAllocating(start, length);
        }
    }
}