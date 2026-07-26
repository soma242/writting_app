using System;
using System.Collections.Generic;
using System.Text;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace writting_app.DirectWrite;

public partial class TextLayoutArray
{


    //realLastは下側の行が足りていない場合に使用される。

    //Scrollから呼ばれる
    //より下側の要素を表示する
    public bool CheckMoveDown(float layoutsOrigin, out int layoutCount, out float sumHeight)
    {


        //上側に移動 => 基準要素の下側が画面に映っているかを確認
        layoutCount = 0;
        sumHeight = 0f;

        //内部のTextLayoutが一つしか存在しないのなら、それだけを保持し続ける。
        //
        if (realLast == 0)
            return false;


        //layoutsOriginは負の値
        float lower = standard_lower + layoutsOrigin;

        //LogChecker.WriteLog("lower: " +lower);

        
        if (lower < 0)
        {
            //映っていないならば現在のstandardと必要分のTextLayoutをDisposeして下側に新しいものを生成
            // => 幾つ再生成する必要があるかを返す
            do
            {
                //全体入れ替えの場合の処理を追加するならLayoutCountを増やした後で確認


                //次の要素の高さを足す。 => 次の要素の下界をチェック
                //　layoutOriginから要素順に下側に表示されていく(y座標がマイナスに向かう)ので、引き算
                layoutCount++;
                lower += _array[layoutCount].GetHeight();

                if (layoutCount == realLast)
                    break;

            } while (lower < 0);



            var disposeSpan = new Span<WrapperTextLayout>(_array, 0, layoutCount);
            //LogChecker.WriteLog("layoutCount:" + layoutCount + "  ");
            foreach (var item in disposeSpan)
            {

                //要素を仮想化した際の差分
                sumHeight += item.GetHeight();// - virtualHeight;
                item.Dispose();
            }
            //realLastまでの長さ => realLast+1
            Array.Copy(_array, layoutCount, _array, 0, (realLast+1) - layoutCount);

            //standard_indexの位置への補正。これをもとにrealLastを確認するのでこの位置でいい
            standard_index += layoutCount;
            
            //standardの要素が変わったので実行
            //UpdateStandardLower();

            //realLastの要素に入れられる行がまだ存在しない。
            int remainLine = (standard_index + realLast) - (drawerSetting.lineCount-1);
            //LogChecker.WriteLog("_remainLine:" + remainLine);
            if (remainLine > 0)
            {
                
                realLast -= remainLine;
                layoutCount = Math.Max(0,layoutCount - remainLine);
                //LogChecker.WriteLog("_realLast:" + realLast);

            }


            return true;

        }
        else
        {
            //映っている　=> 問題ない
            return false;
        }


    }

    //Scrollから呼ばれる
    //より上側の要素をセットする。
    //tempStackの分だけデータをずらして挿入する
    public void MoveUp(int count)
    {
        if(count == 0) return;

        //countが_sizeより大きい場合(1Scrollで画面全体塗り替える)の処理(基本必要ない)については後で考える

        standard_index -= count;




        //可能であれば描画要素を増やす。
        int newLast = Math.Min(realLast + count, GetMaxSize() - 1);




        //ここでrealLastを用いるのでnewLastが必要
        int disposeLength = Math.Max(
            0,
            realLast + count - (GetMaxSize() - 1)
        );


        //現在のrealLast(含む)から、disposeLengthの分だけ前の要素をdispose
        if (disposeLength > 0)
        {

            var disposeSpan = new Span<WrapperTextLayout>(_array, realLast - (disposeLength - 1), disposeLength);
            foreach (var item in disposeSpan)
            {
                item.Dispose();
            }
        }

        //newLastを反映
        realLast = newLast;


        //count分の要素を上側に追加するのでその分ずらす
        Array.Copy(_array, 0, _array, count, (realLast + 1) - count);

        //内部でclearを行っている。
        var content = tempStack.PopAll();
        //後ろから順に全てを_arrayに移して
        var target = new Span<WrapperTextLayout>(_array, 0, count);

        content.CopyTo(target);


    }

