using System;
using System.Collections.Generic;
using System.Text;
using writting_app.CustomUI;

namespace writting_app.MessageInstance;

public struct ChangeScreenFont
{

    public int size;
    public ChangeScreenFont(int size)
    {
        this.size = size; 
    }
}

/*
public struct ScreenMainTextMessage 
{
    public TestMainTextBox instance;
    public ScreenMainTextMessage(TestMainTextBox instance)
    {
        this.instance = instance;
    }
}
*/

public struct ScreenWidth
{
    public ScreenWidth(int width)
    {
        this.width = width;
    }
    public int width;
}

public struct TextLayoutHeightChange { }
public struct ReturnScreen { }