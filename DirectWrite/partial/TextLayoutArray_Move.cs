using System;
using System.Collections.Generic;
using System.Text;

namespace writting_app.DirectWrite;

public partial class TextLayoutArray
{

    private WrapperTextLayout[]? temp = null;
    private int tempLength = 0;

    public void ArrayControl(float layoutsOrigin)
    {
        if (MoveArray(layoutsOrigin, out bool up, out int count))
        {
            //上書きされて実体がなくなる部分のDisposeを行う。ここで漏れるとリークする。
            //realStart,realLastは　入るデータがないときに、要素の上書き(生成)をする必要をなくし、呼び出し回数を必要最小限にするための措置。
            //RealStart,realLastの外に出ているデータは、内側に移動されているはずなのでDisposeする必要はない。Disposeすると、二重Disposeになってしまうため、避ける。
            if (up)
            {
                var disposeSpan = new Span<WrapperTextLayout>(_array, realLast - count, count);
                foreach (var item in disposeSpan)
                {
                    item.Dispose();
                }

                Array.Copy(_array, 0, _array, count-1, _size - count);
            }


        }
        else
        {
            return;
        }
    }

    //Paintのタイミングにscrollが行われていた場合に呼ばれる関数から呼ばれる。
    internal bool MoveArray(float layoutsOrigin, out bool up, out int count)
    {
        //

        const float upperLimit = -5f;

        count = 0;

        //LayoutsOriginはいまのところマイナスの値。
        //upper => 基準要素の上端がある位置。0なら画面上端
        //lower => 基準要素の下端がある位置。
        float upper = standard_upper + layoutsOrigin;
        float lower = standard_lower + layoutsOrigin;
        if(upper < upperLimit)
        {
            //standardが画面内一番上の要素ではなくなった
            //上の要素の高さをupperから、引いていって
            int nextStandard = margineCapacity;

            //fontの高さとupperの数値から最大の要素数を計算して、arrayPoolから借りてくる



            up = true;

            var span = new Span<WrapperTextLayout>(_array, 0, margineCapacity);
            for (int i = span.Length - 1; i >= 0; i--)
            {
                var item = span[i];
                //一つ上の要素の高さを引く　=> 一つ上の要素の上端の位置
                upper -= item.GetHeight();
                count++;
                if (upper > upperLimit)
                    return true;
            }
            /*
            int 
            while(upper < upperLimit)
            {

                //upper -= margineCapacity
            }
            return;
            */
        }
        else if(lower > 0)
        {
            up = false;
        }
        up = true;
        return false;
    }

    


    //array内部要素のdisposeはクラス内で行う。
    //上書きの場合も必ず呼ぶこと

    //複数の手順を呼び出すので外側でlockをかけること
    /*
    public int MustLockMoveUpArray(int nextStandard)
    {

        //持ってくるlineが存在するか確認すること
        //nextStandard => 次の基準の要素番号。配列のmarginCapacity+1番目　=>　一番目の要素のindexが0より小さい場合確認
        int firstIndex = nextStandard - margineCapacity;
        if(firstIndex < 0)
        {
            realStart = -1 * firstIndex;
        }

        //nextStandard、画面上端との比較を再帰処理で行って算出したものをここに入れる

            //描写する要素を上の物に変更するので
            //下にある要素を削除して、上側に要素を追加する
            // => 元の基準要素は下に下がり、上側の要素を新しい基準要素に選ぶ

            //元の基準要素のほうがindexは大きい
            int length = standard_index - nextStandard;

            //基準の更新
            standard_index = nextStandard;
            //upper, lower

            float sumHeight = 0f;


            int temp = _size - length;

            var disposeSpan = new Span<WrapperTextLayout>(_array, temp, length);
            foreach (var wrapper in disposeSpan)
            {
                wrapper.Dispose();
            }

            //spanの場合testだと一応不整合は生じなかったが、array.Copyとそれほど性能が離れているわけでは無かったのでこっちを採用
            Array.Copy(_array, 0, _array, length, temp);

            //このあと上側の空いた部分に要素を追加

            //仮想化している要素がlengthだけ減る。
            //仮想化されていた要素がlengthだけ実体化される。
            //基準点は元の要素の上にあるので境界位置の値はどちらも小さくなっているはず

            //仮想化を解いた分だけvirtualHeightとの差分をスクロール位置に反映
            //TextLayoutの位置はPaintのタイミングで生成されるのでこっちでは触らないが、その分の補正はこのクラスで取得する。
            //高さだけでよい。

            //// 基準位置の補正
            // 仮想化を解いた => 増えた要素のHeight - virtualHeight 増える
            // 基準点の変更 => 変更後の基準点の下にある要素の　Height分減る

            //// 位置の補正
            // 増えた要素のHeight - virtualHeight 増える

            //lineDataとpieceTableから文章を生成してlengthの数だけ上の要素を生成する。
            return length;
        }
        //realStartUsingがtrueの場合に、realStartの値を減らして、0になったならfalseに変える
        public int MustLockMoveDownArray(int nextStandard)
        {
            if(realStartUsing)
        }

     */


}
