using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace writting_app;



internal class ThrowHelper
{
    [DoesNotReturn]
    internal static void ThrowArgumentNotExistValue()
    {
        throw new ArgumentNullException(); 
    }




}
