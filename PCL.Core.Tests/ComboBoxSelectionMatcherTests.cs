using PCL.Core.Ui;

namespace PCL.Core.Tests;

public class ComboBoxSelectionMatcherTests {

    private static readonly string?[] Items = ["低配", "均衡", "高性能", "Default"];

    [Test]
    public async Task 精确匹配返回下标() {
        await Assert.That(ComboBoxSelectionMatcher.IndexOf(Items, "均衡")).IsEqualTo(1);
        await Assert.That(ComboBoxSelectionMatcher.IndexOf(Items, "高性能")).IsEqualTo(2);
    }

    [Test]
    public async Task 忽略大小写() {
        await Assert.That(ComboBoxSelectionMatcher.IndexOf(Items, "default")).IsEqualTo(3);
        await Assert.That(ComboBoxSelectionMatcher.IndexOf(Items, "DEFAULT")).IsEqualTo(3);
    }

    [Test]
    public async Task 找不到时返回负一() {
        // 关键：必须返回 -1，调用方据此保持原选中项而不是清空
        await Assert.That(ComboBoxSelectionMatcher.IndexOf(Items, "已删除的选项")).IsEqualTo(-1);
        await Assert.That(ComboBoxSelectionMatcher.IndexOf(Items, "0")).IsEqualTo(-1);
    }

    [Test]
    public async Task 空值返回负一() {
        await Assert.That(ComboBoxSelectionMatcher.IndexOf(Items, null)).IsEqualTo(-1);
        await Assert.That(ComboBoxSelectionMatcher.IndexOf(Items, "")).IsEqualTo(-1);
        await Assert.That(ComboBoxSelectionMatcher.IndexOf(null, "x")).IsEqualTo(-1);
    }

    [Test]
    public async Task 忽略空选项但不打乱下标() {
        string?[] withNull = ["a", null, "c"];
        await Assert.That(ComboBoxSelectionMatcher.IndexOf(withNull, "c")).IsEqualTo(2);
        await Assert.That(ComboBoxSelectionMatcher.IndexOf(withNull, "a")).IsEqualTo(0);
    }

    [Test]
    public async Task 空列表返回负一() {
        await Assert.That(ComboBoxSelectionMatcher.IndexOf([], "x")).IsEqualTo(-1);
    }

}
