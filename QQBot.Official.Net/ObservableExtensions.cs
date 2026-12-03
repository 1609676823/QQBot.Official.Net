namespace QQBot.Official.Net;

/// <summary>不依赖第三方库即可使用回调订阅观察序列。返回值用于取消订阅。</summary>
public static class ObservableExtensions
{
    /// <summary>从订阅时起以回调接收通知，不需要手写观察者类。</summary>
    /// <param name="source">要订阅的观察序列。</param>
    /// <param name="onNext">处理每次通知；网关通知在产生它的收发任务中同步调用，应尽快返回。</param>
    /// <returns>调用 Dispose 可取消本次订阅，不影响其他订阅，也不会断开网关连接。</returns>
    /// <typeparam name="T">序列通知的元素类型。</typeparam>
    /// <exception cref="ArgumentNullException">源序列或回调为 null。</exception>
    public static IDisposable Subscribe<T>(this IObservable<T> source, Action<T> onNext)
    {
        if (source is null) throw new ArgumentNullException(nameof(source));
        if (onNext is null) throw new ArgumentNullException(nameof(onNext));
        return source.Subscribe(new CallbackObserver<T>(onNext));
    }

    /// <summary>将值通知转发给委托，不另行缓存或调度。</summary>
    /// <typeparam name="T">观察值的类型。</typeparam>
    /// <param name="onNext">处理每个观察值的委托。</param>
    private sealed class CallbackObserver<T>(Action<T> onNext) : IObserver<T>
    {
        /// <summary>将当前通知交给调用方的回调。</summary>
        /// <param name="value">本次通知值。</param>
        public void OnNext(T value) => onNext(value);
        /// <summary>序列正常结束时不执行其他操作。</summary>
        public void OnCompleted() { }
        /// <summary>将源序列报告的错误按原堆栈重新抛出。</summary>
        /// <param name="error">源序列给出的异常。</param>
        public void OnError(Exception error) =>
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
    }
}
