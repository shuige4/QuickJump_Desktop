using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Work
{
    /// <summary>一个快捷入口（按钮）</summary>
    internal sealed class Entry
    {
        public string Name { get; set; } = "";
        public string Path { get; set; } = "";
        /// <summary>颜色标记，空字符串表示默认配色，否则为 #RRGGBB</summary>
        public string Color { get; set; } = "";
    }

    /// <summary>一个项目，包含若干快捷入口</summary>
    internal sealed class Project
    {
        public string Name { get; set; } = "";
        public List<Entry> Entries { get; set; } = new();
    }

    /// <summary>整体配置</summary>
    internal sealed class AppConfig
    {
        public int Version { get; set; } = 1;
        public string? CurrentProject { get; set; }
        public List<Project> Projects { get; set; } = new();
        public int WinWidth { get; set; }
        public int WinHeight { get; set; }
        public bool WinMaximized { get; set; }
        /// <summary>夜间模式</summary>
        public bool Dark { get; set; }

        /// <summary>窗口置顶（右下角悬浮按钮控制，会记住）</summary>
        public bool TopMost { get; set; }
    }

    /// <summary>配置读写：保存在 exe 同目录的 config.json，随程序携带</summary>
    internal static class Store
    {
        private static readonly JsonSerializerOptions JsonOpt = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            PropertyNameCaseInsensitive = true
        };

        internal static string FilePath => System.IO.Path.Combine(AppContext.BaseDirectory, "config.json");

        internal static AppConfig Load()
        {
            var cfg = LoadFromFile(FilePath);
            return cfg ?? new AppConfig { Projects = new List<Project> { new Project { Name = "默认项目" } } };
        }

        internal static AppConfig? LoadFromFile(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var json = File.ReadAllText(path, Encoding.UTF8);
                var cfg = JsonSerializer.Deserialize<AppConfig>(json, JsonOpt);
                if (cfg == null) return null;
                cfg.Projects ??= new List<Project>();
                foreach (var p in cfg.Projects)
                {
                    p.Name ??= "未命名项目";
                    p.Entries ??= new List<Entry>();
                    foreach (var en in p.Entries) { en.Name ??= ""; en.Path ??= ""; }
                }
                if (cfg.Projects.Count == 0) cfg.Projects.Add(new Project { Name = "默认项目" });
                return cfg;
            }
            catch
            {
                return null;
            }
        }

        internal static void Save(AppConfig cfg)
        {
            SaveToFile(cfg, FilePath, silent: true);
        }

        internal static bool SaveToFile(AppConfig cfg, string path, bool silent)
        {
            try
            {
                var json = JsonSerializer.Serialize(cfg, JsonOpt);
                var tmp = path + ".tmp";
                File.WriteAllText(tmp, json, new UTF8Encoding(false));
                File.Move(tmp, path, true);
                return true;
            }
            catch (Exception ex)
            {
                if (!silent)
                {
                    MsgDialog.Info(null, "保存失败：" + ex.Message);
                }
                return false;
            }
        }
    }

    internal enum PathKind
    {
        /// <summary>本地磁盘路径，可以直接检测是否存在</summary>
        Local,
        /// <summary>UNC 共享或网络映射盘，按要求不主动访问</summary>
        Network
    }

    /// <summary>
    /// 路径校验与打开。刻意避免访问网络映射盘：
    /// 判断“是不是网络盘”只查询本机映射表（mpr.dll），不会去连远程共享。
    /// </summary>
    internal static class PathUtil
    {
        [DllImport("mpr.dll", CharSet = CharSet.Unicode, SetLastError = false)]
        private static extern int WNetGetConnection(string lpLocalName, StringBuilder lpRemoteName, ref int lpnLength);

        private const int ErrorConnectionUnavail = 1201;

        /// <summary>盘符是否为本机网络映射盘。只读本地映射表，不产生网络访问。</summary>
        internal static bool IsMappedDrive(char drive, out bool disconnected)
        {
            disconnected = false;
            try
            {
                var sb = new StringBuilder(1024);
                int len = sb.Capacity;
                int rc = WNetGetConnection(char.ToUpperInvariant(drive) + ":", sb, ref len);
                if (rc == 0) return true;
                if (rc == ErrorConnectionUnavail) { disconnected = true; return true; }
                return false;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>规范化为完整路径，并判断类型。不产生任何磁盘 / 网络访问。</summary>
        internal static bool TryNormalize(string? input, out string full, out PathKind kind, out string error)
        {
            full = string.Empty;
            kind = PathKind.Local;
            error = string.Empty;

            var raw = (input ?? string.Empty).Trim();
            if (raw.Length >= 2 && raw[0] == '"' && raw[^1] == '"') raw = raw.Substring(1, raw.Length - 2).Trim();
            if (raw.Length == 0) { error = "路径不能为空"; return false; }

            // UNC 共享路径 \\server\share\...
            if (raw.StartsWith(@"\\", StringComparison.Ordinal) || raw.StartsWith("//", StringComparison.Ordinal))
            {
                kind = PathKind.Network;
                var unc = (@"\\" + raw.Substring(2).Replace('/', '\\')).TrimEnd('\\');
                var parts = unc.Substring(2).Split('\\', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2) { error = "网络路径要写成 \\\\服务器\\共享名 的形式"; return false; }
                full = unc;
                return true;
            }

            // 必须是带盘符的绝对路径
            if (raw.Length < 2 || !char.IsLetter(raw[0]) || raw[1] != ':')
            {
                error = "请填写完整路径，例如 D:\\工程\\项目A，或 \\\\服务器\\共享\\工程";
                return false;
            }

            kind = IsMappedDrive(raw[0], out _) ? PathKind.Network : PathKind.Local;

            if (raw.IndexOfAny(System.IO.Path.GetInvalidPathChars()) >= 0) { error = "路径中包含非法字符"; return false; }

            try
            {
                full = System.IO.Path.GetFullPath(raw);
            }
            catch
            {
                error = "路径格式不正确";
                return false;
            }

            if (full.Length > 3) full = full.TrimEnd('\\');
            if (full.Length < 2 || full[1] != ':') { error = "路径格式不正确"; return false; }
            return true;
        }

        /// <summary>本地路径是否存在（网络路径绝不做这个判断）</summary>
        internal static bool ExistsLocal(string full, out string message)
        {
            message = string.Empty;
            try
            {
                if (Directory.Exists(full) || File.Exists(full)) return true;
            }
            catch
            {
                // 权限不足等情况按“不可访问”处理
            }
            message = "该路径不可访问";
            return false;
        }

        /// <summary>两条路径是否指向同一个位置（网络路径仅做字符串比较，不访问）</summary>
        internal static bool SamePath(string? a, string? b)
        {
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return false;
            var na = TryNormalize(a, out var fa, out _, out _) ? fa : (a ?? "").Trim().TrimEnd('\\');
            var nb = TryNormalize(b, out var fb, out _, out _) ? fb : (b ?? "").Trim().TrimEnd('\\');
            return string.Equals(na, nb, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>用资源管理器打开；任何异常都转成提示，绝不抛出。</summary>
        internal static bool Open(string? rawPath, out string message)
        {
            message = string.Empty;

            if (!TryNormalize(rawPath, out var full, out var kind, out var err))
            {
                message = "该路径不可访问\r\n\r\n" + err;
                return false;
            }

            if (kind == PathKind.Network)
            {
                // 网络映射盘：只检查映射表状态，不访问远程内容
                if (full.Length >= 2 && char.IsLetter(full[0]) && full[1] == ':' && IsMappedDrive(full[0], out var disconnected) && disconnected)
                {
                    message = "该路径不可访问\r\n\r\n映射盘 " + char.ToUpperInvariant(full[0]) + ": 当前处于断开状态，请先在资源管理器中重新连接。";
                    return false;
                }
            }
            else if (!ExistsLocal(full, out var why))
            {
                message = why + "\r\n\r\n" + full;
                return false;
            }

            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + full + "\"") { UseShellExecute = true });
                return true;
            }
            catch (Exception ex)
            {
                message = "该路径不可访问\r\n\r\n" + ex.Message;
                return false;
            }
        }
    }
}