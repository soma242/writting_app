using System;
using System.Collections.Generic;
using System.Text;

namespace writting_app;

public static class GlobalUseful
{

    private static DPIScaleInstance instance = new DPIScaleInstance();

    public static float dpiScaleX => instance.dpiScaleX;
    public static float dpiScaleY => instance.dpiScaleY;

}

public class DPIScaleInstance
{
    public float dpiScaleX;
    public float dpiScaleY;

    public DPIScaleInstance()
    {
        GlobalDirectWriteFactory.d2dFactory.GetDesktopDpi(out float x, out float y);
        dpiScaleX = x / 96f;
        dpiScaleY = y / 96f;
    }

}
