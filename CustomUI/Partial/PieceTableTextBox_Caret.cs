using PublishStructure;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using writting_app.MessageInstance;

namespace writting_app.CustomUI;

public partial class PieceTableTextBox
{

    //Caret有効化
    private void SetCaret()
    {
        //LogChecker.Clear();
        LogChecker.WriteLog("SetCaret");
        //drawer.CheckArraySize();
        if (caretControl)
        {
            return;
        }
        else
        {
            caretControl = true;
            caretTimer.Start();
        }
    }

    //caret無効化
    private void ResetCaret()
    {
        //LogChecker.Clear();
        LogChecker.WriteLog("ResetCaret");
        if (caretControl)
        {
            caretControl = false;
            caretVisible = false;
            caretTimer.Stop();
            Invalidate();
        }
        else
        {
            return;
        }
    }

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


    }

    //Yのみ変更した際に使用
    private void ReflectionCaretRect_Origin()
    {
        float newCaretY = caretPos.Y + caretOffset;

        caretRect.Y = newCaretY;

        CheckCaretInnerPosition(newCaretY);

    }

    private void CheckCaretInnerPosition(float newCaretY)
    {
        //caretが画面内にあるかを確認する。
        // (0-caretの高さ)よりも上にある時、caretを非表示にする。
        // 画面サイズより下にある時、caretを非表示にする。
        LogChecker.WriteLog("carety: " + caretRect.Y);
        LogChecker.WriteLog(", Height: " + heightF);
        //rect(構造体)越しの呼び出しなので多少の無駄がある。そこそこ呼び出されるので一応floatで保持して使用
        //都度キャストしたくないのでheightFを用意して保持。
        if (!caretInner)
        {
            return;
        }
        else
        {
            if (newCaretY < -caretRect.Height || newCaretY > heightF)
            {
                ResetCaret();
            }
            else
            {
                SetCaret();
            }
        }


    }


    //Caretの動作はターゲットになっている時のみなので隔離
    private void CaretControlStart()
    {
        disposableCaretControl?.Dispose();

        //Pub位置
        //TextLayoutArray.GetControlLayoutOrigin(GetData),  
        disposableCaretControl = GlobalMessagePipe.GetSubscriber<ScreenIndex, CaretControl>().Subscribe(screenSetting.screenIndex, get =>
        {
            LogChecker.WriteLog("calledCaretControl" + get.on);
            if (get.on)
            {
                caretInner = true;
                SetCaret();
            }
            else
            {
                caretInner = false;
                ResetCaret();
            }
        });

        SetCaret();
    }
}
