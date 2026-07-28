using System;
using System.Collections.Generic;
using System.Text;

namespace writting_app;

internal static class GlobalSQLiteSupporter
{
    public static string pathIdentifier = ".wtxt";


    public static string GetFilePath(string pathName)
    {
        //実際にアクセスするファイルのpathを生成。
        string filePath = Path.Combine(GlobalFilePath.docPath, pathName, pathIdentifier);
        return filePath;
    }
}
