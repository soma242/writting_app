using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace writting_app.MyPieceTable;

public partial class TempAllocateList<T>
    where T : struct
{

    //新規に割り当てを行う場合
    public void AllocateSpan(Span<T> span)
    {
        int length = span.Length;
        if (length > 0)
        {
            //サイズが足りていることは前提(ArrayPoolで確保してから)で呼び出される


            var target = new Span<T>(_tempAllocate);
            //AggressiveInlining, Memmove
            span.CopyTo(target);
            //新規割り当てなので以前の数値は無視して今のを入れてしまえばいい
            _tempSize = length;

        }
    }


}
