using System;
using System.Collections.Generic;
using System.Text;

namespace writting_app.MyPieceTable;

public partial class TempAllocateList<T>
    where T : struct
{
    public int Count => _size + TempCount;

    public int mainCount => _size;
    public int MainLastIndex => _size - 1;

    public int TempCount => _tempSize - _tempStart;

    public T this[int index]
    {
        get
        {
            // Following trick can reduce the range check by one
            if ((uint)index >= (uint)Count)
            {
                //ThrowHelper.ThrowArgumentOutOfRange_IndexMustBeLessException();
                LogChecker.WriteLog("outOfIndex: " + index + "Count" + Count);
                return _items[0];
            }
            if (!_allocating)
            {
                return _items[index];
            }
            else
            {
                if (index < _size)
                {
                    return _items[index];
                }
                else
                {
                    return _tempAllocate[index - _size + _tempStart];
                }
            }
        }

        set
        {
            if ((uint)index >= (uint)_size)
            {
                /*
                LogChecker.WriteLog("__indexOut, index" + index + ",_Count" + Count);
                return;
                */

                /*
                if (_allocating)
                {

                    index -= _size;
                    if((uint)index >= _tempSize)
                    {
                        ThrowHelper.ThrowArgumentOutOfRange_IndexMustBeLessException();

                    }
                    else
                    {
                        _tempAllocate[index] = value;
                    }
                }
                else
                {
                    ThrowHelper.ThrowArgumentOutOfRange_IndexMustBeLessException();

                }
                */
                ThrowHelper.ThrowArgumentOutOfRange_IndexMustBeLessException();


            }
            //LogChecker.WriteLog($"_tempSet");
            _items[index] = value;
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

    public T GetControl()
    {

        return _items[MainLastIndex];
    }


    public ref T GetReference(int index)
    {

        // Following trick can reduce the range check by one
        if ((uint)index >= (uint)Count)
        {

            //allocate含む範囲外

            //ThrowHelper.ThrowArgumentOutOfRange_IndexMustBeLessException();
            LogChecker.WriteLog("outOfIndex: " + index + "Count" + Count);
            return ref _items[0];
        }
        if (!_allocating)
        {
            //allocate中でない
            return ref _items[index];
        }
        else
        {
            if (index < _size)
            {
                return ref _items[index];
            }
            else
            {
                return ref _tempAllocate[index - _size + _tempStart];
            }
        }
    }

    public ref T GetControlReference()
    {

        return ref _items[MainLastIndex];
    }

    public T GetAllocateFirst()
    {
        if(!_allocating)
            ThrowHelper.ThrowArgumentNotAllocating();


        return _tempAllocate[_tempStart];
    }

    public ref T GetAllocateFirstReference()
    {
        if(!_allocating)
            ThrowHelper.ThrowArgumentNotAllocating();


        return ref _tempAllocate[_tempStart];
    }

}
