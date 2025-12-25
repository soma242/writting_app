using System;
using System.Buffers;
using System.Collections.Generic;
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

//structなので複数の位置からDisposeしてしまうと問題が起きる(コピーなのでdisposingとか関係ない)
//調整などで触る場合は留意すること

//内部に参照型を含んでいることから8の倍数byteに揃えられる。 intとbool合わせているので追加による変化はないはず

//描写する場所のサイズが変更された際にResizeが必要になるのでreadonlyじゃダメ
public readonly struct WrapperTextLayout
{
    
    //参照型
    public readonly IDWriteTextLayout layoutInstance;

    public readonly char[] textInstance;
    public readonly int textLength;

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
    public WrapperTextLayout(char[] textInstance, int textLength, IDWriteTextFormat textFormat, SizeF size)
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

    public void SetMaxWidth(float widthF)
    {
        //参照をコピーしているので問題ない
        layoutInstance.MaxWidth = widthF;
    }

    public void Dispose()
    {
        if (sharing)
        {
            //layoutInstance = null;
            return;
        }
            layoutInstance?.Dispose();
        CharContentsPool.Return(textInstance);
    }

    public float GetHeight()
    {
        if(layoutInstance is null)
            return 0f;

        var metrics = layoutInstance.Metrics;
        return metrics.Height;

    }
}



public struct SizeWrapperTextLayout
{

    //参照型
    public IDWriteTextLayout layoutInstance;

    public char[] textInstance;
    public int textLength;

}