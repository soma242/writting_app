using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace writting_app.CustomUI;

public partial class PieceTableTextBox
{
    protected override void WndProc(ref Message m)
    {
        const int WM_SETFOCUS = 0x0007;
        const int WM_KILLFOCUS = 0x0008;

        switch (m.Msg)
        {
            //選択されたとき
            case WM_SETFOCUS:
                //SetCaret();
                caretTimer.Start();
                focusing = true;

                originalContext = ImmGetContext(this.Handle);
                ImmAssociateContext(this.Handle, originalContext);
                break;

            //選択が外れた時
            case WM_KILLFOCUS:
                //disposableCaretControl?.Dispose();
                caretTimer.Stop();
                focusing = false;
                caretVisible = false;
                Invalidate();


                //CommitImeComposition(this.Handle);

                break;
                /*
            case WM_IME_STARTCOMPOSITION:
                _isImeComposing = true;
                return;
                */

            case WM_IME_ENDCOMPOSITION:
                //_isImeComposing = false;
                drawer.ResetConversionLayout();
                return;

            //IME入力を受け取る
            case WM_IME_COMPOSITION:
                HandleComposition();
                return;

            //半角入力を受け取るために WM_CHAR　で WM_KEYDOWN以外のcharを扱う。
            //boolで処理
            case WM_CHAR:
                //Composition(IME)との重複入力を避ける
                if (compositionLength > 0)
                {
                    compositionLength--;
                    return;
                }
                char c = (char)m.WParam;
                if (char.IsControl(c))
                {
                    return;
                }
                drawer.AddChar(c);

                return;

            //control系の入力を処理する
            case WM_KEYDOWN:
                //Delete(charに割り当てられていない)
                if ((int)m.WParam == 0x2E)
                {
                    LogChecker.AddChara('d');
                    drawer.DeleteRequest();
                    Invalidate();
                    return;
                }

                //ctrl系の入力を処理
                Keys key = (Keys)m.WParam;
                bool ctrl = (Control.ModifierKeys & Keys.Control) != 0;

                if (ctrl)
                {
                    HandleControlKey(key);
                    return;
                }

                if (HandleKey(key))
                    return;


                char control = (char)m.WParam;
                if (!char.IsControl(control))
                    //break;
                    return;
                ControlKeyDown(control);
                return;

            //MouseWHEEL
            case WM_MOUSEWHEEL:
                if (!Focused)
                {
                    break;
                }
                LogChecker.Clear();
                //LogChecker.AddChara('w');
                int delta = (short)((m.WParam.ToInt64() >> 16) & 0xFFFF) / 120;
                float deltaY = -delta * wheelValue;

                drawer.RequestScroll(deltaY, mouseDown, moveMousePoint);
                Invalidate();
                //LogChecker.WriteLog(deltaY.ToString());
                //LogChecker.WriteLog(m.WParam.GetType().ToString());

                LogChecker.WriteLog($"__scrollY :{scrollY}, paintLayoutOrigin : {paintLayoutsOrigin}");

                break;

        }

        base.WndProc(ref m);
    }
}
