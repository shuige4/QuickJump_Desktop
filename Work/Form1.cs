using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Work
{
    public partial class Form1 : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr hwnd, IntPtr rect, IntPtr region, uint flags);

        private AppConfig _cfg;
        private readonly float _scale = Ui.Scale;
        private bool _loading;

        private readonly Panel _topBar = new();
        private readonly Panel _header = new();
        private readonly ComboBox _cbo = new();
        private readonly Label _lblTitle = new();
        private readonly Label _lblSub = new();
        private readonly Label _lblHint = new();
        private readonly FlowLayoutPanel _flow = new();
        private readonly ContextMenuStrip _cardMenu = new();
        private readonly ContextMenuStrip _moreMenu = new();
        private readonly List<Button> _barButtons = new();
        private Label? _lblBar;
        private Button? _btnTheme;
        private Panel? _status;
        private Panel? _editBar;

        private readonly Button _btnEdit = Ui.MakeButton("编辑", 58, 24, false);
        private readonly Button _btnSelectAll = Ui.MakeButton("全选", 58, 24, false);
        private readonly Button _btnDeleteSel = Ui.MakeButton("删除所选", 84, 24, false);
        private readonly Button _btnDone = Ui.MakeButton("完成", 58, 24, true);
        private readonly System.Windows.Forms.Timer _hintTimer = new();

        private bool _editMode;
        private Action? _layoutEditButtons;
        private DateTime _moreClosedAt = DateTime.MinValue;

        private Entry? _ctxEntry;
        private DateTime _lastOpenAt = DateTime.MinValue;

        private CardControl? _dragCard;
        private Point _dragStart;
        private bool _dragStarted;
        private bool _layingOut;

        public Form1()
        {
            _cfg = Store.Load();
            Ui.SetDark(_cfg.Dark);
            InitializeComponent();

            Icon = Ui.AppIcon;
            KeyPreview = true;
            BackColor = Ui.Bg;

            BuildUi();
            BuildMenus();
            RestoreWindow();
            ApplyTitleBarTheme();

            AllowDrop = true;
            DragEnter += OnFormDragEnter;
            DragDrop += OnFormDragDrop;
            KeyDown += OnFormKeyDown;

            ReloadProjects(_cfg.CurrentProject);
        }

        private int Px(int v) => (int)Math.Round(v * _scale);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyTitleBarTheme();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ApplyTitleBarTheme();
        }

        private Project? Current
        {
            get
            {
                int i = _cbo.SelectedIndex;
                return i >= 0 && i < _cfg.Projects.Count ? _cfg.Projects[i] : null;
            }
        }

        // ---------------------------------------------------------------- 界面

        private void BuildUi()
        {
            SuspendLayout();

            _topBar.Dock = DockStyle.Top;
            _topBar.Height = Px(50);
            _topBar.BackColor = Ui.BarBg;
            _topBar.Paint += (_, e) =>
            {
                using var pen = new Pen(Ui.PanelLine);
                e.Graphics.DrawLine(pen, 0, _topBar.Height - 1, _topBar.Width, _topBar.Height - 1);
            };

            var lblBar = new Label
            {
                Text = "项目",
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Ui.TextSub,
                Font = new Font("Microsoft YaHei UI", 9F)
            };
            _lblBar = lblBar;

            _cbo.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbo.FlatStyle = FlatStyle.Flat;
            _cbo.Font = new Font("Microsoft YaHei UI", 9.5F);
            _cbo.IntegralHeight = false;
            _cbo.DropDownHeight = Px(320);
            _cbo.BackColor = Ui.BarBtnBg;
            _cbo.ForeColor = Ui.TextMain;
            _cbo.SelectedIndexChanged += (_, _) => OnProjectChanged();

            var btnNew = MakeBarButton("＋ 新建", 88);
            btnNew.Click += (_, _) => NewProject();
            var btnRename = MakeBarButton("重命名", 74);
            btnRename.Click += (_, _) => RenameProject();
            var btnDel = MakeBarButton("删除", 62);
            btnDel.Click += (_, _) => DeleteProject();
            var btnMore = MakeBarButton("⋯", 36);
            btnMore.Font = new Font("Microsoft YaHei UI", 11F, FontStyle.Bold);
            btnMore.Click += (_, _) =>
            {
                // 菜单开着时再点一次 = 收起；刚被这次点击关掉的也不要立刻重开
                if (_moreMenu.Visible)
                {
                    _moreMenu.Close();
                    return;
                }
                if ((DateTime.UtcNow - _moreClosedAt).TotalMilliseconds < 300) return;
                _moreMenu.Show(btnMore, new Point(0, btnMore.Height + Px(4)));
            };

            // 夜间 / 白天切换，固定放在 ⋯ 左边
            var btnTheme = MakeBarButton(Ui.Dark ? "白天" : "夜间", 52);
            _btnTheme = btnTheme;
            btnTheme.Click += (_, _) => SetDarkMode(!Ui.Dark);
            var themeTip = new ToolTip();
            themeTip.SetToolTip(btnTheme, "切换夜间 / 浅色模式");

            _barButtons.AddRange(new[] { btnNew, btnRename, btnDel, btnTheme, btnMore });

            // 窄窗口时先收掉「项目」标签、再收掉三个项目按钮（⋯ 菜单里都有），保证下拉框不被挤爆
            void LayoutTop()
            {
                int w = _topBar.ClientSize.Width;
                int h = _topBar.ClientSize.Height;
                int by = (h - Px(28)) / 2;

                bool showLabel = w >= Px(560);
                bool showBarButtons = w >= Px(500);
                lblBar.Visible = showLabel;
                btnNew.Visible = showBarButtons;
                btnRename.Visible = showBarButtons;
                btnDel.Visible = showBarButtons;

                int left = Px(18);
                if (showLabel)
                {
                    lblBar.SetBounds(left, (h - Px(24)) / 2, Px(38), Px(24));
                    left += Px(38) + Px(6);
                }

                int rightEdge = w - Px(18) - Px(36) - Px(6) - Px(52) - Px(12);
                int fixedAfter = showBarButtons ? Px(88) + Px(6) + Px(74) + Px(6) + Px(62) + Px(12) : 0;
                int comboW = Math.Min(Px(206), Math.Max(Px(120), rightEdge - left - fixedAfter));

                int ch = _cbo.PreferredHeight;
                _cbo.SetBounds(left, (h - ch) / 2, comboW, ch);

                int x = left + comboW + Px(12);
                if (showBarButtons)
                {
                    btnNew.SetBounds(x, by, Px(88), Px(28)); x += Px(88) + Px(6);
                    btnRename.SetBounds(x, by, Px(74), Px(28)); x += Px(74) + Px(6);
                    btnDel.SetBounds(x, by, Px(62), Px(28));
                }
                btnMore.SetBounds(w - Px(18) - Px(36), by, Px(36), Px(28));
                btnTheme.SetBounds(w - Px(18) - Px(36) - Px(6) - Px(52), by, Px(52), Px(28));
            }

            _topBar.Controls.AddRange(new Control[] { lblBar, _cbo, btnNew, btnRename, btnDel, btnTheme, btnMore });
            _topBar.Resize += (_, _) => LayoutTop();
            LayoutTop();

            _header.Dock = DockStyle.Top;
            _header.Height = Px(108);
            _header.BackColor = Ui.Bg;

            _lblTitle.AutoSize = false;
            _lblTitle.AutoEllipsis = true;
            _lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            _lblTitle.Font = new Font("Microsoft YaHei UI", 26F, FontStyle.Bold);
            _lblTitle.ForeColor = Ui.TextMain;
            // 点标题 = 切到下一个项目；悬停给一点反馈，让人知道可以点
            _lblTitle.Cursor = Cursors.Hand;
            _lblTitle.Click += (_, _) => NextProject();
            _lblTitle.MouseEnter += (_, _) => _lblTitle.ForeColor = Ui.Accent;
            _lblTitle.MouseLeave += (_, _) => _lblTitle.ForeColor = Ui.TextMain;

            var titleTip = new ToolTip();
            titleTip.SetToolTip(_lblTitle, "点击切换到下一个项目");

            _lblSub.AutoSize = false;
            _lblSub.AutoEllipsis = true;
            _lblSub.TextAlign = ContentAlignment.MiddleCenter;
            _lblSub.Font = new Font("Microsoft YaHei UI", 9F);
            _lblSub.ForeColor = Ui.TextSub;

            _header.Controls.AddRange(new Control[] { _lblTitle, _lblSub });
            _header.Resize += (_, _) => LayoutHeader();
            LayoutHeader();

            _flow.Dock = DockStyle.Fill;
            _flow.AutoScroll = true;
            _flow.WrapContents = true;
            _flow.FlowDirection = FlowDirection.LeftToRight;
            _flow.BackColor = Ui.Bg;
            _flow.Padding = new Padding(Px(18), Px(4), Px(8), Px(16));
            _flow.AllowDrop = true;
            _flow.SizeChanged += (_, _) => ApplyCardLayout();
            _flow.DragEnter += OnFormDragEnter;
            _flow.DragDrop += OnFormDragDrop;

            var status = new Panel { Dock = DockStyle.Bottom, Height = Px(34), BackColor = Ui.StatusBg };
            _status = status;
            status.Paint += (_, e) =>
            {
                using var pen = new Pen(Ui.PanelLine);
                e.Graphics.DrawLine(pen, 0, 0, status.Width, 0);
            };

            _btnEdit.ForeColor = Ui.Accent;
            _btnEdit.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            _btnEdit.Size = new Size(Px(62), Px(26));
            _btnSelectAll.Visible = false;
            _btnDeleteSel.Visible = false;
            _btnDone.Visible = false;
            _btnSelectAll.Size = new Size(Px(62), Px(26));
            _btnDone.Size = new Size(Px(62), Px(26));
            _btnDeleteSel.ForeColor = Ui.TextSub;
            _btnDeleteSel.Enabled = false;

            _btnEdit.Click += (_, _) => SetEditMode(true);
            _btnDone.Click += (_, _) => SetEditMode(false);
            _btnSelectAll.Click += (_, _) => ToggleSelectAll();
            _btnDeleteSel.Click += (_, _) => DeleteSelectedEntries();

            // 编辑按钮组放在卡片区上方右侧，比塞在底部状态条更容易看到；
            // 用一个靠右停靠的面板承载，宽度随可见按钮变化，位置由停靠自动保证
            var editBar = new Panel
            {
                BackColor = _header.BackColor,
                Dock = DockStyle.Right,
                Width = 0
            };
            _editBar = editBar;

            var editButtons = new[] { _btnEdit, _btnDone, _btnDeleteSel, _btnSelectAll };
            foreach (var b in editButtons) editBar.Controls.Add(b);

            void LayoutEditButtons()
            {
                int total = Px(14);
                foreach (var b in editButtons)
                {
                    if (b.Visible) total += b.Width + Px(8);
                }
                if (editBar.Width != total) editBar.Width = total;

                int right = Px(14);
                int y = Px(20);
                void Place(Button b)
                {
                    if (!b.Visible) return;
                    b.SetBounds(editBar.Width - right - b.Width, y, b.Width, b.Height);
                    right += b.Width + Px(8);
                }
                Place(_btnDone);
                Place(_btnDeleteSel);
                Place(_btnSelectAll);
                Place(_btnEdit);
            }

            _layoutEditButtons = LayoutEditButtons;
            _header.Controls.Add(editBar);
            // 标题 Label 是通吃整行的透明标签，会盖住右上角，这里把按钮条提到最前
            editBar.BringToFront();
            LayoutEditButtons();

            _lblHint.Dock = DockStyle.Fill;
            _lblHint.AutoSize = false;
            _lblHint.TextAlign = ContentAlignment.MiddleLeft;
            _lblHint.Padding = new Padding(Px(18), 0, Px(4), 0);
            _lblHint.ForeColor = Ui.HintFg;
            _lblHint.Font = new Font("Microsoft YaHei UI", 8.5F);
            _lblHint.AutoEllipsis = true;
            status.Controls.Add(_lblHint);
            UpdateHintText();

            _hintTimer.Interval = 2600;
            _hintTimer.Tick += (_, _) =>
            {
                _hintTimer.Stop();
                UpdateHintText();
            };

            Controls.Add(_flow);
            Controls.Add(status);
            Controls.Add(_header);
            Controls.Add(_topBar);

            ResumeLayout(true);
        }

        /// <summary>标题只占文字宽度并居中，避免整行空白区域也能点（右侧要留给编辑按钮）</summary>
        private void LayoutHeader()
        {
            int w = _header.ClientSize.Width;
            if (w <= 0) return;

            int th = Px(44);
            int tw = TextRenderer.MeasureText(_lblTitle.Text, _lblTitle.Font).Width + Px(24);
            int limit = w - Px(220);
            if (limit < Px(80)) limit = Px(80);
            if (tw > limit) tw = limit;

            _lblTitle.SetBounds(Math.Max(0, (w - tw) / 2), Px(20), tw, th);
            _lblSub.SetBounds(0, Px(64), w, Px(22));
        }

        /// <summary>点标题：切到下一个项目（到末尾回到第一个）</summary>
        private void NextProject()
        {
            int n = _cbo.Items.Count;
            if (n <= 1)
            {
                ShowHint("当前只有一个项目，点「＋ 新建」可以再加");
                return;
            }
            _cbo.SelectedIndex = (_cbo.SelectedIndex + 1) % n;
        }

        private Button MakeBarButton(string text, int width)
        {
            var b = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Microsoft YaHei UI", 9F),
                Size = new Size(Px(width), Px(28)),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                TabStop = false
            };
            StyleBarButton(b);
            return b;
        }

        private static void StyleBarButton(Button b)
        {
            b.UseVisualStyleBackColor = false;
            b.BackColor = Ui.BarBtnBg;
            b.ForeColor = Ui.BarBtnFg;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Ui.BarBtnBorder;
            b.FlatAppearance.MouseOverBackColor = Ui.BarBtnHover;
            b.FlatAppearance.MouseDownBackColor = Ui.BarBtnDown;
        }

        private void RestoreWindow()
        {
            // 最小宽度按“只放得下一列卡片”算：卡片 190 + 间距 12，两列放不下时自然就是 1 列
            MinimumSize = new Size(Px(420), Px(430));

            // 配置里存的是逻辑像素（DIP），换缩放比例也能还原成合适的窗口大小
            int w = _cfg.WinWidth > 200 ? _cfg.WinWidth : 1020;
            int h = _cfg.WinHeight > 200 ? _cfg.WinHeight : 660;

            var wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);
            int pw = Math.Min(Px(w), wa.Width - Px(40));
            int ph = Math.Min(Px(h), wa.Height - Px(40));

            ClientSize = new Size(Math.Max(Px(420), pw), Math.Max(Px(430), ph));
            if (_cfg.WinMaximized) WindowState = FormWindowState.Maximized;
        }

        private void BuildMenus()
        {
            _cardMenu.ShowImageMargin = false;

            void CardItem(string text, Action act)
            {
                var it = new ToolStripMenuItem(text);
                it.Click += (_, _) => act();
                _cardMenu.Items.Add(it);
            }

            CardItem("打开文件夹", () => OpenEntry(_ctxEntry));
            CardItem("修改名称 / 路径", () => EditEntry(_ctxEntry));

            var colorMenu = new ToolStripMenuItem("颜色标记");
            foreach (var (text, hex) in ColorPalette)
            {
                // 有颜色的项标 Tag="color"，让菜单样式别把它刷成普通文字色；「默认（无色）」跟主题走
                var item = new ToolStripMenuItem(text);
                if (hex.Length > 0)
                {
                    item.Tag = "color";
                    item.ForeColor = CardControl.ParseColor(hex);
                }
                string picked = hex;
                item.Click += (_, _) => SetEntryColor(_ctxEntry, picked);
                colorMenu.DropDownItems.Add(item);
            }
            _cardMenu.Items.Add(colorMenu);

            CardItem("复制路径", () => CopyEntryPath(_ctxEntry));
            _cardMenu.Items.Add(new ToolStripSeparator());
            CardItem("删除此按钮", () => DeleteEntry(_ctxEntry));

            _moreMenu.ShowImageMargin = false;

            void MenuItem(string text, Action act)
            {
                var it = new ToolStripMenuItem(text);
                it.Click += (_, _) => act();
                _moreMenu.Items.Add(it);
            }

            MenuItem("新建项目", NewProject);
            MenuItem("重命名当前项目", RenameProject);
            MenuItem("删除当前项目", DeleteProject);
            _moreMenu.Items.Add(new ToolStripSeparator());
            MenuItem("导入配置…", ImportConfig);
            MenuItem("导出配置…", ExportConfig);
            MenuItem("打开配置文件位置", () => SafeOpen(AppContext.BaseDirectory));
            _moreMenu.Items.Add(new ToolStripSeparator());
            MenuItem("使用说明", ShowHelp);

            // 两个菜单统一成主界面的风格：卡片底、主色悬停、细边框
            Ui.StyleMenu(_cardMenu, 9.5f);
            Ui.StyleMenu(_moreMenu, 9.5f);

            _moreMenu.Closed += (_, _) => _moreClosedAt = DateTime.UtcNow;
        }

        /// <summary>切换夜间模式：换配色 + 刷新所有已存在控件，最后写盘</summary>
        private void SetDarkMode(bool dark)
        {
            if (Ui.Dark == dark) return;

            Ui.SetDark(dark);
            _cfg.Dark = dark;
            ApplyTheme();
            Store.Save(_cfg);

            ShowHint(dark ? "已切换到夜间模式" : "已切换到浅色模式");
        }

        /// <summary>把当前主题应用到已经建好的控件上（控件是在构造时按旧配色建的）</summary>
        private void ApplyTheme()
        {
            SuspendLayout();

            BackColor = Ui.Bg;

            _topBar.BackColor = Ui.BarBg;
            _header.BackColor = Ui.Bg;
            _status!.BackColor = Ui.StatusBg;
            _editBar!.BackColor = Ui.Bg;
            _flow.BackColor = Ui.Bg;

            if (_lblBar != null) _lblBar.ForeColor = Ui.TextSub;

            _cbo.BackColor = Ui.BarBtnBg;
            _cbo.ForeColor = Ui.TextMain;

            foreach (var b in _barButtons) StyleBarButton(b);
            if (_btnTheme != null) _btnTheme.Text = Ui.Dark ? "深色" : "浅色";

            _lblTitle.ForeColor = Ui.TextMain;
            _lblSub.ForeColor = Ui.TextSub;
            UpdateHintText();

            // 编辑按钮组
            Ui.StyleButton(_btnEdit, false);
            _btnEdit.ForeColor = Ui.Accent;
            Ui.StyleButton(_btnSelectAll, false);
            Ui.StyleButton(_btnDone, true);
            Ui.StyleButton(_btnDeleteSel, false);
            UpdateEditStatus();

            // 卡片与“新增入口”
            foreach (Control c in _flow.Controls)
            {
                c.BackColor = Ui.Bg;
                c.Invalidate();
            }

            // 菜单（主题项已挪到顶栏按钮，这里只需重套一遍配色）
            Ui.StyleMenu(_cardMenu, 9.5f);
            Ui.StyleMenu(_moreMenu, 9.5f);

            ResumeLayout(true);

            // 配色换完立刻重画一遍，别等下一次鼠标移动/窗口事件才刷新
            Invalidate(true);
            _topBar.Invalidate(true);
            _header.Invalidate(true);
            _status.Invalidate(true);
            _flow.Invalidate(true);
            Update();
            ApplyTitleBarTheme();
        }

        /// <summary>让标题栏跟着主题走（深色主题下不再是刺眼的白色标题栏）</summary>
        private void ApplyTitleBarTheme()
        {
            if (!IsHandleCreated) return;
            int on = Ui.Dark ? 1 : 0;
            try
            {
                // 20 = DWMWA_USE_IMMERSIVE_DARK_MODE（Win10 2004+），19 是更早版本的编号
                if (DwmSetWindowAttribute(Handle, 20, ref on, sizeof(int)) != 0)
                    DwmSetWindowAttribute(Handle, 19, ref on, sizeof(int));

                // 属性改完系统不一定马上重画标题栏：先当成失活刷一次再刷回激活，标题栏才会整块换色
                SendMessage(Handle, 0x0086, IntPtr.Zero, IntPtr.Zero);      // WM_NCACTIVATE(false)
                SendMessage(Handle, 0x0086, (IntPtr)1, IntPtr.Zero);        // WM_NCACTIVATE(true)
                RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, 0x0001 | 0x0100 | 0x0400); // INVALIDATE|FRAME|UPDATENOW
            }
            catch
            {
                // 老系统上没有这个属性，忽略即可
            }
        }

        // ---------------------------------------------------------------- 批量编辑

        private List<CardControl> CardControls() => _flow.Controls.OfType<CardControl>().ToList();

        private List<Entry> SelectedEntries() =>
            CardControls().Where(c => c.IsSelected).Select(c => c.Model).ToList();

        private void SetEditMode(bool on)
        {
            if (_editMode == on) return;
            _editMode = on;

            if (!on)
            {
                foreach (var c in CardControls()) c.IsSelected = false;
            }

            _btnEdit.Visible = !on;
            _btnSelectAll.Visible = on;
            _btnDeleteSel.Visible = on;
            _btnDone.Visible = on;
            _btnSelectAll.Text = "全选";
            _layoutEditButtons?.Invoke();
            UpdateEditStatus();
            UpdateHintText();
            Cursor = Cursors.Default;
        }

        private void ToggleSelectAll()
        {
            var cards = CardControls();
            if (cards.Count == 0) return;

            bool all = cards.All(c => c.IsSelected);
            foreach (var c in cards) c.IsSelected = !all;
            _btnSelectAll.Text = all ? "全选" : "取消全选";
            UpdateEditStatus();
        }

        private void ToggleCardSelection(CardControl card)
        {
            card.IsSelected = !card.IsSelected;
            if (_btnSelectAll.Visible)
            {
                var cards = CardControls();
                _btnSelectAll.Text = cards.Count > 0 && cards.All(c => c.IsSelected) ? "取消全选" : "全选";
            }
            UpdateEditStatus();
        }

        private void UpdateEditStatus()
        {
            int n = SelectedEntries().Count;
            _btnDeleteSel.Text = n > 0 ? $"删除所选 ({n})" : "删除所选";
            _btnDeleteSel.Enabled = n > 0;
            _btnDeleteSel.ForeColor = n > 0 ? Ui.Danger : Ui.TextSub;
            _layoutEditButtons?.Invoke();
        }

        private void DeleteSelectedEntries()
        {
            var p = Current;
            if (p == null) return;

            var picked = SelectedEntries();
            if (picked.Count == 0) return;

            var names = string.Join("、", picked.Take(4).Select(x => string.IsNullOrWhiteSpace(x.Name) ? x.Path : x.Name));
            if (picked.Count > 4) names += " 等";
            bool go = MsgDialog.Confirm(this,
                $"确定删除选中的 {picked.Count} 个按钮吗？\r\n\r\n{names}\r\n\r\n删除后不可恢复。",
                "批量删除", "删除", "取消");
            if (!go) return;

            foreach (var en in picked) p.Entries.Remove(en);
            Store.Save(_cfg);
            RenderProject();

            // 一次编辑动作做完就退出编辑模式，避免还停在“选择状态”里
            SetEditMode(false);
            ShowHint($"已删除 {picked.Count} 个按钮");
        }

        private void UpdateHintText()
        {
            _lblHint.Text = _editMode
                ? "编辑模式：点卡片选中（可多选），点「删除所选」批量删除，Esc 退出"
                : "单击打开   ·   右键可改颜色 / 修改 / 删除   ·   按住卡片拖动可排序   ·   把文件夹拖进窗口即可新增";
            _lblHint.ForeColor = _editMode ? Ui.Accent : Ui.HintFg;
        }

        /// <summary>在底部提示条临时显示一句话，几秒后恢复</summary>
        private void ShowHint(string text)
        {
            _lblHint.Text = text;
            _lblHint.ForeColor = Ui.Accent;
            _hintTimer.Stop();
            _hintTimer.Start();
        }

        private void OnFormKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape && _editMode)
            {
                SetEditMode(false);
                e.Handled = true;
            }
            else if (e.Control && e.KeyCode == Keys.A && _editMode)
            {
                ToggleSelectAll();
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        // ---------------------------------------------------------------- 项目

        private void ReloadProjects(string? select)
        {
            _loading = true;
            _cbo.Items.Clear();
            foreach (var p in _cfg.Projects) _cbo.Items.Add(p.Name);

            int idx = 0;
            if (!string.IsNullOrEmpty(select))
            {
                int i = _cfg.Projects.FindIndex(x => string.Equals(x.Name, select, StringComparison.OrdinalIgnoreCase));
                if (i >= 0) idx = i;
            }
            if (_cbo.Items.Count > 0) _cbo.SelectedIndex = Math.Min(idx, _cbo.Items.Count - 1);
            _loading = false;

            RenderProject();
        }

        private void OnProjectChanged()
        {
            if (_loading) return;
            var p = Current;
            if (p != null)
            {
                _cfg.CurrentProject = p.Name;
                Store.Save(_cfg);
            }
            RenderProject();
        }

        private void RenderProject()
        {
            var p = Current;

            _flow.SuspendLayout();
            var old = _flow.Controls.Cast<Control>().ToList();
            _flow.Controls.Clear();
            foreach (var c in old) c.Dispose();

            if (p == null)
            {
                _lblTitle.Text = "没有项目";
                _lblSub.Text = string.Empty;
                LayoutHeader();
                _flow.ResumeLayout();
                return;
            }

            _lblTitle.Text = p.Name;
            _lblSub.Text = p.Entries.Count == 0
                ? "这里还没有快捷入口 —— 点「＋ 新增入口」，或把文件夹直接拖进窗口"
                : $"共 {p.Entries.Count} 个快捷入口   ·   单击打开   ·   右键改颜色 / 修改 / 删除   ·   按住拖动可排序";
            LayoutHeader();

            foreach (var en in p.Entries)
            {
                var card = new CardControl(en)
                {
                    Radius = Px(10),
                    AccentColor = CardControl.ParseColor(en.Color),
                    Size = new Size(Px(238), Px(74)),
                    Margin = new Padding(0, 0, Px(12), Px(12))
                };
                // 用 MouseUp 明确区分左右键：Click 在自绘控件上右键也会触发，会把菜单顶掉
                card.MouseDown += (s, e) =>
                {
                    if (e.Button != MouseButtons.Left) return;
                    if (_editMode)
                    {
                        _dragCard = null;
                        return;
                    }
                    _dragCard = (CardControl)s!;
                    _dragStart = e.Location;
                    _dragStarted = false;
                };
                card.MouseMove += (s, e) =>
                {
                    var c = (CardControl)s!;
                    if (_editMode || _dragCard != c) return;
                    if (e.Button != MouseButtons.Left) return;
                    if (!_dragStarted)
                    {
                        if (Math.Abs(e.X - _dragStart.X) < Px(4) && Math.Abs(e.Y - _dragStart.Y) < Px(4)) return;
                        _dragStarted = true;
                        Cursor = Cursors.SizeAll;
                        c.Capture = true;
                    }
                    LiveReorder(c);
                };
                card.MouseUp += (s, e) =>
                {
                    var c = (CardControl)s!;
                    if (_dragStarted)
                    {
                        _dragStarted = false;
                        c.Capture = false;
                        Cursor = Cursors.Default;
                        _dragCard = null;
                        CommitCardOrder();
                        return;
                    }
                    if (e.Button == MouseButtons.Right)
                    {
                        _ctxEntry = c.Model;
                        _cardMenu.Show(c, e.Location);
                        return;
                    }
                    if (e.Button != MouseButtons.Left) return;

                    // 编辑模式：点一下就是选中 / 取消选中
                    if (_editMode)
                    {
                        ToggleCardSelection(c);
                        return;
                    }

                    if ((DateTime.UtcNow - _lastOpenAt).TotalMilliseconds < 500) return;
                    _lastOpenAt = DateTime.UtcNow;
                    OpenEntry(c.Model);
                };

                // 允许把文件夹直接拖到卡片上，转发给窗体统一处理
                card.AllowDrop = true;
                card.DragEnter += OnFormDragEnter;
                card.DragDrop += OnFormDragDrop;

                _flow.Controls.Add(card);
            }

            var add = new AddCardControl
            {
                Radius = Px(10),
                Size = new Size(Px(238), Px(74)),
                Margin = new Padding(0, 0, Px(12), Px(12))
            };
            add.MouseUp += (_, e) =>
            {
                if (e.Button == MouseButtons.Left && !_editMode) AddEntry();
            };
            _flow.Controls.Add(add);

            _flow.ResumeLayout();
            ApplyCardLayout();
        }

        /// <summary>按面板可用宽度自动决定每行几张卡，把整行铺满</summary>
        private void ApplyCardLayout()
        {
            if (_layingOut) return;
            if (_flow.Controls.Count == 0) return;

            _layingOut = true;
            try
            {
                int gap = Px(12);
                int avail = _flow.ClientSize.Width - _flow.Padding.Horizontal;
                if (_flow.VerticalScroll.Visible) avail -= SystemInformation.VerticalScrollBarWidth;

                int minW = Px(190);
                int maxW = Px(340);
                if (avail < minW + gap) avail = minW + gap;

                // 每张卡右侧都带 gap 外边距，所以按 cols*(w+gap) <= avail 反算
                int cols = Math.Max(1, avail / (minW + gap));
                int w = avail / cols - gap;
                // 单列时铺满整行（窄窗口下卡片不会右边空一截），多列时限制最大宽度
                if (cols > 1 && w > maxW) w = maxW;
                if (w < minW) w = minW;

                int h = Px(74);
                foreach (Control c in _flow.Controls)
                {
                    var m = c.Margin;
                    if (m.Right != gap)
                    {
                        c.Margin = new Padding(0, 0, gap, gap);
                    }
                    if (c.Width != w || c.Height != h)
                    {
                        c.Size = new Size(w, h);
                    }
                }
            }
            finally
            {
                _layingOut = false;
            }
        }

        /// <summary>拖动过程中实时把卡片挪到光标所在位置（不重建控件，避免丢失鼠标捕获）</summary>
        private void LiveReorder(CardControl card)
        {
            var pt = _flow.PointToClient(Cursor.Position);
            var others = _flow.Controls.OfType<CardControl>().Where(x => x != card).ToList();
            int idx = others.Count;
            for (int i = 0; i < others.Count; i++)
            {
                var b = others[i].Bounds;
                bool before = pt.Y > b.Bottom
                              || (pt.Y >= b.Top && pt.Y <= b.Bottom && pt.X > b.Left + b.Width / 2);
                if (!before)
                {
                    idx = i;
                    break;
                }
            }

            if (_flow.Controls.GetChildIndex(card) == idx) return;
            _flow.Controls.SetChildIndex(card, idx);
            _flow.PerformLayout();
        }

        /// <summary>拖动结束后把界面顺序写回数据并保存</summary>
        private void CommitCardOrder()
        {
            var p = Current;
            if (p == null) return;

            var ordered = _flow.Controls.OfType<CardControl>().Select(c => c.Model).ToList();
            if (ordered.Count != p.Entries.Count) return;

            bool same = true;
            for (int i = 0; i < ordered.Count; i++)
            {
                if (!ReferenceEquals(ordered[i], p.Entries[i])) { same = false; break; }
            }
            if (same) return;

            p.Entries = ordered;
            Store.Save(_cfg);
            _lblSub.Text = $"共 {p.Entries.Count} 个快捷入口   ·   单击打开   ·   右键改颜色 / 修改 / 删除   ·   按住拖动可排序";
        }

        private static readonly (string Text, string Hex)[] ColorPalette =
        {
            ("默认（无色）", ""),
            ("● 蓝色", "#2F6FED"),
            ("● 绿色", "#12B76A"),
            ("● 橙色", "#F79009"),
            ("● 红色", "#F04438"),
            ("● 紫色", "#7A5AF8")
        };

        private void SetEntryColor(Entry? en, string hex)
        {
            if (en == null) return;
            if (string.Equals(en.Color, hex, StringComparison.Ordinal)) return;
            en.Color = hex;
            Store.Save(_cfg);
            RenderProject();
        }

        private void NewProject()
        {
            var name = TextPromptDialog.Show(this, "新建项目", "项目名称（例如：RDA_s2、UTS）", "新项目");
            if (name == null) return;
            name = name.Trim();
            if (name.Length == 0) return;
            if (_cfg.Projects.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                MsgDialog.Info(this, "已经有同名项目了");
                return;
            }

            _cfg.Projects.Add(new Project { Name = name });
            _cfg.CurrentProject = name;
            Store.Save(_cfg);
            ReloadProjects(name);
        }

        private void RenameProject()
        {
            var p = Current;
            if (p == null) return;

            var name = TextPromptDialog.Show(this, "重命名项目", "项目名称", p.Name);
            if (name == null) return;
            name = name.Trim();
            if (name.Length == 0 || name == p.Name) return;
            if (_cfg.Projects.Any(x => x != p && string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                MsgDialog.Info(this, "已经有同名项目了");
                return;
            }

            p.Name = name;
            _cfg.CurrentProject = name;
            Store.Save(_cfg);
            ReloadProjects(name);
        }

        private void DeleteProject()
        {
            var p = Current;
            if (p == null) return;
            if (_cfg.Projects.Count <= 1)
            {
                MsgDialog.Info(this, "至少要保留一个项目");
                return;
            }

            var del = MsgDialog.Confirm(this,
                $"确定删除项目「{p.Name}」吗？\r\n该项目下的 {p.Entries.Count} 个按钮会一起删除，不可恢复。",
                "删除项目", "删除", "取消");
            if (!del) return;

            int i = _cfg.Projects.IndexOf(p);
            _cfg.Projects.Remove(p);
            if (i >= _cfg.Projects.Count) i = _cfg.Projects.Count - 1;
            _cfg.CurrentProject = _cfg.Projects[i].Name;
            Store.Save(_cfg);
            ReloadProjects(_cfg.CurrentProject);
        }

        // ---------------------------------------------------------------- 入口

        private void AddEntry()
        {
            var p = Current;
            if (p == null)
            {
                MsgDialog.Info(this, "请先新建一个项目");
                return;
            }

            using var dlg = new EntryDialog("新增快捷入口", "", "", p.Entries, null);
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            p.Entries.Add(new Entry { Name = dlg.EntryName, Path = dlg.EntryPath });
            Store.Save(_cfg);
            RenderProject();
        }

        private void EditEntry(Entry? en)
        {
            var p = Current;
            if (p == null || en == null) return;

            using var dlg = new EntryDialog("修改快捷入口", en.Name, en.Path, p.Entries, en);
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            en.Name = dlg.EntryName;
            en.Path = dlg.EntryPath;
            Store.Save(_cfg);
            RenderProject();
        }

        private void DeleteEntry(Entry? en)
        {
            var p = Current;
            if (p == null || en == null) return;

            var title = string.IsNullOrWhiteSpace(en.Name) ? en.Path : en.Name;
            if (!MsgDialog.Confirm(this, $"确定删除按钮「{title}」吗？", "删除按钮", "删除", "取消")) return;

            p.Entries.Remove(en);
            Store.Save(_cfg);
            RenderProject();
        }

        private void OpenEntry(Entry? en)
        {
            if (en == null) return;
            if (!PathUtil.Open(en.Path, out var msg))
            {
                MsgDialog.Info(this, msg);
            }
        }

        private void CopyEntryPath(Entry? en)
        {
            if (en == null || string.IsNullOrWhiteSpace(en.Path)) return;
            try
            {
                Clipboard.SetText(en.Path);
                _lblHint.Text = "已复制路径：" + en.Path;
            }
            catch
            {
                MsgDialog.Info(this, "复制失败，剪贴板可能被其他程序占用");
            }
        }

        private void SafeOpen(string path)
        {
            try
            {
                Process.Start(new ProcessStartInfo("explorer.exe", "\"" + path + "\"") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MsgDialog.Info(this, "打开失败：" + ex.Message);
            }
        }

        // ---------------------------------------------------------------- 拖拽 / 配置

        private void OnFormDragEnter(object? sender, DragEventArgs e)
        {
            e.Effect = e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop)
                ? DragDropEffects.Copy
                : DragDropEffects.None;
        }

        private void OnFormDragDrop(object? sender, DragEventArgs e)
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is not string[] items || items.Length == 0) return;

            var p = Current;
            if (p == null) return;

            int added = 0;
            foreach (var item in items)
            {
                if (!PathUtil.TryNormalize(item, out var full, out _, out _)) continue;
                if (p.Entries.Any(x => PathUtil.SamePath(x.Path, full))) continue;

                var name = System.IO.Path.GetFileName(full.TrimEnd('\\'));
                if (string.IsNullOrWhiteSpace(name)) name = full;
                p.Entries.Add(new Entry { Name = name, Path = full });
                added++;
            }

            if (added > 0)
            {
                Store.Save(_cfg);
                RenderProject();
            }
        }

        private void ImportConfig()
        {
            using var dlg = new OpenFileDialog
            {
                Title = "导入配置",
                Filter = "配置文件 (*.json)|*.json",
                InitialDirectory = AppContext.BaseDirectory
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            var cfg = Store.LoadFromFile(dlg.FileName);
            if (cfg == null)
            {
                MsgDialog.Info(this, "这个文件不是有效的配置文件", "导入配置");
                return;
            }

            var r = MsgDialog.Confirm(this, "导入后当前所有项目配置会被替换，确定继续吗？", "导入配置", "导入", "取消");
            if (!r) return;

            cfg.WinWidth = _cfg.WinWidth;
            cfg.WinHeight = _cfg.WinHeight;
            cfg.WinMaximized = _cfg.WinMaximized;
            _cfg = cfg;
            Store.Save(_cfg);
            ReloadProjects(_cfg.CurrentProject);
        }

        private void ExportConfig()
        {
            using var dlg = new SaveFileDialog
            {
                Title = "导出配置",
                Filter = "配置文件 (*.json)|*.json",
                FileName = "快捷打开-配置备份.json",
                InitialDirectory = AppContext.BaseDirectory
            };
            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            if (Store.SaveToFile(_cfg, dlg.FileName, silent: false))
            {
                MsgDialog.Info(this, "已导出到：\r\n" + dlg.FileName, "导出配置");
            }
        }

        private void ShowHelp()
        {
            MsgDialog.Info(this,
                "1. 顶部「项目」下拉框切换项目，每个项目的按钮各自独立保存。\r\n" +
                "2. 单击卡片 → 用资源管理器打开对应目录。\r\n" +
                "3. 右键卡片 → 改颜色标记、修改名称 / 路径、复制路径、删除。\r\n" +
                "4. 按住卡片拖动可以调整顺序，常用的放前面。\r\n" +
                "5. 底部右下角「编辑」→ 点卡片多选 → 「删除所选」批量删除。\r\n" +
                "6. 卡片区的「＋ 新增入口」可以随时加按钮，数量不限；文件夹直接拖进窗口也能批量新增。\r\n" +
                "7. 所有配置保存在程序目录的 config.json，可用「⋯」菜单导入 / 导出备份。\r\n\r\n" +
                "说明：本地路径保存时会校验是否存在；映射盘与共享路径只校验格式，不会主动连接，\r\n" +
                "避免映射盘离线时卡死；点按钮打不开时会提示“该路径不可访问”，程序不会闪退。",
                "使用说明");
        }

        // ---------------------------------------------------------------- 生命周期

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (WindowState == FormWindowState.Normal)
            {
                _cfg.WinWidth = (int)Math.Round(ClientSize.Width / _scale);
                _cfg.WinHeight = (int)Math.Round(ClientSize.Height / _scale);
            }
            _cfg.WinMaximized = WindowState == FormWindowState.Maximized;
            _cfg.CurrentProject = Current?.Name;
            Store.Save(_cfg);
            base.OnFormClosing(e);
        }
    }
}