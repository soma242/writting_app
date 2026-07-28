using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using Vortice.Direct2D1.Effects;
using Vortice.DirectWrite;
using writting_app.CustomUI;
using writting_app.CustomUI.PeaceTableTextBox;
using writting_app.MessageInstance;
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
    //public char[] sharedCharArray;
    public IDWriteTextLayout blankLayout;


    /// <summary>
    /// 
    /// </summary>
    internal ReverseList<WrapperTextLayout> tempStack;

    //private int _realLast;


    //実際に使用されている最後のindex。realLast+1が使用されている要素数。
    public int realLast;


    //private int realSize = 0;

    public object gate = new object();

    private ScreenSetting screenSetting;

    private FontSetting fontSetting;

    private IGetLineCount ILineCount;
    private int LineCount => ILineCount.lineCount;

    /// <summary>
    /// 基準位置
    /// </summary>
    // 基準となるTextLayoutの下端位置
    //　画面に移る一番上の要素なので画面上端と比較する
    //（TextLayout内での位置）

    //public float standard_upper;
    public float standard_lower
    {
        get
        {
            //基準要素の高さを返す。
            if(GetMaxSize() == 0)
            {
                return 0f;
            }
            return _array[0].GetHeight();
        }
    }

    //基準の行番号(listData内のindex)
    public int standard_index { get; private set; }


    //固定値。値は適当に決めたので問題あったら変える
    //textLayoutの最大高さ
    private const float MaxHeight = 2048f;

    //textBoxの幅
    //都度intから変換するのは無駄なのでキャッシュする
    private float maxWidthF;

    private const int DefaultCapacity = 64;

    //上下につけるマージンTextLayoutの数
    //private const int margineCapacity = 1;

    private const float virtualHeight = 10f;

    private const float epsilon = 0.01f;

    //private const int buildMargineLine = 3;

    public TextLayoutArray(int capacity, IGetLineCount ILineCount)
    {
        _array = new WrapperTextLayout[capacity];

        this.ILineCount = ILineCount;

        tempStack = new ReverseList<WrapperTextLayout>(8);

        realLast = -1;
        _size = 0;

        standard_index = 0;

        //test
        //realStart = 0;
        //InitializeCumulativeSumArray(capacity);

        //sharedCharArray = new char[1];
        //sharedCharArray[0] = ' ';
    }

    // PTTBにセットされた
    public void Initialize(FontSetting fontSetting, float widthF)
    {


        //fontの設定
        SetFontSetting(fontSetting);

        //画面横幅の設定
        SetMaxWidth(widthF);

        //画面高さの設定は外で行う
        //画面高さとfontのサイズをもとに_sizeを設定、GetMaxSizeでrealLastの設定、縮小の場合は必要ない部分のDispose、拡大の場合は生成が必要になる範囲を返す



    }

    //fontの変更
    public void SetFontSetting(FontSetting newFontSetting)
    {
        // fontSettingの参照に変更があった場合のみ変更
        if (fontSetting is not null && fontSetting == newFontSetting)
            return;

        //fontの設定
        fontSetting = newFontSetting;

        //使いまわす空白layoutの生成
        InitializeBlankLayout();

    }

    public void SetMaxWidth(float widthF)
    {
        if (Math.Abs(widthF - maxWidthF) < epsilon)
            return;
        else if (realLast == -1)
            return;

        maxWidthF = widthF;


        blankLayout.MaxWidth = maxWidthF;

        var span = AsUsedSpan();
        foreach (ref var wrapper in span)
        {
            if (!wrapper.sharing)
            {
                wrapper.SetMaxWidth(maxWidthF);

            }
        }

    }

    public bool SetScreenHeight(int screenHeight, out RebuildRange expandRange)
    {
        expandRange = default;

        int height = fontSetting.fontSize * 3 / 2;

        //新しい_size
        int count = (screenHeight / height) + 2;

        //LogChecker.WriteLog($"layoutArrayCount: {count}");

        int gap = _size - count;

        if(gap == 0)
        {
            //変更なし
            return false;

        }else if(gap > 0)
        {
            //元のサイズの方が大きい
            //縮小

            //新しいrealLast
            int shrinkLast = Math.Min(realLast, GetMaxSize());

            int disposeLength = realLast - shrinkLast;

            //不要範囲のDispose
            if(disposeLength > 0)
            {
                int disposeStart = shrinkLast + 1;
                var disposeSpan = AsUsedSpan().Slice(disposeStart, disposeLength);

                foreach(var item in disposeSpan)
                {
                    item.Dispose();
                }

                realLast = shrinkLast;

            }

            Resize(count);

            return false;

        }
        else
        {
            //元のサイズのほうが小さい
            //拡大

            //新しいrealLastを決定

            Resize(count);


            int expandLast = Math.Max(realLast, (GetMaxSize() - 1));

            int expandLength = expandLast - realLast;


            if (expandLength <= 0)
            {
                return false;
            }


            expandRange = new RebuildRange((realLast + 1) + standard_index, expandLength);
            realLast = expandLast;

            LogChecker.Clear();
            LogChecker.WriteLog($"_size: {_size}, realLast: {realLast}, expandStart:{expandRange.start}, expandLength: {expandRange.length}");

            return true;
        }

    }




    private void InitializeBlankLayout()
    {
        var span = GlobalDirectWriteFactory.blankSpan();
        blankLayout = GlobalDirectWriteFactory.dwFactory_AllowSpan.CreateTextLayout(
            span,
            fontSetting.textFormat,
            10f,
            MaxHeight
        );


        /*
        blankLayout.HitTestTextPosition(
            textPosition: 0,
            isTrailingHit: false,   // ← 前側
            out _
        );
        */
    }

    public void Dispose()
    {
        var span = AsUsedSpan();
        foreach(var item in span)
        {
            item.Dispose();
        }
    }

    




    public void SetStandardIndex(int newStandard)
    {
        standard_index = newStandard;
    }


    /*
    public int SetHeight(int height)
    {
        int expand = ArraySizeChange(height);
        LogChecker.WriteLog("__expand:" + expand);

        return expand;
    }
    */
    

    





    internal void Resize(int size)
    {
        int arraySize = Math.Max(size, 3);// + margineCapacity * 2;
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

    public int stackSize => tempStack._size;


}
