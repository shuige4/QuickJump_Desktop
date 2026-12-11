using System.Diagnostics;
using System.Reflection;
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

        /// <summary>复用窗口开关：开 = 单击复用同一个资源管理器窗口，关 = 每次单击新开</summary>
        public bool ReuseWindow { get; set; }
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
    /// 快速打开文件夹。实测（本机 Win10 19045 / Release 构建，目标 C:\Users\yyy\Desktop\_opentest）：
    /// 用 explorer.exe 起新窗口，从调用到窗口可见 1243~1900ms；
    /// 改成 ShellExecute 直接给目录，780~862ms；
    /// 把“上次给我们用的那个资源管理器窗口”直接导航过去，6~96ms。
    /// 所以默认复用上次的窗口，按住 Shift 点击才新开一个；COM 不可用时自动退回新开窗口。
    /// 整个打开动作放在后台 STA 线程里做，点击立刻返回，不会因为资源管理器正忙把界面卡住。
    /// </summary>
    internal static class ExplorerFast
    {
        /// <summary>上次交给我们用的目录；下次点击时按它找到那个窗口</summary>
        private static volatile string _lastPath = "";
        private static volatile bool _comBroken;

        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int cmd);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hWnd);
        private const int SW_RESTORE = 9;

        /// <summary>打开目录（后台线程执行，调用立即返回）</summary>
        internal static void OpenAsync(string full, bool forceNewWindow, Form? owner)
        {
            var th = new Thread(() =>
            {
                try
                {
                    // 复用开关打开：优先把“上次那个窗口”导航过去；它本来就停在目标目录时只把它拎到前面，
                    // 不再新开（否则连点同一个按钮会一直往外蹦窗口）。
                    if (!forceNewWindow && TryNavigateExisting(full)) return;

                    // 复用开关关闭（或没有可复用的窗口）：明确新开一个。
                    // 不能只靠 ShellExecute 给目录——那个目录本来就有窗口时，系统只会把它拎到前面；
                    // COM 的 Shell.Application.Open 也只在第一次新开。实测能稳定每次都新开的是
                    // verb = "explore"（0.4~1.0s），失败再退回 explorer.exe（1.1~1.8s）。
                    if (forceNewWindow)
                    {
                        if (!TryOpenNewWindow(full))
                            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + full + "\"") { UseShellExecute = true });
                        _lastPath = full;
                        return;
                    }

                    Process.Start(new ProcessStartInfo(full) { UseShellExecute = true });
                    _lastPath = full;      // 记住，下次点击就复用这个窗口
                }
                catch (Exception ex)
                {
                    if (owner != null && owner.IsHandleCreated)
                    {
                        try { owner.BeginInvoke(new Action(() => MsgDialog.Info(owner, "打开失败：" + ex.Message))); }
                        catch { }
                    }
                }
            })
            { IsBackground = true };
            th.SetApartmentState(ApartmentState.STA);
            th.Start();
        }

        private static bool SameFolder(string? a, string? b)
        {
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return false;
            return string.Equals(a.Trim().TrimEnd('\\'), b.Trim().TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 明确地“新开一个窗口”。用 ShellExecute 的 explore 动作：即使已经有一个窗口停在同一个目录，
        /// 也会再开一个（实测连开 3 次都新开，0.8~1.0s；同样条件下 explorer.exe 要 1.1~1.8s，
        /// COM 的 Shell.Application.Open 只有第一次新开）。
        /// </summary>
        private static bool TryOpenNewWindow(string target)
        {
            try
            {
                Process.Start(new ProcessStartInfo(target) { UseShellExecute = true, Verb = "explore" });
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 把“正停在我们上次打开的那个目录”的资源管理器窗口导航到 target。
        /// 注意不能用 LocationName 判断：桌面下的文件夹它只给显示名（“_ot1” 而不是完整路径），
        /// 必须用 LocationURL（file:///C:/...）转回本地路径。
        /// 如果它本来就停在 target 上，就只把它拎到前面，不开新窗口。
        /// </summary>
        private static bool TryNavigateExisting(string target)
        {
            if (_comBroken || _lastPath.Length == 0) return false;

            Type? t = null;
            object? shell = null;
            try
            {
                t = Type.GetTypeFromProgID("Shell.Application");
                if (t == null) { _comBroken = true; return false; }
                shell = Activator.CreateInstance(t);
                if (shell == null) { _comBroken = true; return false; }

                object? Get(object o, string name, params object[] args)
                    => t.InvokeMember(name, BindingFlags.InvokeMethod | BindingFlags.GetProperty, null, o, args);

                var wins = Get(shell, "Windows");
                if (wins == null) return false;
                int count = Convert.ToInt32(Get(wins, "Count") ?? 0);
                for (int i = 0; i < count; i++)
                {
                    var w = Get(wins, "Item", i);
                    if (w == null) continue;

                    string? loc = null;
                    try
                    {
                        var url = Get(w, "LocationURL") as string;
                        if (!string.IsNullOrEmpty(url) && url.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
                            loc = new Uri(url).LocalPath;
                    }
                    catch { }
                    if (!SameFolder(loc, _lastPath)) continue;

                    // 这个窗口本来就停在目标目录上（再点同一个按钮，或另一个指到同一路径的按钮）：
                    // 导航过去等于没动作，所以不导航、也不新开，只把它拎到前面给个反馈。
                    if (!SameFolder(loc, target))
                    {
                        Get(w, "Navigate2", target);
                        _lastPath = target;
                    }

                    // 复用的窗口可能被最小化或在后面，得把它拎到最前面，否则用户以为没反应
                    try
                    {
                        long hwnd = Convert.ToInt64(Get(w, "HWND") ?? 0L);
                        if (hwnd != 0)
                        {
                            var h = new IntPtr(hwnd);
                            if (IsWindow(h))
                            {
                                ShowWindow(h, SW_RESTORE);
                                SetForegroundWindow(h);
                            }
                        }
                    }
                    catch { }
                    return true;
                }
            }
            catch
            {
                // 枚举/导航任一步失败就放开：这一轮直接新开窗口，不影响用户
                return false;
            }
            finally
            {
                if (shell != null)
                {
                    try { Marshal.FinalReleaseComObject(shell); } catch { }
                }
            }
            return false;
        }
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

        /// <summary>复用窗口开关（由界面上的小开关控制，启动时从配置读）</summary>
        internal static bool ReuseWindow;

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
        internal static bool Open(string? rawPath, out string message, Form? owner = null, bool forceNewWindow = false)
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

            // 复用开关（界面上的小开关）：开 = 复用上次的资源管理器窗口（实测 10~50ms）；
            // 关 = 每次都新开一个窗口（约 300~700ms）。按住 Shift 始终强制新开。
            // 打开动作在后台线程做，这里立即返回，界面不会卡。
            bool shift = (Control.ModifierKeys & Keys.Shift) == Keys.Shift;
            ExplorerFast.OpenAsync(full, forceNewWindow || shift || !ReuseWindow, owner);
            return true;
        }
    }
}
