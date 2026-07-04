

using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipelines;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static System.Net.Mime.MediaTypeNames;

namespace writting_app.IBufferWriter;
//StreamPipeWriter
//と
//MemoryPack
//ReusableLinkedArrayBufferWriter 
//を参考にした

//Memoryの利点
//ref structじゃないのでフィールドに保持可能でasyncを抜けられる

//必要な要件
//fileStream書き込みだと


//とりあえず単純なcharの書き込みでPipeWriter利用より2倍くらい早かった

public class FileWriteBufferWriter : System.Buffers.IBufferWriter<byte>, IDisposable
{
    const int InitialBufferSize = 262144;

    static readonly byte[] noUseFirstBufferSentinel = new byte[0];

    List<BufferSegment<byte>> buffers; // add freezed buffer.

    //小さい呼び出しで都度ArrayPoolから確保しないための配列
    //大きい呼び出しのみで使うつもりなので無視する
    //byte[] firstBuffer; // cache firstBuffer to avoid call ArrayPool.Rent/Return
    //int firstBufferWritten;

    //現在の(Hotな)buffer
    BufferSegment<byte> current;
    int nextBufferSize;

    int totalWritten;

    public int TotalWritten => totalWritten;



    public FileStream InnerStream { get; }

    public FileWriteBufferWriter(FileStream fs)
    {


        InnerStream = fs;
        //_minimumBufferSize = options.MinimumBufferSize;
        //options.PoolがSharedの場合はnullにしておく
        //Shared固定で使うつもりなので一旦無視する
        //_pool = options.Pool == MemoryPool<byte>.Shared ? null : options.Pool;
        //_maxPooledBufferSize = _pool?.MaxBufferSize ?? -1;
        //終了時にfsをDisposeするかどうか。usingで呼び出すので一旦無視する
        //_leaveOpen = options.LeaveOpen;

        this.buffers = new List<BufferSegment<byte>>();

        //this.firstBufferWritten = 0;
        current = new BufferSegment<byte>(InitialBufferSize);
        nextBufferSize = MathEx.NewArrayCapacity(nextBufferSize);
        this.totalWritten = 0;
    }

    public void StoreData(Span<byte> data)
    {
        int length = data.Length;
        var target = GetSpan(length);
        data.CopyTo(target);
        Advance(length);
    }

    public Memory<byte> GetMemory(int sizeHint = 0)
    {
        // MemoryPack don't use GetMemory.
        throw new NotSupportedException();
    }

    //copy対象のspanを返す
    public Span<byte> GetSpan(int sizeHint = 0)
    {
        //小さい場合にfirstBufferを用いて安く済ませるため
        /*
        if (current.IsNull)
        {
            // use firstBuffer
            var free = firstBuffer.Length - firstBufferWritten;
            if (free != 0 && sizeHint <= free)
            {
                return firstBuffer.AsSpan(firstBufferWritten);
            }
        }
        */

        //今のsegmentから空いている部分のspanを切り取ってサイズが足りているならそのまま渡す
        var buffer = current.FreeBuffer;
        if (buffer.Length > sizeHint)
        {
            return buffer;
        }


        BufferSegment<byte> next;
        if (sizeHint <= nextBufferSize)
        {
            next = new BufferSegment<byte>(nextBufferSize);
            nextBufferSize = MathEx.NewArrayCapacity(nextBufferSize);
        }
        else
        {
            next = new BufferSegment<byte>(sizeHint);
        }

        //この時点でcurrentではサイズが足りていないことがわかっている
        //currentに少しでも書き込まれていたらlistに追加しておく
        // => 書かれていないなら返ってもらう
        if (current.WrittenCount != 0)
        {
            buffers.Add(current);
        }
        //一応追加した。 元コードだと何も書かれていないcurrentが放置されてそうに見えた
        else
        {
            current.Clear();
        }
        current = next;
        return next.FreeBuffer;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Advance(int count)
    {

        current.Advance(count);
        totalWritten += count;
    }

    public async ValueTask WriteToAndResetAsync()
    {
        if (totalWritten == 0) return;



        if (buffers.Count > 0)
        {
            //spanにするとawaitを超えられない
            foreach (var item in buffers)
            {
                //  ConfigureAwait(false)   =>  呼び出し元のタスクと指定されたブール値をラップする構造体 ( ) を返す
                await InnerStream.WriteAsync(item.WrittenMemory).ConfigureAwait(false);
                //内部bufferのreturn
                item.Clear(); // reset
            }
        }

        //現在書き込み中でbuffersに追加されていない
        if (!current.IsNull)
        {
            await InnerStream.WriteAsync(current.WrittenMemory).ConfigureAwait(false);
            current.Clear();
        }

        buffers.Clear();
        Dispose();

    }



    public void Dispose()
    {
        //InnereStreamは生成もとでusingを使ってDisposeを予約される。
        buffers = null;
    }
}


internal struct BufferSegment<T>
    where T : struct
{
    //実配列
    T[] buffer;
    //次に書き込む先頭
    int written;

    public bool IsNull => buffer is null;

    public int WrittenCount => written;
    public Span<T> WrittenBuffer => buffer.AsSpan(0, written);
    public Memory<T> WrittenMemory => buffer.AsMemory(0, written);

    //MemoryExtentionでこのarray自体を渡してspan生成
    //intを引数に指定された位置を開始位置
    public Span<T> FreeBuffer => buffer.AsSpan(written);

    public BufferSegment(int size)
    {
        buffer = ArrayPool<T>.Shared.Rent(size);
        written = 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Advance(int count)
    {
        written += count;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Clear()
    {
        if (buffer != null)
        {
            ArrayPool<T>.Shared.Return(buffer);
        }
        buffer = null!;
        written = 0;
    }
}

internal static class MathEx
{
    const int ArrayMexLength = 0x7FFFFFC7;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static int NewArrayCapacity(int size)
    {
        var newSize = unchecked(size * 2);
        if ((uint)newSize > ArrayMexLength)
        {
            newSize = ArrayMexLength;
        }
        return newSize;
    }
}