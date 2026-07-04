using System;
using System.Collections.Generic;
using System.Text;

namespace writting_app;

public static class GlobalIndexList
{
    private static object gate = new object();

    internal static IndexList screenIndexList = new IndexList();

    internal static IndexList drawerIndexList = new IndexList(16);

    public static int GetScreenIndex()
    {
        return screenIndexList.Add(); 
    } 

    public static void RemoveScreen(int index)
    {
        screenIndexList.Remove(index);
    }

    public static int GetDrawerIndex()
    {
        return drawerIndexList.Add();
    }

    public static void RemoveDrawerIndex(int index)
    {
        drawerIndexList.Remove(index);
    }


}