    //操作位置移動に伴う位置の移動。
    public void MoveUpWithControl(int count)
    {
        if(count == 0) return;

        //countが_sizeより大きい場合(1Scrollで画面全体塗り替える)の処理(基本必要ない)については後で考える

        standard_index -= count;




        //可能であれば描画要素を増やす。
        int newLast = Math.Min(realLast + count, GetMaxSize() - 1);




        //ここでrealLastを用いるのでnewLastが必要
        int disposeLength = Math.Max(
            0,
            realLast + count - (GetMaxSize() - 1)
        );



        //現在のrealLast(含む)から、disposeLengthの分だけ前の要素をdispose
        if (disposeLength > 0)
        {

            var disposeSpan = new Span<WrapperTextLayout>(_array, realLast - (disposeLength - 1), disposeLength);
            foreach (var item in disposeSpan)
            {
                item.Dispose();
            }
        }

        //newLastを反映
        realLast = newLast;
        Array.Copy(_array, 0, _array, count, (realLast+1) - count);


    }

    public void MoveDownWithControl(int count)
    {
        if(count == 0) return;

        //Disposeと移動を必要とせずに格納できる数
        int free = GetMaxSize() - (realLast + 1);

        int insertCount = Math.Min(count, free);

        int newLast = realLast + insertCount;

        // 入りきらなかった数
        int disposeLength = count - insertCount;


        //可能であれば描画要素を増やす。
        //int newLast = Math.Min(realLast + count, _size - 1);




        //ここでrealLastを用いるのでnewLastが必要
        //int disposeLength = Math.Max(
        //    0,
        //    realLast + count - (_size - 1)
        //);

        //現在のrealLast(含む)から、disposeLengthの分だけ前の要素をdispose
        if (disposeLength > 0)
        {
            //下から上に移動する際に上書きされる要素をDispose
            var disposeSpan = new Span<WrapperTextLayout>(_array, 0, disposeLength);
            foreach (var item in disposeSpan)
            {
                item.Dispose();
            }
        }

        standard_index += disposeLength;

        //
        Array.Copy(_array, disposeLength, _array, 0, (realLast + 1) - disposeLength);


        realLast = newLast;

    }


    //改行時の移動
    //指定要素以下の要素を一つ後ろにずらす
    //操作位置+1(layoutを生成する位置)のindexを渡される
    public bool MoveWithLineBreak(int index)
    {
        // 0から(realLast-1)ではない場合
        //外でRebuild
        //if (!((uint)index < (uint)(realLast)))
         //   return false;

        if(index < 0)
        {
            standard_index++;
            return false;
        }
        else if(index > realLast)
        {
            return false;
        }


        if(realLast == GetMaxSize() - 1)
        {
            _array[realLast].Dispose();

        }
        else
        {
            realLast++;
        }

        Array.Copy(_array, index, _array, index + 1, (realLast - index) + 1);

        return true;
    }


    //消える行のindexを受け取り、それ以降の要素を上に詰め、呼び出しもとで最下行を再生成
    //trueを返したら最下行の再生成
    public bool MoveWithDelete(LayoutArrayIndex layoutIndex)
    {
        int index = layoutIndex.index;

        // 0から(realLast)ではない場合
        //一応呼び出しもとより0でもない
        if (!((uint)index <= (uint)(realLast)))
            return false;

        //参照が切れるindexだけ削除
        _array[index].Dispose();


        if (index == realLast)
        {
            //indexがrealLast

            //移動は必要ない。realLastだけ生成

            return true;
        }





        int moveLength = realLast - index;

        Array.Copy(_array, index + 1, _array, index, moveLength);

        //realLastが更新されたlineCountからはみ出している場合
        if (realLast + standard_index == drawerSetting.lineCount)
        {
            realLast--;
            return false;

        }
        else
            return true;


    }



}
