using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Work
{
    internal static class Ui
    {
        [DllImport("user32.dll")]
        private static extern uint GetDpiForSystem();

        /// <summary>系统缩放比例（96 DPI = 1.0），布局与字体保持一致</summary>
        internal static readonly float Scale = ReadScale();

        private static float ReadScale()
        {
            try
            {
                uint dpi = GetDpiForSystem();
                if (dpi >= 72 && dpi <= 480) return dpi / 96f;
            }
            catch
            {
            }
            try
            {
                using var g = Graphics.FromHwnd(IntPtr.Zero);
                if (g.DpiX >= 72) return g.DpiX / 96f;
            }
            catch
            {
            }
            return 1f;
        }

        internal static int Px(int v) => (int)Math.Round(v * Scale);

        // ---------------------------------------------------------------- 主题
        // 浅色 / 夜间两套配色。所有自绘控件都从这里取色，切换主题后重绘即可。

        internal static bool Dark { get; private set; }

        internal static Color Accent { get; private set; } = Color.FromArgb(47, 111, 237);
        internal static Color AccentHover { get; private set; } = Color.FromArgb(38, 98, 216);
        internal static Color AccentDown { get; private set; } = Color.FromArgb(32, 88, 200);
        internal static Color Bg { get; private set; } = Color.FromArgb(245, 247, 250);
        internal static Color Border { get; private set; } = Color.FromArgb(226, 232, 240);
        internal static Color Hover { get; private set; } = Color.FromArgb(247, 250, 255);
        internal static Color TextMain { get; private set; } = Color.FromArgb(26, 38, 58);
        internal static Color TextSub { get; private set; } = Color.FromArgb(141, 151, 169);
        internal static Color TextLabel { get; private set; } = Color.FromArgb(90, 100, 118);
        internal static Color TextBody { get; private set; } = Color.FromArgb(72, 84, 104);
        internal static Color Danger { get; private set; } = Color.FromArgb(217, 45, 32);
        internal static Color PanelLine { get; private set; } = Color.FromArgb(228, 233, 241);

        /// <summary>顶栏底色</summary>
        internal static Color BarBg { get; private set; } = Color.FromArgb(249, 251, 254);
        /// <summary>底部提示条底色</summary>
        internal static Color StatusBg { get; private set; } = Color.FromArgb(252, 253, 255);
        /// <summary>卡片 / 弹窗 / 输入框底色</summary>
        internal static Color CardBg { get; private set; } = Color.White;
        internal static Color HintFg { get; private set; } = Color.FromArgb(150, 160, 178);

        /// <summary>顶栏小按钮</summary>
        internal static Color BarBtnBg { get; private set; } = Color.FromArgb(240, 244, 251);
        internal static Color BarBtnFg { get; private set; } = Color.FromArgb(62, 76, 98);
        internal static Color BarBtnBorder { get; private set; } = Color.FromArgb(223, 230, 240);
        internal static Color BarBtnHover { get; private set; } = Color.FromArgb(230, 239, 253);
        internal static Color BarBtnDown { get; private set; } = Color.FromArgb(218, 231, 252);

        /// <summary>描边按钮（次要按钮）</summary>
        internal static Color SecondBg { get; private set; } = Color.White;
        internal static Color SecondFg { get; private set; } = Color.FromArgb(70, 82, 102);
        internal static Color SecondBorder { get; private set; } = Color.FromArgb(216, 224, 236);
        internal static Color SecondHover { get; private set; } = Color.FromArgb(244, 247, 252);
        internal static Color SecondDown { get; private set; } = Color.FromArgb(235, 241, 250);

        /// <summary>输入框描边</summary>
        internal static Color FieldBorder { get; private set; } = Color.FromArgb(214, 221, 232);
        /// <summary>虚线“新增入口”卡片</summary>
        internal static Color AddCardBorder { get; private set; } = Color.FromArgb(196, 206, 220);
        internal static Color AddCardHover { get; private set; } = Color.FromArgb(240, 246, 255);

        /// <summary>右键菜单：悬停底色 / 选中描边</summary>
        internal static Color MenuHover { get; private set; } = Color.FromArgb(237, 243, 255);
        internal static Color MenuHoverBorder { get; private set; } = Color.FromArgb(214, 228, 252);
        internal static Color MenuPressed { get; private set; } = Color.FromArgb(230, 240, 255);
        internal static Color MenuCheck { get; private set; } = Color.FromArgb(224, 236, 255);

        /// <summary>自绘标题栏：底色比顶栏再深一档，但保持界面同色调（不用纯黑）</summary>
        internal static Color CaptionBg { get; private set; } = Color.FromArgb(238, 242, 248);
        internal static Color CaptionFg { get; private set; } = Color.FromArgb(26, 38, 58);
        internal static Color CaptionBtnHover { get; private set; } = Color.FromArgb(226, 233, 242);

        /// <summary>切换夜间 / 浅色主题</summary>
        internal static void SetDark(bool dark)
        {
            Dark = dark;
            if (dark)
            {
                Accent = Color.FromArgb(88, 143, 255);
                AccentHover = Color.FromArgb(108, 158, 255);
                AccentDown = Color.FromArgb(70, 126, 240);
                Bg = Color.FromArgb(22, 25, 31);
                Border = Color.FromArgb(52, 58, 68);
                Hover = Color.FromArgb(38, 44, 53);
                TextMain = Color.FromArgb(232, 236, 244);
                TextSub = Color.FromArgb(139, 149, 165);
                TextLabel = Color.FromArgb(168, 178, 194);
                TextBody = Color.FromArgb(185, 194, 208);
                Danger = Color.FromArgb(249, 112, 102);
                PanelLine = Color.FromArgb(42, 48, 58);

                BarBg = Color.FromArgb(28, 32, 39);
                StatusBg = Color.FromArgb(26, 30, 36);
                CardBg = Color.FromArgb(34, 39, 47);
                HintFg = Color.FromArgb(124, 134, 150);

                BarBtnBg = Color.FromArgb(40, 46, 55);
                BarBtnFg = Color.FromArgb(199, 208, 222);
                BarBtnBorder = Color.FromArgb(56, 63, 74);
                BarBtnHover = Color.FromArgb(50, 58, 70);
                BarBtnDown = Color.FromArgb(58, 67, 80);

                SecondBg = Color.FromArgb(40, 46, 55);
                SecondFg = Color.FromArgb(199, 208, 222);
                SecondBorder = Color.FromArgb(58, 65, 77);
                SecondHover = Color.FromArgb(48, 55, 66);
                SecondDown = Color.FromArgb(56, 64, 77);

                FieldBorder = Color.FromArgb(60, 68, 80);
                AddCardBorder = Color.FromArgb(66, 74, 88);
                AddCardHover = Color.FromArgb(36, 44, 55);

                MenuHover = Color.FromArgb(44, 54, 70);
                MenuHoverBorder = Color.FromArgb(62, 78, 104);
                MenuPressed = Color.FromArgb(52, 64, 82);
                MenuCheck = Color.FromArgb(60, 76, 100);

                CaptionBg = Color.FromArgb(20, 23, 29);
                CaptionFg = Color.FromArgb(226, 231, 240);
                CaptionBtnHover = Color.FromArgb(40, 46, 56);
            }
            else
            {
                Accent = Color.FromArgb(47, 111, 237);
                AccentHover = Color.FromArgb(38, 98, 216);
                AccentDown = Color.FromArgb(32, 88, 200);
                Bg = Color.FromArgb(245, 247, 250);
                Border = Color.FromArgb(226, 232, 240);
                Hover = Color.FromArgb(247, 250, 255);
                TextMain = Color.FromArgb(26, 38, 58);
                TextSub = Color.FromArgb(141, 151, 169);
                TextLabel = Color.FromArgb(90, 100, 118);
                TextBody = Color.FromArgb(72, 84, 104);
                Danger = Color.FromArgb(217, 45, 32);
                PanelLine = Color.FromArgb(228, 233, 241);

                BarBg = Color.FromArgb(249, 251, 254);
                StatusBg = Color.FromArgb(252, 253, 255);
                CardBg = Color.White;
                HintFg = Color.FromArgb(150, 160, 178);

                BarBtnBg = Color.FromArgb(240, 244, 251);
                BarBtnFg = Color.FromArgb(62, 76, 98);
                BarBtnBorder = Color.FromArgb(223, 230, 240);
                BarBtnHover = Color.FromArgb(230, 239, 253);
                BarBtnDown = Color.FromArgb(218, 231, 252);

                SecondBg = Color.White;
                SecondFg = Color.FromArgb(70, 82, 102);
                SecondBorder = Color.FromArgb(216, 224, 236);
                SecondHover = Color.FromArgb(244, 247, 252);
                SecondDown = Color.FromArgb(235, 241, 250);

                FieldBorder = Color.FromArgb(214, 221, 232);
                AddCardBorder = Color.FromArgb(196, 206, 220);
                AddCardHover = Color.FromArgb(240, 246, 255);

                MenuHover = Color.FromArgb(237, 243, 255);
                MenuHoverBorder = Color.FromArgb(214, 228, 252);
                MenuPressed = Color.FromArgb(230, 240, 255);
                MenuCheck = Color.FromArgb(224, 236, 255);

                CaptionBg = Color.FromArgb(238, 242, 248);
                CaptionFg = Color.FromArgb(26, 38, 58);
                CaptionBtnHover = Color.FromArgb(226, 233, 242);
            }
        }

        /// <summary>有颜色标记的卡片底色：把标记色往底色里兑，深浅主题都适配</summary>
        internal static Color Tint(Color accent, float amount) => Blend(accent, CardBg, amount);

        internal static Color Blend(Color a, Color b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * t),
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        private static readonly Font UiFont = new("Microsoft YaHei UI", 9F);

        /// <summary>程序图标（来自内嵌的 res\app.ico），失败返回 null</summary>
        internal static Icon? AppIcon
        {
            get
            {
                if (_appIcon == null && !_iconTried)
                {
                    _iconTried = true;
                    try
                    {
                        using var s = typeof(Ui).Assembly.GetManifestResourceStream("Work.app.ico");
                        if (s != null) _appIcon = new Icon(s);
                    }
                    catch
                    {
                        _appIcon = null;
                    }
                }
                return _appIcon;
            }
        }

        private static Icon? _appIcon;
        private static bool _iconTried;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hwnd, IntPtr rect, IntPtr region, uint flags);

        /// <summary>让任意窗口的标题栏跟随主题（夜间主题下不再是刺眼的白色标题栏）</summary>
        internal static void ApplyTitleBar(Form f)
        {
            if (f == null || !f.IsHandleCreated) return;
            int on = Dark ? 1 : 0;
            try
            {
                // 20 = DWMWA_USE_IMMERSIVE_DARK_MODE（Win10 2004+），19 是更早版本的编号
                if (DwmSetWindowAttribute(f.Handle, 20, ref on, sizeof(int)) != 0)
                    DwmSetWindowAttribute(f.Handle, 19, ref on, sizeof(int));

                // 属性改完系统不一定马上重画：先按失活刷一次再刷回激活，标题栏才会整块换色
                SendMessage(f.Handle, 0x0086, IntPtr.Zero, IntPtr.Zero);   // WM_NCACTIVATE(false)
                SendMessage(f.Handle, 0x0086, (IntPtr)1, IntPtr.Zero);     // WM_NCACTIVATE(true)
                RedrawWindow(f.Handle, IntPtr.Zero, IntPtr.Zero, 0x0001 | 0x0100 | 0x0400);
            }
            catch
            {
                // 老系统上没有这个属性，忽略即可
            }
        }

        private static Form? OwnerForm(IWin32Window? owner) =>
            owner as Form ?? (owner as Control)?.FindForm();

        /// <summary>
        /// 弹出自家写的模态窗（输入框、提示框）。
        /// 主窗口置顶时弹窗也必须置顶，否则非置顶的弹窗会被顶到主窗口下面去——
        /// 模态循环又把主窗口禁用了，用户看到的就是“窗口卡死、点什么都动不了”。
        /// </summary>
        internal static DialogResult ShowModal(Form dlg, IWin32Window? owner)
        {
            var f = OwnerForm(owner);
            if (f != null && Chrome.IsReallyTopMost(f))
            {
                dlg.TopMost = true;
                dlg.Shown += (_, _) => Chrome.RaiseTopMost(dlg);
            }

            return owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog();
        }

        /// <summary>
        /// 弹出系统自带的对话框（文件夹选择框、文件打开/保存框）。
        /// 这类窗口不归我们画，没法让它置顶，所以反过来：打开期间先摘掉主窗口的置顶，
        /// 关掉再恢复，避免系统对话框被压在置顶的主窗口下面。
        /// </summary>
        internal static DialogResult ShowShellDialog(CommonDialog dlg, Form? owner)
        {
            if (owner == null) return dlg.ShowDialog();
            using (Chrome.SuspendTopMost(owner))
                return dlg.ShowDialog(owner);
        }

        /// <summary>统一风格的右键菜单（白底 + 蓝色悬停 + 细边框）</summary>
        internal static void StyleMenu(ContextMenuStrip menu, float fontSize = 9.5f)
        {
            Font font = MenuFont(fontSize);
            if (!(ToolStripManager.Renderer is FlatMenuRenderer)) ToolStripManager.Renderer = new FlatMenuRenderer();

            menu.Renderer = ToolStripManager.Renderer;
            menu.ShowImageMargin = false;
            menu.ShowCheckMargin = false;
            menu.BackColor = CardBg;
            menu.ForeColor = TextMain;
            menu.Font = font;
            menu.Padding = new Padding(0, Px(4), 0, Px(4));
            menu.DropShadowEnabled = true;

            // 菜单项在建好后改父级 Font 不会自动继承，必须逐项显式设置；子菜单同理
            void StyleItem(ToolStripMenuItem mi)
            {
                // 「颜色标记」这类自带语义色的项保留自己的颜色（Tag="color"），其余一律跟随主题文字色
                if ((mi.Tag as string) != "color") mi.ForeColor = TextMain;
                mi.Font = font;
                mi.Padding = new Padding(Px(6), Px(2), Px(6), Px(3));
                mi.DropDown.Renderer = ToolStripManager.Renderer;
                mi.DropDown.Font = font;
                if (mi.DropDown is ToolStripDropDownMenu dm)
                {
                    dm.ShowImageMargin = false;
                    dm.ShowCheckMargin = false;
                }
                mi.DropDown.BackColor = CardBg;
                mi.DropDown.Padding = new Padding(0, Px(4), 0, Px(4));
                foreach (ToolStripItem sub in mi.DropDownItems)
                {
                    if (sub is ToolStripMenuItem smi) StyleItem(smi);
                }
            }

            foreach (ToolStripItem item in menu.Items)
            {
                if (item is ToolStripMenuItem mi)
                {
                    StyleItem(mi);
                }
                else if (item is ToolStripSeparator sep) sep.Padding = new Padding(0);
            }
        }

        private static readonly Dictionary<float, Font> MenuFonts = new();

        private static Font MenuFont(float size)
        {
            lock (MenuFonts)
            {
                if (!MenuFonts.TryGetValue(size, out var f))
                {
                    f = new Font("Microsoft YaHei UI", size);
                    MenuFonts[size] = f;
                }
                return f;
            }
        }

        /// <summary>统一风格的普通按钮：primary = 主色底白字，secondary = 描边按钮（都是圆角，不用方角原生按钮）</summary>
        internal static Button MakeButton(string text, int width, int height, bool primary)
        {
            var b = new RoundButton(text, Px(width), Px(height),
                primary ? BtnKind.Primary : BtnKind.Secondary);
            StyleButton(b, primary);
            return b;
        }

        /// <summary>按当前主题刷新按钮配色（切换夜间模式后调用）</summary>
        internal static void StyleButton(Button b, bool primary)
        {
            if (b is RoundButton rb)
            {
                rb.Kind = primary ? BtnKind.Primary : BtnKind.Secondary;
                rb.Invalidate();
                return;
            }

            b.UseVisualStyleBackColor = false;
            if (primary)
            {
                b.BackColor = Accent;
                b.ForeColor = Color.White;
                b.FlatAppearance.BorderSize = 0;
                b.FlatAppearance.MouseOverBackColor = AccentHover;
                b.FlatAppearance.MouseDownBackColor = AccentDown;
            }
            else
            {
                b.BackColor = SecondBg;
                b.ForeColor = SecondFg;
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = SecondBorder;
                b.FlatAppearance.MouseOverBackColor = SecondHover;
                b.FlatAppearance.MouseDownBackColor = SecondDown;
            }
        }

        /// <summary>顶栏那种贴在工具条上的小按钮</summary>
        internal static void StyleBarButton(Button b)
        {
            if (b is RoundButton rb)
            {
                rb.Kind = BtnKind.Bar;
                rb.Invalidate();
                return;
            }

            b.UseVisualStyleBackColor = false;
            b.BackColor = BarBtnBg;
            b.ForeColor = BarBtnFg;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = BarBtnBorder;
            b.FlatAppearance.MouseOverBackColor = BarBtnHover;
            b.FlatAppearance.MouseDownBackColor = BarBtnDown;
        }

        internal static GraphicsPath Rounded(Rectangle r, int radius)
        {
            var gp = new GraphicsPath();
            if (r.Width <= 2 || r.Height <= 2) return gp;
            radius = Math.Max(0, Math.Min(radius, Math.Min(r.Width, r.Height) / 2));
            if (radius <= 0) { gp.AddRectangle(r); return gp; }
            int d = radius * 2;
            gp.AddArc(r.X, r.Y, d, d, 180, 90);
            gp.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            gp.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            gp.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            gp.CloseFigure();
            return gp;
        }
    }

    /// <summary>按钮配色角色：主色 / 描边 / 顶栏小按钮</summary>
    internal enum BtnKind
    {
        Primary,
        Secondary,
        Bar
    }

    /// <summary>自绘圆角按钮：所有配色都实时读 Ui 里的主题色，切主题只需 Invalidate</summary>
    internal sealed class RoundButton : Button
    {
        private BtnKind _kind = BtnKind.Secondary;
        private bool _hover;
        private bool _down;

        internal RoundButton(string text, int width, int height, BtnKind kind)
        {
            Text = text;
            _kind = kind;
            Size = new Size(width, height);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            TabStop = false;
            Font = new Font("Microsoft YaHei UI", 9.5F,
                kind == BtnKind.Primary ? FontStyle.Bold : FontStyle.Regular);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Opaque, true);
            BackColor = Color.Transparent;
        }

        /// <summary>
        /// 把控件窗口裁成圆角，避免原生 Button 在矩形边界上留下 1px 方角描边。
        /// </summary>
        private void ApplyShape()
        {
            if (Width < 6 || Height < 6) return;
            int radius = _kind == BtnKind.Bar ? Ui.Px(7) : Ui.Px(8);
            using (var path = Ui.Rounded(new Rectangle(0, 0, Width, Height), radius))
            {
                if (path.PointCount == 0) return;
                var old = Region;
                Region = new Region(path);
                old?.Dispose();
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyShape();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ApplyShape();
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        internal BtnKind Kind
        {
            get => _kind;
            set
            {
                if (_kind == value) return;
                _kind = value;
                Font = new Font("Microsoft YaHei UI", 9.5F,
                    value == BtnKind.Primary ? FontStyle.Bold : FontStyle.Regular);
                ApplyShape();
                Invalidate();
            }
        }

        /// <summary>描边按钮但文字用主色（比如「编辑」）</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        internal bool AccentText { get; set; }

        /// <summary>指定文字色（比如删除按钮选中时变红），Color.Empty 表示跟主题走</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        internal Color TextOverride { get; set; } = Color.Empty;

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            // 圆角外面的四个角要跟父容器同色，否则会露出一块方角
            var parentBg = Parent?.BackColor ?? Ui.Bg;
            if (parentBg.IsEmpty) parentBg = Ui.Bg;
            using (var back = new SolidBrush(parentBg)) g.FillRectangle(back, ClientRectangle);

            Color fill, border, fg;
            int radius;
            switch (_kind)
            {
                case BtnKind.Primary:
                    fill = _down ? Ui.AccentDown : _hover ? Ui.AccentHover : Ui.Accent;
                    border = fill;
                    fg = Color.White;
                    radius = Ui.Px(8);
                    break;
                case BtnKind.Bar:
                    fill = _down ? Ui.BarBtnDown : _hover ? Ui.BarBtnHover : Ui.BarBtnBg;
                    border = Ui.BarBtnBorder;
                    fg = Ui.BarBtnFg;
                    radius = Ui.Px(7);
                    break;
                default:
                    fill = _down ? Ui.SecondDown : _hover ? Ui.SecondHover : Ui.SecondBg;
                    border = Ui.SecondBorder;
                    fg = AccentText ? Ui.Accent : Ui.SecondFg;
                    radius = Ui.Px(8);
                    break;
            }

            if (!Enabled)
            {
                fill = _kind == BtnKind.Primary ? Ui.Tint(Ui.Accent, 0.55f) : Ui.SecondBg;
                border = _kind == BtnKind.Primary ? fill : Ui.SecondBorder;
                fg = _kind == BtnKind.Primary ? Color.White : Ui.TextSub;
            }
            else if (_kind != BtnKind.Primary && TextOverride != Color.Empty)
            {
                fg = TextOverride;
            }

            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Ui.Rounded(r, radius))
            {
                if (path.PointCount > 0)
                {
                    using var brush = new SolidBrush(fill);
                    g.FillPath(brush, path);
                    if (_kind != BtnKind.Primary || !Enabled)
                    {
                        using var pen = new Pen(border, 1f);
                        g.DrawPath(pen, path);
                    }
                }
            }

            var textRect = new Rectangle(Ui.Px(5), 0, Math.Max(4, Width - Ui.Px(10)), Height);
            TextRenderer.DrawText(g, Text, Font, textRect, fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>
    /// 「复用窗口」开关：左边文字 + 右边胶囊滑钮，颜色全部实时取主题色，
    /// 开 = 强调色底、滑块靠右；关 = 灰底、滑块靠左。切主题只需 Invalidate。
    /// </summary>
    internal sealed class SwitchButton : Control
    {
        private bool _on;
        private bool _hover;
        private bool _down;

        internal event Action<bool>? Toggled;

        internal SwitchButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.Opaque, true);
            BackColor = Ui.Bg;
            Font = new Font("Microsoft YaHei UI", 8.5F);
            Cursor = Cursors.Hand;
            Size = new Size(Ui.Px(104), Ui.Px(26));
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        internal bool ShowCaption { get; set; } = true;

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        internal string Caption { get; set; } = "复用窗口";

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        internal bool On
        {
            get => _on;
            set
            {
                if (_on == value) return;
                _on = value;
                Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && _down)
            {
                _down = false;
                On = !On;
                Invalidate();
                Toggled?.Invoke(On);
            }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Ui.Bg);
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int pillW = Ui.Px(34);
            int pillH = Ui.Px(18);
            int pillX = Width - pillW - Ui.Px(1);
            int pillY = (Height - pillH) / 2;

            var fg = _on ? Ui.TextMain : (_hover ? Ui.TextBody : Ui.TextSub);
            if (ShowCaption)
            {
                var textRect = new Rectangle(0, 0, Math.Max(4, pillX - Ui.Px(8)), Height);
                TextRenderer.DrawText(g, Caption, Font, textRect, fg,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }

            // 胶囊底：开=强调色，关=描边灰（两套主题都用 Blend 出来，保证都不刺眼）
            var track = _on
                ? (_down ? Ui.AccentDown : (_hover ? Ui.AccentHover : Ui.Accent))
                : Ui.Blend(Ui.Border, Ui.TextSub, _hover ? 0.55f : 0.35f);

            using (var path = Ui.Rounded(new Rectangle(pillX, pillY, pillW, pillH), pillH / 2))
            {
                if (path.PointCount > 0)
                {
                    using var brush = new SolidBrush(track);
                    g.FillPath(brush, path);
                }
            }

            // 滑块
            int knob = pillH - Ui.Px(4);
            int knobX = _on ? pillX + pillW - knob - Ui.Px(2) : pillX + Ui.Px(2);
            using (var brush = new SolidBrush(Color.White))
                g.FillEllipse(brush, knobX, pillY + Ui.Px(2), knob, knob);
        }
    }

    /// <summary>顶栏的项目选择器：圆角描边 + 下拉菜单，替代方硬的 ComboBox</summary>
    internal sealed class ProjectPicker : Control
    {
        private readonly List<string> _items = new();
        private int _index = -1;
        private bool _hover;
        private ContextMenuStrip? _menu;
        private long _closedTicks;
        private bool _closedByItem;

        internal event EventHandler? SelectionChanged;

        internal ProjectPicker()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = new Font("Microsoft YaHei UI", 9.5F);
            Cursor = Cursors.Hand;
            TabStop = false;
            Size = new Size(Ui.Px(180), Ui.Px(28));
        }

        internal int Count => _items.Count;

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        internal int SelectedIndex
        {
            get => _index;
            set
            {
                int v = _items.Count == 0 ? -1 : Math.Clamp(value, 0, _items.Count - 1);
                if (_index == v) return;
                _index = v;
                Invalidate();
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        internal void SetItems(IEnumerable<string> names, int index)
        {
            _items.Clear();
            _items.AddRange(names);
            _index = _items.Count == 0 ? -1 : Math.Clamp(index, 0, _items.Count - 1);
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left) return;

            // 菜单还开着：这一下就当「收起来」，不要又弹一个新的
            if (_menu != null)
            {
                CloseMenu();
                return;
            }

            // 点击别处时菜单会先自己关掉，然后这次点击才落到这里；
            // 如果刚刚才因为「点了外面」关掉，就不再重新展开，实现点第二次收起
            if (!_closedByItem && _closedTicks != 0 &&
                Environment.TickCount64 - _closedTicks < 600)
            {
                _closedTicks = 0;
                return;
            }

            OpenMenu();
        }

        private void CloseMenu()
        {
            var m = _menu;
            _menu = null;
            _closedTicks = Environment.TickCount64;
            _closedByItem = false;
            try { m?.Close(); }
            catch { /* 已经销毁 */ }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var parentBg = Parent?.BackColor ?? Ui.BarBg;
            if (parentBg.IsEmpty) parentBg = Ui.BarBg;
            using (var back = new SolidBrush(parentBg)) g.FillRectangle(back, ClientRectangle);

            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Ui.Rounded(r, Ui.Px(7)))
            {
                if (path.PointCount > 0)
                {
                    using var brush = new SolidBrush(_hover ? Ui.BarBtnHover : Ui.BarBtnBg);
                    g.FillPath(brush, path);
                    using var pen = new Pen(_hover ? Ui.Accent : Ui.BarBtnBorder, 1f);
                    g.DrawPath(pen, path);
                }
            }

            int arrow = Ui.Px(15);
            var textRect = new Rectangle(Ui.Px(10), 0, Math.Max(4, Width - Ui.Px(10) - arrow), Height);
            var text = _index >= 0 && _index < _items.Count ? _items[_index] : "（没有项目）";
            TextRenderer.DrawText(g, text, Font, textRect, Ui.TextMain,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);

            // 小箭头
            float s = Ui.Scale;
            int cx = Width - Ui.Px(14), cy = Height / 2;
            using var penArrow = new Pen(Ui.TextSub, Math.Max(1.2f, 1.2f * s))
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawLines(penArrow, new[]
            {
                new PointF(cx - 4 * s, cy - 2f * s),
                new PointF(cx, cy + 2.4f * s),
                new PointF(cx + 4 * s, cy - 2f * s)
            });
        }

        private void OpenMenu()
        {
            var menu = new ContextMenuStrip { ShowImageMargin = false, ShowCheckMargin = false };
            if (_items.Count == 0)
            {
                menu.Items.Add(new ToolStripMenuItem("还没有项目") { Enabled = false });
            }
            for (int i = 0; i < _items.Count; i++)
            {
                var it = new ToolStripMenuItem(_items[i]);
                if (i == _index)
                {
                    // 当前项目用主色 + Tag="color"，让菜单样式别把它刷成普通文字色
                    it.Tag = "color";
                    it.ForeColor = Ui.Accent;
                }
                int pick = i;
                it.Click += (_, _) => SelectedIndex = pick;
                menu.Items.Add(it);
            }

            Ui.StyleMenu(menu, 9.5f);
            menu.Closed += (_, e) =>
            {
                if (ReferenceEquals(_menu, menu)) _menu = null;
                _closedTicks = Environment.TickCount64;
                _closedByItem = e.CloseReason == ToolStripDropDownCloseReason.ItemClicked;
                try { BeginInvoke(new Action(menu.Dispose)); }
                catch { /* 控件已销毁，交给 GC */ }
            };
            _menu = menu;
            _closedTicks = 0;
            menu.Show(this, new Point(0, Height + Ui.Px(4)));
        }
    }

    /// <summary>极简滚动条：只有一根圆角滑块，不滚的时候淡出消失</summary>
    internal sealed class ThinScrollBar : Control
    {
        private readonly System.Windows.Forms.Timer _anim = new() { Interval = 30 };
        private int _alpha;
        private int _hold;
        private int _value;
        private int _max;
        private int _view;
        private bool _hover;
        private bool _drag;
        private int _dragOffset;

        internal event Action<int>? Scrolled;

        internal ThinScrollBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Width = Ui.Px(8);
            BackColor = Ui.Bg;
            Visible = false;
            _anim.Tick += OnAnimTick;
        }

        internal void SetRange(int view, int max)
        {
            _view = Math.Max(0, view);
            _max = Math.Max(0, max);
            _value = Math.Clamp(_value, 0, _max);
            if (_max <= 0)
            {
                _alpha = 0;
                Visible = false;
                _anim.Stop();
            }
            Invalidate();
        }

        internal void SetValue(int v)
        {
            _value = Math.Clamp(v, 0, _max);
            Invalidate();
        }

        /// <summary>滚动 / 鼠标靠右时把滑块亮出来，然后自动淡出</summary>
        internal void Pulse()
        {
            if (_max <= 0) return;
            Visible = true;
            _alpha = 255;
            _hold = 800;
            if (!_anim.Enabled) _anim.Start();
            Invalidate();
        }

        private void OnAnimTick(object? sender, EventArgs e)
        {
            if (_hover || _drag)
            {
                _hold = 800;
                _alpha = 255;
                Invalidate();
                return;
            }
            if (_hold > 0)
            {
                _hold -= _anim.Interval;
                return;
            }
            _alpha -= 32;
            if (_alpha <= 0)
            {
                _alpha = 0;
                _anim.Stop();
                Visible = false;
            }
            Invalidate();
        }

        private Rectangle ThumbRect()
        {
            int pad = Ui.Px(3);
            int track = Math.Max(1, Height - pad * 2);
            int wThumb = Math.Max(Ui.Px(3), Width - Ui.Px(4));
            int total = _max + Math.Max(1, _view);
            int th = Math.Max(Ui.Px(26), (int)(track * (_view / (float)total)));
            if (th > track) th = track;
            int y = pad + (_max <= 0 ? 0 : (int)((track - th) * (_value / (float)_max)));
            return new Rectangle((Width - wThumb) / 2, y, wThumb, th);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Ui.Bg);
            if (_max <= 0 || _alpha <= 0) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int baseAlpha = Ui.Dark ? 108 : 82;
            if (_hover || _drag) baseAlpha = Ui.Dark ? 168 : 132;
            int a = _alpha * baseAlpha / 255;
            var color = Color.FromArgb(Math.Clamp(a, 0, 255), Ui.TextSub);

            var th = ThumbRect();
            using var path = Ui.Rounded(th, Math.Max(2, th.Width / 2));
            if (path.PointCount > 0)
            {
                using var brush = new SolidBrush(color);
                g.FillPath(brush, path);
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Pulse(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || _max <= 0) return;

            var th = ThumbRect();
            if (e.Y < th.Top || e.Y > th.Bottom)
            {
                // 点空白处：直接把滑块跳到这里
                int pad = Ui.Px(3);
                int track = Math.Max(1, Height - pad * 2);
                float t = (e.Y - pad - th.Height / 2f) / Math.Max(1, track - th.Height);
                ScrollTo((int)Math.Round(Math.Clamp(t, 0f, 1f) * _max));
                th = ThumbRect();
            }
            _drag = true;
            _dragOffset = e.Y - th.Top;
            Capture = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_drag || _max <= 0) return;
            var th = ThumbRect();
            int pad = Ui.Px(3);
            int track = Math.Max(1, Height - pad * 2);
            int span = Math.Max(1, track - th.Height);
            float t = (e.Y - _dragOffset - pad) / (float)span;
            ScrollTo((int)Math.Round(Math.Clamp(t, 0f, 1f) * _max));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _drag = false;
            Capture = false;
            Pulse();
        }

        private void ScrollTo(int v)
        {
            v = Math.Clamp(v, 0, _max);
            if (v == _value) return;
            _value = v;
            Invalidate();
            Scrolled?.Invoke(v);
        }
    }

    /// <summary>底栏提示：永远单行 + 省略号，窄窗口下不会折行堆成两行</summary>
    internal sealed class HintLabel : Label
    {
        internal HintLabel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            AutoSize = false;
            AutoEllipsis = false;
        }

        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }
        protected override void OnForeColorChanged(EventArgs e) { base.OnForeColorChanged(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            var r = ClientRectangle;
            r = new Rectangle(r.X + Padding.Left, r.Y,
                Math.Max(4, r.Width - Padding.Left - Padding.Right), r.Height);
            TextRenderer.DrawText(g, Text, Font, r, ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    /// <summary>右键菜单配色，和主界面同一套（卡片底 / 主色悬停 / 细描边）</summary>
    internal sealed class FlatColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Ui.CardBg;
        public override Color ImageMarginGradientBegin => Ui.CardBg;
        public override Color ImageMarginGradientMiddle => Ui.CardBg;
        public override Color ImageMarginGradientEnd => Ui.CardBg;
        public override Color MenuBorder => Ui.PanelLine;
        public override Color MenuItemBorder => Ui.MenuHoverBorder;
        public override Color MenuItemSelected => Ui.MenuHover;
        public override Color MenuItemSelectedGradientBegin => Ui.MenuHover;
        public override Color MenuItemSelectedGradientEnd => Ui.MenuHover;
        public override Color MenuItemPressedGradientBegin => Ui.MenuPressed;
        public override Color MenuItemPressedGradientEnd => Ui.MenuPressed;
        public override Color SeparatorDark => Ui.PanelLine;
        public override Color SeparatorLight => Ui.CardBg;
        public override Color CheckBackground => Ui.MenuHover;
        public override Color CheckSelectedBackground => Ui.MenuCheck;
        public override Color CheckPressedBackground => Ui.MenuCheck;
    }

    internal sealed class FlatMenuRenderer : ToolStripProfessionalRenderer
    {
        internal FlatMenuRenderer() : base(new FlatColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            // 悬停时把文字换成能看清的对比色，避免“彩色文字压在蓝底/深底上”看不清
            var c = e.Item.ForeColor;
            if (!e.Item.Enabled)
            {
                e.TextColor = Ui.TextSub;
                base.OnRenderItemText(e);
                return;
            }

            bool special = c != Color.Empty && c != Ui.TextMain;
            if (special)
            {
                float b = c.GetBrightness();
                if (e.Item.Selected)
                {
                    // 悬停：底色是主色系，浅色文字压深、深色文字提亮
                    e.TextColor = b > 0.72f
                        ? Ui.TextMain
                        : (Ui.Dark ? Lighten(c, 70) : Darken(c, 40));
                }
                else if (Ui.Dark && b < 0.62f)
                {
                    // 夜间：深色语义色（比如深蓝的「蓝」标记）直接提亮，否则压在深底上看不见
                    e.TextColor = Lighten(c, 85);
                }
            }
            base.OnRenderItemText(e);
        }

        private static Color Lighten(Color c, int delta) => Color.FromArgb(
            c.A, Math.Min(255, c.R + delta), Math.Min(255, c.G + delta), Math.Min(255, c.B + delta));

        private static Color Darken(Color c, int delta) => Color.FromArgb(
            c.A, Math.Max(0, c.R - delta), Math.Max(0, c.G - delta), Math.Max(0, c.B - delta));
    }

    /// <summary>带圆角描边的输入框：TextBox 无边框，边框由外层绘制，聚焦时变蓝</summary>
    internal sealed class FieldBox : Panel
    {
        internal TextBox Box { get; }

        private bool _focus;

        internal FieldBox(int width, string text, float fontSize = 10f)
        {
            BackColor = Ui.CardBg;
            Size = new Size(width, Ui.Px(34));

            Box = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = new Font("Microsoft YaHei UI", fontSize),
                BackColor = Ui.CardBg,
                ForeColor = Ui.TextMain,
                Text = text
            };
            Controls.Add(Box);

            void LayoutBox()
            {
                int h = Box.PreferredHeight;
                Box.SetBounds(Ui.Px(10), Math.Max(Ui.Px(2), (Height - h) / 2), Math.Max(Ui.Px(20), Width - Ui.Px(20)), h);
            }

            Resize += (_, _) => LayoutBox();
            Box.Enter += (_, _) => { _focus = true; Invalidate(); };
            Box.Leave += (_, _) => { _focus = false; Invalidate(); };
            LayoutBox();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using var path = Ui.Rounded(r, Ui.Px(7));
            if (path.PointCount > 0)
            {
                using var pen = new Pen(_focus ? Ui.Accent : Ui.FieldBorder, _focus ? 1.4f : 1f);
                e.Graphics.DrawPath(pen, path);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Box.Focus();
        }
    }

    /// <summary>程序统一风格的消息弹窗（替代系统的 MessageBox）</summary>
    internal sealed class MsgDialog : Form
    {
        private MsgDialog(string caption, string text, bool confirm, string okText, string cancelText)
        {
            int Px(int v) => Ui.Px(v);

            Text = caption;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            BackColor = Ui.CardBg;
            Font = new Font("Microsoft YaHei UI", 9F);
            Icon = Ui.AppIcon;
            AutoScaleMode = AutoScaleMode.None;

            int maxW = Px(470);
            var bodyFont = new Font("Microsoft YaHei UI", 10F);
            var size = TextRenderer.MeasureText(text, bodyFont, new Size(maxW, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
            int bodyW = Math.Max(Px(180), Math.Min(maxW, size.Width + Px(4)));
            int bodyH = Math.Max(Px(20), size.Height);

            var title = new Label
            {
                Text = caption,
                AutoSize = false,
                Font = new Font("Microsoft YaHei UI", 11.5F, FontStyle.Bold),
                ForeColor = Ui.TextMain,
                TextAlign = ContentAlignment.MiddleLeft
            };
            title.SetBounds(Px(22), Px(16), bodyW, Px(26));

            var body = new Label
            {
                Text = text,
                AutoSize = false,
                Font = bodyFont,
                ForeColor = Ui.TextBody,
                TextAlign = ContentAlignment.TopLeft
            };
            body.SetBounds(Px(22), title.Bottom + Px(10), bodyW, bodyH);

            ClientSize = new Size(bodyW + Px(44), body.Bottom + Px(24) + Px(34) + Px(20));

            var ok = Ui.MakeButton(okText, 86, 32, true);
            ok.Location = new Point(ClientSize.Width - Px(22) - ok.Width, ClientSize.Height - Px(20) - ok.Height);
            ok.Click += (_, _) =>
            {
                DialogResult = confirm ? DialogResult.Yes : DialogResult.OK;
            };

            Controls.Add(title);
            Controls.Add(body);
            Controls.Add(ok);
            AcceptButton = ok;

            if (confirm)
            {
                var cancel = Ui.MakeButton(cancelText, 86, 32, false);
                cancel.Location = new Point(ok.Left - Px(10) - cancel.Width, ok.Top);
                cancel.Click += (_, _) => DialogResult = DialogResult.No;
                Controls.Add(cancel);
                CancelButton = cancel;
            }
            else
            {
                CancelButton = ok;
            }

            ActiveControl = ok;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Ui.ApplyTitleBar(this);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Ui.ApplyTitleBar(this);
        }

        internal static void Info(IWin32Window? owner, string text, string caption = "快捷打开")
        {
            using var dlg = new MsgDialog(caption, text, false, "确定", "取消");
            Ui.ShowModal(dlg, owner);
        }

        internal static bool Confirm(IWin32Window? owner, string text, string caption,
            string okText = "确定", string cancelText = "取消")
        {
            using var dlg = new MsgDialog(caption, text, true, okText, cancelText);
            var r = Ui.ShowModal(dlg, owner);
            return r == DialogResult.Yes;
        }
    }

    /// <summary>
    /// 带 WS_CLIPCHILDREN / WS_CLIPSIBLINGS 的面板。
    /// 滚动时只是移动子控件，普通 Panel 会把自己的背景刷到子控件上面，连带着让所有卡片跟着重画
    /// （实测滚一格会触发 94 次卡片重绘，帧时间被拖到 20~60ms）。加上这两个样式，父窗口不再
    /// 覆盖子控件区域，卡片就不用跟着重画了。
    /// </summary>
    internal sealed class ClipPanel : Panel
    {
        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.Style |= 0x02000000;   // WS_CLIPCHILDREN
                cp.Style |= 0x04000000;   // WS_CLIPSIBLINGS
                return cp;
            }
        }
    }

    /// <summary>可点击的快捷入口卡片：上行名称，下行路径</summary>
    internal sealed class CardControl : Control
    {
        private static readonly Font NameFont = new("Microsoft YaHei UI", 10.5F, FontStyle.Bold);
        private static readonly Font PathFont = new("Microsoft YaHei UI", 8.5F, FontStyle.Regular);

        private bool _hover;
        private int _radius = 10;
        private Color _accent = Color.Empty;
        private bool _selected;
        private bool _editMode;

        internal Entry Model { get; }

        /// <summary>是否处于批量编辑（选择）状态：卡片换成可勾选的样子</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        internal bool EditMode
        {
            get => _editMode;
            set
            {
                if (_editMode == value) return;
                _editMode = value;
                Invalidate();
            }
        }

        /// <summary>编辑模式下的选中状态</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        internal bool IsSelected
        {
            get => _selected;
            set
            {
                if (_selected == value) return;
                _selected = value;
                Invalidate();
            }
        }

        /// <summary>颜色标记，Color.Empty 表示默认配色</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        internal Color AccentColor
        {
            get => _accent;
            set
            {
                var v = value;
                if (_accent == v) return;
                _accent = v;
                Invalidate();
            }
        }

        /// <summary>按 #RRGGBB 解析颜色，空或非法返回 Color.Empty</summary>
        internal static Color ParseColor(string? hex)
        {
            if (string.IsNullOrWhiteSpace(hex)) return Color.Empty;
            try
            {
                var s = hex.Trim().TrimStart('#');
                if (s.Length != 6) return Color.Empty;
                return Color.FromArgb(
                    Convert.ToInt32(s.Substring(0, 2), 16),
                    Convert.ToInt32(s.Substring(2, 2), 16),
                    Convert.ToInt32(s.Substring(4, 2), 16));
            }
            catch
            {
                return Color.Empty;
            }
        }

        private static Color Blend(Color a, Color b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * t),
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        [System.ComponentModel.DefaultValue(10)]
        internal int Radius
        {
            get => _radius;
            set { _radius = Math.Max(0, value); Invalidate(); }
        }

        internal CardControl(Entry model)
        {
            Model = model;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Bg;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            bool hasColor = _accent != Color.Empty;

            Color fillColor;
            Color borderColor;
            float borderWidth;

            if (_selected)
            {
                fillColor = Ui.Tint(Ui.Accent, 0.88f);
                borderColor = Ui.Accent;
                borderWidth = 2f;
            }
            else if (_editMode)
            {
                // 编辑态：不是原来的普通卡片，也不是选中态 —— 淡底 + 虚线强调色描边，
                // 让每个卡片一眼就看得出“现在可以点选”。
                fillColor = _hover ? Ui.Tint(Ui.Accent, 0.92f) : Ui.Tint(Ui.Accent, 0.965f);
                borderColor = _hover ? Ui.Accent : Ui.Tint(Ui.Accent, 0.30f);
                borderWidth = 1.3f;
            }
            else
            {
                fillColor = _hover ? Ui.Hover : (hasColor ? Ui.Tint(_accent, 0.90f) : Ui.CardBg);
                borderColor = _hover ? Ui.Accent : (hasColor ? Ui.Tint(_accent, 0.45f) : Ui.Border);
                borderWidth = _hover ? 1.6f : 1.1f;
            }

            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Ui.Rounded(r, Radius))
            {
                if (path.PointCount > 0)
                {
                    using var fill = new SolidBrush(fillColor);
                    g.FillPath(fill, path);
                    using var pen = new Pen(borderColor, borderWidth);
                    if (_editMode && !_selected)
                    {
                        // 悬停时用实线，平时虚线 —— 跟“新增入口”卡片的虚线语言保持一致
                        if (!_hover) pen.DashPattern = new[] { 3f, 3f };
                    }
                    g.DrawPath(pen, path);
                }
            }

            // 左侧色条：有颜色标记时常显，否则悬停时显示（编辑态下色条让位给勾选框，避免太花）
            if ((hasColor || _hover) && !_editMode)
            {
                using var brush = new SolidBrush(hasColor ? _accent : Ui.Accent);
                int barH = hasColor ? Height - (Radius + 6) * 2 : 22;
                using var bar = Ui.Rounded(new Rectangle(0, (Height - barH) / 2, 3, barH), 2);
                if (bar.PointCount > 0) g.FillPath(brush, bar);
            }

            int pad = Radius + 8;
            int textWidth = Math.Max(10, Width - pad - Radius - 6);

            if (_selected)
            {
                // 右上角勾选标记
                int d = Ui.Px(16);
                var circle = new Rectangle(Width - d - Ui.Px(10), Ui.Px(10), d, d);
                using (var brush = new SolidBrush(Ui.Accent)) g.FillEllipse(brush, circle);
                using var check = new Pen(Color.White, Math.Max(1.6f, Ui.Scale * 1.6f))
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round
                };
                g.DrawLines(check, new[]
                {
                    new PointF(circle.Left + circle.Width * 0.28f, circle.Top + circle.Height * 0.52f),
                    new PointF(circle.Left + circle.Width * 0.44f, circle.Top + circle.Height * 0.70f),
                    new PointF(circle.Left + circle.Width * 0.74f, circle.Top + circle.Height * 0.32f)
                });
                textWidth = Math.Max(10, textWidth - d);
            }
            else if (_editMode)
            {
                // 未选中：空心圈，提示“这里点一下就能选”
                int d = Ui.Px(16);
                var circle = new Rectangle(Width - d - Ui.Px(10), Ui.Px(10), d, d);
                using var pen = new Pen(_hover ? Ui.Accent : Ui.Tint(Ui.Accent, 0.45f), Math.Max(1.2f, Ui.Scale * 1.2f));
                g.DrawEllipse(pen, circle);
                textWidth = Math.Max(10, textWidth - d);
            }

            var name = string.IsNullOrWhiteSpace(Model.Name) ? "(未命名)" : Model.Name;
            var nameRect = new Rectangle(pad, Height / 2 - NameFont.Height - 1, textWidth, NameFont.Height + 1);
            TextRenderer.DrawText(g, name, NameFont, nameRect, Ui.TextMain,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

            var pathRect = new Rectangle(pad, Height / 2 + 3, textWidth, PathFont.Height + 1);
            TextRenderer.DrawText(g, Model.Path, PathFont, pathRect, Ui.TextSub,
                TextFormatFlags.Left | TextFormatFlags.PathEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }
    }

    /// <summary>虚线样式的“新增入口”卡片</summary>
    internal sealed class AddCardControl : Control
    {
        private static readonly Font FontText = new("Microsoft YaHei UI", 9.5F, FontStyle.Regular);

        private bool _hover;
        private int _radius = 10;
        private bool _editMode;

        /// <summary>编辑（选择）态下这张卡片不能点，画得淡一点，别让人误以为还能新增</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        internal bool EditMode
        {
            get => _editMode;
            set
            {
                if (_editMode == value) return;
                _editMode = value;
                Invalidate();
            }
        }

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        [System.ComponentModel.DefaultValue(10)]
        internal int Radius
        {
            get => _radius;
            set { _radius = Math.Max(0, value); Invalidate(); }
        }

        internal AddCardControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Bg;
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Ui.Rounded(r, Radius))
            {
                if (path.PointCount > 0)
                {
                    bool hot = _hover && !_editMode;
                    if (hot)
                    {
                        using var fill = new SolidBrush(Ui.AddCardHover);
                        g.FillPath(fill, path);
                    }
                    using var pen = new Pen(hot ? Ui.Accent : (_editMode ? Ui.Border : Ui.AddCardBorder), 1.2f)
                    {
                        DashStyle = DashStyle.Dash,
                        DashPattern = new[] { 4f, 3f }
                    };
                    g.DrawPath(pen, path);
                }
            }

            var textRect = new Rectangle(0, 0, Width, Height);
            TextRenderer.DrawText(g, "＋  新增入口", FontText, textRect,
                _editMode ? Ui.HintFg : (_hover ? Ui.Accent : Ui.TextSub),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    /// <summary>
    /// 右下角的圆形悬浮按钮：点一下切换“窗口始终在最前面”。
    /// 关着的时候是淡边框 + 灰色箭头，开着的时候整颗填主题色 + 白色箭头，状态一眼能看出来。
    /// </summary>
    internal sealed class PinButton : Control
    {
        private bool _hover;
        private bool _active;
        private bool _pressed;

        /// <summary>是否已置顶</summary>
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        internal bool Active
        {
            get => _active;
            set
            {
                if (_active == value) return;
                _active = value;
                Invalidate();
            }
        }

        internal PinButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Ui.Bg;
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        /// <summary>控件本身剪成圆形，这样浮在卡片上时，四个角露出的是底下的卡片而不是一块底色</summary>
        private void UpdateRegion()
        {
            var r = CircleRect();
            var old = Region;
            if (r.Width <= 2 || r.Height <= 2)
            {
                Region = null;
            }
            else
            {
                using var path = new GraphicsPath();
                path.AddEllipse(r);
                Region = new Region(path);
            }
            old?.Dispose();
        }

        private Rectangle CircleRect()
        {
            int s = Math.Min(Width, Height);
            if (s <= 4) return Rectangle.Empty;
            return new Rectangle((Width - s) / 2, (Height - s) / 2, s - 1, s - 1);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            UpdateRegion();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            int s = Math.Min(Width, Height);
            if (s <= 4) return;
            var circle = CircleRect();
            if (circle.Width <= 2) return;

            // Region 的圆边是硬裁剪，直接按它画圆会有一圈锯齿。
            // 先把整个（被裁成圆的）区域铺成主题底色，再把圆往里缩一点画：
            // 这样锯齿那条线落在底色上，等于看不见，圆本身的抗锯齿边缘是完整的。
            using (var bgBrush = new SolidBrush(Ui.Bg))
                g.FillRectangle(bgBrush, ClientRectangle);

            // 留出缩放余量：悬停放大后仍在裁剪圆内，不会被切掉
            int inset = Math.Max(3, (int)Math.Round(Ui.Scale * 2f));
            var baseRect = Rectangle.Inflate(circle, -inset, -inset);
            if (baseRect.Width <= 4) return;

            // 悬停不再描强调色边框，改成整体微微放大一点点（按下时回落到原尺寸）
            float scale = _pressed ? 1f : (_hover ? 1.06f : 1f);
            int dw = (int)Math.Round(baseRect.Width * scale);
            int dh = (int)Math.Round(baseRect.Height * scale);
            var drawRect = new Rectangle(
                baseRect.X + (baseRect.Width - dw) / 2,
                baseRect.Y + (baseRect.Height - dh) / 2,
                dw, dh);

            Color fill = _active
                ? (_pressed ? Ui.Blend(Ui.Accent, Ui.Bg, 0.18f) : Ui.Accent)
                : (_pressed ? Ui.CardBg : (_hover ? Ui.Hover : Ui.CardBg));
            Color border = _active ? Ui.Accent : Ui.Border;

            using (var b = new SolidBrush(fill)) g.FillEllipse(b, drawRect);
            using (var p = new Pen(border, 1.4f)) g.DrawEllipse(p, drawRect);

            Color icon = _active ? Color.White : (_hover ? Ui.TextMain : Ui.TextSub);
            DrawPinIcon(g, drawRect, icon);
        }

        /// <summary>“置顶”图标：线条勾勒的钉针（顶帽 → 收腰 → 宽底 → 中间一根针）</summary>
        private static void DrawPinIcon(Graphics g, Rectangle rect, Color color)
        {
            float u = rect.Width;                        // 以圆直径为单位，跟着缩放一起变
            float cx = rect.Left + rect.Width / 2f;
            float cy = rect.Top + rect.Height / 2f;

            float topY = cy - u * 0.250f;
            float neckY = cy - u * 0.133f;
            float bottomY = cy + u * 0.017f;
            float tipY = cy + u * 0.225f;

            float halfTop = u * 0.125f;
            float halfNeck = u * 0.075f;
            float halfBottom = u * 0.190f;

            using var pen = new Pen(color, Math.Max(1.5f, u * 0.042f))
            {
                LineJoin = LineJoin.Miter,
                MiterLimit = 2.5f,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };

            // 闭合轮廓：顶边 → 右侧收腰 → 右下角 → 底边 → 左下角 → 左侧收腰 → 回顶边
            g.DrawPolygon(pen, new[]
            {
                new PointF(cx - halfTop, topY),
                new PointF(cx + halfTop, topY),
                new PointF(cx + halfNeck, neckY),
                new PointF(cx + halfBottom, bottomY),
                new PointF(cx - halfBottom, bottomY),
                new PointF(cx - halfNeck, neckY)
            });

            // 针
            g.DrawLine(pen, cx, bottomY, cx, tipY);
        }
    }
}