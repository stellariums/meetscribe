using System.Diagnostics;
using RecordingDevice.Audio;
using RecordingDevice.Core;

namespace RecordingDevice;

public sealed class MainForm : Form
{
    private const float MicrophoneActiveThreshold = 0.005f;
    private static readonly TimeSpan MicrophoneWarningDelay = TimeSpan.FromSeconds(3);

    private readonly NaudioRecorder _recorder = new();
    private readonly System.Windows.Forms.Timer _timer = new();
    private readonly string _outputDirectory;

    private readonly ComboBox _modeComboBox = new();
    private readonly ComboBox _playbackComboBox = new();
    private readonly ComboBox _microphoneComboBox = new();
    private readonly TextBox _outputDirectoryTextBox = new();
    private readonly Button _refreshButton = new();
    private readonly Button _startButton = new();
    private readonly Button _pauseButton = new();
    private readonly Button _stopButton = new();
    private readonly Button _openFolderButton = new();
    private readonly Label _elapsedLabel = new();
    private readonly Label _statusLabel = new();
    private readonly ProgressBar _playbackLevelBar = new();
    private readonly ProgressBar _microphoneLevelBar = new();

    private RecordingSession? _session;
    private bool _microphoneInputObserved;
    private bool _microphoneWarningShown;

    public MainForm()
    {
        Text = "录音设备";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(760, 430);
        ClientSize = new Size(760, 430);
        Font = new Font("Microsoft YaHei UI", 9F);

        _outputDirectory = AppPaths.GetRecordingsDirectory(AppContext.BaseDirectory);
        BuildLayout();
        WireEvents();
        RefreshDevices();
        UpdateModeDependentControls();
        SetIdleState("准备就绪。");
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _session?.Dispose();
            _recorder.Dispose();
        }

