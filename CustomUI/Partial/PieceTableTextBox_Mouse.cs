using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace writting_app.CustomUI;

public partial class PieceTableTextBox
{
    private bool mouseDown = false;
    //左クリックを行った際の位置
    private Vector2 moveMousePoint;


    private bool barDown = false;

    public bool rangeSelecting => drawer.rangeSelecting;

    const float filter = 4f;


    //Control内のWndProcからの呼び出し
    protected override void OnMouseDown(MouseEventArgs e)
    {

        

        if (e.Button == MouseButtons.Left)
        {
            Vector2 mousePos = new Vector2(e.X / GlobalUseful.dpiScaleX, (e.Y / GlobalUseful.dpiScaleY));

            float mouseX = mousePos.X;
            LogChecker.Clear();
            LogChecker.WriteLog($", mouseX: {mouseX}");

            if(mouseX <= widthF)
            {
                //文章エリアのクリック

                mouseDown = true;
                //mousePoint = e.Location;
                this.Capture = true;

                drawer.SetRangeSelecting(false);

                //click処理
                //範囲選択するときに開始位置がlayoutの外側に出ている可能性があるためここで移動処理をしておく
                //  LayoutArray次元に直していない位置。(y - paintLayoutsOriginで直せる。)
                drawer.ClickSelectPoint(mousePos);

                //スクロール等で使うためにキャッシュ
                moveMousePoint = mousePos;

                //変更をもとにcaret位置の反映
                drawer.RequestUpdataPosition();

                Invalidate();
            }else if (mouseX > widthF)
                //&& mouseX <= widthF + scrollBarWidthF)
            {
                //scrollAreaのクリック。

                LogChecker.WriteLog("scrollMouse");
                if (!drawer.GetClickScrollBar(mousePos.Y))
                {
                    //click位置がスクロールバーと被っていない

                    //基準位置を変更してlayoutArrayの再構築
                    drawer.ScrollBarMove(mousePos.Y);

                    //caret表示位置の更新
                    drawer.RequestUpdataPosition();

                    Invalidate();
                }
                barDown = true;
                this.Capture = true;
                moveMousePoint = mousePos;


            }


        }

    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (mouseDown)
        {
            mouseDown = false;
            this.Capture = false;


            if (rangeSelecting)
            {
                //操作位置の変更。範囲選択はこの後もShift+矢印で拡大縮小可能なので特別な処理はいらない。
                drawer.MouseUp();

                drawer.RequestUpdataPosition();


            }

        }
        else if (barDown)
        {
            barDown = false;
            this.Capture = false;
        }


    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (mouseDown)
        {
            // MouseMoveSelect内部で行っている
            /*
            if (!rangeSelecting)
            {
                //boolをセットしているだけ
                drawer.SetRangeSelecting(true);
                //現在の操作位置から　currentLineとcharIndexをキャッシュ (操作位置はShift+矢印かOnMouseUpで範囲選択しながら変化する)

                //
            }
            */

            //現在のマウス位置を取得してlayoutArray基準に変換
            Vector2 mousePos = new Vector2(e.X / GlobalUseful.dpiScaleX, (e.Y / GlobalUseful.dpiScaleY));

            float moveX = moveMousePoint.X - mousePos.X;
            float moveY = moveMousePoint.Y - mousePos.Y;

            if (moveX * moveX + moveY * moveY < filter * filter)
            {
                return;
            }

            drawer.MouseMoveSelect(mousePos);

            //スクロール等で使うためにキャッシュ
            moveMousePoint = mousePos;

            //選択範囲の決定とinvalidiate

            //

            Invalidate();
        }else if (barDown)
        {
            Vector2 mousePos = new Vector2(e.X / GlobalUseful.dpiScaleX, (e.Y / GlobalUseful.dpiScaleY));
            float moveY = moveMousePoint.Y - mousePos.Y;
            if (moveY * moveY < filter * filter)
            {
                return;
            }
            LogChecker.Clear();


            //基準位置を変更してlayoutArrayの再構築
            drawer.ScrollBarMove(mousePos.Y);

            //caret表示位置の更新
            //drawer.RequestUpdataPosition();

            Invalidate();

        }



    }

    /*
    private bool CheckMouseClick(Point location)
    {
        int tempX = mousePoint.X - location.X;
        int tempY = mousePoint.Y - location.Y;
        int temp = tempX * tempX + tempY * tempY;


        return temp < 9;
    }
    */
}





