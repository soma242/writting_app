using System;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection.Metadata;
using System.Text;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using writting_app.DirectWrite;
using writting_app.GlobalClass;
using writting_app.MyPieceTable;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{
    ScreenSetting screenSetting;

    private PieceTable table;
    private TextLayoutArray layoutArray;

    private IDWriteTextLayout conversionLayout;


    //現在のキャッシュ
    ////操作位置に関係する値
    private int currentLine;
    //現在の行内の最初のpiece
    private int firstPiece;

    private int currentPiece;
    //pieceがさしているcharの何番目か
    //private int currentPiecePos;

    public int lineCount => table.lineCount;




    /// <summary>
    /// DirectWrite
    /// </summary>
    //ControlのHandleに紐づけているので
    //textBoxで保持してResizeに対応させる
    private ID2D1HwndRenderTarget? _renderTarget => renderData.renderTarget;
    //RenderTargetから生成しているので寿命を合わせる
    private ID2D1SolidColorBrush? _brush => renderData.brush;

    private float widthF;
    private const float maxHeightF = 2048f;
    private const int maxHeight = 2048;
    private DirectRender renderData;

    /// <summary>
    /// 
    /// </summary>
    /// 


    private CancellationTokenSource? currentCts;

    public PieceTableDrawer(ScreenSetting screenSetting)
    {
        this.screenSetting = screenSetting;


        table = screenSetting.GetPieceTable();
        layoutArray = new TextLayoutArray(64, screenSetting);


        //引数いらない部分
        currentLine = 0;
        currentPiece = 0;

        //test
        //tableのほうでやっている
        //table.pieceList.Add(new Piece());

    }

    


    public void BuildTextLayouts(Size size)
    {
        //最後の行の最後の文字の後ろを対象に取る
        layoutArray.TextLayoutsBuild(table, size);
        currentLine = table.lineCount - 1;

        //一つもなければ-1から
        currentPiece = table.pieceList.Count - 1;
        firstPiece = currentPiece - table.lineData[currentLine] + 1;
    }

    public void ChangeFont(float widthF)
    {
        layoutArray.ChangeFontRebuild(widthF);
    }



    public void Dispose()
    {
        currentCts?.Dispose();
    }


    public Vector2 GetInnerPoint()
    {


        //操作位置に対応するTextLayoutのindexを取得。
        //描画範囲までの要素数がわかっている。

        //これだと、操作位置の行が描画範囲外になったときにindex外に出てしまう
        int textLayoutIndex = currentLine - layoutArray.GetUpperLineIndex();

        //int pieceの数

        int count;
        if (firstPiece == currentPiece)
        {
            count = table.pieceList[firstPiece].length;
        }
        else
        {
            var pieces = table.pieceList.AsSliceSpan(firstPiece, currentPiece - firstPiece);
            count = 0;
            foreach (var piece in pieces)
            {
                count += piece.length;
            }
        }


        return layoutArray.GetRectPoint(textLayoutIndex, (uint)count);

    }




    //IME変換中のテキストを格納するTextLayout
    public void ChangeConversionLayout(Span<char> content, float maxWidth)
    {


        conversionLayout?.Dispose();
        unsafe
        {
            fixed (char* p = content)
            {
                conversionLayout = GlobalDirectWriteFactory.dwFactory_AllowSpan.CreateTextLayout(
                    p,
                    (uint)content.Length,
                    screenSetting.fontSetting.textFormat,
                    maxWidth,
                    maxHeight
                );
            }
        }
        conversionLayout.SetUnderline(true, new TextRange(0, (uint)content.Length));
    }

    public void ResetConversionLayout()
    {
        conversionLayout?.Dispose();
        conversionLayout = null;
    }

    //操作位置の変更時のキャッシュ更新
    /*
    public int GetLineFirstPieceIndex(int line)
    {

        int count = currentLine - line;
        //操作箇所と近いほうが呼ばれやすいのでそっちで初期化
        int pieceIndex = firstPiece;
        //現在の選択行の行番号がcurrentLine(現在操作箇所に選択されている行)との距離より小さいならそっちで計算する。
        //ifの中では渡された行の最初のpieceを確認しているだけ
        if (count <= line)
        {
            pieceIndex = 0;
            var span = table.lineData.AsSliceSpanFromFirst(line);
            foreach (var item in span)
            {
                pieceIndex += item;
            }
        }
        else
        {
            if (count < 0)
            {
                //渡された行から現在選択している行まで
                var foreSpan = table.lineData.MustLockAsSliceSpan(line, count - 1);
                foreach (var item in foreSpan)
                {
                    pieceIndex -= item;
                }
            }
            else if (count > 0)
            {
                var afterSpan = table.lineData.MustLockAsSliceSpan(currentLine, count - 1);
                foreach (var item in afterSpan)
                {
                    pieceIndex += item;
                }
            }
        }


        return pieceIndex;
    }
    */

    public float GetCurrentLayoutOrigin()
    {
        int textLayoutIndex = currentLine - layoutArray.GetUpperLineIndex();
        return layoutArray.GetLayoutOrigin(textLayoutIndex);
        //return layoutArray.cumulativeSumArray[textLayoutIndex];
    }

    public void SetRenderData(DirectRender renderData)
    {
        this.renderData = renderData;
    }

    public void SetWidthF(float widthF)
    {
        this.widthF = widthF;
    }

    public float virtualSumHeight => layoutArray.GetVirtualCount();
}
