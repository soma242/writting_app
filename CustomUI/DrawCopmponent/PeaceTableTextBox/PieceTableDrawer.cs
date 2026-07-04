using System;
using System.Buffers;
using System.Collections.Generic;
using System.Numerics;
using System.Reflection;
using System.Reflection.Metadata;
using System.Text;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using writting_app.DirectWrite;
using writting_app.GlobalClass;
using writting_app.MyPieceTable;
using static System.Windows.Forms.LinkLabel;

namespace writting_app.CustomUI.PeaceTableTextBox;

public partial class PieceTableDrawer
{
    ScreenSetting screenSetting;
    DrawerSetting drawerSetting;

    private PieceTable table;
    private TextLayoutArray layoutArray;

    private IDWriteTextLayout conversionLayout;


    //操作位置の変更中(操作位置を変更してからまだ操作をしていない)
    // => pieceやlineの分割(allocate)を行っていない。
    private bool selecting;

    //　行頭0文字目を操作位置にしていると、firstPieceの
    //private bool firstPieceSelecting;

    //行内部での位置（前に何文字あるか）
    //selecting中のみ扱う
    private int charIndex;

    //現在の選択位置。selectingをfalseにするタイミングでここに処理を入れる。
    //private SelectingPoint selectPoint;




    //現在のキャッシュ
    ////操作位置に関係する値
    private int currentLine;
    //現在の行内の最初のpiece
    private int firstPiece;

    private int currentPiece;
    //pieceがさしているcharの何番目か
    //private int currentPiecePos;


    //範囲選択の実行中かのbool。
    //paintのタイミングで、塗りつぶしを行うか確認するために使うかも。 別のboolにわけるかも
    public bool rangeSelecting { get; private set; } = false;

    //選択開始位置と終了位置を保持し、
    private SelectPointHolder selectRange;



    public int lineCount => table.lineCount;


    public int standardIndex => layoutArray.standard_index;

    /// <summary>
    /// DirectWrite
    /// </summary>
    //ControlのHandleに紐づけているので
    //textBoxで保持してResizeに対応させる
    private ID2D1HwndRenderTarget? _renderTarget => renderData.renderTarget;
    //RenderTargetから生成しているので寿命を合わせる
    private ID2D1SolidColorBrush? _brush => renderData.brush;
    private ID2D1SolidColorBrush? _backBrush => renderData.backBrush;
    private ID2D1SolidColorBrush? _selectBackBrush => renderData.selectBackBrush;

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


        table = new PieceTable();
        int drawerIndex = GlobalIndexList.GetDrawerIndex();
        drawerSetting = new DrawerSetting(drawerIndex, table);


        layoutArray = new TextLayoutArray(64, screenSetting, drawerSetting);


        selecting = false;

        //引数いらない部分
        currentLine = 0;
        currentPiece = 0;

        selectRange = new SelectPointHolder();

