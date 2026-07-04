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



    public bool rangeSelecting => drawer.rangeSelecting;


    //Control内のWndProcからの呼び出し
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            mouseDown = true;
            //mousePoint = e.Location;
            this.Capture = true;

            drawer.SetRangeSelecting(false);

            //click処理
            //範囲選択するときに開始位置がlayoutの外側に出ている可能性があるためここで移動処理をしておく
            Vector2 mousePos = new Vector2(e.X / GlobalUseful.dpiScaleX, (e.Y / GlobalUseful.dpiScaleY) - paintLayoutsOrigin);
            drawer.ClickSelectPoint(mousePos);

            //スクロール等で使うためにキャッシュ
            moveMousePoint = mousePos;

            //変更をもとにcaret位置の反映
            float layoutOrigin = drawer.GetCurrentLayoutOrigin();
            UpdateLayoutOriginPosition(layoutOrigin);

            Vector2 newPoint = drawer.GetInnerPoint();
            UpdateLayoutInnerPosition(newPoint);

            //反映
            ReflectionCaretRect_Inner();

            caretVisible = false;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (!mouseDown)
        {
            return;

        }

        mouseDown = false;
        this.Capture = false;


        if (rangeSelecting)
        {
            //操作位置の変更。範囲選択はこの後もShift+矢印で拡大縮小可能なので特別な処理はいらない。
            drawer.MouseUp();

            //変更をもとにcaret位置の反映
            float layoutOrigin = drawer.GetCurrentLayoutOrigin();
            UpdateLayoutOriginPosition(layoutOrigin);

            Vector2 newPoint = drawer.GetInnerPoint();
            UpdateLayoutInnerPosition(newPoint);

            //反映
            ReflectionCaretRect_Inner();

            caretVisible = true;
            Invalidate();

        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (!mouseDown)
            return;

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
        Vector2 mousePos = new Vector2(e.X / GlobalUseful.dpiScaleX, (e.Y / GlobalUseful.dpiScaleY) - paintLayoutsOrigin);
        drawer.MouseMoveSelect(mousePos);

        //スクロール等で使うためにキャッシュ
        moveMousePoint = mousePos;

        //選択範囲の決定とinvalidiate

        //

        Invalidate();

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





