using PCL.Core.Worlds;

namespace PCL.Core.Tests;

public class WorldNameGuardTests {

    [Test]
    public async Task 普通世界名合法() {
        await Assert.That(WorldNameGuard.Validate("My World")).IsNull();
        await Assert.That(WorldNameGuard.Validate("新的世界")).IsNull();
        await Assert.That(WorldNameGuard.Validate("world_1")).IsNull();
    }

    [Test]
    public async Task 拒绝路径分隔符() {
        await Assert.That(WorldNameGuard.Validate("a/b")).IsNotNull();
        await Assert.That(WorldNameGuard.Validate("a\\b")).IsNotNull();
        await Assert.That(WorldNameGuard.Validate("..\\..\\Documents")).IsNotNull();
        await Assert.That(WorldNameGuard.Validate("../outside")).IsNotNull();
    }

    [Test]
    public async Task 拒绝相对路径标记() {
        await Assert.That(WorldNameGuard.Validate(".")).IsNotNull();
        await Assert.That(WorldNameGuard.Validate("..")).IsNotNull();
        await Assert.That(WorldNameGuard.Validate("a..b")).IsNotNull();
    }

    [Test]
    public async Task 拒绝空与超长() {
        await Assert.That(WorldNameGuard.Validate(null)).IsNotNull();
        await Assert.That(WorldNameGuard.Validate("")).IsNotNull();
        await Assert.That(WorldNameGuard.Validate("   ")).IsNotNull();
        await Assert.That(WorldNameGuard.Validate(new string('a', 200))).IsNotNull();
    }

    [Test]
    public async Task 拒绝非法字符() {
        foreach (var name in new[] { "a:b", "a*b", "a?b", "a<b", "a>b", "a|b", "a" + '"' + "b" }) {
            await Assert.That(WorldNameGuard.Validate(name)).IsNotNull();
        }
    }

    [Test]
    public async Task 拒绝以空格或点结尾() {
        await Assert.That(WorldNameGuard.Validate("world ")).IsNotNull();
        await Assert.That(WorldNameGuard.Validate("world.")).IsNotNull();
    }

    [Test]
    public async Task IsSafe与Validate一致() {
        await Assert.That(WorldNameGuard.IsSafe("ok")).IsTrue();
        await Assert.That(WorldNameGuard.IsSafe("../bad")).IsFalse();
    }

}
