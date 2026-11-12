using System.Net.Http;
using PCL.Core.Net;

namespace PCL.Core.Tests;

public class MultiRequestCoordinatorTests {

    [Test]
    public async Task 返回第一个成功结果() {
        var requests = new List<Func<CancellationToken, Task<string>>> {
            _ => Task.FromResult("first"),
            _ => Task.Delay(100).ContinueWith(_ => "second"),
            _ => Task.Delay(200).ContinueWith(_ => "third")
        };
        var result = await MultiRequestCoordinator.FetchFirstAsync(requests, 10);
        await Assert.That(result).IsEqualTo("first");
    }

    [Test]
    public async Task 全部失败时抛出最后一个异常() {
        var requests = new List<Func<CancellationToken, Task<string>>> {
            _ => Task.FromException<string>(new HttpRequestException("one")),
            _ => Task.FromException<string>(new HttpRequestException("two"))
        };
        await Assert.ThrowsAsync<HttpRequestException>(() => MultiRequestCoordinator.FetchFirstAsync(requests, 1));
    }

    [Test]
    public async Task 请求列表为空时抛出参数异常() {
        await Assert.ThrowsAsync<ArgumentException>(() => MultiRequestCoordinator.FetchFirstAsync([]));
    }

    [Test]
    public async Task 失败请求不会阻止后续成功() {
        var requests = new List<Func<CancellationToken, Task<string>>> {
            _ => Task.FromException<string>(new HttpRequestException("坏源")),
            _ => Task.FromResult("备源可用")
        };
        var result = await MultiRequestCoordinator.FetchFirstAsync(requests, 0);
        await Assert.That(result).IsEqualTo("备源可用");
    }

    [Test]
    public async Task 外部取消能打断完全无视令牌的请求() {
        // 这个请求永不完成，也完全忽略 CancellationToken。
        // 修复前 Task.WhenAny 会一直挂住；修复后 WaitAsync 让取消立即生效。
        static Task<string> Never(CancellationToken _) =>
            new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously).Task;

        using var cts = new CancellationTokenSource();
        var only = new List<Func<CancellationToken, Task<string>>> { Never };
        var task = MultiRequestCoordinator.FetchFirstAsync(only, 0, cts.Token);
        cts.CancelAfter(150);

        var finished = await Task.WhenAny(task, Task.Delay(5000));
        await Assert.That(finished).IsSameReferenceAs(task);
        await Assert.That(async () => await task).Throws<OperationCanceledException>();
    }

    [Test]
    public async Task 成功返回后剩余任务迟到的失败不会影响结果() {
        var lateFailed = false;
        var pending = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

        var requests = new List<Func<CancellationToken, Task<string>>> {
            _ => Task.FromResult("ok"),
            ct => {
                // 成功返回时它还在跑，随后才失败（ct 参数名避免与丢弃符 _ 冲突）
                _ = Task.Run(async () => {
                    await Task.Delay(50);
                    lateFailed = true;
                    pending.TrySetException(new HttpRequestException("迟到的失败"));
                });
                return pending.Task;
            }
        };
        var result = await MultiRequestCoordinator.FetchFirstAsync(requests, delayStepMilliseconds: 0);

        await Assert.That(result).IsEqualTo("ok");
        await Task.Delay(200);   // 等第二个任务真正失败
        await Assert.That(lateFailed).IsTrue();
    }

}
