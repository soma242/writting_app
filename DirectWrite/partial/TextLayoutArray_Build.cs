using System;
using System.Collections.Generic;
using System.Text;
using writting_app.MyPieceTable;

namespace writting_app.DirectWrite;

public partial class TextLayoutArray
{
    //配列自体の準備をしているが、実データは作成していない
    public int TextLayoutsBuild(PieceTable table, Size screenSize)
    {


        ArraySizeChange(screenSize.Height);
        float maxWidth = (float)screenSize.Width;

        // //最後のindex(からbuildMargineLine戻した行)
        //構築した文章の最後の行のindex
        int lastLineIndex = screenSetting.lineCount - 1;

        //TextLayoutに対応するLineの最初のindex
        int startIndex;

        //test

        //pieceTableを形成してから呼び出される。1ということは一行しか存在しない。
        if (screenSetting.lineCount == 1)
        {

            realStart = margineCapacity;
            realStartUsing = true;
            standard_index = 0;

            startIndex = 0;
            realLast = realStart;
            //_array[0] = new WrapperTextLayout(screenSetting.format, new SizeF(maxWidth, MaxHeight));
            return standard_index;
        }





        //lastLineIndexを基準において問題ない
        if (lastLineIndex - margineCapacity >= 0)
        {
            realStart = 0;
            realStartUsing = false;
            standard_index = lastLineIndex;
            startIndex = standard_index - margineCapacity;
        }
        //Lineが足りていない。 => 基準に置いた場合、上側のマージン要素を埋められない。
        else
        {
            //基準要素を最初の行にセットする
            realStart = margineCapacity;
            realStartUsing = true;
            standard_index = 0;

            startIndex = 0;
        }

        // _size-realStart =>　要求されるlineの数。
        // 実際に存在する行数と要求される行数の小さい方が構築される行の数。
        int temp = Math.Min(screenSetting.lineCount - 1, (_size - 1) - realStart);

        //realLastが(_size-1)より小さい場合は増加を行う
        //最後のindexなので
        realLast = realStart + temp;

        int pieceIndex = 0;

        if (startIndex != 0)
        {
            var countSpan = table.lineData.AsSliceSpan(0, startIndex);
            foreach (int count in countSpan)
            {
                pieceIndex += count;
            }
        }

        //LogChecker.WriteLog("__length:"+ temp);
        //LogChecker.WriteLog("maxWidth:" + (screenSetting.format is null));

        var span = table.lineData.AsSliceSpan(startIndex, realLast - realStart + 1);

        int i = realStart;
        //Span<char> content;
        foreach (int pieceCount in span)
        {
            //var content = table.GetLineSpanFromPiece(pieceIndex, pieceCount);
            //LogChecker.WriteLog(content.Length);
            //_array[i] = new WrapperTextLayout(content, screenSetting.format, new SizeF(maxWidth, MaxHeight));
            i++;
        }
        return standard_index;
    }

    //内部要素のないTextLayout
    public void RebuildTextLayout(int index, float WidthF)
    {
        //LogChecker.WriteLog("RebuildTextLayout index:" + index);

        if ((uint)index >= (uint)_size)
        {
            return;
        }




        if (index > realLast)
            realLast = index;



        _array[index].Dispose();
        _array[index] = new WrapperTextLayout(blankLayout);
        //new WrapperTextLayout(screenSetting.format, new SizeF(WidthF, MaxHeight));


    }

    //currentLine - 上端indexからindexを算出しているので、_arrayの内側にあるかは未確定
    public void RebuildTextLayout(int index, Span<char> content, float WidthF)
    {
        //LogChecker.WriteLog("RebuildTextLayout index:" + index);

        if ((uint)index >= (uint)_size)
        {
            return;
        }




        if (index > realLast)
            realLast = index;
        else if(index < realStart)
            realStart = index;
        else
            _array[index].Dispose();

        float past = _array[index].GetHeight();

        if (content.Length == 0)
        {
            _array[index] = new WrapperTextLayout(blankLayout);
        }
        else
        {
            //LogChecker.WriteLog("realLast:" + realLast + "index:" + index + "realStart:" + realStart);


            _array[index] = new WrapperTextLayout(content, screenSetting.format, new SizeF(WidthF, MaxHeight));
        }

        float current = _array[index].GetHeight();

        /*
        if (CheckFloatChange(past, current))
        {
            RebuildCumulative(index);
        }
        */

    }

    public void ChangeFontRebuild(float widthF)
    {
        blankLayout.Dispose();
        var blankSpan = new Span<char>(sharedCharArray, 0, 1);
        blankLayout = blankLayout = GlobalDirectWriteFactory.dwFactory_AllowSpan.CreateTextLayout(
            blankSpan,
            screenSetting.format,
            widthF,
            MaxHeight
        );

        var span = AsUsedSpan();
        char[] tempArray = null;
        int tempLength = 0;
        foreach (ref var item in span)
        {
            if (item.sharing)
            {
                item = new WrapperTextLayout(blankLayout);
                continue;
            }
            tempArray = item.textInstance;
            tempLength = item.textLength;
            item.Dispose();
            item = new WrapperTextLayout(tempArray, tempLength, screenSetting.format, new SizeF(widthF, MaxHeight));
        }
    }
}
