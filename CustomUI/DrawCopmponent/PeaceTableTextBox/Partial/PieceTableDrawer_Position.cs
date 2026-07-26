using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using System.Timers;
using Vortice.Mathematics;
using writting_app.DirectWrite;
using writting_app.MessageInstance;


namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{

    private IScreenData screenData => screenSetting.screenData;


    private float scrollY;

    private float paintLayoutsOrigin
    {
        get { return -1f * scrollY; }
    }


    //floatx,y 
    //TextLayout内部での位置(基準点からの位置)と、TextLayoutの位置(左上の基準点)をそれぞれ保持して、変更があるたびに実際の位置を算出。
    //LayoutOrigin + LayoutInner = caretPos
    //Layout内部の位置
    private Vector2 caretPos_LayoutInner;
    //Layoutの位置
    private float caretPos_LayoutOrigin;
    //補正の乗らない位置
    private Vector2 caretPos;

    //caretと同じ場所から描画を開始するとめり込むので、Updateのタイミングで補正を入れる
    private const float caretOffset = 5f;

    //paintで実際に使用する
    private Rect caretRect = new Rect(4, 4, 2f, 20f);

    //caret表示が有効であるか
    //  caretがlayoutArray内部に存在するか否か
    //      =>内部にあるなら画面内部に存在するか否か確認。
    //      =>外部にあるなら確認は不要
    //  選択位置がtextLayoutArray内部に存在するlayoutであるかどうか。選択位置の所属するlayoutOriginを確認する際に変更が行われる。
    //      caretValidがfalseである間はcaretInnerPositionの変更は実行する必要がないはず
    private bool caretValid;
    //  caret表示位置が画面内部に存在するか否か
    private bool caretOuter;

    private bool caretDraw => caretValid && !caretOuter;


    //caretが属するLayoutの基準位置
    private void UpdateLayoutOriginPosition(float layoutOrigin)
    {
        caretPos_LayoutOrigin = layoutOrigin;
        caretPos.Y = caretPos_LayoutOrigin + caretPos_LayoutInner.Y + paintLayoutsOrigin;
        //caretRect.Y = caretPos.Y + caretOffset;
    }

    //caretのLayout内での位置
    private void UpdateLayoutInnerPosition(Vector2 layoutInner)
    {
        caretPos_LayoutInner = layoutInner;
        caretPos.Y = caretPos_LayoutOrigin + caretPos_LayoutInner.Y + paintLayoutsOrigin;
        caretPos.X = caretPos_LayoutInner.X + caretOffset;
        //caretRect.X = caretPos.X;
        //caretRect.Y = caretPos.Y + caretOffset;
    }


    //上のUpdateでcaretPosの変更を行ったあとにReflectionで反映を行う。
    //originとinnerを同時に変更した際に処理の重複を避けること、caretRect変更時のonoff切り替えのロジックを重複させないことを目的に実装。
    private void ReflectionCaretRect_Inner()
    {
        float newCaretY = caretPos.Y + caretOffset;

        //caret位置を合わせる
        caretRect.X = caretPos.X;
        caretRect.Y = newCaretY;


        CheckCaretInnerPosition(newCaretY);

        //caretController.Invalidate();


    }

    //Yのみ変更した際に使用
    private void ReflectionCaretRect_Origin()
    {
        float newCaretY = caretPos.Y + caretOffset;

        caretRect.Y = newCaretY;

        CheckCaretInnerPosition(newCaretY);

        //caretController.Invalidate();

    }


    private void CheckCaretInnerPosition(float newCaretY)
    {

        //caretが画面内にあるかを確認する。
        // (0-caretの高さ)よりも上にある時、caretを非表示にする。
        // 画面サイズより下にある時、caretを非表示にする。


        LogChecker.WriteLog("carety: " + caretRect.Y);
        LogChecker.WriteLog(", Height: " + screenData.heightF);


        if (!caretValid)
        {
            //そもそも描画範囲に存在しない
            return;
        }

        //内部でない場合にtrue
        caretOuter = newCaretY < 0 || newCaretY >= screenData.heightF;

        if (!caretOuter)
        {
            screenData.caretTimer.Start();
        }
        else
        {
            screenData.caretTimer.Stop();
        }
        //caretController.caretTimer.Start();

        //LogChecker.Clear();
        LogChecker.WriteLog($"{screenData.caretTimer.Enabled}");
    }





    //現在操作位置のoriginとinnerを読み取って反映。
    public void RequestUpdataPosition()
    {
        //変更をもとにcaret位置の反映
        if(!layoutArray.TryGetControlLayoutOrigin(layoutArray.ConvertIndex(currentLine), out float layoutOrigin))
        {
            //現在操作位置はlayout内部に存在しない。
            caretValid = false;
            return;
        }

        caretValid = true;

        UpdateLayoutOriginPosition(layoutOrigin);

        Vector2 newPoint = GetInnerPoint();
        UpdateLayoutInnerPosition(newPoint);

        //反映
        ReflectionCaretRect_Inner();

        //caretController.Invalidate();
    }

    //originのみ変更。
    public void RequestUpdataOrigin()
    {
        LayoutArrayIndex textLayoutIndex = layoutArray.ConvertIndex(currentLine);
        if ( ! layoutArray.TryGetControlLayoutOrigin(textLayoutIndex, out float layoutOrigin))
        {
            //現在操作位置はlayout内部に存在しない。
            caretValid = false;
            return;
        }

        caretValid = true;

        LogChecker.WriteLog($"caretRectY: {caretRect.Y}");

        UpdateLayoutOriginPosition(layoutOrigin);
        ReflectionCaretRect_Origin();
        LogChecker.WriteLog($"caretRectY: {caretRect.Y}");

    }


    //innerのみ変える
    public void RequestUpdataInner()
    {
        //if (!caretValid)
        //    return;

        UpdateLayoutInnerPosition(GetInnerPoint());
        ReflectionCaretRect_Inner();
    }



    ////scroll
    
    public void RequestScroll(float deltaY, bool mouseDown, Vector2 moveMouse)
    {
        //scrollの反映。


        if (awaiting == 1)
            return;

        //1行目より上にはいけない。
        if (standardIndex != 0)
        {
            scrollY += deltaY;
        }
        else
        {
            scrollY = MathF.Max(scrollY + deltaY, 0);
        }


        //deltaYは下側に回したときに + の値
        bool upWheel = deltaY < 0;

        if (upWheel)
        {
            //layoutが下側にずれた時。=> 上側に向かっているとき
            if (MoveUpChecker(paintLayoutsOrigin, out float offset))
            {
                scrollY += offset;
                //内部でlock
                //paintLayoutsOrigin = drawer.virtualSumHeight - scrollY;
            }
        }
        else
        {
            if (MoveDownChecker(paintLayoutsOrigin, out float offset))
            {
                //LogChecker.WriteLog("_offset:" + offset);
                scrollY -= offset;
                //内部でlock
                //paintLayoutsOrigin = drawer.virtualSumHeight - scrollY;
            }

        }

        //click継続中ならば
        if (mouseDown)
        {
            MouseMoveSelect(moveMouse);
        }

        RequestUpdataOrigin();
        LogChecker.WriteLog($"__scrollY :{scrollY}, paintLayoutOrigin : {paintLayoutsOrigin}, upWheel: {upWheel}");

    }


    ///Key移動
    
    public void UpKeyRequest()
    {
        if (awaiting == 1)
            return;

        int preStandard = GetStandardIndex();
        if (UpKey(out bool lineMoveUp))
        {
            //行内での行移動か行間移動が実行された。論理位置は既に更新済み
            //Layoutの移動なども既に行っている。

            //layoutArray基準でのlayoutの位置
            float layoutOrigin = GetCurrentLayoutOrigin();
            //layout内部での位置
            Vector2 pointUp = GetInnerPoint();


            if (lineMoveUp)
            {
                // 行間移動が実行された場合

                UpdateLayoutOriginPosition(layoutOrigin);

                if (preStandard != GetStandardIndex())
                {
                    //基準行が変化していたなら

                    //現在の基準行の最後の行が描画画面最上に表示される
                    float offset = GetStandardLayoutHeightWithoutLast();
                    scrollY = offset;
                }
            }
            else
            {
                // 論理行内部での行移動
                if (layoutOrigin + pointUp.Y + paintLayoutsOrigin < 0)
                {
                    //移動後の選択位置が
                    //論理行内での行移動を行って、かつ移動後の位置が画面内に表示されていない場合の移動。
                    //  paintLayoutsOrigin  =>  描画画面内のlayoutArrayの描画開始基準位置
                    //  layoutOrigin + pointUp.Y + paintLayoutsOrigin   =>  選択位置の描画画面基準での位置

                    //LogChecker.WriteLog($"___layoutOrigin: {layoutOrigin}, pointUpY: {pointUp.Y}, paintLayoutsOrigin: {paintLayoutsOrigin}");

                    // 以前の選択位置のyから移動後の選択位置のyを減算
                    float lineHeight = caretPos_LayoutInner.Y - pointUp.Y;
                    scrollY -= lineHeight;

                }
            }


            //Layout内部位置
            UpdateLayoutInnerPosition(pointUp);

            //反映
            ReflectionCaretRect_Inner();

        }

    }

    public void LeftKeyRequest()
    {
        if (awaiting == 1)
            return;
        LogChecker.WriteLog("_leftKey");

        bool lineMove = LeftKey();

        //ここは操作位置が一番最初のとき以外は通る
        //内部でcurrentLineを使用しているのでLeftKey()より先に動かせない。
        //行移動を行った場合に、layoutの生成より早く呼び出してしまうとinner位置が得られない。
        Vector2 point;

        //論理行の移動を行ったかどうか
        //  移動実行時は選択位置の移動のみを行う
        if (lineMove)
        {
            //行の移動を行った

            if (CheckUpLayout())
            {
                //もともとの行が基準行だった

                //layoutArrayの更新を行う
                float offset = UpdateUpLayout();
                //scrollY -= offset;
                //paintLayoutsOrigin = drawer.virtualSumHeight - scrollY;

                //新たに生成されたlayoutの最後の行を除いた高さをscrollYに代入
                scrollY = offset;
            }

            //caretのための処理
            //layoutArray基準での現在行の位置
            float layoutOrigin = GetCurrentLayoutOrigin();
            UpdateLayoutOriginPosition(layoutOrigin);

            point = GetInnerPoint();


        }
        else
        {
            //行移動を実行していない。

            float layoutOrigin = GetCurrentLayoutOrigin();
            point = GetInnerPoint();


            //行移動を実行しておらず、caretを画面外(上)に出した場合、新しい選択行を画面最上部に表示するように更新。

            if (layoutOrigin + point.Y + paintLayoutsOrigin < 0)
            {
                //移動後の選択位置が
                //論理行内での行移動を行って、移動後の位置が画面内に表示されていない場合の移動。

                // point => layout内での現在位置
                // 
                float lineHeight = caretPos_LayoutInner.Y - point.Y;
                scrollY -= lineHeight;

            }
        }








        UpdateLayoutInnerPosition(point);




        //反映
        ReflectionCaretRect_Inner();

        LogChecker.Clear();
        LogChecker.WriteLog($"currentPiece: {currentPiece}, firstPiece{firstPiece}");
        LogChecker.WriteLog($"currentLine: {currentLine}");



    }

    public void DownKeyRequest()
    {

        if (awaiting == 1)
            return;

        //次の選択位置のhitPointも行うので内部で済ませたほうが楽
        DownKey();

        //移動後に所属するlayoutの基準位置を獲得
        float layoutOrigin = GetCurrentLayoutOrigin();
        //移動後のlayout内部での位置を獲得
        Vector2 point = GetInnerPoint();

        //caretの左上位置
        float newY = layoutOrigin + point.Y + paintLayoutsOrigin;

        //LogChecker.Clear();
        //LogChecker.WriteLog($"newY:{newY}, height:{screenData.heightF}, caretHeight:{caretRect.Height}");


        if (newY + caretRect.Height > screenData.heightF)
        {
            //caret位置が画面外に出たなら
            //選択位置に画面表示を追従させる

            //正の値
            float offset = newY - caretPos.Y;
            scrollY += offset;


            //layoutの更新が必要なら実行。
            if (MoveDownChecker(paintLayoutsOrigin, out float layoutOffset))
            {
                //LogChecker.WriteLog("_offset:" + offset);
                scrollY -= layoutOffset;
                layoutOrigin -= layoutOffset;

            }
        }

        UpdateLayoutOriginPosition(layoutOrigin);
        UpdateLayoutInnerPosition(point);
        ReflectionCaretRect_Inner();

    }

    public void RigthKeyRequest()
    {

        if (awaiting == 1)
            return;

        //選択文字を次に移行。論理行の移動が生じたならば確認。
        //  RightKey return bool

        // left, upの場合とは違い、論理行移動、行内移動のどちらにおいてもcaretが画面外に出る可能性がある。
        // => 必ずcaretの位置を確認する必要がある。

        //
        //　scrollYを補正したタイミングでlayoutArrayの基準行が画面外になっている可能性がある。
        //  その場合はscroll処理と同様に対応を行う

        if (RightKey())
        {
            // 論理行の移動が生じた
            // 選択位置のアップデートは行われている。

            if (CheckDownLayout())
            {
                //移動前の選択行がrealLastであったなら

                //realLastを増加させるかデータを移動させて現在の選択行を生成

                //レイアウト変化による補正
                //  realLastを増加させた場合  =>  caret位置による補正は必要かもしれないがここではscrollYに触る必要はない
                //  Disposeを伴ってlayoutを移動させた場合   =>  
                //      最上要素をDispose。基本的には生じない(全ての論理行が単一行でも遊びをもって画面を埋められるように_sizeが決定される)
                //      =>　ややこしいうえに現状使わないので一旦放置。
                UpdateDownLayout();
            }

        }

        //生じるであろう位置移動は1行分
        //ここでの位置移動によってlayoutArrayの基準位置が上に移動するので基準要素が画面外に出る可能性がある。layoutの更新とは無関係に生じうる
        //　多分scroll処理を使いまわせる

        //必要なのは更新後のcaret位置が画面最下部より下にあるかという判定

        //移動後に所属するlayoutの基準位置を獲得
        float layoutOrigin = GetCurrentLayoutOrigin();
        //移動後のlayout内部での位置を獲得
        Vector2 point = GetInnerPoint();

        //caretの左上位置
        float newY = layoutOrigin + point.Y + paintLayoutsOrigin;


        if (newY + caretRect.Height > screenData.heightF)
        {
            //caret位置が画面外に出たなら
            //選択位置に画面表示を追従させる

            //正の値
            float offset = newY - caretPos.Y;
            scrollY += offset;


            //layoutの更新が必要なら実行。
            if (MoveDownChecker(paintLayoutsOrigin, out float layoutOffset))
            {
                //LogChecker.WriteLog("_offset:" + offset);
                scrollY -= layoutOffset;
                layoutOrigin -= layoutOffset;

            }
        }

        UpdateLayoutOriginPosition(layoutOrigin);
        UpdateLayoutInnerPosition(point);
        ReflectionCaretRect_Inner();

        LogChecker.WriteLog($"newY:{newY}, height:{screenData.heightF}");


    }




    //copy Paste

    public void PasteRequest()
    {
        if (PasteFromClipboard(out bool lineBreak))
        {
            if (lineBreak)
            {
                RequestUpdataPosition();
            }
            else
            {
                RequestUpdataInner();
            }

            DrawRangeOffset();

        }
    }

}



