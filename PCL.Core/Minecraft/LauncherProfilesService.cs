using System.Text;
using Newtonsoft.Json.Linq;

namespace PCL.Core.Minecraft;

public sealed class LauncherProfilesResult {

    public bool Success { get; init; }
    public Exception? Error { get; init; }

    /// <summary>原文件损坏被重建时，旧内容的备份路径（未重建时为 null）。</summary>
    public string? BackupPath { get; init; }

}

/// <summary>
/// 创建与更新 launcher_profiles.json。
/// </summary>
public static class LauncherProfilesService {

    static LauncherProfilesService() {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public static void EnsureCreated(string mcFolder) {
        var path = Path.Combine(mcFolder, "launcher_profiles.json");
        if (File.Exists(path)) return;
        var now = DateTime.Now;
        var json = new JObject {
            ["profiles"] = new JObject {
                ["PCL"] = new JObject {
                    ["icon"] = "Grass",
                    ["name"] = "PCL",
                    ["lastVersionId"] = "latest-release",
                    ["type"] = "latest-release",
                    ["lastUsed"] = now.ToString("yyyy'-'MM'-'dd'T'HH':'mm':'ss'.0000Z'")
                }
            },
            ["selectedProfile"] = "PCL",
            ["clientToken"] = "23323323323323323323323323323333"
        };
        File.WriteAllText(path, json.ToString(), Encoding.GetEncoding("GB18030"));
    }

    public static LauncherProfilesResult Update(string mcFolder, string name, string clientToken) {
        try {
            Apply(mcFolder, name, clientToken);
            return new LauncherProfilesResult { Success = true };
        } catch (Exception first) {
            // 只有「文件内容确实损坏」才重建；IO/权限类失败不应删除用户的文件，
            // 该文件除 PCL 的 profile 外还存有其他启动器的账号数据库与用户手工档案。
            if (first is not Newtonsoft.Json.JsonException and not FormatException) {
                return new LauncherProfilesResult { Success = false, Error = first };
            }
            string? backupPath = null;
            try {
                backupPath = BackupBrokenFile(mcFolder);
                Apply(mcFolder, name, clientToken);
                return new LauncherProfilesResult { Success = true, BackupPath = backupPath };
            } catch (Exception second) {
                return new LauncherProfilesResult {
                    Success = false,
                    Error = new AggregateException(first, second),
                    BackupPath = backupPath
                };
            }
        }
    }

    /// <summary>把损坏的文件改名备份（不删除），返回备份路径。</summary>
    private static string? BackupBrokenFile(string mcFolder) {
        var path = Path.Combine(mcFolder, "launcher_profiles.json");
        if (!File.Exists(path)) return null;
        var backup = path + ".broken-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
        File.Move(path, backup, overwrite: true);
        Logger.Warn("launcher_profiles.json 内容损坏，已备份到：" + backup);
        return backup;
    }

    private static void Apply(string mcFolder, string name, string clientToken) {
        EnsureCreated(mcFolder);
        var path = Path.Combine(mcFolder, "launcher_profiles.json");
        var profiles = JObject.Parse(ReadText(path));
        var replacement = new JObject {
            ["authenticationDatabase"] = new JObject {
                ["00000111112222233333444445555566"] = new JObject {
                    ["username"] = name.Replace("\"", "-"),
                    ["profiles"] = new JObject {
                        ["66666555554444433333222221111100"] = new JObject {
                            ["displayName"] = name
                        }
                    }
                }
            },
            ["clientToken"] = clientToken,
            ["selectedUser"] = new JObject {
                ["account"] = "00000111112222233333444445555566",
                ["profile"] = "66666555554444433333222221111100"
            }
        };
        profiles.Merge(replacement);
        File.WriteAllText(path, profiles.ToString(), Encoding.GetEncoding("GB18030"));
    }

    private static string ReadText(string path) {
        var bytes = File.ReadAllBytes(path);
        try {
            return new UTF8Encoding(false, true).GetString(bytes);
        } catch (DecoderFallbackException) {
            return Encoding.GetEncoding("GB18030").GetString(bytes);
        }
    }

}

