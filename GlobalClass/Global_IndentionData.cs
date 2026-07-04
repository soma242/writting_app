using System;
using System.Collections.Generic;
using System.Text;

namespace writting_app;

public static class Global_IndentionData
{

    public static Span<char> IndentionSpan
    {
        get
        {

            return IndentionContent.AsSpan<char>(0, 1);

        }
    }

    public static string indention_LineFeed_CarriageReturn = "\n\r";




    public static Span<char> SelectableIndentionSpan(IndentionType type)
    {
        switch (type)
        {
            // \n
            case IndentionType.LineFeed:
                return IndentionContent.AsSpan<char>(0, 1);
            case IndentionType.CarriageReturn:
                return IndentionContent.AsSpan<char>(1, 1);
            case IndentionType.LineFeed_CarriageReturn:
                return IndentionContent.AsSpan<char>(0, 2);
            default:
                return IndentionContent.AsSpan<char>(0, 1);


        }
    }


    internal static char[] IndentionContent = new char[2] { '\n', '\r' };


}




public enum IndentionType
{
    LineFeed = 0,
    CarriageReturn = 1,
    LineFeed_CarriageReturn = 2,
}