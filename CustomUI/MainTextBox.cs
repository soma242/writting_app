using System;
using System.Collections.Generic;
using System.Text;

namespace writting_app.CustomUI;

//後々長文エディタ用にControlを作成するが一旦Test用に標準TextBoxを流用
//stringを都度再生成しておりパフォーマンスがとても悪いはず
//できればPieceTableの形式で作成
/*
public class MainTextBox
{

}
*/


public class TestMainTextBox : TextBox  
{
    public TestMainTextBox()
    {
        Multiline = true;
        ScrollBars = ScrollBars.Vertical;
        WordWrap = true;
    }
}