        //test
        //tableのほうでやっている
        //table.pieceList.Add(new Piece());

    }



    


    public void BuildTextLayouts(Size size)
    {
        //最後の行の最後の文字の後ろを対象に取る
        int standard = layoutArray.TextLayoutsBuild(table, size);
        int realLast = layoutArray.realLast;

        //最後の行
        currentLine = table.lineCount - 1;

        //一つもなければ-1から
        currentPiece = table.pieceList.Count - 1;
        //次の行の最初のpiece(仮想)から今の行のpiece数を引いた
        firstPiece = (currentPiece+1) - table.lineData[currentLine];

        int pieceIndex = 0;
        //standard => index 長さとして使えば一つ前まで

        //standardの行の最初のpieceIndexを演算
        //standardが0の場合は必要ない
        if (standard != 0) {
            var span = table.lineData.AsSliceSpanFromFirst(standard);
            foreach (var line in span)
            {
                pieceIndex += line;
            }

            LogChecker.WriteLog("pieceIndex; " + pieceIndex);
        }
        else if (table.pieceList.Count == 0)

        {
            //standardが0でかつ、pieceが0の場合
            layoutArray.RebuildTextLayout(0);
            return;


        }

        //必要な範囲の行を獲得
        //realLastの設定の時点で、lineDataのCountは考慮済み
        var lineSpan = table.lineData.AsSliceSpan(standard, realLast + 1);
        //LogChecker.Clear();
        //LogChecker.WriteLog(lineSpan.Length);
        for (int i = 0; i < lineSpan.Length; i++)
        {
            
            var content = table.GetLineSpanFromPiece(pieceIndex, lineSpan[i]);
            if (content.Length == 0)
            {
                layoutArray.RebuildTextLayout(i);
            }
            else
            {
                layoutArray.RebuildTextLayout(i, content);

            }
            pieceIndex += lineSpan[i] ;
            
        }




    }

    public void ChangeFont(float widthF, int height)
    {
        lock (layoutArray.gate)
        {
            int count = layoutArray.ChangeFontRebuild(widthF, height);
            if (count == 0)
            {
                return;
            }

            // 稼働のCheckしてない
            
            //TextLayoutの再生成

            int index = layoutArray.RealLastLineIndex() + 1;
            int firstPieceIndex = GetFirstPiece(index);

            var lineSpan = table.lineData.AsSliceSpan(index, count);
            for (int i = 0; i < count; i++)
            {
                var content = table.GetLineSpanFromPiece(firstPieceIndex, lineSpan[i]);

                layoutArray.RebuildTextLayout(index + i, content);
                firstPieceIndex += i;
            }
        }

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



    public void SetRenderData(DirectRender renderData)
    {
        this.renderData = renderData;
    }

    public void SetWidthF(float widthF)
    {
        layoutArray.SetMaxWidth(widthF);
    }

    public void SetHeight(int height)
    {
        lock (layoutArray.gate)
        {
            int count = layoutArray.SetHeight(height);
            if (count == 0)
            {
                //LogChecker.WriteLog("_emptySpanLength" + Span<char>.Empty.Length);

                return;
            }

            // 稼働のCheckしてない

            int lineIndex = layoutArray.RealLastLineIndex();//+1 ;
            //LogChecker.WriteLog("realLast+1" + index);
            //LogChecker.WriteLog("_count " +count);
            
            int firstPieceIndex = GetFirstPiece(lineIndex);

            int lauoutIndex = layoutArray.realLast - (count-1);

            var lineSpan = table.lineData.AsSliceSpan(lineIndex, count);
            for (int i = 0; i < count; i++)
            {
                var content = table.GetLineSpanFromPiece(firstPieceIndex, lineSpan[i]);

                //index+i
                layoutArray.RebuildTextLayout(lauoutIndex+i, content);
                firstPieceIndex += lineSpan[i];
            }
            
        }


    }

    public void SetRangeSelecting(bool rangeSelecting)
    {
        this.rangeSelecting = rangeSelecting;
    }

    public float virtualSumHeight => layoutArray.GetVirtualHeight();



    //マウスホイールによる移動

    public bool MoveDownChecker(float paintLayoutsOrigin, out float offset)
    {
        offset = 0f;
        lock (layoutArray.gate)
        {
            if (layoutArray.CheckMoveDown(paintLayoutsOrigin, out int layoutCount, out float sumHeight))
            {
                //trueの時点で、floatは0でない。
                offset = sumHeight;

                //layoutCountが0以下の場合
                //if (layoutCount <= 0)
                //    return true;


                //LineのIndex, LayoutArrayのIndexとは別
                int index = layoutArray.RealLastLineIndex() - (layoutCount-1);

                int firstPieceIndex = GetFirstPiece(index);

                //CheckのほうでDIsposeしないでこっちでrealLastを処理しないのでもいいかも

                //realLast内に入っている場合、RebuildTextLayout内で元の要素のDisposeを行ってしまう(二重Dispose)
                int layoutIndex = Math.Max(0, layoutArray.realLast - (layoutCount - 1));
                //追加を開始する要素より一つ前の要素にrealLastをset
                //layoutArray.realLast = layoutIndex - 1;


                var lineSpan = table.lineData.AsSliceSpan(index, layoutCount);

                LogChecker.WriteLog("realLast" + layoutArray.realLast);


                /*
                //下側の要素を追加する。
                for (int i = 0; i < layoutCount; i++)
                {
                    var content = table.GetLineSpanFromPiece(firstPieceIndex, lineSpan[i]);

                    //
                    LogChecker.WriteLog("layoutIndex"+(layoutIndex + i));
                    LogChecker.WriteLog("_after realLast"+layoutArray.realLast);
                    //

                    layoutArray.RebuildTextLayoutWithoutDispose(layoutIndex + i, content);

                    firstPieceIndex += lineSpan[i];
                }
                */
                int i = 0;
                foreach(var item in lineSpan)
                {
                    var content = table.GetLineSpanFromPiece(firstPieceIndex, item);

                    //
                    LogChecker.WriteLog("layoutIndex" + (layoutIndex + i));
                    LogChecker.WriteLog("_after realLast" + layoutArray.realLast);
                    //

                    layoutArray.RebuildTextLayoutWithoutDispose(layoutIndex + i, content);

                    firstPieceIndex += item;
                    i++;
                }

                return true;

            }
            else
            {
                return false;
            }
        }

    }

    public bool MoveUpChecker(float paintLayoutsOrigin, out float sumHeight)
    {
        sumHeight = 0f;

        lock (layoutArray.gate)
        {
            if (paintLayoutsOrigin > 0)
            {
                LogChecker.WriteLog("_OnMoveUpChecker");


                //現在の最上要素の行index
                int lineIndex = layoutArray.standard_index;
                int firstPieceIndex = GetFirstPiece(lineIndex);
                //- table.lineData[lineIndex];

                int count = 0;

                //indexが-の要素を要求しない。
                //
                do
                {
                    //index範囲外は処理しない
                    //PieceTableTextBox_Wndでindex0の場合の処理をしているのでここに入る時点で最初の一回は保証されているはず
                    if (lineIndex == 0)
                        break;

                    //ひとつ前の行にindexと最初のpieceを合わせる
                    lineIndex--;
                    firstPieceIndex -= table.lineData[lineIndex];

                    //指定ラインの文章構築
                    var content = table.GetLineSpanFromPiece(firstPieceIndex, table.lineData[lineIndex]);
                    if(content.Length == 0)
                    {
                        //空白の場合
                        sumHeight += layoutArray.GetBlankHeight();
                        layoutArray.WrapperPushStack();

                    }
                    else
                    {
                        //都度生成したWrapperを(論理)stackに入れて高さを計算
                        sumHeight += layoutArray.WrapperPushStack(content);
                    }

                    count++;


                } while (paintLayoutsOrigin - sumHeight > 0);

                //LogChecker.Clear();
                LogChecker.WriteLog("count" + count);
                LogChecker.WriteLog("_stackSize" + layoutArray.stackSize);

                layoutArray.MoveUp(count);

                LogChecker.WriteLog("lastIndex" + layoutArray.realLast);

                return true;
            }
            else
            {
                return false;
            }
        }


        
    }

    public void CheckArraySize()
    {
        LogChecker.WriteLog("CheckArraySize"+ layoutArray.realLast);
    }

    public void SaveText()
    {
        //mmfを開放
        //データをファイルに保存
    }



}


public class DrawerSetting
{

    public DrawerIndex drawerIndex { get; private set; }
    public PieceTable pieceTable { get; private set; }

    public int lineCount => pieceTable.lineCount;


    public DrawerSetting(int drawerIndex, PieceTable pieceTable)
    {
        this.drawerIndex = new DrawerIndex(drawerIndex);
        this.pieceTable = pieceTable;
    }


}

public readonly struct DrawerIndex : IEquatable<DrawerIndex>
{
    public readonly int index;

    public DrawerIndex(int index){
        this.index = index;
    }

    public bool Equals(DrawerIndex other) => other.index == index;

    public override int GetHashCode() => index.GetHashCode();

}
