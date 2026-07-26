using System;
using System.Buffers;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Numerics;
using System.Text;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using Vortice.Mathematics;
using writting_app.DirectWrite;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{

    internal const float layoutOriginX = 5f;

    public void Paint()
    {

        //起点となる行のpiece数を確認する。
        //引数は後で変える
        //int pieceIndex = GetLineFirstPieceIndex(0);

        int upperIndex = layoutArray.GetUpperLineIndex();
        //float y = (float)upperIndex * virtualHeight;
        float y = paintLayoutsOrigin;

        //LogChecker.WriteLog("Paint Start");


        //読むだけかつ呼ばれるタイミングがわからないので一旦lockなし
        lock (layoutArray.gate)
        {
            //
            int count = 0;
            //

            var span = layoutArray.AsUsedSpan();
            //layoutArray.AsUsedSpan();
            foreach (ref var layout in span)
            {
                
                if (layout.layoutInstance is null)
                {
                    LogChecker.WriteLog("layoutInstance is null" + count);
                    y += screenSetting.fontSetting.font.Size;
                    return;
                }
                
                //LogChecker.WriteLog("text Height: " + layout.GetHeight());
                
                _renderTarget.DrawTextLayout(new Vector2(layoutOriginX, y), layout.layoutInstance, _brush);
                y += layout.GetHeight();

                //
                count++;
                //
            }
            //LogChecker.WriteLog("Paint Layout Count: " + span.Length);

        }



    }

    public void PaintCaret()
    {
        if (caretDraw)
        {
            _renderTarget.FillRectangle(in caretRect, _brush);

        }

    }

    public void PaintAsyncMessage()
    {
        if (awaiting == 0)
        {
            return;
        }

        var layout = GlobalTaskTracker.awaitingLayout;
        var matrix = layout.Metrics;

        var rectF = new RectangleF(caretPos.X, caretPos.Y, matrix.Width, matrix.Height);
        var rect = new Rect(rectF);


        _renderTarget.FillRectangle(rect, _brush);

        _renderTarget.DrawTextLayout(caretPos, layout, _backBrush);
    }

    //Spanで渡しているので、invalidiateのサイズが呼び出しに必要な分だけ。基本はPaintで上書きされるので問題ないはず
    public void PaintConversion()
    {
        if (conversionLayout is null)
        {
            return;
        }
        else if (!caretDraw)
            return;

        var matrix = conversionLayout.Metrics;

        var rectF = new RectangleF(caretPos.X, caretPos.Y, matrix.Width, matrix.Height);

        var rect = new Rect(rectF);

        _renderTarget.FillRectangle(rect, _backBrush);

        _renderTarget.DrawTextLayout(caretPos, conversionLayout, _brush);

    }


    public void PaintSelectingRange()
    {
        //塗りつぶす一番上のlayoutのOriginを獲得するのはforeachになる。
        //Paintで同じこと (layoutの高さを足していく処理) を一回やっている
        //  => こちらを先にやらないと描画した文字列が塗りつぶされてしまう (透明度を高めれば可能かも)
        //  => こちらを先に行った場合、キャッシュする意味はあまりない
        //  
        //　一旦こちらでも実行するとする

        if (selectRange.same)
            return;


        //LayoutArray
        //まずpreとafterを含めて複数行であるかを確認する。
        //複数行でなければ preからafterの文字を塗るだけ

        //複数行ならば、gapLineをlayoutArrayに含まれている行になおす。

        //　layoutの背景を塗るならばlayoutのorigin(位置)を獲得しなければならない。
        //最初と最後の行を渡して　tryでlayoutArray内の最初のindexを確認、falseならここでreturn

        float y = paintLayoutsOrigin;

        SelectPoint prePoint = selectRange.PrePoint;
        SelectPoint afterPoint = selectRange.AfterPoint;

        //LogChecker.Clear();
        //LogChecker.WriteLog("__prePoint, line:" + prePoint.lineIndex + ", charPoint" + prePoint.charPoint);
        //LogChecker.WriteLog("__afterPoint, line:" + afterPoint.lineIndex + ", charPoint" + afterPoint.charPoint);

        lock (layoutArray.gate)
        {

            //行内選択である場合の処理
            if (prePoint.lineIndex == afterPoint.lineIndex)
            {
                //行内選択

                //layoutArray次元に
                int paintLineIndex = prePoint.lineIndex - standardIndex;
                LayoutArrayIndex paintIndex = new(paintLineIndex);
                if (!layoutArray.CheckIndex(paintIndex))
                {
                    //渡したindexがlayoutArray内部にない
                    return;
                }

                //LogChecker.WriteLog("_paintLine");

                y += layoutArray.GetLayoutOrigin(paintLineIndex);
                int length = afterPoint.charPoint - prePoint.charPoint;
                (var array, int arraySize) = layoutArray.GetHitMetricsPaintLine(paintLineIndex, prePoint.charPoint, new Vector2(layoutOriginX, y), length);


                var paintSpan = new Span<HitTestMetrics>(array, 0, arraySize);

                foreach (ref var metrics in paintSpan)
                {
                    _renderTarget.FillRectangle(new Vortice.RawRectF(metrics.Left, metrics.Top, metrics.Left + metrics.Width, metrics.Top + metrics.Height), _selectBackBrush);

                }

                ArrayPool<HitTestMetrics>.Shared.Return(array);
                return;

            }




            //行のindexは連続している。

            //preとafterを先に処理する
            int preLineIndex = prePoint.lineIndex - standardIndex;
            int afterLineIndex = afterPoint.lineIndex - standardIndex;
            if (preLineIndex > layoutArray.realLast)
            {
                // prePointのlineIndexを配列indexに直したものがrealLastより大きい
                //  =>　全ての行がlayout配列の外
                return;
            }
            else if (preLineIndex < 0)
            {
                // prePointのline次元Indexを配列indexに直したものが0より小さい

                if (afterLineIndex < 0)
                {
                    //afterPointのlineIndexを配列indexに直したものが0より小さい
                    // => 最初と最後が0より小さい。
                    //  =>全ての行がlayout配列の外
                    return;
                }
                else if (afterLineIndex == 0)
                {
                    //afterLineIndexが0である。
                    //gapLineなどの処理がいらなくなるのでここで行う

                    (var array, int arraySize) = layoutArray.GetHitTestMetricsAfterPoint(afterLineIndex, new Vector2(layoutOriginX, y), afterPoint.charPoint);
                    var afterSpan = new Span<HitTestMetrics>(array, 0, arraySize);

                    foreach (ref var metrics in afterSpan)
                    {
                        _renderTarget.FillRectangle(new Vortice.RawRectF(metrics.Left, metrics.Top, metrics.Left + metrics.Width, metrics.Top + metrics.Height), _selectBackBrush);
                    }
                    ArrayPool<HitTestMetrics>.Shared.Return(array);

                    return;

                }
                // prePointのlineIndexを配列indexに直したものが0より小さく、afterPointが0以上。
                //  => 少なくとも一つの行は内部にある
                //  gapLineかafterPointがindex　0

                // prePointが0より小さく、連続したindexであるので、最初の行のindexは必ず0。
                // => yを変える必要はない


            }
            else
            {
                //prePointのlineIndexを配列indexに直したものが配列の中
                //配列内の最初の要素がprePoint

                //LogChecker.WriteLog("_paintPre");

                y += layoutArray.GetLayoutOrigin(preLineIndex);
                (var array, int arraySize) = layoutArray.GetHitMetricsPrePoint(preLineIndex, prePoint.charPoint, new Vector2(layoutOriginX, y));
                var preSpan = new Span<HitTestMetrics>(array, 0, arraySize);

                foreach (ref var metrics in preSpan)
                {
                    //LogChecker.WriteLog("_top"+metrics.Top);
                    _renderTarget.FillRectangle(new Vortice.RawRectF(metrics.Left, metrics.Top, metrics.Left + metrics.Width, metrics.Top + metrics.Height), _selectBackBrush);

                }
                ArrayPool<HitTestMetrics>.Shared.Return(array);

                //preLineが描画layoutの最後であるなら以降の処理はいらない
                if (preLineIndex == layoutArray.realLast)
                {
                    return;
                }

                y += layoutArray.GetLayoutHeight(preLineIndex);
            }



            if (selectRange.TryGetGapLine(out GapLine gapLine))
            {
                //GapLine(preとafterの間の行)が存在する。
                if (layoutArray.TryGetGapLineSpan(gapLine, out var gapSpan))
                {
                    //GapLineが描画範囲に存在する

                    //LogChecker.WriteLog("_paintGap");

                    foreach (ref var item in gapSpan)
                    {
                        (var array, int arraySize) = item.GetHitMetrics(new Vector2(layoutOriginX, y));

                        var metricsSpan = new Span<HitTestMetrics>(array, 0 , arraySize);

                        foreach (ref var metrics in metricsSpan)
                        {
                            _renderTarget.FillRectangle(new Vortice.RawRectF(metrics.Left, metrics.Top, metrics.Left + metrics.Width, metrics.Top + metrics.Height), _selectBackBrush);
                        }

                        ArrayPool<HitTestMetrics>.Shared.Return(array);

                        y += item.GetHeight();
                    }
                }
            }


            LayoutArrayIndex afterLineLayoutIndex = new(afterLineIndex);

            //範囲選択の後ろ側が描画範囲に含まれているならその行の背景を塗りつぶす。
            if (layoutArray.CheckIndex(afterLineLayoutIndex))
            {
                //LogChecker.WriteLog("_paintAfter_Last");
                //dLogChecker.WriteLog("_charPoint"+ afterPoint.charPoint);

                (var array, int arraySize) = layoutArray.GetHitTestMetricsAfterPoint(afterLineIndex, new Vector2(layoutOriginX, y), afterPoint.charPoint);
                var afterSpan = new Span<HitTestMetrics>(array, 0, arraySize);

                foreach (ref var metrics in afterSpan)
                {
                    _renderTarget.FillRectangle(new Vortice.RawRectF(metrics.Left, metrics.Top, metrics.Left + metrics.Width, metrics.Top + metrics.Height), _selectBackBrush);
                }
                ArrayPool<HitTestMetrics>.Shared.Return(array);
            }



        }


    }


}