using System;
using System.Collections.Generic;
using System.Text;

namespace writting_app.MyPieceTable;

public partial class TempAllocateList<T>
    where T : struct
{
    public int Count => _size;
    public int TempCount => _tempSize;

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
                        Array.Copy(_items, newItems, _size);
                    }
                    _items = newItems;
                }
                //Capacityを0以下に変更しようとしたとき
                /*
                else
                {
                    _items = s_emptyArray;
                }
                */
            }
        }
    }
}
