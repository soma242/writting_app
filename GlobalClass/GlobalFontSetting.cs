using System;
using System.Collections.Generic;
using System.Text;

namespace writting_app;

public class GlobalFontSetting
{
    private static FontHolder instance = new FontHolder();

    public static Font GetFont(int fontSize) => instance.GetFont(fontSize);
    public static Font GetGeneralFont() => instance.GetGeneralFont();

    public static int indentSize = 20;


    public static Font testFont = instance.GetGeneralFont();

    
}

public class FontHolder
{
    public string fontName;
    public Dictionary<int, System.Drawing.Font> fonts = new Dictionary<int, Font>();

    public int generalSize;

    public FontHolder()
    {
        fontName = "Meiryo";
        generalSize = 20;
        FontAdd(generalSize);
    }
    /*
    public void ChangeFontName(string fontName)
    {

    }
    */
    public Font GetGeneralFont()
    {
        return fonts[generalSize];
    }


    public Font GetFont(int fontSize)
    {
        if (fonts.ContainsKey(fontSize))
        {
            return fonts[fontSize];
        }
        else
        {
            FontAdd(fontSize);
            return fonts[fontSize];
        }
    }

    //fontが存在しない場合に内部から呼ばれるので判定必要うなし
    private void FontAdd(int fontSize)
    {

        Font font = new Font(fontName, fontSize);
        fonts.Add(fontSize, font);
    }
}
