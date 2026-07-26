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
using writting_app.MyPieceTable;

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
    private int GetMaxSize()
    {
        int lineMax = drawerSetting.lineCount - standard_index;
        return Math.Min(lineMax, _size);
    }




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
        point = new Vector2(0f, 0f);
        //LogChecker.WriteLog(_array[index].textLength);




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

    public int GetCharCount(LayoutArrayIndex layoutIndex)
    {
        int index = layoutIndex.index;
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

    public bool TryGetControlLayoutOrigin(LayoutArrayIndex layoutIndex, out float value)
    {
        int index = layoutIndex.index;
        value = 0f;

        //渡されたindex(行)がlayoutArrayの範囲外ならCaretを消す。
        if ((uint)index > (uint)realLast)
        {
            //LogChecker.WriteLog("controlOff");
            return false;
        }else if(index == 0)
        {
            return true;
        }
        else
        {
            

            //index+1-1
            var span = new Span<WrapperTextLayout>(_array, 0, index);

            foreach (var item in span)
            {
                value += item.GetHeight();
            }
            return true;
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


    public bool CheckIndex(LayoutArrayIndex layoutIndex)
    {
        //indexが 0-realLastの内部に入っている場合にtrue
        return (uint)layoutIndex.index <= (uint)realLast;
    }

    public float GetBlankHeight()
    {
        return blankLayout.Metrics.Height;
    }



    //渡されたpieceTableの論理行をもとにその行がlayoutArray内部に存在するかを確認。
    /*
    public bool GetBoolContain(int index)
    {
        //受け取った論理行をlayoutArray内部の基準行を使って補正
        int check = index - standard_index;

        //補正された後ならcheckIndexで処理していい。
        return CheckIndex(check);

    }
    */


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
        int end = Math.Min(GetMaxSize() - 1, preStart + gapLine.length - 1);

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

        if(range.start < standard_index)
        {
            standard_index -= range.length;
            return false;
        }


        //rangeの開始位置は削除範囲最上行
        //使用するのはその次のindexから
        int preStart = range.start + 1 - standard_index;
        int preLength = range.length - 1;
        if (preLength == 0)
            return false;


        //start位置は別に再構築(あるなら) endを考える必要はないはず(startと統合されるので)
        //削除された部分の範囲(startを除く)を受け取る。描画範囲と被っている部分をdispose。下側に描画要素が残っているなら、移動を行う。realLastを調整し、空になった要素の範囲を返す。
        
        
        //startをlayoutArrayのindexに変換


        // 削除範囲と描画範囲の重複範囲のパラメータ
        int end = Math.Min(realLast, preStart + preLength - 1);
        int start = Math.Max(preStart, 0);
        int length = end - start + 1;

        //LogChecker.Clear();
        LogChecker.WriteLog($"start: {start}, end: {end}, length: {length}");
        //return false;

        if (length <= 0)
            return false;


        //削除範囲と被りがあった場合はその描画要素をDispose
        var disposeSpan = AsUsedSpan().Slice(start, length);

        foreach (var item in disposeSpan)
        {
            item.Dispose();
        }



        if(end < realLast)
        {
            //削除範囲の最下行要素より下にも要素があるなら
            //上に詰める




            int moveStart = end + 1;
            int moveLength = realLast - moveStart + 1;

            Array.Copy(_array, moveStart, _array, start, moveLength);

            //再構築範囲
            int remainStart = start + moveLength + 1;

            //realLastの更新
            int lastLine = (drawerSetting.lineCount - 1) - standard_index;
            realLast = Math.Min(realLast, lastLine);

            int rebuildLength = realLast - remainStart + 1;

            if(rebuildLength > 0)
            {
                correctRange = new RebuildRange(remainStart + standard_index, rebuildLength);
                return true;
            }
            else
            {
                return false;
            }




        }
        else
        {
            //削除範囲がrealLastまで及んでいる。

            //realLastの更新
            int lastLine = (drawerSetting.lineCount - 1) - standard_index;
            realLast = Math.Min(realLast, lastLine);

            //削除範囲のstartとから、realLastまでの範囲を返す

            int rebuildLength = realLast - start + 1;

            correctRange = new RebuildRange(start + standard_index, rebuildLength);
            return true;

        }




        /*
        correctRange = default;

        //LayoutArray次元における最終行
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


        //startからlength個の位置が削除されて、下の行が上に詰める。
        //このとき、削除された最後の行、その次の行からrealLastまでの要素に、変化前の後ろ側の要素から同数の要素を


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
        */

    }


    //追加処理を行ったあとのrebuildRangeをlayoutArrayの共通部分に変換して返す。
    public bool TryGetRebuildRangeOffsetWithAdd(RebuildRange range, out RebuildRange correctRange)
    {

        //line次元
        correctRange = default;


        //受け取ったrangeは操作位置を除いた範囲


        //standardIndexの変更があるかもしれない。

        //追加された範囲のrange.start
        //  基準要素より上
        //      要素数だけstandardIndexを下にずらすだけでいい。
        //  基準要素以下
        //      layoutArray内部にrange.startがあるならばその位置から下を操作する
        //      追加範囲が描画範囲の最後までいくなら、range.startより下の要素をDisposeして再生成
        //      追加範囲が最後まで行かないならば、描画範囲の外に出る要素をDispose、追加範囲の分だけ、要素をずらして、追加範囲を再構築
        //      

        //line次元で比較
        int rangeStandard = range.start;

        int preStart = range.start +1 - standard_index;
        int rangeLength = range.length - 1;

        if(rangeStandard < standard_index)
        {
            //追加範囲は描画範囲よりも上

            //最初の行以外が描画範囲に入ったとしても、現在の描画範囲が下に押し出されるだけなので問題ない

            //増えた行の分だけ基準位置をずらす
            standard_index += range.length ;
            return false;
        }
        else
        {
            

            if ((uint)preStart - 1 <= (uint)realLast)
            {
                //rangeStandard 0 - realLastの間にある
                //  =>  preStart は描画範囲内であるか、realLastの一つ後ろ

                //end(追加範囲の最後尾index)が描画範囲内である保証はない
                //  行は追加されているはずなのでlineCountは問題ない
                //  問題になるとすれば_size
                int end = Math.Min(_size - 1, preStart + rangeLength - 1);

                //追加範囲と描画範囲の重複部分のパラメータ設定

                int start = Math.Max(preStart, 0);
                int length = end - start + 1;


                /*
                else if(length == 0)
                {
                    int onlyIndex = start + standard_index;
                    correctRange = new RebuildRange(onlyIndex, 1);
                    return true;
                }
                */

                //重複範囲が存在する



                //追加範囲はすべて再生成する


                //不必要な要素のDispose => 再利用可能な要素の移動

                //lengthは重複範囲の要素数

                //startとrealLast両端を含む要素数
                //int underLength = realLast - start + 1;

                //更新後のrealLast
                int layoutEnd = Math.Min(GetMaxSize() - 1, (realLast + 1) + length);


                //endの次のindexからlayoutEndまでのindexに移動させる
                //ここからあぶれた分をDispose

                //操作行は移動させない
                //layoutArray次元なので気を付ける

                //int moveStart = start;
                //追加範囲の次のindexから変更後の最後のindexまでの長さ
                //変更前の描画範囲における、startより下の全ての要素の数
                int useableLength = realLast - start + 1;


                //あぶれる要素の数なので
                int disposeLength = Math.Max(0, (realLast + 1) + length - 1 - layoutEnd);

                useableLength -= disposeLength;

                //LogChecker.WriteLog($"standard: {standard_index}, correctStart: {start + standard_index}, realLast: {realLast}, layoutEnd: {layoutEnd}, moveStart: {start}, useableLength: {useableLength}, disposeLength: {disposeLength}");
                LogChecker.WriteLog($"disposeLength: {disposeLength}");
                //return false;


                //moveRangeの開始indexから更新後の最終indexまでの長さからuseableLengthを引いたもの
                if (disposeLength > 0)
                {
                    //全てが再利用可能でないばあい
                    int disposeStart = realLast - disposeLength + 1;

                    var disposeSpan = AsUsedSpan().Slice(disposeStart, disposeLength);
                    foreach (var item in disposeSpan)
                    {
                        item.Dispose();
                    }
                }


                //移動を実行
                realLast = layoutEnd;
                Array.Copy(_array, start, _array, end + 1, useableLength);

                correctRange = new RebuildRange(start + standard_index, length);
                return true;











            }
            else
            {
                //rangeStandard(操作位置)が描画範囲外
                return false;
            }
        }



        /*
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
        */

    }



    //ある範囲のLayout全体を生成する処理において、交差範囲を使いまわすために使う。
    //　使いまわせる範囲を返す。layoutArray次元
    public bool TryGetCrossRangeWithDispose(LayoutRange newRange, out LayoutRange crossRange)
    {
        crossRange = default;
        /*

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
        */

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


        return _array[index].GetHitMetrics((uint)start, origin);

    }

    public (HitTestMetrics[], int) GetHitTestMetricsAfterPoint(int index, Vector2 origin, int length)
    {
        return _array[index].GetHitMetrics(origin, (uint)length);
    }

    public (HitTestMetrics[], int) GetHitMetricsPaintLine(int index, int start, Vector2 origin, int length)
    {

        return _array[index].GetHitMetrics((uint)start, origin, (uint)length);
    }


    public LayoutArrayIndex ConvertIndex(int index)
    {
        return new(index - standard_index);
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


public struct LayoutArrayIndex
{
    public int index;

    public LayoutArrayIndex(int index)
    {
        this.index = index;
    }
}