using System;
using System.Collections.Generic;
using System.Text;
using writting_app.MessageInstance;
using writting_app.MyPieceTable;

namespace writting_app.DirectWrite;

public partial class TextLayoutArray
{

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


            _array[index] = new WrapperTextLayout(content, fontSetting.textFormat, new SizeF(maxWidthF, MaxHeight));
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


            _array[index] = new WrapperTextLayout(content, fontSetting.textFormat, new SizeF(maxWidthF, MaxHeight));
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

            _array[index] = new WrapperTextLayout(content, fontSetting.textFormat, new SizeF(maxWidthF, MaxHeight));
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



    //新しいstandardIndexに合わせてlayoutArrayを再構築する。
    public void RebuildArrayStandardChanging()
    {
        //新しいstandardIndexを受け取る
        //
    }


    public float WrapperPushStack(Span<char> content)
    {
        var item = new WrapperTextLayout(content, fontSetting.textFormat, new SizeF(maxWidthF, MaxHeight));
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
