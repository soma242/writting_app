using PublishStructure;
using SharpGen.Runtime;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Runtime.InteropServices;
using System.Text;
using Vortice.Direct2D1;
using Vortice.DirectWrite;
using static System.Net.Mime.MediaTypeNames;


namespace writting_app;

public static class GlobalDirectWriteFactory
{
    public static ID2D1Factory1 d2dFactory = D2D1.D2D1CreateFactory<ID2D1Factory1>(Vortice.Direct2D1.FactoryType.SingleThreaded);
    public static IDWriteFactory dwFactory = DWrite.DWriteCreateFactory<IDWriteFactory>(Vortice.DirectWrite.FactoryType.Shared);
    public static IDWriteFactory_AllowSpan dwFactory_AllowSpan =
        new IDWriteFactory_AllowSpan(dwFactory.NativePointer);

    public static char[] sharedCharArray = new char[' '];
    public static Span<char> blankSpan()
    {
        return new Span<char>(sharedCharArray,0,1);
    }



}






//内部的にポインタと長さで扱っているにも関わらずstringしか渡せないのは効率が悪い
//char[]の寿命を同期させてspanで渡すためにFactoryを更にラップしてspanを渡せるようにオーバーロードを作成。
// => base[18]のように番号で呼び出しているのでオープンソースのバージョン変化などで動かなくなる可能性あり。
// バグが起きたら元ソースコードを確認して番号変化ないか確認

//stringを引数に取っていない => ライフサイクルが問題になりやすいはず。
//使用するときは渡す配列のライフサイクルを気を付ける。

//内部Constructorはnintだけを受け取ってbaseに流している。 => 恐らく継承すれば内部的な処理はほとんど必要ない
//調べた限り、factoryはpointerを保持するラッパーらしい
//pointerを保持するdwFactoryから直接受け取って初期化、保持する。
public class IDWriteFactory_AllowSpan : IDWriteFactory
{
    public IDWriteGdiInterop GdiInterop => GetGdiInterop();


    public IDWriteFactory_AllowSpan(nint nativePtr)
    : base(nativePtr)
    {
    }

    public static explicit operator IDWriteFactory_AllowSpan(nint nativePtr)
    {
        if (nativePtr != IntPtr.Zero)
        {
            return new IDWriteFactory_AllowSpan(nativePtr);
        }

        return null;
    }

    internal unsafe IDWriteGdiInterop GetGdiInterop()
    {
        nint zero = IntPtr.Zero;
        Result result = ((delegate* unmanaged[Stdcall]<nint, void*, int>)base[17])(base.NativePointer, &zero);
        IDWriteGdiInterop result2 = ((zero != IntPtr.Zero) ? new IDWriteGdiInterop(zero) : null);
        result.CheckError();
        return result2;
    }

    public unsafe IDWriteTextLayout CreateTextLayout(char* ptr, uint length, IDWriteTextFormat textFormat, float maxWidth, float maxHeight)
    {
        //uint length = (uint)spanLength;
        nint zero = IntPtr.Zero;
        nint zero2 = IntPtr.Zero;
        zero = textFormat?.NativePointer ?? IntPtr.Zero;
        Result result;

        result = ((delegate* unmanaged[Stdcall]<nint, void*, uint, void*, float, float, void*, int>)base[18])(base.NativePointer, ptr, length, (void*)zero, maxWidth, maxHeight, &zero2);

        IDWriteTextLayout result2 = ((zero2 != IntPtr.Zero) ? new IDWriteTextLayout(zero2) : null);
        GC.KeepAlive(textFormat);
        result.CheckError();
        return result2;
    }
    public unsafe IDWriteTextLayout CreateTextLayout(Span<char> content, IDWriteTextFormat textFormat, float maxWidth, float maxHeight)
    {
        fixed (char* ptr = content)
        {
            return CreateTextLayout(ptr, (uint)content.Length, textFormat, maxWidth, maxHeight);
        }
    }



}







//拡張メソッドだとbaseに干渉できないのでダメ
//同じbaseを持つインスタンスを生成してそこを経由してresultを作成(力技)
//　=>結局外側なので意味がない
/*
public static class IDWriteTextLayout_Extention
{
    public static IDWriteFactory_AllowSpan extentionInstance = new IDWriteFactory_AllowSpan();

    public static unsafe IDWriteTextLayout CreateTextLayout(this IDWriteFactory dwFactory, char* ptr, int spanLength, IDWriteTextFormat textFormat, float maxWidth, float maxHeight)
    {
        uint length = (uint)spanLength;
        nint zero = IntPtr.Zero;
        nint zero2 = IntPtr.Zero;
        zero = textFormat?.NativePointer ?? IntPtr.Zero;
        Result result;

        result = extentionInstance.CreateResult(ptr, length, textFormat, maxWidth, maxHeight, zero, zero2);

        IDWriteTextLayout result2 = ((zero2 != IntPtr.Zero) ? new IDWriteTextLayout(zero2) : null);
        GC.KeepAlive(textFormat);
        result.CheckError();
        return result2;
    }
}
*/