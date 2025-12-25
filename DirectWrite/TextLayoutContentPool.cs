using System;
using System.Buffers;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Numerics;
using System.Text;

namespace writting_app.DirectWrite;

public static class CharContentsPool
{
    private static PoolInstance instance = new PoolInstance();

    public static char[] Rent(int length) => instance.Rent(length);
    public static void Return(char[] buffer) => instance.Return(buffer);
}

public class PoolInstance
{
    const int MaxCacheLength = 4 * 1024;

    private readonly Dictionary<int, LockableStack> _free = new();

    private object dictionaryGate = new object();

    public char[] Rent(int length)
    {
        //最も近い2の乗数に直す
        //貸し出した先では不変なので大きく取る必要はない => 配列のインスタンスを限るためだけ
        int bigLength = RoundUpToPowerOf2(length);

        var lockable = GetLockable(bigLength);
        lock (lockable.gate)
        {
            if (lockable.stack.Count != 0)
                return lockable.stack.Pop();
            else
                return new char[bigLength];
        }



    }

    public void Return(char[] buffer)
    {
        if (buffer == null)
            return;

        var lockable = GetLockable(buffer.Length);

        lock (lockable.gate)
        {
            lockable.stack.Push(buffer);
        }
    }

    private LockableStack GetLockable(int size)
    {
        lock (dictionaryGate)
        {
            if (!_free.TryGetValue(size, out var b))
            {
                b = new LockableStack();
                _free[size] = b;
            }
            return b;
        }
    }

    private int RoundUpToPowerOf2(int value)
    {
        if (value <= 1)
            return 1;

        return 1 << (32 - BitOperations.LeadingZeroCount((uint)value - 1));
    }
}

internal class LockableStack
{
    public readonly Stack<char[]> stack = new();
    public readonly object gate = new();
}

