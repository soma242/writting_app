using SharpGen.Runtime;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection.Metadata;
using System.Text;
using Vortice.DirectWrite;
using writting_app.GlobalClass;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.TextBox;

namespace writting_app.DirectWrite;

//textLayoutとその内部のchar配列
//stringの生成を都度行わないためにarrayPoolからchar配列を必要数だけ生成して借りる。

//頻繁に生成して削除するのでwrapperにstructを採用。

//structなので複数の位置からDisposeしてしまうと問題が起きる
//  =>　内部実装確認したらIsDisposedのチェックしてるので大丈夫かも
//調整などで触る場合は留意すること

//内部に参照型を含んでいることから8の倍数byteに揃えられる。 intとbool合わせているので追加による変化はないはず

//描写する場所のサイズが変更された際にResizeが必要になるのでreadonlyじゃダメ
public readonly struct WrapperTextLayout
{
    
    //参照型
    public readonly IDWriteTextLayout layoutInstance;

    public readonly char[] textInstance;
    public readonly int textLength;

    //使いまわしするTextLayout(空白行)であるかどうか
    public readonly bool sharing;

    /*
    public WrapperTextLayout(IDWriteTextFormat textFormat, SizeF size)
    {
        textLength = 1;
        textInstance = CharContentsPool.Rent(textLength);
        textInstance[0] = ' ';
        var target = new Span<char>(textInstance, 0, textLength);

        unsafe
        {
            fixed (char* p = target)
            {
                layoutInstance = GlobalDirectWriteFactory.dwFactory_AllowSpan.CreateTextLayout(
                    p,
                    (uint)target.Length,
                    textFormat,
                    size.Width,
                    size.Height
                );
            }

        }
    }
    */

    //共有されたTextLayoutを保持する
    public WrapperTextLayout(IDWriteTextLayout shareLayout)
    {
        textLength = 0;
        sharing = true;
        layoutInstance = shareLayout;

    }

    //font変更などで内容そのまま
    /*
    public WrapperTextLayout(Span<char> content, int textLength, IDWriteTextFormat textFormat, SizeF size)
    {
        this.textInstance = textInstance;
        this.textLength = textLength;

        var target = new Span<char>(textInstance,0,textLength);

        layoutInstance = GlobalDirectWriteFactory.dwFactory_AllowSpan.CreateTextLayout(
             target,
             textFormat,
             size.Width,
             size.Height
        );
    }
    */

    //基本作成
    public WrapperTextLayout(Span<char> content, IDWriteTextFormat textFormat, SizeF size)
    {
        this.sharing = false;
        this.textLength = content.Length;
        textInstance = CharContentsPool.Rent(textLength);
        var target = new Span<char>(textInstance, 0, textLength);
        content.CopyTo(target);

        layoutInstance = GlobalDirectWriteFactory.dwFactory_AllowSpan.CreateTextLayout(
           target,
           textFormat,
           size.Width,
           size.Height
        );

        /*
        unsafe
        {
            fixed (char* p = content)
            {
                layoutInstance = GlobalDirectWriteFactory.dwFactory_AllowSpan.CreateTextLayout(
                    p,
                    (uint)content.Length,
                    textFormat,
                    size.Width,
                    size.Height
                );
            }
        }
        */

        //LogChecker.WriteLog("content:"+content.ToString());
    }


    public TextMetrics GetMetrics()
    {
        return layoutInstance.Metrics;
    }

    /*
    public int GetHitTextPosition(Vector2 point)
    {
        HitTestMetrics hit = layoutInstance.HitTestPoint(
            point,
            out RawBool isTrailingHit,
            out RawBool isInside
        );

        if (isInside)
        {
            
        }

        return (int)hit.TextPosition;
    }
    */

    public void SetMaxWidth(float widthF)
    {
        //参照をコピーしているので問題ない
        layoutInstance.MaxWidth = widthF;
    }

    public void Dispose()
    {
        //これだとつかわれてないsharingが残り続ける
        /*
        if (sharing)
        {
            //layoutInstance = null;
            return;
        }
        */

        //test
        var span = GetSpan();
        foreach (char c in span)
        {
            LogChecker.AddChara(c);
        }
        //

        layoutInstance?.Dispose();
        CharContentsPool.Return(textInstance);
    }

    public float GetHeight()
    {


        var metrics = layoutInstance.Metrics;
        return metrics.Height;

    }

    public float GetHeightWithoutLast()
    {
        float height = layoutInstance.Metrics.Height;
        var lineMetrics = layoutInstance.LineMetrics;
        float lastHeight = lineMetrics[lineMetrics.Length - 1].Height;
        return height - lastHeight;
    }

    public int GetCharCount()
    {
        if (sharing)
            return 0;
        return textLength;
    }

    public Span<char> GetSpan()
    {
        return new Span<char>(textInstance, 0, textLength);
    }

    public (HitTestMetrics[], int) GetHitMetrics(Vector2 origin)
    {
        //内部で配列を生成している。PoolArrayで置き換える。
        //小中規模の配列の生成が高頻度で行われるはず。
        uint start = 0;
        uint length = (uint)textLength;

        HitTestMetrics[] array = InternalGetHitMetrics(start, length, origin);
        return (array, textLength);

    }
    public (HitTestMetrics[], int) GetHitMetrics(uint start, Vector2 origin)
    {
        //内部で配列を生成している。PoolArrayで置き換える。
        //小中規模の配列の生成が高頻度で行われるはず。
        uint length = (uint)textLength - start;

        HitTestMetrics[] array = InternalGetHitMetrics(start, length, origin);
        return (array, (int)length);

    }
    public HitTestMetrics[] GetHitMetrics(Vector2 origin, uint length)
    {
        //内部で配列を生成している。PoolArrayで置き換える。
        //小中規模の配列の生成が高頻度で行われるはず。
        uint start = 0;

        HitTestMetrics[] array = InternalGetHitMetrics(start, length, origin);
        return array;

    }

    public HitTestMetrics[] GetHitMetrics(uint start, Vector2 origin, uint length)
    {
        //内部で配列を生成している。PoolArrayで置き換える。
        //小中規模の配列の生成が高頻度で行われるはず。

        HitTestMetrics[] array = InternalGetHitMetrics(start, length, origin);
        return array;

    }



    //Voritceでは都度配列を生成しているため、PoolArrayで置き換える。
    //受取先でArrayPoolに対するreturn必須
    internal HitTestMetrics[] InternalGetHitMetrics(uint start, uint length, Vector2 origin)
    {
        layoutInstance.HitTestTextRange(start, length, origin.X, origin.Y, null, out var actualHitTestMetricsCount);

        //受取先でreturn必須
        HitTestMetrics[] array = ArrayPool<HitTestMetrics>.Shared.Rent((int)actualHitTestMetricsCount);

        if (actualHitTestMetricsCount != 0)
        {
            layoutInstance.HitTestTextRange(start, length, origin.X, origin.Y, array, out var _);

        }

        return array;
    }
}




/*
public struct SizeWrapperTextLayout
{

    //参照型
    public IDWriteTextLayout layoutInstance;

    public char[] textInstance;
    public int textLength;

}*/