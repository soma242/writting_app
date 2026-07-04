using SharpGen.Runtime.Win32;
using System;
using System.Collections.Generic;
using System.IO.MemoryMappedFiles;
using System.IO.Pipelines;
using System.Runtime.InteropServices;
using System.Text;

using writting_app.IBufferWriter;


namespace writting_app.Test;



internal class TestMemoryMappedFile
{
    private string basePath; 
    private string instancePath;

    MemoryMappedFile? mmf;
    public MemoryMappedViewAccessor? accessor;
    private int accessorSize;

    public TestMemoryMappedFile()
    {
        basePath = Path.Combine(GlobalFilePath.docPath, """test/TestMMF""");
        instancePath = Path.Combine(basePath, "instance.txt");

        if (!File.Exists(instancePath))
        {
            //ファイルがなければ作成する。
            using (var fs = File.Create(instancePath))
            {
                //空のファイルを作成

            }
            FileWrite();

        }

        MMFCreate();
    }

    //byteとしてそのまま書き込んだところ外部からはbyteを文字列として呼んでいる
    private async Task FileWrite()
    {
        char[] testData = "あいうえお\nかきくけこ\nさしすせそ".ToCharArray();
        var charSpan = testData.AsSpan<char>();
        var span = MemoryMarshal.Cast<char, byte>(charSpan);

        using (var fs = File.OpenWrite(instancePath))
        {
            using(var writer = new FileWriteBufferWriter(fs))
            {
                writer.StoreData(span);
                await writer.WriteToAndResetAsync();
            }

        }

    }

    private void MMFCreate()
    {
        accessor?.Dispose();
        mmf?.Dispose();

        accessorSize = (int)new FileInfo(instancePath).Length;
        if (accessorSize < 0)
            return;


        mmf = MemoryMappedFile.CreateFromFile(instancePath, FileMode.Open, "testMap");
        accessor = mmf.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
        //mmf.Dispose();
    }

    public Span<char> ReadFile()
    {
        if (accessor is null)
            return null;

        //
        unsafe
        {
            byte* ptr = null;
            accessor.SafeMemoryMappedViewHandle.AcquirePointer(ref ptr);

            var span = new Span<byte>(ptr, accessorSize);
            var charSpan = MemoryMarshal.Cast<byte, char>(span);
            return charSpan;
        }
    }

}
