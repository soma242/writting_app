using System;
using System.Collections.Generic;
using System.Text;
using Vortice.DirectWrite;

namespace writting_app;

public class GlobalFontSetting
{
    private static FontHolder instance = new FontHolder();

    public static FontSetting GetFont(int fontSize) => instance.GetFont(fontSize);
    public static FontSetting GetGeneralFont() => instance.GetGeneralFont();

    public static string fontName => instance.fontName;

    public static int indentSize = 20;


    public static Font testFont = instance.GetGeneralFont().font;

    
}

public class FontHolder
{
    public string fontName;
    public Dictionary<int, FontSetting> fonts = new Dictionary<int, FontSetting>();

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
    public FontSetting GetGeneralFont()
    {
        return fonts[generalSize];
    }


    public FontSetting GetFont(int fontSize)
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

        FontSetting fontSetting = new FontSetting(fontSize, fontName);
        fonts.Add(fontSize, fontSetting);
    }

    
    //font種類の変更は頻繁でもなく数も増えるわけでないのでClear => messagePipeで実装する
}


public class FontSetting
{
    public int fontSize;
    public Font font;
    public IDWriteTextFormat textFormat;

    public FontSetting(int fontSize, string fontText)
    {
        this.fontSize = fontSize;
        this.font = new Font(fontText, fontSize);
        textFormat = DWrite.DWriteCreateFactory<IDWriteFactory>(Vortice.DirectWrite.FactoryType.Shared)
            .CreateTextFormat(fontText, null, FontWeight.Normal, Vortice.DirectWrite.FontStyle.Normal, FontStretch.Normal, font.Size);

    }

    ~FontSetting() {
        textFormat?.Dispose();
        font?.Dispose();
    }

}