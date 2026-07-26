using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using Vortice.Direct2D1.Effects;
using Vortice.DirectWrite;
using writting_app.CustomUI;
using writting_app.CustomUI.PeaceTableTextBox;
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
        /*
    {
        get
        {
            return _realLast;
        }

        set
        {
            if(value >= _size)
            {
                _realLast = _size - 1;
            }
            else
            {
                _realLast = value;
            }
            
        } 
    }
        */


    //private int realSize = 0;

    public object gate = new object();

    private ScreenSetting screenSetting;
    private DrawerSetting drawerSetting;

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
    private float maxWidthF => screenSetting.screenData.widthF;

    private const int DefaultCapacity = 64;

    //上下につけるマージンTextLayoutの数
    //private const int margineCapacity = 1;

    private const float virtualHeight = 10f;

    //private const int buildMargineLine = 3;

    public TextLayoutArray(int capacity, ScreenSetting screenSetting, DrawerSetting drawerSetting)
    {
        _array = new WrapperTextLayout[capacity];
        this.screenSetting = screenSetting;
        this.drawerSetting = drawerSetting;

        tempStack = new ReverseList<WrapperTextLayout>(8);

        //test
        //realStart = 0;
        //InitializeCumulativeSumArray(capacity);

        //sharedCharArray = new char[1];
        //sharedCharArray[0] = ' ';
        InitializeBlankLayout();
    }

    //配列の_sizeを初期化する。
    public void ArraySizeInitialize(int screenHeight)
    {
        int height = screenSetting.halfFontHeight;

        int count = screenHeight / height;

        Resize(count);
    }

    //配列の_sizeに触る。
    //最初の一回を除く場合に扱う。
    //下に追加する。
    public int ArraySizeChange(int screenHeight)
    {
        int pastSize = _size;

        int height = screenSetting.halfFontHeight;

        int count = screenHeight / height;

        Resize(count);

        //縮小の場合は-
        int sizeGap = _size - pastSize;

        if (sizeGap > 0)
        {
            //拡張

            if (realLast + 1 == pastSize)
            {
                // (realLast+1)が以前の_sizeと同一( = 拡張前の配列において_sizeまで使用されていた。)ならば、拡張した分のTextLayoutを生成することになる。
                // (拡張するタイミングでrealLastは拡大されるのでここで触らない。)
                // 拡張するサイズは存在する行の最大値確認



                //データのある最後の行か、TextLayoutに入れられる配列の最後の行までの行の小さいほうまでデータを構築する。
                // lineCount - (standardIndex + realLast)
                //lastLineからの距離

                //realLastの一つ後ろのindexを含む個数。

                int lastLine = drawerSetting.lineCount　- (standard_index + realLast + 1);
                //LogChecker.Clear();
                LogChecker.WriteLog("lastLine" + lastLine);
                LogChecker.WriteLog("expandValue" + (_size - (realLast + 1)));

                int expand = Math.Min(sizeGap, lastLine);

                LogChecker.WriteLog("_sizeGap" + sizeGap);
                LogChecker.WriteLog("expand_expand" + expand);
                //expand = 0;
                //for文の開始位置に使用するためまだ待つ。rebuildした際にどうせ拡張される。
                //realLast += expand;

                return expand;
            }
            else
            {
                //LogChecker.Clear();
                LogChecker.WriteLog("_expand and notRebuild");
                LogChecker.WriteLog("_realLast:" + realLast + "_pastSize" + pastSize);

                //fontSizeに応じて配列の拡張
                // realLastが効いているので、layoutを追加で生成する必要はない。
                //要素の拡張は必要ない。

                //
                return 0;
            }
        }
        else if(sizeGap < 0)
        {
            //縮小
            //残った部分の取り扱いは呼び出しもとで行うのではみ出した分だけDispose

            if(GetMaxSize() - 1 < realLast)
            {
                //realLastが縮小後の最後のindexより大きい場合、realLastを調整する。

                LogChecker.WriteLog("__size:" + _size +"__reaLast:" + realLast + "__realLast - _size:" + (realLast - _size));

                //現在の配列の最後のindexの次から
                var disposeSpan = new Span<WrapperTextLayout>(_array, _size, realLast-(_size-1));
                foreach (var item in disposeSpan)
                {
                    item.Dispose();
                }
                realLast = GetMaxSize() - 1;
            }
            //else
            //{
                //realLastが縮小後の最後のindexより小さい(または同一)場合、realLastから_sizeまでの要素は中身がないので処理は必要ない。
            //}
            return 0;

        }
        else
        {
            //sizeに変化なし
            return 0;
        }



    }

    private void InitializeBlankLayout()
    {
        var span = GlobalDirectWriteFactory.blankSpan();
        blankLayout = GlobalDirectWriteFactory.dwFactory_AllowSpan.CreateTextLayout(
            span,
            screenSetting.format,
            10f,
            MaxHeight);


        blankLayout.HitTestTextPosition(
textPosition: 0,
isTrailingHit: false,   // ← 前側
out _);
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

    public void SetMaxWidth()
    {
        


        blankLayout.MaxWidth = maxWidthF;

        var span = AsUsedSpan();
        foreach (ref var wrapper in span)
        {
            if(!wrapper.sharing)
                wrapper.SetMaxWidth(maxWidthF);
        }
        
    }

    
    public int SetHeight(int height)
    {
        int expand = ArraySizeChange(height);
        LogChecker.WriteLog("__expand:" + expand);

        return expand;
    }
    

    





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
