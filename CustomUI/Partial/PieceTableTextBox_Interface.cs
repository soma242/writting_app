using System;
using System.Collections.Generic;
using System.Text;
using Vortice.Direct2D1;

namespace writting_app.CustomUI;

public partial class PieceTableTextBox: IScreenInstanse
{
    public Control view => this;
}


public interface IScreenData
{
    public System.Windows.Forms.Timer caretTimer { get; }

    public void Invalidate();

    //temp

    public int height { get; }

    public float heightF { get; }
    public float widthF { get; }

    public ID2D1HwndRenderTarget RenderTarget { get; }
    public ID2D1SolidColorBrush Brush { get; }
    public ID2D1SolidColorBrush BackBrush { get; }
    public ID2D1SolidColorBrush SelectBackBrush { get; }
    public ID2D1SolidColorBrush ScrollBrush { get; }


}
