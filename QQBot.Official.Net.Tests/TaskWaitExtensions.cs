#if !NET6_0_OR_GREATER
namespace QQBot.Official.Net.Tests;

// Test-only equivalent of the Task.WaitAsync overloads absent on .NET 5 and .NET Framework.
// Timeouts bound a broken test; neither timeout nor token cancellation cancels the task being observed.
/// <summary>为 .NET 5 和 .NET Framework 测试提供带时限或取消的等待；停止等待不改变被观察任务。</summary>
internal static class TaskWaitExtensions
{
    /// <summary>在旧目标框架上为测试等待设置时限，保留被观察任务本身的异常或取消状态。</summary>
    /// <param name="task">需要观察的原始任务。</param>
    /// <param name="timeout">允许等待的最长时长。</param>
    /// <returns>跟随原任务结束的等待任务；超时则以 TimeoutException 失败。</returns>
    public static async Task WaitAsync(this Task task, TimeSpan timeout)
    {
        if (!task.IsCompleted)
        {
            using var clock = new CancellationTokenSource();
            var deadline = Task.Delay(timeout, clock.Token);
            if (await Task.WhenAny(task, deadline).ConfigureAwait(false) != task)
                throw new TimeoutException();
            clock.Cancel();
        }
        await task.ConfigureAwait(false); // Propagate the original fault or cancellation.
    }

    /// <summary>在旧目标框架上允许取消等待，不向被观察任务传播取消请求。</summary>
    /// <param name="task">需要观察的原始任务。</param>
    /// <param name="token">仅控制等待过程的取消标记。</param>
    /// <returns>随原任务结束或因等待被取消而结束的任务。</returns>
    public static async Task WaitAsync(this Task task, CancellationToken token)
    {
        if (!task.IsCompleted)
        {
            token.ThrowIfCancellationRequested();
            var cancelled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using var registration = token.Register(() => cancelled.TrySetResult(true));
            if (await Task.WhenAny(task, cancelled.Task).ConfigureAwait(false) != task)
                throw new OperationCanceledException(token);
        }
        await task.ConfigureAwait(false);
    }
}
#endif
