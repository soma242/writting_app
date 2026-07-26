using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using Vortice.Mathematics;
using writting_app.DirectWrite;


namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{
    //caretが描画範囲に存在しない場合に操作などが行われた際に描画の範囲を調整する。

    float y;

    //Origin位置のみに触るため、既に存在する描画位置内部での移動がある場合はinnerを更新してから呼ぶ
    public void DrawRangeOffset()
    {

        if (!caretValid)
        {
            //選択位置がlayoutArray内部に存在しない

            //再生成すればいい
            SetStandardLayout(currentLine);

        }

        //基準位置に合わせても、一論理行が画面を埋めている場合に下側になる可能性がある。
        else if (caretOuter)
        {
            //選択位置はlayoutArrayの内部に存在するが画面内部に存在しない
            // !caretValidの時は変更が行われないので else ifを変えることがあれば留意

            //表示が行われるように位置を移動して、MoveUp(Down)Checkerで必要なlayout変更を実行する

            y = caretPos.Y;
            LogChecker.Clear();
            LogChecker.WriteLog($"y:{y}");

            //newCaretY < 0 || newCaretY + caretRect.Height > screenData.heightF;

            if (y < 0)
            {

                float move = (y * -1f);
                scrollY -= move;
                if (MoveUpChecker(paintLayoutsOrigin, out float offset))
                {
                    scrollY += offset;
                    //内部でlock
                    //paintLayoutsOrigin = drawer.virtualSumHeight - scrollY;
                }

                float layoutOrigin = GetCurrentLayoutOrigin();

                UpdateLayoutOriginPosition(layoutOrigin);
                ReflectionCaretRect_Origin();

                return;

            }

            //画面より下の場合は後に処理
        }

        y = caretPos.Y;

        if (y + caretRect.Height >= screenData.heightF)
        {

            //caretOuterで画面外、!caretValidで変更後に画面外、操作位置が中途半端に隠れている場合
            //以上の全てを処理したいのでここで処理

            //LogChecker.Clear();
            LogChecker.WriteLog($"scrollY:{scrollY}");


            //yはcaretの左上なので単体だと問題
            //移動量が微妙なので思いつくまで*1.5fしておく
            //数例でテストした感じでは異なるfontSizeでも上手くいく
            float move = (y + caretRect.Height * 1.5f) - screenData.heightF;
            scrollY += move;


            if (MoveDownChecker(paintLayoutsOrigin, out float offset))
            {
                //LogChecker.WriteLog("_offset:" + offset);
                scrollY -= offset;
                //内部でlock
                //paintLayoutsOrigin = drawer.virtualSumHeight - scrollY;
            }

            LogChecker.WriteLog($"scrollY:{scrollY}");

            float layoutOrigin = GetCurrentLayoutOrigin();

            UpdateLayoutOriginPosition(layoutOrigin);
            ReflectionCaretRect_Origin();
        }


    }







    //ScrollBar

    const float scrollBarWidthF = 10f;

    //PTTB側から、クリック位置のyがスクロールバー矩形と重なっているかの判定を行いたい。
    //スクロールバーのy位置と縦幅をキャッシュするかどうか
    //  依存する対象が画面の縦幅とlineDataの要素数。縦幅の変更時に反映するのは簡単。要素数変化にactionなりでイベント紐づけしてもいいが、あまり整っていないように感じる
    //  テストしてみた結果、int=>float(single)へのキャストなら1000回行っても15n程度のロスなので都度キャストでよさそう。

    //分割した一つ当たりのサイズ
    private float stairsSizeF => screenData.heightF / (float)table.lineCount;
    private float scrollBarHeightF => stairsSizeF * 10f;


    //クリック位置がスクロールバーならmouseMoveによる位置移動、それ以外ならクリック位置への位置移動からmouseMoveによる位置移動
    public bool GetClickScrollBar(float y)
    {
        float stairsPosF = (float)layoutArray.standard_index * stairsSizeF;

        //stairsPosFより大きく、+scrollBarHeightより小さい
        return y >= stairsPosF && stairsPosF + scrollBarHeightF >= y;
    }

    //クリック位置のyを受け取って基準位置を決定、layoutArrayの内部要素の変更を実装。
    
    public void PaintScrollBar()
    {
        //スクロールエリアのrect
        //float x = screenData.widthF - scrollBarWidthF;
        //float y = 0f;
        //float width = scrollBarWidthF;
        //float height = screenData.heightF;
        //Rect scrollArea = new Rect(x, y, width, height);


        //分割された中の何番目か
        int stairsPos = layoutArray.standard_index;
        float stairsPosF = (float)stairsPos * stairsSizeF;

        float x = screenData.widthF;
        float y = stairsPosF;
        float width = scrollBarWidthF;
        float height = scrollBarHeightF;

        Rect scrollBar = new Rect(x, y, width, height);


        _renderTarget.FillRectangle(in scrollBar, _scrollBrush);
    }


    public void ScrollBarMove(float y)
    {
        if (awaiting == 1)
            return;

        int stairsPoint =(int)(y / stairsSizeF);

        LogChecker.WriteLog($"stairsPoint: {stairsPoint}");
        SetStandardLayout(stairsPoint);

    }

    public void SetStandardLayout(int index)
    {
        //指定行が存在しない場合は無効
        if ((uint)index >= (uint)table.lineCount)
            return;
        //現在の基準位置と同一ならば無効
        else if (index == layoutArray.standard_index)
            return;

        //使用するのはstartとlength
        // endは実際のindexではなく、startとlengthを足したものとして代用。

        //生成する範囲はindexをstart, lengthを長さとする。
        int length = Math.Min(layoutArray._size, table.lineCount - index);
        int endS = index + length;

        int newRealLast = length - 1;

        //現在のlayoutArrayに収まっている範囲(line次元)
        int currentStart = layoutArray.standard_index;
        int currentLength = layoutArray.realLast + 1;
        int currentEndS = currentStart + currentLength;

        //line次元での重複部分の最初のindex
        int overlapStart = Math.Max(index, currentStart);
        int overlapEnd = Math.Min(endS, currentEndS);

        int overlapLength = Math.Max(overlapEnd - overlapStart, 0);


        

        if(overlapLength > 0)
        {
            //重複部分が存在する

            //完全一致は最初にreturnしている
            //基本的にsizeは同じで、違う場合は最後の部分の時だけ
            //部分一致
            //  基準要素以外に新しい基準要素が含まれている   overlapStart == index
            //      => 基準要素から、重複していない分の要素をDispose。新しい基準要素とその後ろ側の要素を前に持ってくる。必要になる残りの要素を生成
            //  基準要素が更新後に基準でない要素になる overlapStart  currentStart
            //      => overlapEndを開始位置とする要素をDispose。


            // 012345 current

            // 123456 overlapStart == index
            // n01234 

            if (overlapStart == index)
            {
                //新しい基準要素が重複部分の始まり

                // 重複部分の移動とそれ以外のdispose
                //layoutArray次元
                LayoutRange overlapAfter = new LayoutRange(overlapStart - standardIndex, overlapLength);
                layoutArray.OverlapAfter(overlapAfter, newRealLast);

                //LogChecker.WriteLog($"index: {index}, ");


                //残りの部分のlayout生成。
                int buildStart = index + overlapLength;
                int buildLength = length - overlapLength;

                int layoutPoint = buildStart - standardIndex;

                RangeRebuildWithoutDispose(buildStart, buildLength, layoutPoint);




            }
            else
            {
                //元の基準要素が重複部分の始まり

                //元の基準要素からoverlapLength個の要素を使いまわす
                //純粋に使いまわせる個数



                // 重複部分の移動とそれ以外のdispose
                layoutArray.OverlapPre(overlapLength, newRealLast);


                int buildStart = index;
                int buildLength = length - overlapLength;


                int layoutPoint = 0;

                RangeRebuildWithoutDispose(buildStart, buildLength, layoutPoint);

            }

        }
        else
        {
            //重複部分が存在しない。
            //全てをdisposeして再生成
            LogChecker.Clear();
            LogChecker.WriteLog("not overlap");

            layoutArray.NothingOverlap(newRealLast);

            int buildStart = index;
            int buildLength = length;

            int layoutPoint = 0;

            RangeRebuildWithoutDispose(buildStart, buildLength, layoutPoint);


        }

        layoutArray.SetStandardIndex(index);
        scrollY = 0;

        //移動後に所属するlayoutの基準位置を獲得
        float layoutOrigin = GetCurrentLayoutOrigin();
        //移動後のlayout内部での位置を獲得
        Vector2 point = GetInnerPoint();


        UpdateLayoutOriginPosition(layoutOrigin);
        UpdateLayoutInnerPosition(point);
        ReflectionCaretRect_Inner();

    }

    //buildを行う最初の行のindex、長さ、最初のlayoutのindexを受け取ってlayoutを再生成する。
    private void RangeRebuildWithoutDispose(int buildStart, int buildLength, int layoutIndex)
    {
        int piecePoint = GetFirstPiece(buildStart);
        var lineSpan = table.lineData.AsSliceSpan(buildStart, buildLength);


        foreach (var line in lineSpan)
        {
            var charSpan = table.GetLineSpanFromPiece(piecePoint, line);

            layoutArray.RebuildTextLayoutWithoutDispose(new(layoutIndex), charSpan);

            piecePoint += line;
            layoutIndex++;
        }
    }

}
