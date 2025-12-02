using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace writting_app;

public partial class InputFileString : UserControl
{
    public string returnValue
    {
        get { return textBox1.Text; }
        //set { textBox1.Text = value; }
    }
    public InputFileString()
    {
        InitializeComponent();

        textBox1.KeyPress += textBox1_KeyPress;
    }

    //パフォーマンスあんまりよくないけど使用率低いのでとりあえず

    private void textBox1_KeyPress(object sender, KeyPressEventArgs e)
    {
        char c = e.KeyChar;



        // 禁止文字一覧

        if (GlobalFilePath.fileInvalid.Contains(c))
        {
            e.Handled = true; // 入力キャンセル
            System.Media.SystemSounds.Beep.Play(); // 任意：警告音
        }
    }
}
