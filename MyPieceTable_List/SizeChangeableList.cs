using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;



namespace writting_app.MyPieceTable;

//Add, AddRange, RemoveAt, RemoveRange, Clear

public partial class SizeChangeableList<T>
    where T : struct
{
    //呼び出し側でちゃんと設定する
    private const int DefaultCapacity = 3000;

    internal T[] _items; 
    internal int _size;

    



    //恐らく内部versionとしてループの最中に変更が生じた場合にそこでしゅうりょうさせるための変数。lock(gate)で代用する。
    //internal int version;

    //人間操作を起点として重い操作は少ないはず(少なくするためのクラス)なのでスレッド競合もそう生じないはず
    //spanで渡すことが多いはずなので外側からgateをlockできるように公開
    public object gate { get; private set; }

    public SizeChangeableList()
    {
        gate = new object();

        _items = new T[DefaultCapacity];
    }

    public SizeChangeableList(int capacity)
    {
        gate = new object();
        if (capacity < 0)
            _items = new T[DefaultCapacity];

        if (capacity == 0)
            _items = new T[0];
        else
            _items = new T[capacity];
    }
    /*
    public int IndexOf(T item)
    => Array.IndexOf(_items, item, 0, _size);
    */

    




    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Add(T item)
    {
        lock (gate)
        {
            T[] array = _items;
            int size = _size;
            // Following trick can reduce the range check by one
            //複数のチェックを纏めている
            //最適化の手法としてarrayに対する自動境界チェックが削除されるので高速化されるらしい
            if ((uint)size < (uint)array.Length)
            {
                _size = size + 1;
                array[size] = item;
            }
            else
            {
                AddWithResize(item);
            }
        }

    }

    //Removeは基本しないしデッドロック対策も面倒なのでRemoveAtする

    public void RemoveAt(int index)
    {
        lock (gate)
        {
            if ((uint)index >= (uint)_size)
            {
                return;
                //ThrowHelper.ThrowArgumentOutOfRange_IndexMustBeLessException();
            }
            _size--;
            if (index < _size)
            {
                Array.Copy(_items, index + 1, _items, index, _size - index);
            }
            if (RuntimeHelpers.IsReferenceOrContainsReferences<T>())
            {
                _items[_size] = default!;
            }
        }
    }

    public void AddRangeSpan(Span<T> span)
    {
        lock (gate)
        {
            int length = span.Length;
            if (length > 0)
            {
                //もしも(配列サイズ-現在の要素数を引いたものよりlengthがおおきければ)配列の拡大を行う
                if (_items.Length - _size < length)
                {
                    //オーバーフローチェック。オーバーフローしていたら例外が発生する
                    Grow(checked(_size + length));
                }

                var slice = new Span<T>(_items, Count, length);
                //AggressiveInlining, Memmove
                span.CopyTo(slice);
                _size += length;

            }


        }
    }

    public void AddRangeReadOnlySpan(ReadOnlySpan<T> span)
    {
        lock (gate)
        {
            int length = span.Length;
            if (length > 0)
            {
                //もしも(配列サイズ-現在の要素数を引いたものよりlengthがおおきければ)配列の拡大を行う
                if (_items.Length - _size < length)
                {
                    //オーバーフローチェック。オーバーフローしていたら例外が発生する
                    Grow(checked(_size + length));
                }

                var slice = new Span<T>(_items, Count, length);
                //AggressiveInlining, Memmove
                span.CopyTo(slice);
                _size += length;

            }


        }
    }

    public void OverWriteWithSpan(Span<T> span)
    {
        int length = span.Length;
        if ((uint)length > (uint)_items.Length)
        {
            Grow(checked(_size + length));
        }

        var target = new Span<T>(_items);
        _size = length;
        span.CopyTo(target);
    }


    //受け取ったindex以降のデータを削除
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RemoveRange(int index)
    {
        lock (gate)
        {
            //struct限定のリストなので確認不要

            _size = index+1;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Clear()
    {
        lock (gate)
        {
            //struct限定のリストなので確認不要

            _size = 0;
        }
    }

    //内部でしか呼ばれないからlockの必要がない

    // Non-inline from List.Add to improve its code quality as uncommon path
    //遅くて頻度の低い処理なのでもしaddにインラインするとパフォーマンスが落ちるっぽい
    [MethodImpl(MethodImplOptions.NoInlining)]
    private void AddWithResize(T item)
    {
        //Debug.Assert(_size == _items.Length);
        int size = _size;
        Grow(size + 1);
        _size = size + 1;
        _items[size] = item;
    }

    internal void Grow(int capacity)
    {
        //Debug.Assert(_items.Length < capacity);

        int newCapacity = _items.Length == 0 ? DefaultCapacity : 2 * _items.Length;

        // Allow the list to grow to maximum possible capacity (~2G elements) before encountering overflow.
        // Note that this check works even when _items.Length overflowed thanks to the (uint) cast
        if ((uint)newCapacity > Array.MaxLength) newCapacity = Array.MaxLength;

        // If the computed capacity is still less than specified, set to the original argument.
        // Capacities exceeding Array.MaxLength will be surfaced as OutOfMemoryException by Array.Resize.
        if (newCapacity < capacity) newCapacity = capacity;

        Capacity = newCapacity;
    }
}
