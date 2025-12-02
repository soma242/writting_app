using System;
using System.Collections.Generic;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Text;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace writting_app;


//仮想メモリなので2GBを超えてはいけない
/*
public static class GlobalMappedMemoryFile
{
    private static MMF_Instance instance = new MMF_Instance();

    public static void InitializeMainScreen(string path) => instance.InstanceInitialize(path);

}
*/

public class MMF_Instance
{


    MemoryMappedFile? mmf;
    public MemoryMappedViewAccessor? accessor;
    //ポインタからMemoryを作るコンストラクタが存在しない
    //private Memory<char> pinMemory;

    private int accessorSize;

    public MMF_Instance()
    {

    }

    public void InstanceInitialize(string path)
    {
        accessor?.Dispose();
        mmf?.Dispose();

        accessorSize = (int)new FileInfo(path).Length;
        if(accessorSize < 0)
            return;
        

        mmf = MemoryMappedFile.CreateFromFile(path, FileMode.Open, "testMap");
        accessor = mmf.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
        //span生成の引数がintなのでファイル内のbyteの
        //2,147,483,647が上限 => この半分が文字数制限



        
    }

    public Span<char> GetCharSpan()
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


                