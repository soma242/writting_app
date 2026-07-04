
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


//PieceTableからのコピー処理を行う際にstringの組み立てを行うために作成。一つのstringとして出力を行う(最終的に全データの入る配列を要求する)ため、Fileの書き込み用ではない。

public class StringBufferWriter : System.Buffers.IBufferWriter<char>, IDisposable
{
    const int InitialBufferSize = 262144;

    static readonly byte[] noUseFirstBufferSentinel = new byte[0];

    List<BufferSegment<char>> buffers; // add freezed buffer.

    //小さい呼び出しで都度ArrayPoolから確保しないための配列
    //大きい呼び出しのみで使うつもりなので無視する
    //byte[] firstBuffer; // cache firstBuffer to avoid call ArrayPool.Rent/Return
    //int firstBufferWritten;

    //現在の(Hotな)buffer
    BufferSegment<char> current;
    int nextBufferSize;

    int totalWritten;

    public int TotalWritten => totalWritten;



    //public FileStream InnerStream { get; }

    public StringBufferWriter()
    {


        //_minimumBufferSize = options.MinimumBufferSize;
        //options.PoolがSharedの場合はnullにしておく
        //Shared固定で使うつもりなので一旦無視する
        //_pool = options.Pool == MemoryPool<byte>.Shared ? null : options.Pool;
        //_maxPooledBufferSize = _pool?.MaxBufferSize ?? -1;
        //終了時にfsをDisposeするかどうか。usingで呼び出すので一旦無視する
        //_leaveOpen = options.LeaveOpen;

        this.buffers = new List<BufferSegment<char>>();

        //this.firstBufferWritten = 0;
        current = new BufferSegment<char>(InitialBufferSize);
        nextBufferSize = MathEx.NewArrayCapacity(nextBufferSize);
        this.totalWritten = 0;
    }

    public void StoreData(Span<char> data)
    {
        int length = data.Length;
        var target = GetSpan(length);
        data.CopyTo(target);
        Advance(length);
    }

    public Memory<char> GetMemory(int sizeHint = 0)
    {
        // MemoryPack don't use GetMemory.
        throw new NotSupportedException();
    }

    public Span<char> GetSpan(int sizeHint = 0)
    {
        //小さい場合にfirstBufferを用いて安く済ませるための処理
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

        //今のsegmentからspanを切り取ってサイズが足りているならそのまま渡す
        var buffer = current.FreeBuffer;
        if (buffer.Length > sizeHint)
        {
            return buffer;
        }


        BufferSegment<char> next;
        if (sizeHint <= nextBufferSize)
        {
            next = new BufferSegment<char>(nextBufferSize);
            nextBufferSize = MathEx.NewArrayCapacity(nextBufferSize);
        }
        else
        {
            next = new BufferSegment<char>(sizeHint);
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

    public async Task<string> WriteToAndResetAsync()
    {
        if (totalWritten == 0) return string.Empty;


        var array = ArrayPool<char>.Shared.Rent(totalWritten);

        int done = 0;

        if (buffers.Count > 0)
        {
            //spanにするとawaitを超えられない
            foreach (var item in buffers)
            {
                var target = array.AsSpan<char>(done);
                var content = item.WrittenBuffer;
                content.CopyTo(target);
                //内部bufferのreturn
                item.Clear(); // reset
                done += content.Length;
            }
        }

        //現在書き込み中でbuffersに追加されていない
        if (!current.IsNull)
        {
            var target = array.AsSpan<char>(done);
            current.WrittenBuffer.CopyTo(target);
            current.Clear();
        }

        buffers.Clear();
        Dispose();

        var result = array.AsSpan<char>(0, totalWritten);
        return result.ToString();

    }

    /*
    public async Task<string> BuildString()
    {
        var result = await WriteToAndResetAsync();
        return result;
    }
    */


    public void Dispose()
    {
        buffers = null;
    }
}
