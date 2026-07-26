using System;
using System.Collections.Generic;
using System.Text;
using writting_app.MessageInstance;
using writting_app.MyPieceTable;

namespace writting_app.DirectWrite;

public partial class TextLayoutArray
{
    //配列自体の準備をしているが、実データは作成していない
    //returnしたintの位置から、realLastまで外からTextLayoutの構築を行う。
    public int TextLayoutsBuild(PieceTable table, Size screenSize)
    {

        //置き換え。
        //ArraySizeChange();

        //fontのサイズと画面の高さから最大のtextLayout数を算出して配列のサイズを決定
        ArraySizeInitialize(screenSize.Height);

        //画面自体の幅のキャストを繰り返さないために保存。
        //maxWidthF = (float)screenSize.Width;

        // //最後のindex(からbuildMargineLine戻した行)
        //構築した文章の最後の行のindex
        //int lastLineIndex = drawerSetting.lineCount - 1;

        //TextLayoutに対応するLineの最初のindex
        int startIndex;


        //最後の行から少し戻した行と0の大きいほう
        //lineData(配列)のindexなので-は受け入れない
        //standard_index = Math.Max(0, lastLineIndex - ((_size - 1) / 2));
        //index
        //realLast = lastLineIndex - standard_index;
        //var span = AsUsedSpan();

        standard_index = 0;

        realLast = GetMaxSize()-1;


        return standard_index;






    }

    //Disposeなどを既に済ませてある場合に使用
    public void BuildTextLayout(int index)
    {
        if ((uint)index >= (uint)GetMaxSize())
        {
            return;
        }




        if (index > realLast)
            realLast = index;


        LogChecker.WriteLog("realLast:" + realLast);


        _array[index] = new WrapperTextLayout(blankLayout);
    }
    public void BuildTextLayout(int index, Span<char> content)
    {
        //LogChecker.WriteLog("RebuildTextLayout index:" + index);

        if ((uint)index >= (uint)GetMaxSize())
        {
            LogChecker.WriteLog("_IndexOutOfLange");

            return;
        }

        LogChecker.WriteLog("__contentLength:" + content.Length);


        if (index > realLast)
            //拡張。Disposeは行わない。
            realLast = index;



        if (content.Length == 0)
        {
            _array[index] = new WrapperTextLayout(blankLayout);
        }
        else
        {
            //LogChecker.WriteLog("realLast:" + realLast + "index:" + index + "realStart:" + realStart);


            _array[index] = new WrapperTextLayout(content, screenSetting.format, new SizeF(maxWidthF, MaxHeight));
        }

        //float current = _array[index].GetHeight();

        /*
        if (CheckFloatChange(past, current))
        {
            RebuildCumulative(index);
        }
        */



    }


    //内部要素のないTextLayout
    public void RebuildTextLayout(LayoutArrayIndex layoutIndex)
    {
        int index = layoutIndex.index;
        LogChecker.WriteLog("RebuildTextLayout index:" + index + "blank_");

        if ((uint)index >= (uint)GetMaxSize())
        {
            return;
        }




        if (index > realLast)
            realLast = index;
        else
            _array[index].Dispose();

        LogChecker.WriteLog("realLast:" + realLast);


        _array[index] = new WrapperTextLayout(blankLayout);
        //new WrapperTextLayout(screenSetting.format, new SizeF(WidthF, MaxHeight));


    }

    //currentLine - 上端indexからindexを算出しているので、_arrayの内側にあるかは未確定
    //上書きで使用する。要素をずらしたりする場合には使えない
    public void RebuildTextLayout(LayoutArrayIndex layoutIndex, Span<char> content)
    {
        int index = layoutIndex.index;


        //LogChecker.WriteLog("RebuildTextLayout index:" + index);

        if ((uint)index >= (uint)GetMaxSize())
        {
            LogChecker.WriteLog("_IndexOutOfLange");

            return;
        }

        LogChecker.WriteLog("__contentLength:"+content.Length);


        if (index > realLast)
            //拡張。Disposeは行わない。
            realLast = index;
        else
            _array[index].Dispose();


        if (content.Length == 0)
        {
            _array[index] = new WrapperTextLayout(blankLayout);
        }
        else
        {
            //LogChecker.WriteLog("realLast:" + realLast + "index:" + index + "realStart:" + realStart);


            _array[index] = new WrapperTextLayout(content, screenSetting.format, new SizeF(maxWidthF, MaxHeight));
        }

        //float current = _array[index].GetHeight();

        /*
        if (CheckFloatChange(past, current))
        {
            RebuildCumulative(index);
        }
        */



    }


    //要素のずらしなどを行うときに重複Disposeしないように使う
    public void RebuildTextLayoutWithoutDispose(LayoutArrayIndex layoutIndex, Span<char> content)
    {

        int index = layoutIndex.index;

        if ((uint)index >= (uint)GetMaxSize())
        {
            LogChecker.WriteLog("_IndexOutOfLange");

            return;
        }

        LogChecker.WriteLog("__contentLength:" + content.Length);


        if (index > realLast)
            realLast = index;


        if (content.Length == 0)
        {
            _array[index] = new WrapperTextLayout(blankLayout);
        }
        else
        {

            _array[index] = new WrapperTextLayout(content, screenSetting.format, new SizeF(maxWidthF, MaxHeight));
        }



    }

    public void RebuildTextLayoutWithoutDispose(int index)
    {

        if ((uint)index >= (uint)GetMaxSize())
        {
            LogChecker.WriteLog("_IndexOutOfLange");


            return;
        }



        if (index > realLast)
            realLast = index;



        _array[index] = new WrapperTextLayout(blankLayout);



    }

    public int ChangeFontRebuild(float widthF, int Height)
    {

        //maxWidthF = widthF;

        blankLayout?.Dispose();
        var blankSpan = GlobalDirectWriteFactory.blankSpan();
        blankLayout = GlobalDirectWriteFactory.dwFactory_AllowSpan.CreateTextLayout(
            blankSpan,
            screenSetting.format,
            10f,
            MaxHeight
        );






        int expand = ArraySizeChange(Height);
        LogChecker.WriteLog("__expand:" + expand);

        var span = AsUsedSpan();
        int tempLength = 0;
        foreach (ref var item in span)
        {
            if (item.sharing)
            {
                item = new WrapperTextLayout(blankLayout);
                continue;
            }
            var content = item.GetSpan();

            //新しいインスタンスを生成するまでSpanの元であるtextInstanceがなくなられると困る。
            WrapperTextLayout temp = item;
            item = new WrapperTextLayout(content, screenSetting.format, new SizeF(widthF, MaxHeight));
            temp.Dispose();
        }

        return expand;
    }


    //新しいstandardIndexに合わせてlayoutArrayを再構築する。
    public void RebuildArrayStandardChanging()
    {
        //新しいstandardIndexを受け取る
        //
    }


    public float WrapperPushStack(Span<char> content)
    {
        var item = new WrapperTextLayout(content, screenSetting.format, new SizeF(maxWidthF, MaxHeight));
        //後ろ側から順に追加
        tempStack.Push(item);
        return item.GetHeight();
    }

    public void WrapperPushStack()
    {
        var item = new WrapperTextLayout(blankLayout);
        tempStack.Push(item);
    }

    public void InstanceSpan(Span<WrapperTextLayout> content, int index)
    {
        var target = new Span<WrapperTextLayout>(_array, index, content.Length);

    }


}
