using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Work
{
    /// <summary>
    /// 自绘标题栏。Win10 的深色系统标题栏是纯黑（0,0,0），跟界面的蓝灰调放在一起很割裂，
    /// 而且 Win10 没有 DWMWA_CAPTION_COLOR 可以改色，所以干脆去掉系统标题栏，
    /// 用跟界面同色调、加深一点的自绘条来替代。
    /// </summary>
    internal sealed class TitleBar : Control
    {
        private readonly Form _owner;
        private readonly Font _font = new("Microsoft YaHei UI", 9F);
        private Icon? _smallIcon;
        private bool _iconTried;

        private int _hot = -1;          // 0 = 最小化, 1 = 最大化/还原, 2 = 关闭
        private bool _pressed;
        private bool _glyphPressed;
        private bool _dragging;
        private Point _downAt;

        internal TitleBar(Form owner)
        {
            _owner = owner;
            // 注意：这里不要开 OptimizedDoubleBuffer。开了之后控件会把自己缓冲区的第一行
            // 混合着刷到客户区最上面那行上，浅色主题下会在标题栏顶部留下一道深色细线。
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.ResizeRedraw | ControlStyles.Opaque, true);
            Dock = DockStyle.Top;
            Height = Ui.Px(34);
            BackColor = Ui.CaptionBg;
            Cursor = Cursors.Default;
            owner.SizeChanged += (_, _) =>
            {
                if (Height != Ui.Px(34)) Height = Ui.Px(34);
                Invalidate();
            };
            owner.TextChanged += (_, _) => Invalidate();
        }

        private int BtnW => Ui.Px(36);

        private Rectangle GlyphRect(int i) => new(Width - (3 - i) * BtnW, 0, BtnW, Height);

        private int HitTest(Point p)
        {
            for (int i = 0; i < 3; i++)
                if (GlyphRect(i).Contains(p)) return i;
            return -1;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (var back = new SolidBrush(Ui.CaptionBg)) g.FillRectangle(back, ClientRectangle);

            int left = Ui.Px(12);
            var ico = SmallIcon();
            if (ico != null)
            {
                int s = Ui.Px(16);
                g.DrawIcon(ico, new Rectangle(left, (Height - s) / 2, s, s));
                left += s + Ui.Px(8);
            }

            int textW = Math.Max(0, Math.Min(Width, Width - 3 * BtnW) - left + Ui.Px(8));
            if (textW > Ui.Px(12))
            {
                // 窗口很窄时标题用短名，别挤成「快捷打开 · …」这种
                string title = _owner.Text;
                var shortName = title.Split('·')[0].Trim();
                if (shortName.Length > 0 && TextRenderer.MeasureText(title, _font).Width > textW)
                    title = shortName;

                var tr = new Rectangle(left, 0, textW, Height);
                TextRenderer.DrawText(g, title, _font, tr, Ui.CaptionFg,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix |
                    TextFormatFlags.EndEllipsis);
            }

            for (int i = 0; i < 3; i++) DrawGlyph(g, i);
        }

        private Icon? SmallIcon()
        {
            if (_iconTried) return _smallIcon;
            _iconTried = true;
            try
            {
                var src = _owner.Icon ?? Ui.AppIcon;
                if (src != null)
                {
                    int s = Ui.Px(16);
                    _smallIcon = new Icon(src, new Size(s, s));
                }
            }
            catch
            {
                _smallIcon = null;
            }
            return _smallIcon;
        }

        private void DrawGlyph(Graphics g, int i)
        {
            var r = GlyphRect(i);
            bool hot = _hot == i;
            bool maxed = _owner.WindowState == FormWindowState.Maximized;

            if (hot)
            {
                // 悬停底色做成小圆角块，跟界面里的其他按钮风格一致
                var hr = new Rectangle(r.X + Ui.Px(2), r.Y + Ui.Px(5),
                                       r.Width - Ui.Px(4), r.Height - Ui.Px(10));
                if (hr.Width > 2 && hr.Height > 2)
                {
                    using var path = Ui.Rounded(hr, Ui.Px(6));
                    if (path.PointCount > 0)
                    {
                        using var hb = new SolidBrush(i == 2 ? Ui.Danger : Ui.CaptionBtnHover);
                        g.FillPath(hb, path);
                    }
                }
            }

            Color fg = hot && i == 2 ? Color.White : Ui.CaptionFg;
            using var pen = new Pen(fg, Math.Max(1f, 1f * Ui.Scale));

            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;
            int h = Ui.Px(5);

            switch (i)
            {
                case 0:
                    g.DrawLine(pen, cx - h, cy, cx + h, cy);
                    break;
                case 1:
                    if (maxed)
                    {
                        // 还原：两个叠在一起的方框
                        g.DrawRectangle(pen, cx - h + Ui.Px(1), cy - h, h * 2 - Ui.Px(2), h * 2 - Ui.Px(2));
                        g.DrawRectangle(pen, cx - h - Ui.Px(1), cy - h + Ui.Px(2), h * 2 - Ui.Px(2), h * 2 - Ui.Px(2));
                    }
                    else
                    {
                        g.DrawRectangle(pen, cx - h, cy - h, h * 2, h * 2);
                    }
                    break;
                default:
                    g.DrawLine(pen, cx - h, cy - h, cx + h, cy + h);
                    g.DrawLine(pen, cx - h, cy + h, cx + h, cy - h);
                    break;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int hot = HitTest(e.Location);
            if (hot != _hot)
            {
                _hot = hot;
                Cursor = hot >= 0 ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }

            // 按住标题栏拖动 → 交给系统做移动循环，Aero Snap / 拖到边缘贴边都保留
            if (_pressed && !_dragging && e.Button == MouseButtons.Left)
            {
                if (Math.Abs(e.X - _downAt.X) + Math.Abs(e.Y - _downAt.Y) > Ui.Px(4))
                {
                    _dragging = true;
                    _pressed = false;
                    _hot = -1;
                    Invalidate();
                    Chrome.DragMove(_owner.Handle);
                    _dragging = false;
                }
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hot != -1)
            {
                _hot = -1;
                Invalidate();
            }
            Cursor = Cursors.Default;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (HitTest(e.Location) >= 0) _glyphPressed = true;   // 点在最小化/最大化/关闭上
                else { _pressed = true; _downAt = e.Location; }        // 点在标题空白处 = 准备拖动
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                bool wasGlyph = _glyphPressed;
                _glyphPressed = false;
                _pressed = false;

                int i = HitTest(e.Location);
                if (wasGlyph && i >= 0)
                {
                    if (i == 0) _owner.WindowState = FormWindowState.Minimized;
                    else if (i == 1) ToggleMax();
                    else _owner.Close();
                    Invalidate();
                }
            }
            base.OnMouseUp(e);
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            // 双击标题栏空白处 = 最大化 / 还原（跟系统标题栏一致）
            if (HitTest(PointToClient(Cursor.Position)) < 0) ToggleMax();
            base.OnDoubleClick(e);
        }

        private void ToggleMax()
        {
            _owner.WindowState = _owner.WindowState == FormWindowState.Maximized
                ? FormWindowState.Normal
                : FormWindowState.Maximized;
            Invalidate();
        }
    }

    /// <summary>去掉系统标题栏所要用到的 Win32 小工具</summary>
    internal static class Chrome
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NCCALCSIZE_PARAMS
        {
            public RECT Rc0, Rc1, Rc2;
            public IntPtr Pos;
        }

        private const int WM_NCCALCSIZE = 0x0083;
        private const int WM_NCPAINT = 0x0085;
        private const int WM_NCACTIVATE = 0x0086;
        private const int WM_NCUAHDRAWCAPTION = 0x00AE;   // 未公开：系统让窗口自己画标题栏
        private const int WM_NCUAHDRAWFRAME = 0x00AF;     // 未公开：系统让窗口自己画边框
        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int HTCAPTION = 2;

        private const int SM_CXSIZEFRAME = 32;
        private const int SM_CYSIZEFRAME = 33;
        private const int SM_CXPADDEDBORDER = 92;

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int index);

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindowDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDc);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT rect);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X, Y;
        }

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr hWnd, ref POINT pt);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_FRAMECHANGED = 0x0020;
        private const uint SWP_NOREDRAW = 0x0008;

        /// <summary>
        /// 只挪位置、不触发任何重绘的移动（滚动用）。
        /// 普通 SetWindowPos 挪一个带几十个子窗口的容器，系统会挨个给子窗口排失效重绘，
        /// 单帧能卡掉几十甚至两百多毫秒，滚动就一顿一顿的；带 NOREDRAW 只改窗口位置，
        /// 由 DWM 直接合成新位置，卡片内容不需要重画。
        /// </summary>
        internal static void MoveNoRedraw(IntPtr hWnd, int x, int y)
        {
            if (hWnd == IntPtr.Zero) return;
            SetWindowPos(hWnd, IntPtr.Zero, x, y, 0, 0,
                SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_NOREDRAW);
        }

        /// <summary>

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOPMOST = 0x00000008;
        private static readonly IntPtr HWND_TOPMOST = new(-1);
        private static readonly IntPtr HWND_NOTOPMOST = new(-2);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong(IntPtr hWnd, int index);

        /// <summary>窗口当前是不是真的带 WS_EX_TOPMOST（跟上层的期望值可能不一致）</summary>
        internal static bool IsReallyTopMost(Form f)
        {
            if (!f.IsHandleCreated) return false;
            return (GetWindowLong(f.Handle, GWL_EXSTYLE) & WS_EX_TOPMOST) != 0;
        }

        /// <summary>
        /// 把置顶状态纠正回期望值。
        /// 系统在“摇动窗口最小化其他窗口”（Aero Shake）、极速拖动、某些还原/激活时序下
        /// 会把 WS_EX_TOPMOST 悄悄摘掉，之后窗口就沉下去了，所以这里定期对一下。
        /// </summary>
        internal static bool EnsureTopMost(Form f, bool want)
        {
            if (!f.IsHandleCreated || f.WindowState == FormWindowState.Minimized) return false;
            if (_suspendTopMost > 0) return false;   // 系统对话框正开着，先别抢最上层
            bool now = IsReallyTopMost(f);
            if (now == want) return false;

            Dbg($"置顶状态被改掉：期望={want} 实际={now}，重新设置");
            if (f.TopMost != want) f.TopMost = want;
            if (IsReallyTopMost(f) != want)
            {
                SetWindowPos(f.Handle, want ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0,
                    SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
            }
            return true;
        }

        private static DateTime _lastForceFix = DateTime.MinValue;

        /// <summary>把某个窗口顶到最上层（不移动、不改大小、不抢焦点）</summary>
        internal static void RaiseTopMost(Form f)
        {
            if (!f.IsHandleCreated) return;
            SetWindowPos(f.Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
        }

        private static int _suspendTopMost;

        /// <summary>
        /// 临时摘掉置顶，给系统自带的对话框（文件夹选择框、文件打开/保存框）让路；
        /// 这些窗口不受我们控制，主窗口还压在最上层的话会把它们盖住。Dispose 时恢复。
        /// </summary>
        internal static IDisposable SuspendTopMost(Form f)
        {
            var scopes = new List<IDisposable>();
            for (Form? cur = f; cur != null; cur = cur.Owner) scopes.Add(SuspendOne(cur));
            return new ChainScope(scopes);
        }

        private sealed class ChainScope : IDisposable
        {
            private readonly List<IDisposable> _scopes;
            private bool _done;

            internal ChainScope(List<IDisposable> scopes) => _scopes = scopes;

            public void Dispose()
            {
                if (_done) return;
                _done = true;
                for (int i = _scopes.Count - 1; i >= 0; i--) _scopes[i].Dispose();
            }
        }

        private static IDisposable SuspendOne(Form f)
        {
            bool was = IsReallyTopMost(f);
            _suspendTopMost++;
            if (was && f.IsHandleCreated)
            {
                f.TopMost = false;
                SetWindowPos(f.Handle, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
            }

            return new ResumeScope(f, was);
        }

        private sealed class ResumeScope : IDisposable
        {
            private readonly Form _f;
            private readonly bool _was;
            private bool _done;

            internal ResumeScope(Form f, bool was) { _f = f; _was = was; }

            public void Dispose()
            {
                if (_done) return;
                _done = true;
                _suspendTopMost--;
                if (_was && _f.IsHandleCreated && !_f.IsDisposed)
                {
                    _f.TopMost = true;
                    SetWindowPos(_f.Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
                }
            }
        }

        /// <summary>
        /// 把客户区顶到窗口最上边（只剩一圈缩放边框），系统标题栏就不再绘制了。
        /// 最大化的窗口会被系统放大一圈边框，这里同样内缩，客户区正好等于工作区。
        /// </summary>
        internal static bool HandleNcCalcSize(ref Message m)
        {
            if (m.Msg != WM_NCCALCSIZE) return false;
            try
            {
                int fx = GetSystemMetrics(SM_CXSIZEFRAME) + GetSystemMetrics(SM_CXPADDEDBORDER);
                int fy = GetSystemMetrics(SM_CYSIZEFRAME) + GetSystemMetrics(SM_CXPADDEDBORDER);

                if (m.WParam != IntPtr.Zero)
                {
                    var p = Marshal.PtrToStructure<NCCALCSIZE_PARAMS>(m.LParam);
                    p.Rc0.Left += fx;
                    p.Rc0.Right -= fx;
                    p.Rc0.Top += fy;
                    p.Rc0.Bottom -= fy;
                    Marshal.StructureToPtr(p, m.LParam, false);
                }
                else
                {
                    // wParam = FALSE：系统在重新商量客户区矩形，这里同样要撑满窗口，
                    // 否则默认处理会按“有标题栏”再算一遍，标题栏就冒出来了
                    if (GetWindowRect(m.HWnd, out var wr))
                    {
                        var r = new RECT
                        {
                            Left = wr.Left + fx,
                            Top = wr.Top + fy,
                            Right = wr.Right - fx,
                            Bottom = wr.Bottom - fy
                        };
                        Marshal.StructureToPtr(r, m.LParam, false);
                    }
                }

                m.Result = IntPtr.Zero;
                return true;
            }
            catch (Exception ex)
            {
                Dbg($"NCCALCSIZE 处理失败 wParam={m.WParam} lParam={m.LParam} {ex.GetType().Name}: {ex.Message}");
                return false;
            }
        }

        /// <summary>排查用：设了环境变量 WORK_NCDEBUG=1 才写 %TEMP%\work-nc-debug.log</summary>
        internal static void Dbg(string line)
        {
            try
            {
                if (Environment.GetEnvironmentVariable("WORK_NCDEBUG") != "1") return;
                File.AppendAllText(Path.Combine(Path.GetTempPath(), "work-nc-debug.log"),
                    $"{DateTime.Now:HH:mm:ss.fff} {line}{Environment.NewLine}");
            }
            catch
            {
            }
        }

        /// <summary>
        /// 激活 / 失活时系统会自己把标题栏画进非客户区（WM_NCACTIVATE 交给 DefWindowProc 就是这个后果：
        /// Alt+Tab 切回来那一下，浅蓝色的系统标题栏 + 系统边框直接盖在界面上）。
        /// 这里全部拦掉，边框自己刷。
        /// </summary>
        internal static bool HandleNcActivate(Form f, ref Message m)
        {
            if (m.Msg == WM_NCUAHDRAWCAPTION || m.Msg == WM_NCUAHDRAWFRAME)
            {
                m.Result = IntPtr.Zero;
                return true;
            }

            if (m.Msg != WM_NCACTIVATE) return false;

            m.Result = (IntPtr)1;        // 告诉系统“边框我已经处理好了”，别再去画
            RepaintFrame(f);
            return true;
        }

        /// <summary>兜底自检：万一某一刻系统又按“有标题栏”算了一遍非客户区（激活、还原、DPI 变化时都可能），
        /// 这里发现客户区被压下去了就强制重算一次，把标题栏挤回去。
        /// </summary>
        internal static void EnsureFrameless(Form f)
        {
            if (!f.IsHandleCreated || f.WindowState == FormWindowState.Minimized) return;
            try
            {
                int fx = GetSystemMetrics(SM_CXSIZEFRAME) + GetSystemMetrics(SM_CXPADDEDBORDER);
                int fy = GetSystemMetrics(SM_CYSIZEFRAME) + GetSystemMetrics(SM_CXPADDEDBORDER);

                if (!GetWindowRect(f.Handle, out var wr)) return;
                var pt = new POINT { X = 0, Y = 0 };
                if (!ClientToScreen(f.Handle, ref pt)) return;

                int top = pt.Y - wr.Top;
                int left = pt.X - wr.Left;
                if (top <= fy + 2 && left <= fx + 2) return;   // 正常：只剩一圈缩放边框

                // 万一这状态反复出现，别一直猛刷，1.5 秒最多纠正一次，避免闪烁
                if (DateTime.UtcNow - _lastForceFix < TimeSpan.FromMilliseconds(1500)) return;
                _lastForceFix = DateTime.UtcNow;

                Dbg($"客户区被系统压缩了：上={top} 左={left}（应为 {fy}/{fx}），强制重算");
                SetWindowPos(f.Handle, IntPtr.Zero, 0, 0, 0, 0,
                    SWP_NOSIZE | SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED);
                RepaintFrame(f);
            }
            catch
            {
            }
        }

        /// <summary>非客户区（那圈缩放边框）自己刷成主题色，否则会透出桌面</summary>
        internal static bool HandleNcPaint(Form f, ref Message m)
        {
            if (m.Msg != WM_NCPAINT) return false;
            IntPtr hdc = GetWindowDC(f.Handle);
            if (hdc == IntPtr.Zero) return false;
            try
            {
                // 千万不能用 f.Bounds / f.ClientRectangle：它们由 WinForms 在 WM_MOVE / WM_SIZE
                // 之后才更新，而 WM_NCPAINT 可能先到。拖动窗口时这两者会差一个位移量，
                // 排除客户区的那块矩形就整体偏移，非客户区底色会被刷进客户区，
                // 看起来就是“框里多出一条底色带 / 拖动时画面发花”。
                // 这里全部改用实时 API，保证和窗口当前状态严格一致。
                if (!GetWindowRect(f.Handle, out var wr)) return false;
                if (!GetClientRect(f.Handle, out var crLocal)) return false;
                var origin = new POINT { X = 0, Y = 0 };
                if (!ClientToScreen(f.Handle, ref origin)) return false;

                int ww = wr.Right - wr.Left;
                int wh = wr.Bottom - wr.Top;
                if (ww <= 0 || wh <= 0) return false;

                int cw = crLocal.Right - crLocal.Left;
                int ch = crLocal.Bottom - crLocal.Top;

                using (var g = Graphics.FromHdc(hdc))
                {
                    g.SmoothingMode = SmoothingMode.None;
                    using var rgn = new Region(new Rectangle(0, 0, ww, wh));
                    // 系统真正绘制的客户区比 ClientRectangle 往里偏 1px，只按 ClientRectangle 排掉
                    // 会剩下一圈 1px 的客户区没人画：既不跟着主题重绘，浅色主题下就是一条黑线。
                    // 这里多排掉 1px，把这一圈也刷成标题栏底色（子控件本来就不画这一圈，不会被盖掉）。
                    const int inner = 1;
                    int iw = Math.Max(0, cw - inner * 2);
                    int ih = Math.Max(0, ch - inner * 2);
                    rgn.Exclude(new Rectangle(origin.X - wr.Left + inner, origin.Y - wr.Top + inner, iw, ih));
                    g.SetClip(rgn, CombineMode.Replace);
                    using (var b = new SolidBrush(Ui.CaptionBg))
                        g.FillRectangle(b, 0, 0, ww, wh);
                    using (var pen = new Pen(Ui.Border))
                        g.DrawRectangle(pen, 0, 0, ww - 1, wh - 1);
                }
            }
            catch
            {
            }
            finally
            {
                ReleaseDC(f.Handle, hdc);
            }
            m.Result = IntPtr.Zero;
            return true;
        }

        /// <summary>主题切换后让那圈边框按新配色重画</summary>
        internal static void RepaintFrame(Form f)
        {
            if (f == null || !f.IsHandleCreated) return;
            try { SendMessage(f.Handle, WM_NCPAINT, (IntPtr)1, IntPtr.Zero); }
            catch
            {
            }
        }

        /// <summary>以系统标题栏的方式拖动窗口（保留贴边、双击最大化等系统行为）</summary>
        internal static void DragMove(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return;
            try
            {
                ReleaseCapture();
                SendMessage(hWnd, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
            }
            catch
            {
            }
        }
    }
}