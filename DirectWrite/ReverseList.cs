using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using Vortice.Direct2D1.Effects;
using writting_app.MyPieceTable;

namespace writting_app.DirectWrite;

//後ろ側から順に追加していくためのリスト
internal class ReverseList<T>
    where T : struct
{

    //呼び出し側でちゃんと設定する
    private const int DefaultCapacity = 16;

    internal T[] _items;
    internal int _size = 0;

    //internal int _lastIndex => _items.Length;



    //恐らく内部versionとしてループの最中に変更が生じた場合にそこでしゅうりょうさせるための変数。lock(gate)で代用する。
    //internal int version;

    //人間操作を起点として重い操作は少ないはず(少なくするためのクラス)なのでスレッド競合もそう生じないはず
    //spanで渡すことが多いはずなので外側からgateをlockできるように公開
    public object gate { get; private set; }

    public ReverseList()
    {
        gate = new object();

        _items = new T[DefaultCapacity];
    }

    public ReverseList(int capacity)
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

    public Span<T> PopAll()
    {
        if (_size == 0)
            return Span<T>.Empty;

        int size = _size;
        Clear();

        return new Span<T>(_items, _items.Length - size, size);

    }




    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Push(T item)
    {
        lock (gate)
        {
            T[] array = _items;
            //int size = _size;
            // Following trick can reduce the range check by one
            //複数のチェックを纏めている
            //最適化の手法としてarrayに対する自動境界チェックが削除されるので高速化されるらしい
            if ((uint)_size < (uint)array.Length)
            {
                _size++;
                //上で増加しているのは
                array[_items.Length - _size] = item;
            }
            else
            {
                AddWithResize(item);
            }
        }

    }








    //受け取ったindex以降のデータを削除
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RemoveRange(int index)
    {
        lock (gate)
        {
            //struct限定のリストなので確認不要

            _size = index + 1;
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
        _items[_items.Length - size] = item;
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

    public int Count => _size;

    /*
    public T this[int index]
    {
        get
        {
            lock (gate)
            {
                // Following trick can reduce the range check by one
                if ((uint)index >= (uint)_size)
                {
                    ThrowHelper.ThrowArgumentOutOfRange_IndexMustBeLessException();
                }
                return _items[index];
            }
        }

        set
        {
            lock (gate)
            {
                if ((uint)index >= (uint)_size)
                {
                    ThrowHelper.ThrowArgumentOutOfRange_IndexMustBeLessException();
                }
                _items[index] = value;
            }
        }
    }
    */

    public int Capacity
    {
        get => _items.Length;
        set
        {
            if (value < _size)
            {
                return;
            }

            if (value != _items.Length)
            {
                if (value > 0)
                {
                    T[] newItems = new T[value];
                    if (_size > 0)
                    {
                        Array.Copy(_items, 0, newItems, newItems.Length - _size, _size);
                    }
                    _items = newItems;
                }
            }
        }
    }
}

