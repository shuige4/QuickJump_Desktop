using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Work
{
    public partial class Form1 : Form
    {
        private AppConfig _cfg;
        private readonly float _scale = Ui.Scale;
        private bool _loading;

        private readonly Panel _topBar = new();
        private readonly Panel _header = new();
        private TitleBar? _titleBar;
        private readonly ProjectPicker _cbo = new();
        private readonly Label _lblTitle = new();
        private readonly Label _lblSub = new();
        private readonly Label _lblHint = new HintLabel();
        private readonly Panel _viewport = new ClipPanel();
        private readonly Panel _flow = new ClipPanel();
        private readonly ThinScrollBar _scroll = new();
        private int _scrollY;

        /// <summary>平滑滚动的目标位置（滚轮用），滚动条拖动时直接对齐当前值</summary>
        private int _scrollTarget;

        /// <summary>高精度滚轮每格会拆成很多小增量，攒够 1 像素再走，避免抖动</summary>
        private double _wheelRest;

        /// <summary>滚动动画：按“经过的时间”插值，不按帧数，所以帧间隔抖动也不会让它拖长尾巴</summary>
        private int _animFrom;
        private int _animTo;
        private int _animDur;
        private long _animStart;
        private bool _animOn;
        private long _lastFrameAt;
        private bool _stepQueued;

        private readonly System.Windows.Forms.Timer _scrollAnim = new() { Interval = 15 };
        private readonly ContextMenuStrip _cardMenu = new();
        private readonly ContextMenuStrip _moreMenu = new();
        private readonly List<Button> _barButtons = new();
        private Label? _lblBar;
        private Button? _btnTheme;
        private Panel? _status;
        private Panel? _editBar;
        private readonly SwitchButton _swReuse = new();

        private readonly Button _btnEdit = Ui.MakeButton("编辑", 58, 24, false);
        private readonly Button _btnSelectAll = Ui.MakeButton("全选", 58, 24, false);
        private readonly Button _btnDeleteSel = Ui.MakeButton("删除", 84, 24, false);
        private readonly Button _btnDone = Ui.MakeButton("取消", 58, 24, true);
        private readonly System.Windows.Forms.Timer _hintTimer = new();

        private bool _editMode;
        private Action? _layoutEditButtons;
        private DateTime _moreClosedAt = DateTime.MinValue;

        private PinButton? _pinBtn;
        private ToolTip? _pinTip;
        /// <summary>用户希望的置顶状态（实际窗口样式可能被系统改掉，见 Chrome.EnsureTopMost）</summary>
        private bool _wantTopMost;

        private Entry? _ctxEntry;
        private DateTime _lastOpenAt = DateTime.MinValue;

        private CardControl? _dragCard;
        private Point _dragStart;
        private bool _dragStarted;
        private bool _layingOut;

        private Rectangle _normalBounds;
        private FormWindowState _lastState = FormWindowState.Normal;
        private bool _fixingBounds;
        private bool _inSizeMove;
        private System.Windows.Forms.Timer? _frameGuard;

        public Form1()
        {
            _cfg = Store.Load();
            Ui.SetDark(_cfg.Dark);
            InitializeComponent();

            Icon = Ui.AppIcon;
            KeyPreview = true;
            BackColor = Ui.Bg;
            _wantTopMost = _cfg.TopMost;
            TopMost = _wantTopMost;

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
            StartFrameGuard();
        }

        /// <summary>
        /// 每隔一会儿做一次极轻量的自检：客户区要是被系统按“有标题栏”压下去了，立刻顶回来。
        /// 只在几何尺寸真的不对时才动手，平时就是两次取矩形。
        /// </summary>
        private void StartFrameGuard()
        {
            if (_frameGuard != null) return;
            _frameGuard = new System.Windows.Forms.Timer { Interval = 800 };
            _frameGuard.Tick += (_, _) =>
            {
                Chrome.EnsureFrameless(this);
                // 每 800ms 对一次置顶位：系统在某些操作后会悄悄摘掉它，这里补回来（只是读一次样式，几乎无开销）
                if (Chrome.EnsureTopMost(this, _wantTopMost)) UpdatePinState();
            };
            _frameGuard.Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Application.Idle -= OnAppIdle;
            _animOn = false;
            _scrollAnim.Stop();
            _scrollAnim.Dispose();

            if (_frameGuard != null)
            {
                _frameGuard.Stop();
                _frameGuard.Dispose();
                _frameGuard = null;
            }
            base.OnFormClosed(e);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ApplyTitleBarTheme();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);

            var st = WindowState;
            Chrome.Dbg($"OnResize st={st} last={_lastState} Bounds={Bounds} normal={_normalBounds} client={ClientSize}");
            if (!_fixingBounds && st == FormWindowState.Normal)
            {
                // 去掉系统标题栏后 WinForms 算还原尺寸会偏：还原的那一刻尺寸是对的，
                // 紧接着系统还会再按“有标题栏”改一次（窗口变高一截）。
                // 这里记住正常状态下的窗口大小，还原后按它摆正，摆两次把那一改盖掉。
                if (_lastState != FormWindowState.Normal && _normalBounds.Width > 0)
                {
                    ScheduleRestoreFix(_normalBounds);
                }
                else
                {
                    _normalBounds = Bounds;
                }
            }
            _lastState = st;

            // 最大化/还原时窗口变大变小的区域系统不一定重画，不整窗刷一遍会残留别处的画面
            if (st != FormWindowState.Minimized) Invalidate(true);

            LayoutPin();
        }

        /// <summary>
        /// 还原后把窗口尺寸摆回“正常状态”的大小。立刻摆一次，再晚一点补一次，
        /// 因为系统往往在这一轮消息之后又按“有标题栏”把高度改大。
        /// </summary>
        private void ScheduleRestoreFix(Rectangle target)
        {
            if (_inSizeMove) return;

            void Apply()
            {
                if (IsDisposed || _inSizeMove) return;
                if (WindowState != FormWindowState.Normal) return;
                _normalBounds = target;
                if (Bounds.Width == target.Width && Bounds.Height == target.Height) return;
                _fixingBounds = true;
                Bounds = target;
                _fixingBounds = false;
            }

            BeginInvoke(new Action(Apply));

            var t = new System.Windows.Forms.Timer { Interval = 260 };
            t.Tick += (_, _) =>
            {
                t.Stop();
                t.Dispose();
                Apply();
            };
            t.Start();
        }

        protected override void WndProc(ref Message m)
        {
            // 去掉系统标题栏，改用自己的自绘标题条（只留一圈缩放边框）
            if (Chrome.HandleNcCalcSize(ref m)) return;
            if (Chrome.HandleNcPaint(this, ref m)) return;
            if (Chrome.HandleNcActivate(this, ref m)) return;

            base.WndProc(ref m);

            // 拖大小 / 拖窗口期间不要插手尺寸
            if (m.Msg == 0x0231) _inSizeMove = true;      // WM_ENTERSIZEMOVE
            if (m.Msg == 0x0232) _inSizeMove = false;     // WM_EXITSIZEMOVE

            // 注意：这里千万不要在 WM_MOVE 里 Invalidate/Update。
            // 自绘非客户区之后曾经出现过“拖完一块区域是空的”，当时以为是客户区没重画，
            // 实际是 WM_NCACTIVATE 把系统标题栏画了上去（见 Chrome.HandleNcActivate）。
            // 那个问题修掉之后，移动窗口时客户区由 DWM 自己搬移，画面本来就是对的；
            // 再每移动一步整窗重画一次只会把拖动拖成幻灯片（实测 CPU 32 倍，还更花）。
            // 激活 / 还原 / DPI 变化的瞬间，系统偶尔会自己按“有标题栏”重算一次非客户区，
            // 客户区就被压下去一条标题栏。这里每次状态变化后自检一遍，压下去了就顶回来。
            if (m.Msg == 0x0006 || m.Msg == 0x0086 || m.Msg == 0x0007 || m.Msg == 0x02E0)
                Chrome.EnsureFrameless(this);

            // 激活 / 重新显示的那一刻，系统有可能顺手把 WS_EX_TOPMOST 摘掉
            // （典型场景：置顶状态下点了路径按钮、鼠标快速拖动触发系统“摇动最小化”，
            //  其他窗口回来之后本程序就沉下去了）。这里按用户的期望值补回去。
            if (m.Msg == 0x0006 || m.Msg == 0x0018 || m.Msg == 0x0007 || m.Msg == 0x0047)
            {
                if (Chrome.EnsureTopMost(this, _wantTopMost)) UpdatePinState();
            }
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

            _scrollAnim.Tick += OnScrollAnimTick;
            Application.Idle += OnAppIdle;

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

            _cbo.Font = new Font("Microsoft YaHei UI", 9.5F);
            _cbo.SelectionChanged += (_, _) => OnProjectChanged();

            var btnNew = MakeBarButton("＋ 新建", 84);
            btnNew.Click += (_, _) => NewProject();
            var btnRename = MakeBarButton("重命名", 70);
            btnRename.Click += (_, _) => RenameProject();
            var btnDel = MakeBarButton("删除", 58);
            btnDel.Click += (_, _) => DeleteProject();
            var btnMore = MakeBarButton("⋯", 34);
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
            var btnTheme = MakeBarButton(Ui.Dark ? "白天" : "夜间", 48);
            _btnTheme = btnTheme;
            btnTheme.Click += (_, _) => SetDarkMode(!Ui.Dark);
            var themeTip = new ToolTip();
            themeTip.SetToolTip(btnTheme, "切换夜间 / 浅色模式");

            _barButtons.AddRange(new[] { btnNew, btnRename, btnDel, btnTheme, btnMore });

            // 窄窗口时先收掉「项目」标签、再收掉三个项目按钮（⋯ 菜单里都有），保证项目选择器不被挤爆
            void LayoutTop()
            {
                int w = _topBar.ClientSize.Width;
                int h = _topBar.ClientSize.Height;
                int by = (h - Px(28)) / 2;

                bool showLabel = w >= Px(520);
                bool showBarButtons = w >= Px(470);
                lblBar.Visible = showLabel;
                btnNew.Visible = showBarButtons;
                btnRename.Visible = showBarButtons;
                btnDel.Visible = showBarButtons;

                int left = Px(14);
                if (showLabel)
                {
                    lblBar.SetBounds(left, (h - Px(24)) / 2, Px(34), Px(24));
                    left += Px(34) + Px(6);
                }

                int themeLeft = w - Px(14) - Px(34) - Px(6) - Px(48);
                int rightEdge = themeLeft - Px(10);
                int fixedAfter = showBarButtons ? Px(84) + Px(6) + Px(70) + Px(6) + Px(58) + Px(10) : 0;
                int comboW = Math.Min(Px(206), Math.Max(Px(88), rightEdge - left - fixedAfter));

                _cbo.SetBounds(left, by, comboW, Px(28));

                int x = left + comboW + Px(10);
                if (showBarButtons)
                {
                    btnNew.SetBounds(x, by, Px(84), Px(28)); x += Px(84) + Px(6);
                    btnRename.SetBounds(x, by, Px(70), Px(28)); x += Px(70) + Px(6);
                    btnDel.SetBounds(x, by, Px(58), Px(28));
                }
                btnMore.SetBounds(w - Px(14) - Px(34), by, Px(34), Px(28));
                btnTheme.SetBounds(themeLeft, by, Px(48), Px(28));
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

            // 外层视口固定不动，内层 _flow 的高度等于全部卡片高度，靠上下移动实现滚动（原生滚动条太粗糙、也不能变深色）
            _viewport.Dock = DockStyle.Fill;
            _viewport.BackColor = Ui.Bg;
            _viewport.SizeChanged += (_, _) => ApplyCardLayout();
            _viewport.MouseWheel += OnFlowWheel;
            _viewport.MouseMove += OnViewportMouseMove;

            _flow.BackColor = Ui.Bg;
            _flow.Location = new Point(0, 0);
            _flow.MouseWheel += OnFlowWheel;
            _flow.AllowDrop = true;
            _flow.DragEnter += OnFormDragEnter;
            _flow.DragDrop += OnFormDragDrop;

            _scroll.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _scroll.Scrolled += v => SetScroll(v);
            _scroll.SetBounds(0, 0, Px(7), Px(40));

            var status = new Panel { Dock = DockStyle.Bottom, Height = Px(34), BackColor = Ui.StatusBg };
            _status = status;
            status.Paint += (_, e) =>
            {
                using var pen = new Pen(Ui.PanelLine);
                e.Graphics.DrawLine(pen, 0, 0, status.Width, 0);
            };

            _btnEdit.ForeColor = Ui.Accent;
            if (_btnEdit is RoundButton rbEdit0) rbEdit0.AccentText = true;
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

            // 「复用窗口」开关放在编辑按钮正下方：开 = 单击复用同一个资源管理器窗口，关 = 每次都新开
            _swReuse.On = _cfg.ReuseWindow;
            PathUtil.ReuseWindow = _cfg.ReuseWindow;
            _swReuse.Toggled += on =>
            {
                _cfg.ReuseWindow = on;
                PathUtil.ReuseWindow = on;
                Store.Save(_cfg);
                ShowHint(on ? "已开启复用：单击会在同一个资源管理器窗口里切换目录" : "已关闭复用：每次单击都会新开一个资源管理器窗口");
            };
            editBar.Controls.Add(_swReuse);
            var reuseTip = new ToolTip();
            reuseTip.SetToolTip(_swReuse, "开：单击复用上一次打开的资源管理器窗口（快）\r\n关：每次单击都新开一个窗口");

            void LayoutEditButtons()
            {
                int total = Px(14);
                foreach (var b in editButtons)
                {
                    if (b.Visible) total += b.Width + Px(8);
                }
                // 第二行的开关也要算进去，否则它会顶到窗口外面
                total = Math.Max(total, Px(14) + _swReuse.Width + Px(14));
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

                // 开关贴右、放在按钮下面一行
                _swReuse.SetBounds(editBar.Width - Px(14) - _swReuse.Width, Px(52), _swReuse.Width, _swReuse.Height);

                // 编辑按钮宽度变了，标题要重新算，别被按钮压住
                LayoutHeader();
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

            _viewport.Controls.Add(_flow);
            _viewport.Controls.Add(_scroll);

            Controls.Add(_viewport);
            Controls.Add(status);
            Controls.Add(_header);
            Controls.Add(_topBar);

            // 自己画标题栏，顶在最上面（Dock=Top 后加入的排在最外侧）
            var titleBar = new TitleBar(this) { Height = Px(34) };
            _titleBar = titleBar;
            Controls.Add(titleBar);

            // 右下角悬浮的“置顶”按钮：不占布局，浮在卡片和滚动条上面
            var pin = new PinButton { Size = new Size(Px(42), Px(42)) };
            _pinBtn = pin;
            pin.Click += (_, _) => ToggleTopMost();
            // 悬浮按钮正好压在卡片区右下角，拖文件进来 / 滚轮落在这里也要能用
            pin.AllowDrop = true;
            pin.DragEnter += OnFormDragEnter;
            pin.DragDrop += OnFormDragDrop;
            pin.MouseWheel += OnFlowWheel;
            _pinTip = new ToolTip();
            Controls.Add(pin);
            pin.BringToFront();
            LayoutPin();
            UpdatePinState();

            ResumeLayout(true);
        }

        /// <summary>悬浮置顶按钮跟着窗口右下角走（在底部状态条上方一点，右侧避开滚动条）</summary>
        private void LayoutPin()
        {
            if (_pinBtn == null || _status == null) return;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            int size = _pinBtn.Width;
            int x = Math.Max(Px(4), w - size - Px(22));
            int y = Math.Max(Px(4), h - _status.Height - size - Px(14));
            _pinBtn.SetBounds(x, y, size, size);
            _pinBtn.BringToFront();
        }

        /// <summary>点右下角悬浮按钮：切换“窗口始终在最前面”，并记住这个状态</summary>
        private void ToggleTopMost()
        {
            bool on = !_wantTopMost;
            _wantTopMost = on;
            TopMost = on;
            if (Chrome.IsReallyTopMost(this) != on) Chrome.EnsureTopMost(this, on);
            _cfg.TopMost = on;
            Store.Save(_cfg);
            UpdatePinState();
            ShowHint(on ? "窗口已置顶：会一直浮在其他窗口上面" : "已取消置顶");
        }

        private void UpdatePinState()
        {
            if (_pinBtn == null) return;
            _pinBtn.Active = _wantTopMost;
            _pinTip?.SetToolTip(_pinBtn, _wantTopMost ? "窗口已置顶，点一下取消" : "让窗口始终浮在最前面");
        }

        /// <summary>标题只占文字宽度并居中，避免整行空白区域也能点（右侧要留给编辑按钮）</summary>
        private void LayoutHeader()
        {
            int w = _header.ClientSize.Width;
            if (w <= 0) return;

            // 窗口很窄时开关只留胶囊（说明文字会压到副标题），宽了再显示「复用窗口」
            bool showCap = w >= Px(430);
            if (_swReuse.ShowCaption != showCap)
            {
                _swReuse.ShowCaption = showCap;
                _swReuse.Width = showCap ? Px(104) : Px(36);
                _layoutEditButtons?.Invoke();
            }

            // 右侧「编辑 / 完成」按钮是停靠的独立面板，标题和副标题只在它左边的区域里排版，避免被压住
            int reserve = _editBar != null && _editBar.Width > 0 ? _editBar.Width : 0;
            int areaW = Math.Max(Px(120), w - reserve);

            var font = TitleFont(areaW);
            if (!ReferenceEquals(_lblTitle.Font, font)) _lblTitle.Font = font;

            bool small = !ReferenceEquals(font, _titleFontBig);
            int th = small ? Px(34) : Px(44);
            int ty = small ? Px(26) : Px(20);

            int tw = TextRenderer.MeasureText(_lblTitle.Text, font).Width + Px(20);

            // 特别窄时标题左对齐（右侧留给按钮），否则在按钮左边的区域里居中
            bool leftAlign = areaW < Px(240);
            int limit = Math.Max(Px(50), areaW - (leftAlign ? Px(24) : Px(32)));
            if (tw > limit) tw = limit;

            int tx = leftAlign ? Px(16) : Math.Max(0, (areaW - tw) / 2);
            _lblTitle.SetBounds(tx, ty, tw, th);
            _lblSub.SetBounds(0, Px(64), areaW, Px(22));
        }

        private static readonly Font _titleFontBig = new("Microsoft YaHei UI", 26F, FontStyle.Bold);
        private static readonly Font _titleFontMid = new("Microsoft YaHei UI", 20F, FontStyle.Bold);
        private static readonly Font _titleFontSmall = new("Microsoft YaHei UI", 15.5F, FontStyle.Bold);

        /// <summary>可用宽度越小标题字号越小，否则窄窗口里标题只剩「测…」</summary>
        private Font TitleFont(int areaW)
        {
            if (areaW >= Px(520)) return _titleFontBig;
            if (areaW >= Px(300)) return _titleFontMid;
            return _titleFontSmall;
        }

        /// <summary>点标题：切到下一个项目（到末尾回到第一个）</summary>
        private void NextProject()
        {
            int n = _cbo.Count;
            if (n <= 1)
            {
                ShowHint("当前只有一个项目，点「＋ 新建」可以再加");
                return;
            }
            _cbo.SelectedIndex = (_cbo.SelectedIndex + 1) % n;
        }

        private Button MakeBarButton(string text, int width)
        {
            var b = new RoundButton(text, Px(width), Px(28), BtnKind.Bar)
            {
                Font = new Font("Microsoft YaHei UI", 9F)
            };
            StyleBarButton(b);
            return b;
        }

        private static void StyleBarButton(Button b) => Ui.StyleBarButton(b);

        private void RestoreWindow()
        {
            // 最小宽度按“只放得下一列卡片”算，尽量窄：一列 = 左右留白 + 卡片最小宽度
            MinimumSize = new Size(Px(236), Px(390));

            // 配置里存的是逻辑像素（DIP），换缩放比例也能还原成合适的窗口大小
            int w = _cfg.WinWidth > 200 ? _cfg.WinWidth : 1020;
            int h = _cfg.WinHeight > 200 ? _cfg.WinHeight : 660;

            var wa = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1920, 1080);
            int pw = Math.Min(Px(w), wa.Width - Px(40));
            int ph = Math.Min(Px(h), wa.Height - Px(40));

            ClientSize = new Size(Math.Max(Px(236), pw), Math.Max(Px(390), ph));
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
            _swReuse.BackColor = Ui.Bg;
            _swReuse.Invalidate();
            _viewport.BackColor = Ui.Bg;
            _flow.BackColor = Ui.Bg;

            if (_lblBar != null) _lblBar.ForeColor = Ui.TextSub;

            _cbo.Invalidate();

            foreach (var b in _barButtons) StyleBarButton(b);
            if (_btnTheme != null) _btnTheme.Text = Ui.Dark ? "白天" : "夜间";

            _lblTitle.ForeColor = Ui.TextMain;
            _lblSub.ForeColor = Ui.TextSub;
            UpdateHintText();

            // 编辑按钮组
            Ui.StyleButton(_btnEdit, false);
            if (_btnEdit is RoundButton rbEdit) rbEdit.AccentText = true;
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

            _scroll.Invalidate();
            if (_pinBtn != null)
            {
                _pinBtn.BackColor = Ui.Bg;
                _pinBtn.Invalidate();
            }
            if (_titleBar != null)
            {
                _titleBar.BackColor = Ui.CaptionBg;
                _titleBar.Invalidate(true);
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
            _viewport.Invalidate(true);
            _flow.Invalidate(true);
            Update();
            ApplyTitleBarTheme();
            Chrome.RepaintFrame(this);
        }

        /// <summary>让标题栏跟着主题走（深色主题下不再是刺眼的白色标题栏）</summary>
        private void ApplyTitleBarTheme() => Ui.ApplyTitleBar(this);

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

            // 卡片本身也要换样子：淡底 + 虚线描边 + 右上角空心圈，让人一眼看出“现在在选东西”
            foreach (var c in CardControls()) c.EditMode = on;
            foreach (var a in _flow.Controls.OfType<AddCardControl>()) a.EditMode = on;

            _btnEdit.Visible = !on;
            _btnSelectAll.Visible = on;
            _btnDeleteSel.Visible = on;
            _btnDone.Visible = on;
            _btnSelectAll.Text = "全选";
            _layoutEditButtons?.Invoke();
            UpdateEditStatus();
            UpdateHintText();
            if (Current != null) _lblSub.Text = SubText(Current);
            Cursor = Cursors.Default;
        }

        /// <summary>标题下方的说明文字：编辑模式下换成选择操作的说明，避免写着“单击打开”却点不开</summary>
        private string SubText(Project p)
        {
            if (p.Entries.Count == 0)
                return "这里还没有快捷入口 —— 点「＋ 新增入口」，或把文件夹直接拖进窗口";

            return _editMode
                ? $"正在选择   ·   点卡片选中 / 取消   ·   可多选   ·   共 {p.Entries.Count} 个快捷入口"
                : $"共 {p.Entries.Count} 个快捷入口   ·   单击打开   ·   右键改颜色 / 修改 / 删除   ·   按住拖动可排序";
        }

        /// <summary>按文字长度自动调按钮宽度，避免「取消全选」「删除所选 (10)」被截断</summary>
        private void FitButton(Button b)
        {
            int w = TextRenderer.MeasureText(b.Text, b.Font).Width + Px(24);
            b.Width = Math.Max(Px(56), w);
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
            _btnDeleteSel.Text = n > 0 ? $"删除 ({n})" : "删除";
            FitButton(_btnSelectAll);
            FitButton(_btnDeleteSel);
            _btnDeleteSel.Enabled = n > 0;
            _btnDeleteSel.ForeColor = n > 0 ? Ui.Danger : Ui.TextSub;
            if (_btnDeleteSel is RoundButton rbDel)
            {
                rbDel.TextOverride = n > 0 ? Ui.Danger : Color.Empty;
                rbDel.Invalidate();
            }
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
                : "单击打开（窗口复用看右上开关）  ·  右键改颜色 / 修改 / 删除  ·  拖动可排序  ·  拖文件夹进来可新增";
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

            int idx = 0;
            if (!string.IsNullOrEmpty(select))
            {
                int i = _cfg.Projects.FindIndex(x => string.Equals(x.Name, select, StringComparison.OrdinalIgnoreCase));
                if (i >= 0) idx = i;
            }
            _cbo.SetItems(_cfg.Projects.Select(x => x.Name), idx);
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
                _scrollY = 0;
                _scrollTarget = 0;
                _wheelRest = 0;
                _flow.Top = 0;
                _scroll.SetRange(0, 0);
                return;
            }

            _lblTitle.Text = p.Name;
            _lblSub.Text = SubText(p);
            LayoutHeader();

            foreach (var en in p.Entries)
            {
                var card = new CardControl(en)
                {
                    Radius = Px(10),
                    AccentColor = CardControl.ParseColor(en.Color),
                    Size = new Size(Px(238), Px(74)),
                    Margin = new Padding(0, 0, Px(12), Px(12)),
                    EditMode = _editMode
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

                    // 单击：复用开关打开就走复用（快），关掉就每次新开一个窗口
                    // 只挡掉“一次双击被算两下”的情况（150ms），连续点两个不同按钮不会被吃掉
                    if ((DateTime.UtcNow - _lastOpenAt).TotalMilliseconds < 150) return;
                    _lastOpenAt = DateTime.UtcNow;
                    OpenEntry(c.Model);
                };

                // 允许把文件夹直接拖到卡片上，转发给窗体统一处理
                card.AllowDrop = true;
                card.DragEnter += OnFormDragEnter;
                card.DragDrop += OnFormDragDrop;
                card.MouseWheel += OnFlowWheel;

                _flow.Controls.Add(card);
            }

            var add = new AddCardControl
            {
                Radius = Px(10),
                Size = new Size(Px(238), Px(74)),
                EditMode = _editMode
            };
            add.MouseUp += (_, e) =>
            {
                if (e.Button == MouseButtons.Left && !_editMode) AddEntry();
            };
            add.MouseWheel += OnFlowWheel;
            _flow.Controls.Add(add);

            _scrollY = 0;
            _flow.Top = 0;
            _flow.ResumeLayout();
            ApplyCardLayout();
        }

        /// <summary>按视口宽度自动决定每行几张卡，把整行铺满，并算出内容总高给自绘滚动条用</summary>
        private void ApplyCardLayout()
        {
            if (_layingOut) return;
            if (_flow.Controls.Count == 0) return;

            _layingOut = true;
            try
            {
                int vw = _viewport.ClientSize.Width;
                int vh = _viewport.ClientSize.Height;
                if (vw <= 0 || vh <= 0) return;

                int padL = Px(16), padT = Px(6), padB = Px(16), gap = Px(10), gutter = Px(12);
                int usable = Math.Max(Px(100), vw - padL - gutter);
                int minW = Px(150);
                int maxW = Px(330);

                // cols*(w+gap) <= usable  =>  反算列数后再均分宽度
                int cols = Math.Max(1, (usable + gap) / (minW + gap));
                int w = (usable - (cols - 1) * gap) / cols;
                if (cols > 1 && w > maxW) w = maxW;
                if (w < minW) w = minW;

                int h = Px(74);
                int n = _flow.Controls.Count;
                int rows = (n + cols - 1) / cols;
                int contentH = padT + rows * (h + gap) - gap + padB;
                int listH = Math.Max(vh, contentH);

                _flow.SetBounds(0, _flow.Top, vw, listH);
                for (int i = 0; i < n; i++)
                {
                    var c = _flow.Controls[i];
                    int x = padL + (i % cols) * (w + gap);
                    int y = padT + (i / cols) * (h + gap);
                    if (c.Left != x || c.Top != y || c.Width != w || c.Height != h)
                        c.SetBounds(x, y, w, h);
                }

                int maxScroll = Math.Max(0, contentH - vh);
                _scroll.SetBounds(vw - Px(9), 0, Px(7), vh);
                _scroll.SetRange(vh, maxScroll);
                _scroll.BringToFront();

                _scrollY = Math.Clamp(_scrollY, 0, maxScroll);
                if (!_scrollAnim.Enabled) _scrollTarget = _scrollY;
                else _scrollTarget = Math.Clamp(_scrollTarget, 0, maxScroll);
                _flow.Top = -_scrollY;
                _scroll.SetValue(_scrollY);
            }
            finally
            {
                _layingOut = false;
            }
        }

        /// <summary>滚轮一格走多少 DIP（系统默认“3 行”大约就这个量，比原来的一格 64 更细腻）</summary>
        private const int WheelStepDip = 50;

        /// <summary>立即滚动到指定位置（滚动条拖动、布局复位用，不做动画）</summary>
        private void SetScroll(int y)
        {
            _animOn = false;
            _scrollAnim.Stop();
            _scrollTarget = y;
            ApplyScroll(y);
        }

        /// <summary>调试用：滚动轨迹（WORK_SCROLLTRACE=1 时记录），测试时可以反射读出来</summary>
        internal static readonly List<string> ScrollTrace = new();

        private static bool TraceOn => Environment.GetEnvironmentVariable("WORK_SCROLLTRACE") == "1";

        private static void T(string s)
        {
            if (!TraceOn) return;
            lock (ScrollTrace)
            {
                if (ScrollTrace.Count < 4000) ScrollTrace.Add($"{Environment.TickCount64 % 100000,-6} {s}");
            }
        }

        private void ApplyScroll(int y, bool pulse = false)
        {
            if (_layingOut) { T($"A-skip(lay) y={y}"); return; }
            int max = Math.Max(0, _flow.Height - _viewport.ClientSize.Height);
            y = Math.Clamp(y, 0, max);
            if (y == _scrollY && _flow.Top == -y) { T($"A-same y={y}"); return; }
            T($"A y={y} (旧={_scrollY})");
            // 关键：挪容器时不能走 WinForms 的 Top 赋值（会连带父级重新布局，一帧能卡 150ms 以上），
            // 改成纯 SetWindowPos(SWP_NOREDRAW) 挪位置，再由 RepaintScrollArea 把可见区域重画一遍。
            // 重画一整屏卡片实测只有 11ms 左右，15ms 一帧完全跟得上。
            Chrome.MoveNoRedraw(_flow.Handle, _flow.Left, -y);
            RepaintScrollArea(y);
            bool moved = y != _scrollY;
            _scrollY = y;
            _scroll.SetValue(y);
            if (pulse && moved) _scroll.Pulse();
        }

        private void RepaintScrollArea(int y)
        {
            int vw = _viewport.ClientSize.Width;
            int vh = _viewport.ClientSize.Height;
            if (vw <= 0 || vh <= 0) return;

            var visibleInFlow = new Rectangle(0, y, vw, vh);
            _viewport.Invalidate();
            _flow.Invalidate(visibleInFlow);
            foreach (Control c in _flow.Controls)
                if (c.Bounds.IntersectsWith(visibleInFlow)) c.Invalidate();

            _viewport.Update();
            _flow.Update();
            foreach (Control c in _flow.Controls)
                if (c.Bounds.IntersectsWith(visibleInFlow)) c.Update();
        }


        /// <summary>
        /// 平滑滚动到目标位置。时长按距离给（每像素 1ms，夹在 90~200ms），
        /// 用 ease-out 曲线：起步快、收尾干脆，不会在末尾拖一串 1px 的小碎步。
        /// </summary>
        private void SmoothScrollTo(int y)
        {
            int max = Math.Max(0, _flow.Height - _viewport.ClientSize.Height);
            if (max <= 0) return;

            int to = Math.Clamp(y, 0, max);
            if (to == _scrollTarget && _animOn) return;

            _scrollTarget = to;
            int dist = Math.Abs(to - _scrollY);
            if (dist == 0)
            {
                _animOn = false;
                return;
            }

            _animFrom = _scrollY;
            _animTo = to;
            _animDur = Math.Clamp(70 + dist, 90, 180);
            _animStart = Environment.TickCount64;
            _animOn = true;
            T($"GO from={_scrollY} to={to} dur={_animDur}");

            // 用“消息驱动”接着走下一帧：Invalidate 只是踢一脚产生一条消息，
            // 队列一空就轮到 ScrollStep，帧率就是这台机器能画多快。
            // 千万别在这里对整个视口 Invalidate —— 那会触发整片卡片重画（实测 100ms 以上），
            // 动画直接卡在那里等重画。
            if (!_scrollAnim.Enabled) _scrollAnim.Start();   // 兜底，见 OnScrollAnimTick
            _viewport.Update();
        }

        /// <summary>
        /// 走一帧。由 Application.Idle 驱动——消息队列一空就来一帧，
        /// 所以帧率就是这台机器能画多快（实测 4~8ms 一帧），比 WM_TIMER 稳定得多
        /// （WM_TIMER 精度 15.6ms 且优先级最低，实测经常被拖到 31ms，看起来就是卡帧）。
        /// </summary>
        private void ScrollStep()
        {
            if (!_animOn) { T("S-skip(off)"); return; }

            long now = Environment.TickCount64;
            if (now - _lastFrameAt < 5) { T($"S-throttle {now - _lastFrameAt}ms"); return; }
            _lastFrameAt = now;

            long elapsed = now - _animStart;
            T($"S t={elapsed} from={_animFrom} to={_animTo} dur={_animDur}");
            if (elapsed >= _animDur)
            {
                _animOn = false;
                _scrollAnim.Stop();
                ApplyScroll(_animTo);
                return;
            }

            double t = elapsed / (double)_animDur;
            double eased = 1 - Math.Pow(1 - t, 3);   // ease-out：先快后慢，末段自然收住
            int y = _animFrom + (int)Math.Round((_animTo - _animFrom) * eased);
            if ((_animTo > _animFrom && y > _animTo) || (_animTo < _animFrom && y < _animTo)) y = _animTo;
            ApplyScroll(y);

            // 接着排下一帧：BeginInvoke 的消息优先级比 WM_TIMER 高，不会被重画饿住
            if (_animOn && !_stepQueued)
            {
                _stepQueued = true;
                BeginInvoke(new Action(() => { _stepQueued = false; ScrollStep(); }));
            }
        }

        private void OnAppIdle(object? sender, EventArgs e) => ScrollStep();

        private void OnScrollAnimTick(object? sender, EventArgs e) => ScrollStep();

        private void OnFlowWheel(object? sender, MouseEventArgs e)
        {
            if (e.Delta == 0) return;

            // 一次滚轮消息会沿控件树往上冒泡（卡片 → 卡片区 → 视口），
            // 不拦住的话同一个 delta 会被处理三遍，一格顶三格——之前“一滚就跳好多”就是这个原因
            if (e is HandledMouseEventArgs h) h.Handled = true;

            int max = Math.Max(0, _flow.Height - _viewport.ClientSize.Height);
            if (max <= 0) return;

            // 按实际增量换算：整格（120）走 WheelStepDip，半格走一半；
            // 触摸板/高精度滚轮一次只发 15、30 这种小增量，也只会走对应的一小段
            _wheelRest += e.Delta / 120.0 * Ui.Px(WheelStepDip);
            int move = (int)_wheelRest;
            if (move == 0) return;
            _wheelRest -= move;

            int baseY = _scrollAnim.Enabled ? _scrollTarget : _scrollY;
            _scroll.Pulse();                       // 每次滚动才亮一下滚动条，动画帧里不再重复刷新
            SmoothScrollTo(baseY - move);
        }

        /// <summary>鼠标靠到右边缘时把滚动条亮出来，不用一直占着画面</summary>
        private void OnViewportMouseMove(object? sender, MouseEventArgs e)
        {
            if (e.X < _viewport.ClientSize.Width - Px(22)) return;
            _scroll.Pulse();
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
            // 卡片是手工定位的，换完顺序要重排一次位置
            ApplyCardLayout();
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
            if (Ui.ShowModal(dlg, this) != DialogResult.OK) return;

            p.Entries.Add(new Entry { Name = dlg.EntryName, Path = dlg.EntryPath });
            Store.Save(_cfg);
            RenderProject();
        }

        private void EditEntry(Entry? en)
        {
            var p = Current;
            if (p == null || en == null) return;

            using var dlg = new EntryDialog("修改快捷入口", en.Name, en.Path, p.Entries, en);
            if (Ui.ShowModal(dlg, this) != DialogResult.OK) return;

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

        private void OpenEntry(Entry? en, bool forceNewWindow = false)
        {
            if (en == null) return;
            if (!PathUtil.Open(en.Path, out var msg, this, forceNewWindow))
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
            ExplorerFast.OpenAsync(path, forceNewWindow: false, this);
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
            if (Ui.ShowShellDialog(dlg, this) != DialogResult.OK) return;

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
            if (Ui.ShowShellDialog(dlg, this) != DialogResult.OK) return;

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
                "5. 右上角「编辑」→ 点卡片多选 → 「删除所选」批量删除。\r\n" +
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
