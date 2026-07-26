using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using Vortice.Direct2D1.Effects;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace writting_app.MyPieceTable;

public partial class TempAllocateList<T>
    where T : struct
{

    //新規に割り当てを行う場合
    internal void Allocate_WithSpan(Span<T> span)
    {
        int length = span.Length;
        _tempStart = 0;

        //サイズが足りていることは前提(ArrayPoolで確保してから)で呼び出される
        /*
        if((uint)length > _tempAllocate.Length)
        {
            //tempAllocateのサイズが足りないなら拡大を行う。

            //Debug.Assert(_items.Length < capacity);

            int newCapacity = _tempAllocate.Length == 0 ? DefaultCapacity : 2 * _tempAllocate.Length;

            // Allow the list to grow to maximum possible capacity (~2G elements) before encountering overflow.
            // Note that this check works even when _items.Length overflowed thanks to the (uint) cast
            if ((uint)newCapacity > Array.MaxLength) newCapacity = Array.MaxLength;

            // If the computed capacity is still less than specified, set to the original argument.
            // Capacities exceeding Array.MaxLength will be surfaced as OutOfMemoryException by Array.Resize.
            if (newCapacity < length) newCapacity = length;

            Capacity = newCapacity;

            T[] newItems = new T[Capacity];

            _tempAllocate = newItems;
        }
        */

        if (length > 0)
        {
            //サイズが足りていることは前提(ArrayPoolで確保してから)で呼び出される


            var target = new Span<T>(_tempAllocate);
            //AggressiveInlining, Memmove
            span.CopyTo(target);
            //新規割り当てなので以前の数値は無視して今のを入れてしまえばいい
            _tempSize = length;

        }
    }

    internal void Allocate_WithSpan(int count, Span<T> content)
    {
        int length = content.Length + count;
        _tempStart = 0;

        if (length > 0)
        {
            //サイズが足りていることは前提(ArrayPoolで確保してから)で呼び出される


            var target = new Span<T>(_tempAllocate, count, content.Length);
            //AggressiveInlining, Memmove
            content.CopyTo(target);
            //新規割り当てなので以前の数値は無視して今のを入れてしまえばいい
            _tempSize = length;

        }
    }


}
