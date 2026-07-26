using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;

namespace writting_app.MyPieceTable
{
    internal class ThrowHelper
    {
        [DoesNotReturn]
        internal static void ThrowArgumentOutOfRange_IndexMustBeLessException()
        {
            throw new ArgumentOutOfRangeException("indexOutOfRange");
        }

        [DoesNotReturn]
        internal static void ThrowArgumentNotAllocating()
        {
            throw new ArgumentOutOfRangeException("NotAllocating");
        }

        /*
        [DoesNotReturn]
        internal static void ThrowArgumentOutOfRange_IndexMustBeLessException(int index)
        {
            throw new ArgumentOutOfRangeException("indexOutOfRange: " + index);
        }
        */

    }
}
