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
            switch (instance.type)
            {
                // \n
                case IndentionType.LineFeed:
                    return IndentionContent.AsSpan<char>(0,1);
                case IndentionType.CarriageReturn:
                    return IndentionContent.AsSpan<char>(1,1);
                case IndentionType.LineFeed_CarriageReturn:
                    return IndentionContent.AsSpan<char>(0,2);

            }
            return IndentionContent.AsSpan<char>(0, 1);

        }
    }

    public static string indention_LineFeed_CarriageReturn = "\n\r";


    internal static IndentionTypeHolder instance = new IndentionTypeHolder(IndentionType.LineFeed);

    public static void SetIndentionType(IndentionType type)
    {
        instance.type = type;
    }


    internal static char[] IndentionContent = new char[2] { '\n', '\r' };


}

public class IndentionTypeHolder
{
    public IndentionType type;
    public IndentionTypeHolder(IndentionType type)
    {
        this.type = type;
    }
}


public enum IndentionType
{
    LineFeed = 0,
    CarriageReturn = 1,
    LineFeed_CarriageReturn = 2,
}