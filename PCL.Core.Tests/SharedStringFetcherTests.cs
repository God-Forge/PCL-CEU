using PCL.Core.Net;

namespace PCL.Core.Tests;

public class SharedStringFetcherTests {

    [Test]
    public async Task 多次获取是同一实例() {
        var first = SharedStringFetcher.Instance;
        var second = SharedStringFetcher.Instance;
        await Assert.That(ReferenceEquals(first, second)).IsTrue();
    }

    [Test]
    public async Task 并发获取仍是同一实例() {
        var instances = new IStringFetcher[16];
        Parallel.For(0, instances.Length, index => {
            instances[index] = SharedStringFetcher.Instance;
        });
        var first = instances[0];
        await Assert.That(instances.All(item => ReferenceEquals(item, first))).IsTrue();
    }

    [Test]
    public async Task 创建后标记为已创建() {
        _ = SharedStringFetcher.Instance;
        await Assert.That(SharedStringFetcher.IsCreated).IsTrue();
    }

}
