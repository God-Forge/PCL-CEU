using PCL.Core.Ui;

namespace PCL.Core.Tests;

public class ExclusiveResourceSlotTests {

    private sealed class Resource(string name) {
        public string Name { get; } = name;
    }

    [Test]
    public async Task 放入后可读取() {
        var slot = new ExclusiveResourceSlot<Resource>();
        await Assert.That(slot.HasValue).IsFalse();
        var previous = slot.Swap(new Resource("a"));
        await Assert.That(previous).IsNull();
        await Assert.That(slot.Current!.Name).IsEqualTo("a");
    }

    [Test]
    public async Task 替换时交还旧资源() {
        var slot = new ExclusiveResourceSlot<Resource>();
        slot.Swap(new Resource("old"));
        var previous = slot.Swap(new Resource("new"));
        // 关键：旧资源必须交还给调用方，由它负责退订与释放
        await Assert.That(previous).IsNotNull();
        await Assert.That(previous!.Name).IsEqualTo("old");
        await Assert.That(slot.Current!.Name).IsEqualTo("new");
    }

    [Test]
    public async Task 取出后槽为空() {
        var slot = new ExclusiveResourceSlot<Resource>();
        slot.Swap(new Resource("a"));
        var taken = slot.Take();
        await Assert.That(taken!.Name).IsEqualTo("a");
        await Assert.That(slot.HasValue).IsFalse();
        await Assert.That(slot.Take()).IsNull();
    }

    [Test]
    public async Task 放入空值等于清空() {
        var slot = new ExclusiveResourceSlot<Resource>();
        slot.Swap(new Resource("a"));
        var previous = slot.Swap(null);
        await Assert.That(previous!.Name).IsEqualTo("a");
        await Assert.That(slot.HasValue).IsFalse();
    }

    [Test]
    public async Task 清空不返回资源() {
        var slot = new ExclusiveResourceSlot<Resource>();
        slot.Swap(new Resource("a"));
        slot.Clear();
        await Assert.That(slot.HasValue).IsFalse();
    }

}
