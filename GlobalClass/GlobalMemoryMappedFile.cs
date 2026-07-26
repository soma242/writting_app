using System;
using System.Collections.Generic;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Text;
using writting_app.CustomUI.PeaceTableTextBox;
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


//  drawerの生成可否を判断して可能であればDictionaryに蓄える。

//  生成可否の判断はファイルのpathを用いて行う。
//      重複する生成は不可。すでに開かれている場合は表示切替あるいは最前表示で対応
//      ファイルが存在しない場合も不可。ここで判定を行うかは一旦考える。

//  
public static class GlobalPTDrawerAdmin
{
    private static Dictionary<string, DrawerIndex> DrawerSet;

    //重複確認
    public static bool CheckPath(string path)
    {
        return DrawerSet.TryGetValue(path, out _);
    }

    // ↑で確認後に追加。
    public static void AddDrawer(string path, DrawerIndex index)
    {
        DrawerSet.Add(path, index);
    }
}

public class MMF_Instance: IDisposable
{

    //内部でSafeMemoryMappedViewHandleを用いてGC時のDisposeを代替しているはず。GCに依存するので可能な限りDisposeするべき
    //private MemoryMappedFile? mmf;

    //内部処理(公式ソースコード)見たところ, UnmanagedMemoryAccessor(継承元)において_IsOpen(bool)をfalseにし、継承元にDispose()から呼ばれてview(MemoryMappedView )のDispose。
    //  view内部のDisposeでSafeMemoryMappedViewHandleのDispose。
    //  生成処理において、mmfから受け取ったものをそのまま使っているわけではなかったため、mmfのみをDisposeしたところ正常に働いたため、mmfのhandleをもとに生成したhandleを新たに使用している。
    public MemoryMappedViewAccessor? accessor;
    //ポインタからMemoryを作るコンストラクタが存在しない
    //private Memory<char> pinMemory;

    private int accessorSize;

    private string _path;

    public string Path => _path;

    public MMF_Instance(string path)
    {
        InstanceInitialize(path);
    }

    public void Dispose()
    {
        accessor?.Dispose();
    }

    public void ShutAccess()
    {
        accessor?.Dispose();
        _path = null;

    }

    public void ReloadAccess()
    {
        accessor?.Dispose();

        accessorSize = (int)new FileInfo(_path).Length;
        if (accessorSize < 0)
            return;


        var mmf = MemoryMappedFile.CreateFromFile(_path, FileMode.Open, mapName: null);
        accessor = mmf.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
        //span生成の引数がintなのでファイル内のbyteの
        //2,147,483,647が上限 => この半分が文字数制限

        mmf.Dispose();
    }

    public void InstanceInitialize(string path)
    {
        if (this._path == path && _path is not null)
            return;

        this._path = path;

        accessor?.Dispose();

        accessorSize = (int)new FileInfo(path).Length;
        if(accessorSize < 0)
            return;
        

        var mmf = MemoryMappedFile.CreateFromFile(path, FileMode.Open, mapName: null);
        accessor = mmf.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read);
        //span生成の引数がintなのでファイル内のbyteの
        //2,147,483,647が上限 => この半分が文字数制限

        mmf.Dispose();

        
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


                