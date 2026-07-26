using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using Vortice.DirectWrite;
using writting_app.CustomUI;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

namespace writting_app;

//

public static class GlobalTaskTracker
{

    private static CommonLayout awaiting = new CommonLayout("非同期処理中");

    public static IDWriteTextLayout awaitingLayout => awaiting.layoutInstance;

    public static TaskTracker tracker = new();
    
}

internal class CommonLayout
{
    private string text;
    public readonly IDWriteTextLayout layoutInstance;

    const float MaxHeight = 2048f;
    const float MaxWidth = 2048f;

    internal CommonLayout(string text)
    {
        this.text = text;
        this.layoutInstance = GlobalDirectWriteFactory.dwFactory.CreateTextLayout(
            text,
            GlobalFontSetting.GetGeneralFont().textFormat,
            MaxWidth,
            MaxHeight);
    }
}



public class TaskTracker 
{
    //スレッドセーフなDictionary
    private readonly ConcurrentDictionary<int, TrackTask> _inFlight = new();



    public void Track(TrackTask wrapper, string name)
    {
        int id = wrapper.Id;
        _inFlight[id] = wrapper;

        //taskが終了したさいに実行される。
        _ = wrapper.operation.ContinueWith(completedTask =>
        {
            try
            {
                _inFlight.TryRemove(id, out _);

                wrapper.action();

                if (completedTask.IsFaulted)
                {
                    Console.WriteLine($"{name} failed: {completedTask.Exception?.GetBaseException().Message}");
                }
            }
            catch (Exception ex)
            {
                //LogChecker.WriteLog($"exception: {ex.Message}");
                File.AppendAllText(GlobalFilePath.errorPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}], exception: {ex.Message}\n");
            }

        }, TaskScheduler.Default);
    }



    //全タスクの終了を待つ
    //呼び出しもとでawaitすることで登録されているタスクを待てる
    //Drain開始後にtrack追加されると不整合が生じるのでは
    //現時点で問題が生じた場合に困るのはセーブ処理であり、シャットダウン処理を行う場合は必要なセーブ処理は前のプロセスで行うと考えると現時点では大きな問題にはならなそう
    public Task DrainAsync()
    {
        TrackTask[] snapshot = _inFlight.Values.ToArray();

        if (snapshot.Length == 0)
            return Task.CompletedTask;


        Task[] tasks = new Task[snapshot.Length];

        var span = snapshot.AsSpan<TrackTask>();

        for(int i = 0; i < span.Length; i++)
        {
            tasks[i] = span[i].operation;
        }


        return Task.WhenAll(tasks);
    }
}

public class TrackTask 
{
    public Task operation;
    public Action action;

    public int Id => operation.Id;

    public TrackTask(Task operation, Action action)
    {
        this.operation = operation;
        this.action = action;
    }
}
