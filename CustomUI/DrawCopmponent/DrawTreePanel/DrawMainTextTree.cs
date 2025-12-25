

using PublishStructure;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

using writting_app;
using writting_app.MessageInstance;

namespace writting_app.CustomUI;

public class DrawMainTextTree: IDrawPanel
{

    private Size buttonSize;

    private const int indent = 20;

    public AlignmentData alignData { get; private set;  }



    public DrawMainTextTree(AlignmentData alignData)
    {
        this.alignData = alignData;

        buttonSize = new Size(0, alignData.fontHeight);
    }
    public void IDrawPanel(PaintEventArgs e)
    {
        //test
        //var pub = GlobalMessagePipe.GetPublisher<string>();
        //int test = 0;

        //TreePaintPanelからの座標(ここでも考慮すると二倍動く)
        Graphics g = e.Graphics;
        Rectangle limit = e.ClipRectangle;

        //これ（親からのscroll分の補正）を行うことでちらつきはかなり減った。恐らく複合問題
        limit.Offset(alignData.scrollPoint);

        //描画範囲の左上のY/ボタン一つの高さ
        //
        int start =　Math.Min(GlobalMainTextsCashes.mainTexts.Count -1, limit.Y /  buttonSize.Height);
        //描写される個数
        //intの割り算は切り捨てなのでインデックスに収まる範囲で一つ大きく
        //  fontSizeによっては画面下に引っかかる要素がかけることが多かったので+2に変更。
        int length =Math.Min(limit.Height / buttonSize.Height + 2, GlobalMainTextsCashes.mainTexts.Count -start );

        // pub.Publish(" start" + start + " length" + length + " Y" + limit.Y + " Height" + limit.Height);


        LogChecker.WriteLog("start :" + start + ", length: " + length);
        //描画要求分だけ切り取る
        var span = GlobalMainTextsCashes.mainTextsSpan.Slice(start, length);

        //初期位置合わせ
        int pointY = start * buttonSize.Height;



        //描写要求きた部分だけ計算できてるのを確認
        foreach( var mainText in span)
        {
            g.DrawRectangle(Pens.Black, new Rectangle(new Point(indent, pointY), buttonSize));
            TextRenderer.DrawText(g, mainText.text, alignData.font, new Point(indent, pointY), Color.Black);
            pointY += buttonSize.Height;
            //pub.Publish(" " + test);
            //test++;

        }



        //var pub = GlobalMessagePipe.GetPublisher<string>();
        //pub.Publish("" + location);
    }

    public void IButtonClick(MouseEventArgs e)
    {
        int index = e.Y / alignData.fontHeight;
        if (index > GlobalMainTextsCashes.mainTexts.Count -1)
            return;
        //var pub = GlobalMessagePipe.GetPublisher<int, ScreenMainTextMessage>();
        //pub.Publish(alignData.screenIndex, new MainTextBox());
    }

    public int IResizeHeight()
    {
        buttonSize.Height = alignData.fontHeight;
        int temp = alignData.fontHeight * GlobalMainTextsCashes.mainTexts.Count;
        return temp +5;
    }

    public void IResizeWidth(int width)
    {

        buttonSize.Width = width - indent;
    }

    public void IDisposeSubscribes() 
    {
    
    }
}
