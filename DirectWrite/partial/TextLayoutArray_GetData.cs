using PublishStructure;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using Vortice.DirectWrite;
using writting_app.CustomUI;
using writting_app.CustomUI.PeaceTableTextBox;
using writting_app.MessageInstance;

namespace writting_app.DirectWrite;

public partial class TextLayoutArray 
{


    //上端index(行)の獲得
    //currentIndexに補正を入れて_array内でのindexに変換するために使う。
    
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetUpperLineIndex()
    {

        //基準indexからmargineCapacity分引いたものが実際の上端index(行)になる
        // => 0から上端indexの一つ上の要素までの個数と等しいはず
        return standard_index;
    }
    


    /*
    public void GetLineIndex(float yPos)
    {
        //realStartを使っている場合 => virtualPartはマイナス。
        // スクロールはマイナス領域を描写させないように設計。
        //realStartの位置からspanを生成するので、序盤が見れなくなる。
        float virtualPart = GetVirtualCount() * virtualHeight;
        float y = virtualPart;

        var span = AsUsedSpan();

        int index = 0;

        foreach (var textLayout in span)
        {
            yPos -= textLayout.GetHeight();
            if(yPos < 0f)
            {

            }
            index++;

        }
    }
    */





    //Layout内部におけるcaret位置
    public Vector2 GetRectPoint(int index, uint count)
    {
        //indexが無効なら
        if((uint)index > (uint)(realLast))
        {
            return Vector2.Zero;
        }

        //LogChecker.WriteLog("count" + count);
        Vector2 point;
        _array[index].layoutInstance.HitTestTextPosition(
            textPosition: count,
            isTrailingHit: false,   // ← 前側
            out point);
        //LogChecker.WriteLog("___x:" + point.X+ " y:"+ point.Y);

        return point;
    }

    public float GetVirtualHeight()
    {
        int upperIndex = GetUpperLineIndex();
        if (upperIndex < 0)
        {
            return 0f;
        }

        float value = upperIndex * virtualHeight;
        return value;
    }

    public float GetLayoutHeight(int index)
    {
        if ((uint)index > (uint)(realLast))
            return 0f;

        return _array[index].GetHeight();
    }

    //最後の行を除いたlayout全体の高さ
    public float GetLayoutHeightWithoutLast(int index)
    {
        if ((uint)index > (uint)(realLast))
            return 0f;

        return _array[index].GetHeightWithoutLast();
    }

    public int GetCharCount(int index)
    {
        if ((uint)index > (uint)realLast)
        {
            return 0;
        }

        

        return _array[index].GetCharCount();

    }

    //操作位置のLayoutOrigin(位置)を獲得している。
    public float GetControlLayoutOrigin(int index)
    {
        var pub = GlobalMessagePipe.GetPublisher<ScreenIndex, CaretControl>();

        //渡されたindex(行)がlayoutArrayの範囲外ならCaretを消す。
        if ((uint)index > (uint)realLast)
        {
            //LogChecker.WriteLog("controlOff");
            pub.Publish(screenSetting.screenIndex, new CaretControl(false));
            return 0f;
        }
        else
        {
            pub.Publish(screenSetting.screenIndex, new CaretControl(true));

            //index+1-1
            var span = new Span<WrapperTextLayout>(_array, 0, index);
            float value = 0;
            
            foreach (var item in span)
            {
                value += item.GetHeight();
            }
            return value;
        }
    }

    public float GetLayoutOrigin(int index)
    {

        if ((uint)index > (uint)realLast)
        {
            return 0f;
        }
        else
        {

            //index+1-1
            var span = new Span<WrapperTextLayout>(_array, 0, index);
            float value = 0f;
            
            foreach (var item in span)
            {
                value += item.GetHeight();
            }
            return value;
        }
    }

    public int RealLastLineIndex()
    {

        return standard_index + realLast;
    }

    public Span<WrapperTextLayout> AsUsedSpan()
    {
        //行数がarrayの_sizeよりも小さい間は行数分だけ読み取る。
        return new Span<WrapperTextLayout>(_array, 0, (realLast + 1));

    }


    public bool CheckIndex(int index)
    {
        //indexが 0-realLastの内部に入っている場合にtrue
        return (uint)index <= (uint)realLast;
    }

    public float GetBlankHeight()
    {
        return blankLayout.Metrics.Height;
    }

    public int GetArraySize()
    {
        return _size;
    }

    //渡されたpieceTableの論理行をもとにその行がlayoutArray内部に存在するかを確認。
    public bool GetBoolContain(int index)
    {
        //受け取った論理行をlayoutArray内部の基準行を使って補正
        int check = index - standard_index;

        //補正された後ならcheckIndexで処理していい。
        return CheckIndex(check);

    }


    public IDWriteTextLayout GetTextLayout(int index)
    {

        return _array[index].layoutInstance;
    }
    public (IDWriteTextLayout, int) GetTextLayoutWithTextLength(int index)
    {

        return (_array[index].layoutInstance, _array[index].GetCharCount());
    }


