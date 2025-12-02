using System;
using System.Collections.Generic;
using System.Text;

namespace writting_app.GlobalClass;


public static class StaticVariables
{
    //int => 21250要素超えるとLOHになる
    public static readonly int pieceListCapacity = 5000;
    public static readonly int lineDataCapacity = 4000;

    public static readonly int addDataCapacity = 9000;
    public static readonly int tempCharHolderCapacity = 80;

}