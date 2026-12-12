using HOI4TodoList.Models;
using HOI4TodoList.Services;
using HOI4TodoList.UI;
using HOI4TodoList.UI.Controls;
using HOI4TodoList.UI.Dialogs;

namespace HOI4TodoList
{
    public partial class Form1 : Form
    {
        private readonly GameEngine _engine;
        private readonly TopBarControl _topBar;
        private readonly Panel _contentHost;
        private readonly DecisionsViewControl _decisionsView;
        private readonly FocusTreeControl _focusTreeView;
        private readonly ChronicleViewControl _chronicleView;
        private readonly Panel _statusStrip;
        private readonly Label _lblToast;
        private readonly System.Windows.Forms.Timer _tickTimer;
        private readonly Queue<Hoi4EventNotification> _pendingPopups = new();
        private bool _showingPopup;

        public Form1()
        {
            InitializeComponent();

            Text = "钢铁雄心待办指挥部 · HOI4 Decisions & Focus Todo List";
            MinimumSize = new Size(1020, 660);
            Size = new Size(1260, 800);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Hoi4Theme.BgDeep;
            ForeColor = Hoi4Theme.TextPrimary;
            DoubleBuffered = true;

            HandleCreated += (_, _) => Hoi4Theme.ApplyDarkTitleBar(this);

            // Initialize persistent state & game engine
            var state = StorageService.LoadOrCreate();
            _engine = new GameEngine(state);

            // Top HOI4 Resource & Navigation Bar
            _topBar = new TopBarControl(_engine);
            _topBar.TabSelected += SwitchTab;
            _topBar.FocusBannerClicked += () =>
            {
                SwitchTab(MainTab.FocusTree);
                if (!string.IsNullOrEmpty(_engine.State.ActiveFocusId))
                {
                    _focusTreeView?.SelectFocus(_engine.State.ActiveFocusId);
                }
            };

            // Bottom subtle HOI4 status & toast bar
            _statusStrip = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 28,
                BackColor = Hoi4Theme.BgDeep
            };
            _statusStrip.Paint += (_, e) =>
            {
                using var p = new Pen(Hoi4Theme.BrassDark, 1f);
                e.Graphics.DrawLine(p, 0, 0, _statusStrip.Width, 0);
            };
            _lblToast = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 12, 0),
                Font = Hoi4Theme.FontSmall,
                ForeColor = Hoi4Theme.TextSecondary,
                Text = "就绪 · 鼠标悬停任意决议或国策可查看钢铁雄心4风格实时浮窗 · 推荐前往「国家焦点树」开启默认国策「学习一星期」"
            };
            _statusStrip.Controls.Add(_lblToast);

            // Content Views Host
            _contentHost = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Hoi4Theme.BgWindow
            };

            _decisionsView = new DecisionsViewControl(_engine);
            _decisionsView.RequestEditDecision += OpenDecisionEditor;
            _decisionsView.RequestEditCategory += OpenCategoryEditor;
            _decisionsView.RequestNavigateToFocus += focusId =>
            {
                SwitchTab(MainTab.FocusTree);
                _focusTreeView?.SelectFocus(focusId);
            };

            _focusTreeView = new FocusTreeControl(_engine);
            _focusTreeView.RequestEditFocus += OpenFocusEditor;
            _focusTreeView.RequestAddDecisionForFocus += focus =>
            {
                OpenDecisionEditor(null, presetFocusId: focus.Id);
            };
            _focusTreeView.RequestGoToDecisions += () => SwitchTab(MainTab.Decisions);

            _chronicleView = new ChronicleViewControl(_engine);

            _contentHost.Controls.Add(_decisionsView);
            _contentHost.Controls.Add(_focusTreeView);
            _contentHost.Controls.Add(_chronicleView);

            Controls.Add(_contentHost);
            Controls.Add(_topBar);
            Controls.Add(_statusStrip);

            // Wire engine events
            _engine.StateChanged += OnEngineStateChanged;
            _engine.TimerTicked += OnEngineTimerTicked;
            _engine.ToastTriggered += OnToast;
            _engine.EventPopupTriggered += OnEventPopup;

            SwitchTab(MainTab.Decisions);

            // Smooth 250ms simulation/UI timer
            _tickTimer = new System.Windows.Forms.Timer { Interval = 250 };
            _tickTimer.Tick += (_, _) =>
            {
                _engine.Tick();
                _topBar.Invalidate(); // keeps clock ticking live every quarter second
            };
            _tickTimer.Start();

            FormClosing += (_, _) =>
            {
                _tickTimer.Stop();
                Hoi4TooltipForm.HideTooltip();
                StorageService.Save(_engine.State);
            };
        }

        private void SwitchTab(MainTab tab)
        {
            Hoi4TooltipForm.HideTooltip();
            _topBar.ActiveTab = tab;
            _decisionsView.Visible = tab == MainTab.Decisions;
            _focusTreeView.Visible = tab == MainTab.FocusTree;
            _chronicleView.Visible = tab == MainTab.Chronicle;

            if (tab == MainTab.Decisions) _decisionsView.RefreshView();
            else if (tab == MainTab.FocusTree) _focusTreeView.RefreshView();
            else if (tab == MainTab.Chronicle) _chronicleView.RefreshView();
        }

        private void OnEngineStateChanged()
        {
            if (IsDisposed) return;
            _topBar.Invalidate();
            if (_decisionsView.Visible) _decisionsView.RefreshView();
            if (_focusTreeView.Visible) _focusTreeView.RefreshView();
            if (_chronicleView.Visible) _chronicleView.RefreshView();
        }

        private void OnEngineTimerTicked()
        {
            if (IsDisposed) return;
            _topBar.Invalidate();
            if (_decisionsView.Visible) _decisionsView.TickVisualRefresh();
            if (_focusTreeView.Visible) _focusTreeView.TickVisualRefresh();
        }

        private void OnToast(string message, LogSeverity severity)
        {
            if (IsDisposed) return;
            _lblToast.ForeColor = severity switch
            {
                LogSeverity.Success => Hoi4Theme.TextGreen,
                LogSeverity.Warning => Hoi4Theme.TextAmber,
                LogSeverity.Focus => Hoi4Theme.TextGold,
                _ => Hoi4Theme.TextCyan
            };
            _lblToast.Text = $"[{DateTime.Now:HH:mm:ss}]  {message}";
        }

        private void OnEventPopup(Hoi4EventNotification ev)
        {
            if (IsDisposed) return;
            _pendingPopups.Enqueue(ev);
            if (_showingPopup) return;

            BeginInvoke(ProcessPopupQueue);
        }

        private void ProcessPopupQueue()
        {
            if (_showingPopup || IsDisposed) return;
            _showingPopup = true;
            try
            {
                while (_pendingPopups.Count > 0 && !IsDisposed)
                {
                    var next = _pendingPopups.Dequeue();
                    Hoi4TooltipForm.HideTooltip();
                    using var dlg = new Hoi4EventPopupDialog(next);
                    dlg.ShowDialog(this);
                }
            }
            finally
            {
                _showingPopup = false;
            }
        }

        private void OpenDecisionEditor(DecisionItem? existing) =>
            OpenDecisionEditor(existing, null);

        private void OpenDecisionEditor(DecisionItem? existing, string? presetFocusId)
        {
            Hoi4TooltipForm.HideTooltip();
            using var dlg = new DecisionEditorDialog(_engine, existing, presetFocusId);
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _engine.AddOrUpdateDecision(dlg.ResultItem);
                OnToast(existing is null ? $"已添加新决议：「{dlg.ResultItem.Title}」" : $"已更新决议：「{dlg.ResultItem.Title}」", LogSeverity.Success);
            }
        }

        private void OpenCategoryEditor(DecisionCategory? existing)
        {
            Hoi4TooltipForm.HideTooltip();
            using var dlg = new CategoryEditorDialog(_engine, existing);
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _engine.AddOrUpdateCategory(dlg.ResultCategory);
                OnToast($"已保存决议分类：「{dlg.ResultCategory.Name}」", LogSeverity.Success);
            }
        }

        private void OpenFocusEditor(NationalFocus? existing)
        {
            Hoi4TooltipForm.HideTooltip();
            using var dlg = new FocusEditorDialog(_engine, existing);
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                _engine.AddOrUpdateFocus(dlg.ResultFocus);
                if (dlg.NewlyCreatedLinkedDecision is not null)
                {
                    _engine.AddOrUpdateDecision(dlg.NewlyCreatedLinkedDecision);
                    OnToast($"已创建国策「{dlg.ResultFocus.Title}」并绑定新决议「{dlg.NewlyCreatedLinkedDecision.Title}」", LogSeverity.Focus);
                }
                else
                {
                    OnToast(existing is null ? $"已创建新国策：「{dlg.ResultFocus.Title}」" : $"已更新国策：「{dlg.ResultFocus.Title}」", LogSeverity.Focus);
                }
                _focusTreeView.SelectFocus(dlg.ResultFocus.Id);
            }
        }
    }
}