    public bool TryGetGapLineSpan(GapLine gapLine, out Span<WrapperTextLayout> span)
    {
        span = Span<WrapperTextLayout>.Empty;

        //startをlayoutArrayのindexに変換
        int preStart = gapLine.firstIndex - standard_index;

        //LayoutArrayに含まれている部分だけ抜き取って範囲として獲得する。

        // 新しい範囲内の最後のindex
        int end = Math.Min(_size - 1, preStart + gapLine.length - 1);

        int start = Math.Max(preStart, 0);
        int length = end - start + 1;

        if (length <= 0)
            return false;

        //lineDataのindexに直して返す
        span = AsUsedSpan().Slice(start, length);
        return true;

    }




    //rebuildRangeとlayoutArrayの共通部分を抜き取って、rebuildが必要な範囲をcorrectRangeとして返す。
    //削除と追加で呼び出す関数を分けたほうがいい
    // 削除の場合はendの比較にrealLast、拡大の場合は_size-1を使う。

    public bool TryGetRebuildRangeOffsetWithDelete(RebuildRange range, out RebuildRange correctRange)
    {
        correctRange = default;

        int lastIndex = (drawerSetting.lineCount - 1) - standard_index;
        if(lastIndex < realLast)
        {
            //必要なら配列の範囲縮小とDispose
            var disposeSpan = AsUsedSpan().Slice(lastIndex + 1, realLast - lastIndex);
            foreach(var item in disposeSpan)
            {
                item.Dispose();
            }
            realLast = lastIndex;
        }

        //startをlayoutArrayのindexに変換
        int preStart = range.start - standard_index;

        //LayoutArrayに含まれている部分だけ抜き取って範囲として獲得する。

        // 新しい範囲内の最後のindex
        // realLast
        int end = Math.Min(realLast ,preStart + range.length -1);
        
        int start = Math.Max(preStart, 0);
        int length = end - start+1;

        if(length <= 0) 
            return false;

        //lineDataのindexに直して返す
        correctRange = new RebuildRange(start + standard_index, length);

        return true;


    }

    //追加処理を行ったあとのrebuildRangeをlayoutArrayの共通部分に変換して返す。
    public bool TryGetRebuildRangeOffsetWithAdd(RebuildRange range, out RebuildRange correctRange)
    {
        correctRange = default;


        //startをlayoutArrayのindexに変換
        int preStart = range.start - standard_index;

        //LayoutArrayに含まれている部分だけ抜き取って範囲として獲得する。

        // 新しい範囲内の最後のindex
        // realLast
        int end = Math.Min(_size-1 ,preStart + range.length -1);
        
        int start = Math.Max(preStart, 0);
        int length = end - start+1;

        if(length <= 0) 
            return false;

        //lineDataのindexに直して返す
        correctRange = new RebuildRange(start + standard_index, length);

        return true;


    }


    //ある範囲のLayout全体を生成する処理において、交差範囲を使いまわすために使う。
    //　使いまわせる範囲を返す。layoutArray次元
    public bool TryGetCrossRangeWithDispose(LayoutRange newRange, out LayoutRange crossRange)
    {
        crossRange = default;

        //layoutArrayの基準に変換
        int preStart = newRange.start - standard_index;


        // 0からnewRangeEnd, newRangeStartからrealLastまでのどちらか

        //
        int end = Math.Min(realLast, preStart + newRange.length - 1);
        //newRangeとlayoutArrayの最初のindexの内大きいほう
        int start = Math.Max(0, preStart);

        //
        int length = end - start + 1;

        if(length <= 0)
        {
            //使いまわせる範囲がない
            //全要素Dispose
            var disposeSpan = AsUsedSpan();
            foreach(var item in disposeSpan)
            {
                item.Dispose();
            }
            return false;
        }


        //交差範囲を返す
        crossRange = new LayoutRange(start + standard_index, length);

        //交差範囲以外をDispose
        //外側からやる => 範囲が完全に同じの場合などに分岐を纏められる


        return true;
    }



    public (HitTestMetrics[], int) GetHitMetricsPrePoint(int index, int start, Vector2 origin)
    {
        //呼び出し元で確認している
        /*
        array = null;
        if((uint)index > (uint)realLast)
            return false;
        */


       (var array, int length) = _array[index].GetHitMetrics((uint)start, origin);
        return (array, length);

    }

    public HitTestMetrics[] GetHitTestMetricsAfterPoint(int index, Vector2 origin, int length)
    {
        return _array[index].GetHitMetrics(origin, (uint)length);
    }

    public HitTestMetrics[] GetHitMetricsPaintLine(int index, int start, Vector2 origin, int length)
    {
        var array = _array[index].GetHitMetrics((uint)start , origin, (uint)length);

        return array;
    }
}




public struct LayoutRange
{
    public int start;
    public int length;
    public LayoutRange(int s, int l)
    {
        start = s;
        length = l;
    }
}