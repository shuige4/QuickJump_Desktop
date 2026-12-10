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

        /// <summary>统一风格的普通按钮：primary = 主色底白字，secondary = 描边按钮</summary>
        internal static Button MakeButton(string text, int width, int height, bool primary)
        {
            var b = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(Px(width), Px(height)),
                Font = new Font("Microsoft YaHei UI", 9.5F, primary ? FontStyle.Bold : FontStyle.Regular),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false
            };
            StyleButton(b, primary);
            return b;
        }

        /// <summary>按当前主题刷新按钮配色（切换夜间模式后调用）</summary>
        internal static void StyleButton(Button b, bool primary)
        {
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

        internal static void Info(IWin32Window? owner, string text, string caption = "快捷打开")
        {
            using var dlg = new MsgDialog(caption, text, false, "确定", "取消");
            if (owner != null) dlg.ShowDialog(owner); else dlg.ShowDialog();
        }

        internal static bool Confirm(IWin32Window? owner, string text, string caption,
            string okText = "确定", string cancelText = "取消")
        {
            using var dlg = new MsgDialog(caption, text, true, okText, cancelText);
            var r = owner != null ? dlg.ShowDialog(owner) : dlg.ShowDialog();
            return r == DialogResult.Yes;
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

        internal Entry Model { get; }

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
                    g.DrawPath(pen, path);
                }
            }

            // 左侧色条：有颜色标记时常显，否则悬停时显示
            if (hasColor || _hover)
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
                    if (_hover)
                    {
                        using var fill = new SolidBrush(Ui.AddCardHover);
                        g.FillPath(fill, path);
                    }
                    using var pen = new Pen(_hover ? Ui.Accent : Ui.AddCardBorder, 1.2f)
                    {
                        DashStyle = DashStyle.Dash,
                        DashPattern = new[] { 4f, 3f }
                    };
                    g.DrawPath(pen, path);
                }
            }

            var textRect = new Rectangle(0, 0, Width, Height);
            TextRenderer.DrawText(g, "＋  新增入口", FontText, textRect, _hover ? Ui.Accent : Ui.TextSub,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}