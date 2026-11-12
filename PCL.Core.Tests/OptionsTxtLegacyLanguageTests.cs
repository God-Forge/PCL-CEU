using PCL.Core.Minecraft;

namespace PCL.Core.Tests;

public class OptionsTxtLegacyLanguageTests {

    [Test]
    public async Task 标准的语言码转成老格式() {
        await Assert.That(OptionsTxtUpdater.ToLegacyLanguageCode("zh_cn")).IsEqualTo("zh_CN");
        await Assert.That(OptionsTxtUpdater.ToLegacyLanguageCode("en_us")).IsEqualTo("en_US");
    }

    [Test]
    public async Task 空值与短值不再抛异常() {
        // 修复前 Substring(0, -2) 会抛 ArgumentOutOfRangeException
        await Assert.That(OptionsTxtUpdater.ToLegacyLanguageCode("")).IsEqualTo("");
        await Assert.That(OptionsTxtUpdater.ToLegacyLanguageCode(null)).IsEqualTo("");
        await Assert.That(OptionsTxtUpdater.ToLegacyLanguageCode("a")).IsEqualTo("a");
    }

    [Test]
    public async Task 非两段结构保持原样() {
        // "lzh" 这类不是 ll_CC，机械截取会得到无效语言码
        await Assert.That(OptionsTxtUpdater.ToLegacyLanguageCode("lzh")).IsEqualTo("lzh");
        await Assert.That(OptionsTxtUpdater.ToLegacyLanguageCode("zh_cn_ext")).IsEqualTo("zh_cn_ext");
        await Assert.That(OptionsTxtUpdater.ToLegacyLanguageCode("_cn")).IsEqualTo("_cn");
        await Assert.That(OptionsTxtUpdater.ToLegacyLanguageCode("zh_c")).IsEqualTo("zh_c");
    }

    [Test]
    public async Task 更新流程对空lang不崩溃() {
        var root = Path.Combine(Path.GetTempPath(), "pcl-options-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var path = Path.Combine(root, "options.txt");
            // lang 为空值，且命中「老版本」分支
            File.WriteAllText(path, "lang:\r\nfullscreen:false\r\n");

            var result = OptionsTxtUpdater.Update(path, hasSaves: true, versionValid: false,
                vanillaMajor: 8, helpChinese: true, windowType: 1);

            await Assert.That(result).IsNotNull();
            // 内容被写回且不再抛异常
            await Assert.That(File.Exists(path)).IsTrue();
        } finally {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }

}
