using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using writting_app.MyPieceTable;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.StartPanel;

namespace writting_app.MyPieceTable;

public partial class PieceTable
{

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
    private void Dispose(bool disposing)
    {
        if (disposed)
            return;


        mmf?.Dispose();

        disposed = true;
    }


    private void ReadMMF()
    {
        //PieceTableを初期化


        //mmfからspan<char>を獲得
        var span = mmf.GetCharSpan();

        //spanをもとに'\n'を探索して'\n'を含まない範囲をPieceとして追加
        //  start(\nの次) -> end(\nの前)
        //  indentのpieceを追加
        //  対応するlineDataの値を2に

        //  * 1文字目([0]) が改行の可能性もあるので対応。
        int start = 0;
        int indentPos;

        
        // start == 0 から開始
        while (true)
        {
            var sliceSpan = span[start..];
            indentPos = sliceSpan.IndexOf('\n');

            if (indentPos == -1)
            {
                //これが最後のPiece
                pieceList.Add(new Piece(start, sliceSpan.Length, false));
                lineData.Add(1);
                break;
            }
            else if(indentPos == start)
            {
                //改行のみ
                pieceList.Add(new Piece(true));
                lineData.Add(1);
                start++;
            }
            else
            {
                //文章と改行
                pieceList.Add(new Piece(start, indentPos, false));
                pieceList.Add(new Piece(true));
                lineData.Add(2);
                start += indentPos + 1;
            }
        }

        /*
        var logPath = Path.Combine(basePath, "testLog.txt");

        if (!File.Exists(logPath))
        {
            //ファイルがなければ作成する。
            using (var fs = File.Create(logPath))
            {
                //空のファイルを作成

            }

        }

        using (var sw = new StreamWriter(logPath))
        {
            var logSpan = pieceList.AsSpan();

            foreach(var item in logSpan)
            {
                sw.WriteLine($"s:{item.start}, l:{item.length}, e:{item.edit}");
            }
        }
        */

        
    }

    public async void SaveOnly()
    {
        await SaveFile();
        //描画画面は保持されるので再読み込み
        ReadMMF();
    }

    private async Task SaveFile()
    {
        //mmfを開放
        mmf?.Dispose();

        using (var fs = new FileStream(mmf.Path,
             new FileStreamOptions
             {
                 Access = FileAccess.Write,
                 Mode = FileMode.Open,
                 Options = FileOptions.Asynchronous
             })) 
        { 

            using (var writer = new writting_app.IBufferWriter.FileWriteBufferWriter(fs))
            {
                var lineSpan = lineData.AsSpan();

                int start = 0;

                //全ての行
                foreach(var line in lineSpan)
                {
                    var pieceSpan = pieceList.AsSliceSpan(start, line);
                    foreach(var piece in pieceSpan)
                    {
                        Span<char> charSpan;
                        if (piece.edit)
                        {
                            charSpan = addData.AsSliceSpan(piece.start, piece.length);
                        }
                        else
                        {
                            charSpan = mmf.GetCharSpan().Slice(piece.start, piece.length);
                        }
                        var span = System.Runtime.InteropServices.MemoryMarshal.Cast<char, byte>(charSpan);
                        writer.StoreData(span);

                    }
                }

                await writer.WriteToAndResetAsync();
            }

        }

    }

    
}
