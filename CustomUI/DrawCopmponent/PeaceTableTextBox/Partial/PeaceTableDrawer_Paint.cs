using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{
    public void Paint(float layoutsOrigine)
    {

        //起点となる行のpiece数を確認する。
        //引数は後で変える
        //int pieceIndex = GetLineFirstPieceIndex(0);

        int upperIndex = layoutArray.GetUpperLineIndex();
        //float y = (float)upperIndex * virtualHeight;
        float y = layoutsOrigine;

        //読むだけかつ呼ばれるタイミングがわからないので一旦lockなし
        lock (layoutArray.gate)
        {

            var span = layoutArray.AsUsedSpan();
            //layoutArray.AsUsedSpan();
            foreach (var layout in span)
            {
                
                if (layout.layoutInstance is null)
                {
                    LogChecker.WriteLog("layoutInstance is null");
                    y += screenSetting.fontSetting.font.Size;
                    return;
                }
                
                //LogChecker.WriteLog("text Height: " + layout.GetHeight());
                
                _renderTarget.DrawTextLayout(new Vector2(4, y), layout.layoutInstance, _brush);
                y += layout.GetHeight();
            }
            //LogChecker.WriteLog("Paint Layout Count: " + span.Length);

        }
    }

    //Spanで渡しているので、invalidiateのサイズが呼び出しに必要な分だけ。基本はPaintで上書きされるので問題ないはず
    public void PaintConversion(Vector2 point)
    {
        if(conversionLayout is null)
        {
            return;
        }

        _renderTarget.DrawTextLayout(point, conversionLayout, _brush);

    }
}