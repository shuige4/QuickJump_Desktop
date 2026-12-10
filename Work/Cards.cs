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
        internal static readonly Color Accent = Color.FromArgb(47, 111, 237);
        internal static readonly Color Bg = Color.FromArgb(245, 247, 250);
        internal static readonly Color Border = Color.FromArgb(226, 232, 240);
        internal static readonly Color Hover = Color.FromArgb(247, 250, 255);
        internal static readonly Color TextMain = Color.FromArgb(26, 38, 58);
        internal static readonly Color TextSub = Color.FromArgb(141, 151, 169);
        internal static readonly Color TextLabel = Color.FromArgb(90, 100, 118);
        internal static readonly Color Danger = Color.FromArgb(217, 45, 32);
        internal static readonly Color PanelLine = Color.FromArgb(228, 233, 241);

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
            menu.BackColor = Color.White;
            menu.ForeColor = TextMain;
            menu.Font = font;
            menu.Padding = new Padding(0, Px(4), 0, Px(4));
            menu.DropShadowEnabled = true;

            // 菜单项在建好后改父级 Font 不会自动继承，必须逐项显式设置；子菜单同理
            void StyleItem(ToolStripMenuItem mi)
            {
                mi.Font = font;
                mi.Padding = new Padding(Px(6), Px(2), Px(6), Px(3));
                mi.DropDown.Renderer = ToolStripManager.Renderer;
                mi.DropDown.Font = font;
                if (mi.DropDown is ToolStripDropDownMenu dm)
                {
                    dm.ShowImageMargin = false;
                    dm.ShowCheckMargin = false;
                }
                mi.DropDown.BackColor = Color.White;
                mi.DropDown.Padding = new Padding(0, Px(4), 0, Px(4));
                foreach (ToolStripItem sub in mi.DropDownItems)
                {
                    if (sub is ToolStripMenuItem smi) StyleItem(smi);
                }
            }

            foreach (ToolStripItem item in menu.Items)
            {
                if (item is ToolStripMenuItem mi) StyleItem(mi);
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

        /// <summary>统一风格的普通按钮：primary = 蓝底白字，secondary = 白底描边</summary>
        internal static Button MakeButton(string text, int width, int height, bool primary)
        {
            var b = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(Px(width), Px(height)),
                Font = new Font("Microsoft YaHei UI", 9.5F, primary ? FontStyle.Bold : FontStyle.Regular),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                BackColor = primary ? Accent : Color.White,
                ForeColor = primary ? Color.White : Color.FromArgb(70, 82, 102)
            };
            if (primary)
            {
                b.FlatAppearance.BorderSize = 0;
                b.FlatAppearance.MouseOverBackColor = Color.FromArgb(38, 98, 216);
                b.FlatAppearance.MouseDownBackColor = Color.FromArgb(32, 88, 200);
            }
            else
            {
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = Color.FromArgb(216, 224, 236);
                b.FlatAppearance.MouseOverBackColor = Color.FromArgb(244, 247, 252);
                b.FlatAppearance.MouseDownBackColor = Color.FromArgb(235, 241, 250);
            }
            return b;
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

    /// <summary>右键菜单配色，和主界面同一套（白底 / 蓝色悬停 / 浅灰描边）</summary>
    internal sealed class FlatColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground => Color.White;
        public override Color ImageMarginGradientBegin => Color.White;
        public override Color ImageMarginGradientMiddle => Color.White;
        public override Color ImageMarginGradientEnd => Color.White;
        public override Color MenuBorder => Ui.PanelLine;
        public override Color MenuItemBorder => Color.FromArgb(214, 228, 252);
        public override Color MenuItemSelected => Color.FromArgb(237, 243, 255);
        public override Color MenuItemSelectedGradientBegin => Color.FromArgb(237, 243, 255);
        public override Color MenuItemSelectedGradientEnd => Color.FromArgb(237, 243, 255);
        public override Color MenuItemPressedGradientBegin => Color.FromArgb(230, 240, 255);
        public override Color MenuItemPressedGradientEnd => Color.FromArgb(230, 240, 255);
        public override Color SeparatorDark => Color.FromArgb(238, 241, 246);
        public override Color SeparatorLight => Color.White;
        public override Color CheckBackground => Color.FromArgb(237, 243, 255);
        public override Color CheckSelectedBackground => Color.FromArgb(224, 236, 255);
        public override Color CheckPressedBackground => Color.FromArgb(224, 236, 255);
    }

    internal sealed class FlatMenuRenderer : ToolStripProfessionalRenderer
    {
        internal FlatMenuRenderer() : base(new FlatColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            // 悬停时把文字压成主色，避免“蓝色文字压在蓝底上”看不清
            if (e.Item.Selected && e.Item.ForeColor != Color.Empty && e.Item.ForeColor != Ui.TextMain)
            {
                var c = e.Item.ForeColor;
                bool lightColor = c.GetBrightness() > 0.72f;
                if (lightColor)
                {
                    e.TextColor = Ui.TextMain;
                    base.OnRenderItemText(e);
                    return;
                }
                e.TextColor = Color.FromArgb(Math.Max(0, c.R - 40), Math.Max(0, c.G - 40), Math.Max(0, c.B - 40));
            }
            base.OnRenderItemText(e);
        }
    }

    /// <summary>带圆角描边的输入框：TextBox 无边框，边框由外层绘制，聚焦时变蓝</summary>
    internal sealed class FieldBox : Panel
    {
        internal TextBox Box { get; }

        private bool _focus;

        internal FieldBox(int width, string text, float fontSize = 10f)
        {
            BackColor = Color.White;
            Size = new Size(width, Ui.Px(34));

            Box = new TextBox
            {
                BorderStyle = BorderStyle.None,
                Font = new Font("Microsoft YaHei UI", fontSize),
                BackColor = Color.White,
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
                using var pen = new Pen(_focus ? Ui.Accent : Color.FromArgb(214, 221, 232), _focus ? 1.4f : 1f);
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
            BackColor = Color.White;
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
                ForeColor = Color.FromArgb(72, 84, 104),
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
                fillColor = Blend(Ui.Accent, Color.White, 0.88f);
                borderColor = Ui.Accent;
                borderWidth = 2f;
            }
            else
            {
                fillColor = _hover ? Ui.Hover : (hasColor ? Blend(_accent, Color.White, 0.90f) : Color.White);
                borderColor = _hover ? Ui.Accent : (hasColor ? Blend(_accent, Color.White, 0.45f) : Ui.Border);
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
                        using var fill = new SolidBrush(Color.FromArgb(240, 246, 255));
                        g.FillPath(fill, path);
                    }
                    using var pen = new Pen(_hover ? Ui.Accent : Color.FromArgb(196, 206, 220), 1.2f)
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