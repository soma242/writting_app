using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using Vortice.Direct2D1.Effects;
using Vortice.DirectWrite;
using writting_app.CustomUI;

using writting_app.MyPieceTable;


namespace writting_app.DirectWrite;

//重複実行を避けるためDisposeは新しい要素をセットする際、全体のDisposeを行う際に行うように徹底。
// => 新しい要素がセットされていないのにDisposeが行われてはならないため。

public partial class TextLayoutArray
{
    //実配列とその使用中サイズ
    public WrapperTextLayout[]? _array;
    public int _size;

    //何度も生成されるTextLayoutは共有して使いまわす。
    public char[] sharedCharArray;
    public IDWriteTextLayout blankLayout;

    //上側が
    private int realStart;
    private bool realStartUsing;

    // (realLast+1) - realStartで使用されているLengthを算出する。
    //realLastはindexで上書きするため
    private int realLast;


    //private int realSize = 0;

    public object gate = new object();

    private ScreenSetting screenSetting;

    /// <summary>
    /// 基準位置
    /// </summary>
    // 基準となるTextLayoutの上端位置と下端位置
    //　画面に移る一番上の要素なので画面上端と比較する
    //（TextLayout内での位置）

    public float standard_upper;
    public float standard_lower;

    //基準の行番号(listData内のindex)
    public int standard_index;


    //固定値。値は適当に決めたので問題あったら変える
    private const float MaxHeight = 2048f;

    private const int DefaultCapacity = 64;

    //上下につけるマージンTextLayoutの数
    private const int margineCapacity = 1;

    private const float virtualHeight = 10f;

    //private const int buildMargineLine = 3;

    public TextLayoutArray(int capacity, ScreenSetting screenSetting)
    {
        _array = new WrapperTextLayout[capacity];
        this.screenSetting = screenSetting;

        //test
        //realStart = 0;
        //InitializeCumulativeSumArray(capacity);

        sharedCharArray = new char[1];
        sharedCharArray[0] = ' ';
        InitializeBlankLayout();
    }

    public void ArraySizeChange(int screenHeight)
    {
        int height = screenSetting.fontHeight;

        int count = screenHeight / height;


        Resize(count);

    }

    private void InitializeBlankLayout()
    {
        var span = new Span<char>(sharedCharArray,0,1);
        blankLayout = GlobalDirectWriteFactory.dwFactory_AllowSpan.CreateTextLayout(
            span,
            screenSetting.format,
            10f,
            MaxHeight);
    }

    public void Dispose()
    {
        var span = new Span<WrapperTextLayout>(_array);
        foreach(var item in span)
        {
            item.Dispose();
        }
    }

    






    public void SetMaxWidth(int width)
    {
        float widthF = (float)width;

        var span = new Span<WrapperTextLayout>(_array, 0, _size);
        foreach (var wrapper in span)
        {
            wrapper.SetMaxWidth(widthF);
        }
    }


    





    internal void Resize(int size)
    {
        int arraySize = size + margineCapacity * 2;
        if(arraySize > _array.Length)
        {
            Grow(arraySize);
        }

        _size = arraySize;

    }

    internal void Grow(int capacity)
    {
        //Debug.Assert(_items.Length < capacity);

        int newCapacity = _array.Length == 0 ? DefaultCapacity : 2 * _array.Length;

        // Allow the list to grow to maximum possible capacity (~2G elements) before encountering overflow.
        // Note that this check works even when _items.Length overflowed thanks to the (uint) cast
        if ((uint)newCapacity > Array.MaxLength) newCapacity = Array.MaxLength;

        // If the computed capacity is still less than specified, set to the original argument.
        // Capacities exceeding Array.MaxLength will be surfaced as OutOfMemoryException by Array.Resize.
        if (newCapacity < capacity) newCapacity = capacity;

        Capacity = newCapacity;
    }

    public int Capacity
    {
        get => _array.Length;
        set
        {
            if (value < _size)
            {
                return;
            }

            if (value != _array.Length)
            {
                if (value > 0)
                {
                    WrapperTextLayout[] newItems = new WrapperTextLayout[value];
                    if (_size > 0)
                    {
                        Array.Copy(_array, newItems, _size);
                    }
                    _array = newItems;

                    /*
                    //累積和の配列も拡張
                    float[] newCumulativeSumArray = new float[value];
                    if (_size > 0)
                    {
                        Array.Copy(cumulativeSumArray, newCumulativeSumArray, _size);
                    }
                    cumulativeSumArray = newCumulativeSumArray;
                    //
                    */
                }

            }
        }
    }




}
