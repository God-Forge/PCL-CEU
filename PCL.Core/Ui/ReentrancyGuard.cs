namespace PCL.Core.Ui;

/// <summary>
/// 重入守卫。界面上的「导入」「安装」这类耗时操作，
/// 用户连点会并发执行两次，必须用守卫挡住第二次。
/// </summary>
public sealed class ReentrancyGuard {

    private int _busy;

    /// <summary>当前是否正在执行。</summary>
    public bool IsBusy => Volatile.Read(ref _busy) != 0;

    /// <summary>尝试进入；已在执行时返回 <c>false</c>。</summary>
    public bool TryEnter() => Interlocked.CompareExchange(ref _busy, 1, 0) == 0;

    /// <summary>退出。重复调用是安全的。</summary>
    public void Exit() => Interlocked.Exchange(ref _busy, 0);

    /// <summary>包一层保护区，确保退出时一定释放。</summary>
    public async Task RunAsync(Func<Task> action) {
        ArgumentNullException.ThrowIfNull(action);
        if (!TryEnter()) throw new InvalidOperationException("上一次操作尚未完成。");
        try {
            await action().ConfigureAwait(false);
        } finally {
            Exit();
        }
    }

}
