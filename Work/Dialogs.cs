namespace Work
{
    /// <summary>新增 / 修改快捷入口的对话框</summary>
    internal sealed class EntryDialog : Form
    {
        private readonly FieldBox _name;
        private readonly FieldBox _path;
        private readonly Label _tip = new();
        private readonly IReadOnlyList<Entry> _siblings;
        private readonly Entry? _self;

        internal string EntryName => _name.Box.Text.Trim();
        internal string EntryPath => _path.Box.Text.Trim();

        internal EntryDialog(string caption, string name, string path, IReadOnlyList<Entry> siblings, Entry? self)
        {
            int Px(int v) => Ui.Px(v);
            _siblings = siblings;
            _self = self;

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
            ClientSize = new Size(Px(520), Px(306));

            var l1 = new Label
            {
                Text = "按钮名称",
                AutoSize = true,
                ForeColor = Ui.TextLabel,
                Font = new Font("Microsoft YaHei UI", 9F)
            };
            l1.Location = new Point(Px(22), Px(18));

            _name = new FieldBox(Px(476), name) { Location = new Point(Px(22), Px(40)) };

            var l2 = new Label
            {
                Text = "跳转路径（点击按钮后用资源管理器打开的位置）",
                AutoSize = true,
                ForeColor = Ui.TextLabel,
                Font = new Font("Microsoft YaHei UI", 9F)
            };
            l2.Location = new Point(Px(22), Px(86));

            _path = new FieldBox(Px(392), path) { Location = new Point(Px(22), Px(108)) };

            var browse = Ui.MakeButton("浏览…", 76, 34, false);
            browse.Location = new Point(Px(422), Px(108));
            browse.Click += (_, _) => PickFolder();

            _tip.Location = new Point(Px(22), Px(154));
            _tip.Size = new Size(Px(476), Px(78));
            _tip.ForeColor = Ui.TextSub;
            _tip.Font = new Font("Microsoft YaHei UI", 8.5F);
            _tip.Text = "支持本地路径 D:\\工程\\项目A、映射盘 Z:\\项目、共享路径 \\\\服务器\\share\\项目。\r\n" +
                        "网络路径只做格式校验、不主动连接，避免映射盘离线时卡住；也可点「浏览…」或把文件夹拖到输入框。";

            var line = new Panel
            {
                BackColor = Ui.PanelLine,
                Location = new Point(Px(22), Px(240)),
                Size = new Size(Px(476), 1)
            };

            var ok = Ui.MakeButton("确定", 86, 32, true);
            ok.Location = new Point(Px(520) - Px(22) - ok.Width * 2 - Px(10), Px(306) - Px(20) - Px(32));
            ok.Click += OnOk;

            var cancel = Ui.MakeButton("取消", 86, 32, false);
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Location = new Point(ok.Left + ok.Width + Px(10), ok.Top);

            _path.AllowDrop = true;
            _path.DragEnter += (_, e) =>
            {
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
            };
            _path.DragDrop += (_, e) =>
            {
                if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
                {
                    _path.Box.Text = files[0];
                    if (_name.Box.Text.Trim().Length == 0) _name.Box.Text = SuggestName(files[0]);
                }
            };

            Controls.AddRange(new Control[] { l1, _name, l2, _path, browse, _tip, line, ok, cancel });
            AcceptButton = ok;
            CancelButton = cancel;
            ActiveControl = _name.Box;
            _name.Box.SelectAll();

            // Ctrl+B 也能打开选择框
            KeyPreview = true;
            KeyDown += (_, e) =>
            {
                if (e.Control && e.KeyCode == Keys.B)
                {
                    e.Handled = true;
                    PickFolder();
                }
            };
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

        /// <summary>弹出文件夹选择框，把选中的目录填进路径</summary>
        private void PickFolder()
        {
            try
            {
                using var dlg = new FolderBrowserDialog
                {
                    Description = "选择要跳转的文件夹",
                    UseDescriptionForTitle = true,
                    ShowNewFolderButton = true
                };

                // 只在“本地且确实存在”时预填起始目录；网络路径不去碰，免得离线映射盘卡住
                if (PathUtil.TryNormalize(_path.Box.Text, out var full, out var kind, out _)
                    && kind == PathKind.Local && Directory.Exists(full))
                {
                    dlg.SelectedPath = full;
                }

                // 系统文件夹选择框不归我们画：打开期间连本对话框和主窗口的置顶一起摘掉，关掉再恢复
                DialogResult r;
                using (Chrome.SuspendTopMost(this))
                    r = dlg.ShowDialog(this);

                if (r == DialogResult.OK && dlg.SelectedPath.Length > 0)
                {
                    _path.Box.Text = dlg.SelectedPath;
                    if (_name.Box.Text.Trim().Length == 0) _name.Box.Text = SuggestName(dlg.SelectedPath);
                }
            }
            catch (Exception ex)
            {
                MsgDialog.Info(this, "打开文件夹选择框失败：" + ex.Message);
            }
        }

        private static string SuggestName(string path)
        {
            var trimmed = path.TrimEnd('\\');
            var n = System.IO.Path.GetFileName(trimmed);
            return string.IsNullOrWhiteSpace(n) ? trimmed : n;
        }

        private void OnOk(object? sender, EventArgs e)
        {
            if (EntryName.Length == 0)
            {
                MsgDialog.Info(this, "请填写按钮名称", "还差一点");
                _name.Box.Focus();
                return;
            }

            // 名称不能在本项目内重复
            var sameName = _siblings.FirstOrDefault(x => x != _self
                && string.Equals((x.Name ?? "").Trim(), EntryName, StringComparison.OrdinalIgnoreCase));
            if (sameName != null)
            {
                MsgDialog.Info(this, $"按钮名称重复：「{EntryName}」已经存在了，换一个名字吧。", "名称重复");
                _name.Box.Focus();
                _name.Box.SelectAll();
                return;
            }

            if (!PathUtil.TryNormalize(_path.Box.Text, out var full, out var kind, out var err))
            {
                MsgDialog.Info(this, err, "路径校验");
                _path.Box.Focus();
                return;
            }

            _path.Box.Text = full;

            // 路径不能在本项目内重复（网络路径只做字符串比较，不访问）
            var samePath = _siblings.FirstOrDefault(x => x != _self && PathUtil.SamePath(x.Path, full));
            if (samePath != null)
            {
                MsgDialog.Info(this,
                    "这条路径已经被本项目里的按钮「" + (string.IsNullOrWhiteSpace(samePath.Name) ? samePath.Path : samePath.Name) + "」占用了。\r\n\r\n" + full,
                    "路径重复");
                _path.Box.Focus();
                _path.Box.SelectAll();
                return;
            }

            // 只对本地路径做存在性校验；网络映射盘绝不访问
            if (kind == PathKind.Local && !PathUtil.ExistsLocal(full, out _))
            {
                var go = MsgDialog.Confirm(this,
                    "本地路径当前不存在：\r\n" + full + "\r\n\r\n仍要保存吗？（保存后点这个按钮会提示“该路径不可访问”）",
                    "路径校验", "仍然保存", "改一下");
                if (!go)
                {
                    _path.Box.Focus();
                    return;
                }
            }

            DialogResult = DialogResult.OK;
            Close();
        }
    }

    /// <summary>单行文本输入对话框（项目名用）</summary>
    internal sealed class TextPromptDialog : Form
    {
        private readonly FieldBox _txt;

        internal string Value => _txt.Box.Text.Trim();

        internal TextPromptDialog(string caption, string label, string value)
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
            ClientSize = new Size(Px(420), Px(158));

            var l1 = new Label
            {
                Text = label,
                AutoSize = true,
                ForeColor = Ui.TextLabel,
                Font = new Font("Microsoft YaHei UI", 9F)
            };
            l1.Location = new Point(Px(22), Px(18));

            _txt = new FieldBox(Px(376), value) { Location = new Point(Px(22), Px(40)) };

            var line = new Panel
            {
                BackColor = Ui.PanelLine,
                Location = new Point(Px(22), Px(92)),
                Size = new Size(Px(376), 1)
            };

            var ok = Ui.MakeButton("确定", 86, 32, true);
            ok.DialogResult = DialogResult.OK;
            ok.Location = new Point(Px(420) - Px(22) - ok.Width * 2 - Px(10), Px(158) - Px(20) - Px(32));

            var cancel = Ui.MakeButton("取消", 86, 32, false);
            cancel.DialogResult = DialogResult.Cancel;
            cancel.Location = new Point(ok.Left + ok.Width + Px(10), ok.Top);

            Controls.AddRange(new Control[] { l1, _txt, line, ok, cancel });
            AcceptButton = ok;
            CancelButton = cancel;
            ActiveControl = _txt.Box;
            _txt.Box.SelectAll();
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

        internal static string? Show(IWin32Window owner, string caption, string label, string value)
        {
            using var dlg = new TextPromptDialog(caption, label, value);
            return Ui.ShowModal(dlg, owner) == DialogResult.OK ? dlg.Value : null;
        }
    }
}