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
    private IScreenData screenData;


    private PieceTable table;
    private TextLayoutArray layoutArray;

    private IDWriteTextLayout conversionLayout;

    //バックグラウンドでの非同期処理の実行中に不整合を起こさないために編集を禁止する。
    //非同期処理中は専用のlayoutを画面上に表示
    //1のとき処理中
    private int awaiting;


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

    public IDWriteTextLayout pathLayout { get; private set; }


    //現在のキャッシュ
    ////操作位置に関係する値
    private int currentLine;
    //現在の行内の最初のpiece
    private int firstPiece;

    //0行目の行頭が選択位置の場合は-1
    private int currentPiece;



    //範囲選択の実行中かのbool。
    //paintのタイミングで、塗りつぶしを行うか確認するために使うかも。 別のboolにわけるかも
    public bool rangeSelecting { get; private set; } = false;

    //選択開始位置と終了位置を保持し、
    private SelectPointHolder selectRange;



    private TempAllocateList<Piece> PieceList => table.pieceList;
    private TempAllocateList<int> LineData => table.lineData;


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
    private ID2D1SolidColorBrush? _scrollBrush => renderData.scrollBrush;

    private const float maxHeightF = 2048f;
    private const int maxHeight = 2048;
    private DirectRender renderData;


    //private FontSetting fontMatch;

    /// <summary>
    /// 
    /// </summary>
    /// 


    private CancellationTokenSource? currentCts;

    public PieceTableDrawer()
    {


        table = new PieceTable();
        //fontMatch = screenSetting.fontSetting;


        layoutArray = new TextLayoutArray(64, table);


        selecting = false;
        rangeSelecting = false;
        awaiting = 0;

        //引数いらない部分
        firstPiece = 0;
        currentLine = 0;
        currentPiece = -1;

        selectRange = new SelectPointHolder();

        //test
        //tableのほうでやっている
        //table.pieceList.Add(new Piece());

    }

    //必要要素の生成だけ実行。PTTBにセットしてから処理を行う
    public PieceTableDrawer(string path)
    {
        table = new PieceTable();


        layoutArray = new TextLayoutArray(64, table);


        selecting = false;
        rangeSelecting = false;
        awaiting = 0;

        //引数いらない部分
        firstPiece = 0;
        currentLine = 0;
        currentPiece = -1;

        selectRange = new SelectPointHolder();

        pathLayout = GlobalDrawerCollection.CreatePathLayoutRequest(path);


    }


    public void SetScreen(IScreenData screenData)
    {
        this.screenData = screenData;

        //  renderDataの更新
        SetRenderData(screenData.renderData);

        //  fontと横幅の更新
        layoutArray.Initialize(screenData.fontSetting, screenData.widthF);

        //  縦幅の更新
        if (layoutArray.SetScreenHeight(screenData.height, out RebuildRange expandRange))
        {
            //再構築する最初の行のfirstPiece
            int firstPieceIndex = GetFirstPiece(expandRange.start);
            int targetLayout = expandRange.start - layoutArray.GetUpperLineIndex();

            var span = table.lineData.AsSliceSpan(expandRange.start, expandRange.length);


            foreach (int line in span)
            {
                var content = table.GetLineSpanFromPiece(firstPieceIndex, line);
                layoutArray.RebuildTextLayoutWithoutDispose(new(targetLayout), content);

                targetLayout++;
                firstPieceIndex += line;
            }
        }


        //layoutArrayの後
        //RequestUpdataPosition();
    }


    



    //fontの変更反映
    //後でつなげる
    public void ChangeFont()
    {

        layoutArray.SetFontSetting(screenData.fontSetting);

        //  fontの変更で一行当たりの高さも変更されるので
        //  縦幅の更新
        if (layoutArray.SetScreenHeight(screenData.height, out RebuildRange expandRange))
        {
            //再構築する最初の行のfirstPiece
            int firstPieceIndex = GetFirstPiece(expandRange.start);
            int targetLayout = expandRange.start - layoutArray.GetUpperLineIndex();

            var span = table.lineData.AsSliceSpan(expandRange.start, expandRange.length);


            foreach (int line in span)
            {
                var content = table.GetLineSpanFromPiece(firstPieceIndex, line);
                layoutArray.RebuildTextLayoutWithoutDispose(new(targetLayout), content);

                targetLayout++;
                firstPieceIndex += line;
            }
        }

        RequestUpdataPosition();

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
                    screenData.fontSetting.textFormat,
                    maxWidth - caretRect.X,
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

    public void SetWidthF()
    {
        layoutArray.SetMaxWidth(screenData.widthF);
    }

    public void SetHeight(int height)
    {
        if(layoutArray.SetScreenHeight(height, out RebuildRange expandRange))
        {
            //再構築する最初の行のfirstPiece
            int firstPieceIndex = GetFirstPiece(expandRange.start);
            int targetLayout = expandRange.start - layoutArray.GetUpperLineIndex();

            var span = table.lineData.AsSliceSpan(expandRange.start, expandRange.length);


            foreach (int line in span)
            {
                var content = table.GetLineSpanFromPiece(firstPieceIndex, line);
                layoutArray.RebuildTextLayoutWithoutDispose(new(targetLayout), content);

                targetLayout++;
                firstPieceIndex += line;
            }
        }
    }

    /*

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
                layoutArray.RebuildTextLayout(new(lauoutIndex + i), content);
                firstPieceIndex += lineSpan[i];
            }
            
        }


    }
    */

    public void SetRangeSelecting(bool rangeSelecting)
    {
        this.rangeSelecting = rangeSelecting;
    }

    public float virtualSumHeight => layoutArray.GetVirtualHeight();



    //マウスホイールによる移動

    public bool MoveDownChecker(float layoutsOrigin, out float offset)
    {
        offset = 0f;
        lock (layoutArray.gate)
        {
            if (layoutArray.CheckMoveDown(layoutsOrigin, out int layoutCount, out float sumHeight))
            {
                //基準要素の最下位置が画面外にある。
                // disposeするべき要素の数とそれらの累積高さを獲得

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

                    layoutArray.RebuildTextLayoutWithoutDispose(new(layoutIndex + i), content);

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

    public bool MoveUpChecker(float layoutsOrigin, out float sumHeight)
    {
        sumHeight = 0f;

        lock (layoutArray.gate)
        {
           
            if (layoutsOrigin > 0)
            {
                //  基準layoutの最上位置が画面最上位置より下にある。
                //  => 上に新たなlayoutを生成する必要がある。

                LogChecker.WriteLog("_OnMoveUpChecker");


                //現在の最上要素の行index
                int lineIndex = layoutArray.standard_index;
                //その最初のpiece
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


                } while (layoutsOrigin - sumHeight > 0);

                //LogChecker.Clear();
                LogChecker.WriteLog("count" + count);
                LogChecker.WriteLog("_stackSize" + layoutArray.stackSize);

                //countをもとにDispose、拡張、生成したlayoutのsetを実行。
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

    public void SaveRequest()
    {
        

        if (Interlocked.CompareExchange(ref awaiting, 1, 0) == 0)
        {
            //awaitingの値が0であり、1に変更した。

            /*
            if (!selecting)
            {
                selecting = true;
                charIndex = GetCharIndex_NotSelecting();

            }
            */

            var wrapper = new TrackTask(table.SaveOnly(), FinishAsync);
            GlobalTaskTracker.tracker.Track(wrapper, "test");



        }
        //データをファイルに保存
        // 一時保存用のファイルに保存を実行。成功したら置き換え

        // awaitingの変更があるのでできればActionはdrawerから。
        // awaitingの変更
        //  関連する構造を確認して必要なら選択行と選択文字数からpiece位置の再取得。

    }



    private void FinishAsync()
    {

        awaiting = 0;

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