        base.Dispose(disposing);
    }

    private void BuildLayout()
    {
        var main = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 1,
            RowCount = 5
        };
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 162));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        main.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        main.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(main);

        var title = new Label
        {
            Text = "录音设备",
            Dock = DockStyle.Fill,
            Font = new Font(Font.FontFamily, 18F, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft
        };
        main.Controls.Add(title, 0, 0);

        var settingsGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 4
        };
        settingsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
        settingsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        settingsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
        for (var i = 0; i < 4; i++)
        {
            settingsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        }

        main.Controls.Add(settingsGrid, 0, 1);

        _modeComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _modeComboBox.Items.AddRange(new object[]
        {
            new RecordingModeOption("电脑声音", RecordingMode.SystemAudio),
            new RecordingModeOption("麦克风", RecordingMode.Microphone),
            new RecordingModeOption("电脑声音 + 麦克风", RecordingMode.Mixed)
        });
        _modeComboBox.SelectedIndex = 2;

        _playbackComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _microphoneComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _outputDirectoryTextBox.ReadOnly = true;
        _outputDirectoryTextBox.Text = _outputDirectory;

        _refreshButton.Text = "刷新设备";
        _openFolderButton.Text = "打开目录";

        AddSettingRow(settingsGrid, 0, "录音来源", _modeComboBox, null);
        AddSettingRow(settingsGrid, 1, "电脑声音", _playbackComboBox, _refreshButton);
        AddSettingRow(settingsGrid, 2, "麦克风", _microphoneComboBox, null);
        AddSettingRow(settingsGrid, 3, "保存目录", _outputDirectoryTextBox, _openFolderButton);

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 14, 0, 0),
            WrapContents = false
        };
        main.Controls.Add(buttonPanel, 0, 2);

        _startButton.Text = "开始录音";
        _pauseButton.Text = "暂停";
        _stopButton.Text = "停止并保存";
        foreach (var button in new[] { _startButton, _pauseButton, _stopButton })
        {
            button.Width = 112;
            button.Height = 34;
            button.Margin = new Padding(0, 0, 10, 0);
            buttonPanel.Controls.Add(button);
        }

        _elapsedLabel.Text = "00:00:00";
        _elapsedLabel.AutoSize = false;
        _elapsedLabel.Width = 128;
        _elapsedLabel.Height = 34;
        _elapsedLabel.TextAlign = ContentAlignment.MiddleCenter;
        _elapsedLabel.Font = new Font(FontFamily.GenericMonospace, 14F, FontStyle.Bold);
        buttonPanel.Controls.Add(_elapsedLabel);

        var metersGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2
        };
        metersGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
        metersGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        metersGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        metersGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        main.Controls.Add(metersGrid, 0, 3);

        _playbackLevelBar.Maximum = 100;
        _microphoneLevelBar.Maximum = 100;
        AddMeterRow(metersGrid, 0, "电脑声音", _playbackLevelBar);
        AddMeterRow(metersGrid, 1, "麦克风", _microphoneLevelBar);

        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.TextAlign = ContentAlignment.TopLeft;
        _statusLabel.ForeColor = Color.FromArgb(65, 65, 65);
        main.Controls.Add(_statusLabel, 0, 4);
    }

    private void WireEvents()
    {
        _modeComboBox.SelectedIndexChanged += (_, _) => UpdateModeDependentControls();
        _refreshButton.Click += (_, _) => RefreshDevices();
        _openFolderButton.Click += (_, _) => OpenOutputDirectory();
        _startButton.Click += (_, _) => StartRecording();
        _pauseButton.Click += (_, _) => TogglePause();
        _stopButton.Click += async (_, _) => await StopRecordingAsync().ConfigureAwait(true);

        _timer.Interval = 250;
        _timer.Tick += (_, _) =>
        {
            if (_session is not null)
            {
                _elapsedLabel.Text = FormatDuration(_session.Elapsed);
                WarnIfMicrophoneInputIsMissing();
            }
        };
    }

    private static void AddSettingRow(TableLayoutPanel grid, int row, string labelText, Control editor, Control? action)
    {
        var label = new Label
        {
            Text = labelText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        grid.Controls.Add(label, 0, row);

        editor.Dock = DockStyle.Fill;
        editor.Margin = new Padding(0, 4, 8, 4);
        grid.Controls.Add(editor, 1, row);

        if (action is not null)
        {
            action.Dock = DockStyle.Fill;
            action.Margin = new Padding(0, 4, 0, 4);
            grid.Controls.Add(action, 2, row);
        }
    }

    private static void AddMeterRow(TableLayoutPanel grid, int row, string labelText, ProgressBar progressBar)
    {
        var label = new Label
        {
            Text = labelText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };
        grid.Controls.Add(label, 0, row);

        progressBar.Dock = DockStyle.Fill;
        progressBar.Margin = new Padding(0, 6, 0, 6);
        grid.Controls.Add(progressBar, 1, row);
    }

    private void RefreshDevices()
    {
        try
        {
            BindDevices(_playbackComboBox, _recorder.GetPlaybackDevices());
            BindDevices(_microphoneComboBox, _recorder.GetMicrophoneDevices());
            UpdateModeDependentControls();
            _statusLabel.Text = "设备列表已刷新。";
        }
        catch (Exception ex)
        {
            ShowError("刷新设备失败", ex);
        }
    }

    private static void BindDevices(ComboBox comboBox, IReadOnlyList<AudioDeviceInfo> devices)
    {
        var selectedId = (comboBox.SelectedItem as AudioDeviceInfo)?.Id;
        comboBox.DataSource = null;
        comboBox.DisplayMember = nameof(AudioDeviceInfo.DisplayName);
        comboBox.ValueMember = nameof(AudioDeviceInfo.Id);
        comboBox.DataSource = devices;

        if (!string.IsNullOrWhiteSpace(selectedId))
        {
            var index = devices.ToList().FindIndex(device => device.Id == selectedId);
            if (index >= 0)
            {
                comboBox.SelectedIndex = index;
            }
        }
    }

    private void UpdateModeDependentControls()
    {
        var mode = SelectedMode;
        _playbackComboBox.Enabled = mode is RecordingMode.SystemAudio or RecordingMode.Mixed;
        _microphoneComboBox.Enabled = mode is RecordingMode.Microphone or RecordingMode.Mixed;
        _playbackLevelBar.Enabled = _playbackComboBox.Enabled;
        _microphoneLevelBar.Enabled = _microphoneComboBox.Enabled;
    }

    private void StartRecording()
    {
        try
        {
            var settings = new RecordingSettings(
                SelectedMode,
                SelectedPlaybackDeviceId,
                SelectedMicrophoneDeviceId,
                _outputDirectory,
                Mp3BitRate: 128000);

            var validation = settings.Validate();
            if (!validation.IsValid)
            {
                MessageBox.Show(string.Join(Environment.NewLine, validation.Errors), "无法开始录音", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _microphoneInputObserved = false;
            _microphoneWarningShown = false;

            _session = _recorder.Start(settings);
            _session.LevelChanged += OnLevelChanged;
            _timer.Start();
            SetRecordingState();
            _statusLabel.Text = "正在录音。";
        }
        catch (Exception ex)
        {
            ShowError("开始录音失败", ex);
            SetIdleState("开始录音失败。");
        }
    }

    private void TogglePause()
    {
        if (_session is null)
        {
            return;
        }

        if (_session.IsPaused)
        {
            _session.Resume();
            _pauseButton.Text = "暂停";
            _statusLabel.Text = "录音已继续。";
        }
        else
        {
            _session.Pause();
            _pauseButton.Text = "继续";
            _statusLabel.Text = "录音已暂停。";
        }
    }

    private async Task StopRecordingAsync()
    {
        var session = _session;
        if (session is null)
        {
            return;
        }

        _stopButton.Enabled = false;
        _pauseButton.Enabled = false;
        _statusLabel.Text = "正在停止并转成 MP3...";

        try
        {
            var result = await session.StopAsync().ConfigureAwait(true);
            session.LevelChanged -= OnLevelChanged;
            _session = null;
            SetIdleState($"已保存：{result.OutputPath}");
        }
        catch (Exception ex)
        {
            session.LevelChanged -= OnLevelChanged;
            _session = null;
            ShowError("停止录音失败", ex);
            SetIdleState("停止录音失败。");
        }
    }

    private void SetRecordingState()
    {
        _startButton.Enabled = false;
        _pauseButton.Enabled = true;
        _stopButton.Enabled = true;
        _modeComboBox.Enabled = false;
        _playbackComboBox.Enabled = false;
        _microphoneComboBox.Enabled = false;
        _refreshButton.Enabled = false;
        _pauseButton.Text = "暂停";
    }

    private void SetIdleState(string status)
    {
        _timer.Stop();
        _elapsedLabel.Text = "00:00:00";
        _playbackLevelBar.Value = 0;
        _microphoneLevelBar.Value = 0;
        _startButton.Enabled = true;
        _pauseButton.Enabled = false;
        _stopButton.Enabled = false;
        _modeComboBox.Enabled = true;
        _refreshButton.Enabled = true;
        UpdateModeDependentControls();
        _statusLabel.Text = status;
    }

    private void OnLevelChanged(object? sender, RecordingLevelChangedEventArgs e)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(() => ApplyLevels(e));
            return;
        }

        ApplyLevels(e);
    }

    private void ApplyLevels(RecordingLevelChangedEventArgs e)
    {
        if (e.MicrophoneLevel >= MicrophoneActiveThreshold)
        {
            _microphoneInputObserved = true;
        }

        _playbackLevelBar.Value = ConvertLevel(e.PlaybackLevel);
        _microphoneLevelBar.Value = ConvertLevel(e.MicrophoneLevel);
    }

    private void WarnIfMicrophoneInputIsMissing()
    {
        if (_session is null ||
            SelectedMode is not (RecordingMode.Microphone or RecordingMode.Mixed) ||
            _microphoneInputObserved ||
            _microphoneWarningShown ||
            _session.Elapsed < MicrophoneWarningDelay)
        {
            return;
        }

        _microphoneWarningShown = true;
        _statusLabel.Text = "麦克风输入很低，请检查是否选中了真实麦克风、是否静音，或是否被会议软件占用。";
    }

    private void OpenOutputDirectory()
    {
        Directory.CreateDirectory(_outputDirectory);
        Process.Start(new ProcessStartInfo
        {
            FileName = _outputDirectory,
            UseShellExecute = true
        });
    }

    private void ShowError(string title, Exception ex)
    {
        MessageBox.Show(ex.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
        _statusLabel.Text = ex.Message;
    }

    private RecordingMode SelectedMode => ((RecordingModeOption)_modeComboBox.SelectedItem!).Mode;

    private string? SelectedPlaybackDeviceId => _playbackComboBox.SelectedItem is AudioDeviceInfo device ? device.Id : null;

    private string? SelectedMicrophoneDeviceId => _microphoneComboBox.SelectedItem is AudioDeviceInfo device ? device.Id : null;

    private static int ConvertLevel(float level)
    {
        return Math.Clamp((int)Math.Round(level * 100), 0, 100);
    }

    private static string FormatDuration(TimeSpan duration)
    {
        return duration.ToString(@"hh\:mm\:ss");
    }

    private sealed class RecordingModeOption
    {
        public RecordingModeOption(string text, RecordingMode mode)
        {
            Text = text;
            Mode = mode;
        }

        public string Text { get; }

        public RecordingMode Mode { get; }

        public override string ToString()
        {
            return Text;
        }
    }
}
