namespace PCL.Core.Net;

/// <summary>
/// 同时发起多个请求，采用错峰启动并返回第一个成功结果。
/// </summary>
public static class MultiRequestCoordinator {

    public static async Task<string> FetchFirstAsync(
        IReadOnlyList<Func<CancellationToken, Task<string>>> requests,
        int delayStepMilliseconds = 250,
        CancellationToken cancellationToken = default) {
        if (requests.Count == 0) throw new ArgumentException("至少需要一个请求。", nameof(requests));

        using var source = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var tasks = requests.Select(async (request, index) => {
            if (index > 0) await Task.Delay(index * Math.Max(0, delayStepMilliseconds), source.Token).ConfigureAwait(false);
            source.Token.ThrowIfCancellationRequested();
            return await request(source.Token).ConfigureAwait(false);
        }).ToList();

        Exception? lastError = null;
        try {
            while (tasks.Count > 0) {
                // WaitAsync 让外部取消能打断等待：即使某个请求完全无视 token，
                // Task.WhenAny 也不会把调用方永久挂住
                var completed = await Task.WhenAny(tasks)
                    .WaitAsync(cancellationToken)
                    .ConfigureAwait(false);
                tasks.Remove(completed);
                try {
                    var result = await completed.ConfigureAwait(false);
                    source.Cancel();
                    return result;
                } catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) {
                    throw;
                } catch (Exception ex) {
                    lastError = ex;
                }
            }
        } finally {
            source.Cancel();
            // 收尾：剩余任务不会再被 await，必须显式观察其异常，
            // 否则它们会成为未观察任务异常（TaskScheduler.UnobservedTaskException）
            foreach (var task in tasks) Observe(task);
        }

        throw lastError ?? new InvalidOperationException("所有请求均失败。");
    }

    /// <summary>以不阻塞的方式观察任务的异常，避免产生未观察异常。</summary>
    private static void Observe(Task task) {
        _ = task.ContinueWith(static completed => _ = completed.Exception,
            CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

}
