using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace SonicLift
{
    public sealed class MainForm : Form
    {
        private static readonly Color Back = Color.FromArgb(12, 16, 23);
        private static readonly Color Surface = Color.FromArgb(22, 29, 40);
        private static readonly Color Surface2 = Color.FromArgb(30, 39, 53);
        private static readonly Color TextColor = Color.FromArgb(239, 244, 251);
        private static readonly Color Muted = Color.FromArgb(153, 168, 188);
        private static readonly Color Accent = Color.FromArgb(65, 166, 255);
        private static readonly Color Accent2 = Color.FromArgb(87, 220, 177);

        private MMDeviceEnumerator _enumerator;
        private readonly List<MMDevice> _devices = new List<MMDevice>();
        private readonly Timer _timer = new Timer();
        private readonly float[] _eqSettings = new float[5];

        private ComboBox _deviceCombo;
        private TrackBar _boostSlider;
        private Label _boostValue;
        private TrackBar _systemVolumeSlider;
        private Label _systemVolumeValue;
        private Label _deviceInfo;
        private Label _fileName;
        private Label _timeLabel;
        private TrackBar _seekSlider;
        private Button _playButton;
        private Label _status;
        private FlowLayoutPanel _content;
        private Panel _header;
        private TrackBar[] _eqSliders = new TrackBar[5];
        private Label[] _eqValues = new Label[5];
        private Label _boostHeading, _boostMinLabel, _boostMaxLabel, _systemHeading, _systemHelpLabel;
        private WaveStream _reader;
        private WasapiOut _output;
        private EqualizerSampleProvider _equalizer;
        private string _currentFile;
        private string _initialDefaultDeviceId;
        private float _initialVolume = 0.75f;
        private bool _settingDevice;
        private bool _dragSeeking;
        private bool _initialDefaultsCaptured;

        public MainForm()
        {
            Text = "SonicLift — Volume Booster & Equalizer";
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Back;
            ForeColor = TextColor;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            MinimumSize = new Size(900, 620);
            ClientSize = new Size(1100, 680);
            AutoScaleMode = AutoScaleMode.Dpi;
            KeyPreview = true;

            Program.Trace("MainForm: building controls");
            BuildUi();
            Program.Trace("MainForm: controls built; audio enumeration deferred until Refresh is clicked");
            _deviceInfo.Text = "Press Refresh to find available Windows output devices.";
            _status.Text = "Ready  •  Press Refresh to find an output device, or open an audio file.";

            _timer.Interval = 200;
            _timer.Tick += Timer_Tick;
            _timer.Start();
            Resize += MainForm_Resize;
            FormClosing += MainForm_FormClosing;
        }

        private void BuildUi()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Back,
                Padding = new Padding(18, 12, 18, 8)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            Controls.Add(root);

            _header = new Panel { Dock = DockStyle.Fill, BackColor = Back, Margin = new Padding(0) };
            root.Controls.Add(_header, 0, 0);

            var brand = new Label
            {
                Text = "SONICLIFT",
                Font = new Font("Segoe UI Semibold", 21f, FontStyle.Bold),
                ForeColor = TextColor,
                AutoSize = true,
                Location = new Point(2, 2)
            };
            _header.Controls.Add(brand);

            var subtitle = new Label
            {
                Text = "VOLUME BOOSTER  •  5-BAND EQUALIZER",
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = Muted,
                AutoSize = true,
                Location = new Point(4, 40)
            };
            _header.Controls.Add(subtitle);

            var reset = MakeButton("Set to Default", Accent, Color.White, 150, 42);
            reset.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            reset.Location = new Point(Math.Max(0, ClientSize.Width - 215), 16);
            reset.Click += (s, e) => ResetDefaults();
            _header.Controls.Add(reset);

            _content = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Back,
                Padding = new Padding(0, 2, 12, 16),
                Margin = new Padding(0)
            };
            root.Controls.Add(_content, 0, 1);

            var footer = new Panel { Dock = DockStyle.Fill, BackColor = Back, Margin = new Padding(0) };
            _status = new Label
            {
                Text = "Ready  •  Choose an output device or open an audio file",
                ForeColor = Muted,
                Font = new Font("Segoe UI", 8.5f),
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Dock = DockStyle.Fill
            };
            footer.Controls.Add(_status);
            root.Controls.Add(footer, 0, 2);

            BuildDeviceCard();
            BuildBoostCard();
            BuildEqualizerCard();
            BuildPresetsCard();
            BuildPlayerCard();
            BuildNoticeCard();
            ResizeCards();
        }

        private Panel NewCard(string title, string description, int height, out Panel body)
        {
            var card = new Panel
            {
                Height = height,
                BackColor = Surface,
                Margin = new Padding(0, 0, 0, 12),
                Padding = new Padding(18)
            };
            var heading = new Label
            {
                Text = title,
                ForeColor = TextColor,
                Font = new Font("Segoe UI Semibold", 12f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(18, 14)
            };
            card.Controls.Add(heading);

            var sub = new Label
            {
                Text = description,
                ForeColor = Muted,
                Font = new Font("Segoe UI", 8.5f),
                AutoSize = true,
                Location = new Point(20, 39)
            };
            card.Controls.Add(sub);

            body = new Panel
            {
                BackColor = Color.Transparent,
                Location = new Point(18, 68),
                Size = new Size(900, Math.Max(40, height - 82)),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
            };
            card.Controls.Add(body);
            _content.Controls.Add(card);
            return card;
        }

        private void BuildDeviceCard()
        {
            Panel body;
            NewCard(
                "OUTPUT DEVICE",
                "Choose where SonicLift sends enhanced playback. Device volume below also affects Windows audio.",
                126, out body);

            body.Controls.Add(MakeLabel("Playback device", 10, 10, Muted, true));

            _deviceCombo = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10f),
                BackColor = Surface2,
                ForeColor = TextColor,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(10, 34),
                Size = new Size(470, 34),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            _deviceCombo.SelectedIndexChanged += DeviceCombo_SelectedIndexChanged;
            body.Controls.Add(_deviceCombo);

            var refresh = MakeButton("Refresh", Surface2, TextColor, 92, 34);
            refresh.Location = new Point(492, 34);
            refresh.Click += (s, e) => LoadAudioDevices();
            body.Controls.Add(refresh);

            _deviceInfo = MakeLabel("Loading audio devices…", 10, 75, Muted, false);
            body.Controls.Add(_deviceInfo);
        }

        private void BuildBoostCard()
        {
            Panel body;
            NewCard(
                "VOLUME CONTROL",
                "Extra boost is applied to audio played in SonicLift. Windows device volume is system-wide.",
                156, out body);

            _boostHeading = MakeLabel("SONICLIFT PLAYBACK BOOST", 8, 0, Muted, true);
            body.Controls.Add(_boostHeading);

            _boostSlider = MakeTrackBar(0, 200, 100, 8, 23, 390, 44);
            _boostSlider.ValueChanged += (s, e) =>
            {
                if (_equalizer != null) _equalizer.SetPreampPercent(_boostSlider.Value);
                UpdateBoostLabel();
            };
            body.Controls.Add(_boostSlider);

            _boostValue = MakeLabel("100%  •  0.0 dB", 410, 33, Accent2, true);
            body.Controls.Add(_boostValue);
            _boostMinLabel = MakeLabel("0%", 8, 64, Muted, false);
            body.Controls.Add(_boostMinLabel);
            _boostMaxLabel = MakeLabel("200%", 356, 64, Muted, false);
            body.Controls.Add(_boostMaxLabel);

            _systemHeading = MakeLabel("WINDOWS DEVICE VOLUME", 535, 0, Muted, true);
            body.Controls.Add(_systemHeading);

            _systemVolumeSlider = MakeTrackBar(0, 100, 75, 535, 23, 245, 44);
            _systemVolumeSlider.ValueChanged += (s, e) => ApplySystemVolume();
            body.Controls.Add(_systemVolumeSlider);

            _systemVolumeValue = MakeLabel("75%", 790, 33, Accent2, true);
            body.Controls.Add(_systemVolumeValue);
            _systemHelpLabel = MakeLabel("Affects other Windows apps too", 535, 64, Muted, false);
            body.Controls.Add(_systemHelpLabel);
        }

        private void BuildEqualizerCard()
        {
            Panel body;
            NewCard(
                "5-BAND FREQUENCY EQUALIZER",
                "Shape the sound. Each band moves from −12 dB to +12 dB and updates live during SonicLift playback.",
                222, out body);

            var grid = new TableLayoutPanel
            {
                Location = new Point(0, 2),
                Size = new Size(930, 126),
                ColumnCount = 5,
                RowCount = 1,
                BackColor = Color.Transparent,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            string[] names = { "BASS", "LOW MID", "MID", "HIGH MID", "TREBLE" };
            string[] hz = { "60 Hz", "250 Hz", "1 kHz", "4 kHz", "12 kHz" };

            for (int i = 0; i < 5; i++)
            {
                grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20f));
                var column = new Panel
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.Transparent,
                    Margin = new Padding(4, 0, 4, 0)
                };
                var name = new Label
                {
                    Text = names[i],
                    ForeColor = TextColor,
                    Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
                    AutoSize = true,
                    Location = new Point(2, 2)
                };
                var frequency = new Label
                {
                    Text = hz[i],
                    ForeColor = Muted,
                    Font = new Font("Segoe UI", 8f),
                    AutoSize = true,
                    Location = new Point(2, 21)
                };
                var slider = new TrackBar
                {
                    Minimum = -12,
                    Maximum = 12,
                    Value = 0,
                    TickFrequency = 6,
                    SmallChange = 1,
                    LargeChange = 3,
                    Orientation = Orientation.Vertical,
                    Height = 94,
                    Width = 48,
                    Location = new Point(2, 34),
                    BackColor = Surface,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left
                };
                int band = i;
                slider.ValueChanged += (s, e) =>
                {
                    _eqSettings[band] = slider.Value;
                    _eqValues[band].Text = (slider.Value > 0 ? "+" : "") + slider.Value + " dB";
                    if (_equalizer != null) _equalizer.SetBandGain(band, slider.Value);
                };
                var value = new Label
                {
                    Text = "0 dB",
                    ForeColor = Accent2,
                    Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold),
                    AutoSize = true,
                    Location = new Point(52, 72)
                };
                _eqSliders[i] = slider;
                _eqValues[i] = value;
                column.Controls.Add(name);
                column.Controls.Add(frequency);
                column.Controls.Add(slider);
                column.Controls.Add(value);
                grid.Controls.Add(column, i, 0);
            }

            body.Controls.Add(grid);
            body.Controls.Add(MakeLabel("+12 dB", 6, 132, Muted, false));
            body.Controls.Add(MakeLabel("0 dB", 6, 151, Muted, false));
            body.Controls.Add(MakeLabel("−12 dB", 6, 170, Muted, false));

            var resetEq = MakeButton("Flat EQ", Surface2, TextColor, 100, 34);
            resetEq.Location = new Point(116, 145);
            resetEq.Click += (s, e) => ApplyEqPreset(new[] { 0, 0, 0, 0, 0 });
            body.Controls.Add(resetEq);
        }

        private void BuildPresetsCard()
        {
            Panel body;
            NewCard("QUICK PRESETS", "Start with a sound profile, then fine-tune any frequency slider.", 102, out body);

            string[] names = { "Flat", "Bass Boost", "Vocal", "Treble", "Podcast" };
            int[][] presets =
            {
                new[] { 0, 0, 0, 0, 0 },
                new[] { 7, 4, 0, -1, -2 },
                new[] { -2, 1, 4, 3, 0 },
                new[] { -2, -1, 0, 4, 7 },
                new[] { 2, 2, 4, 2, -2 }
            };

            int x = 6;
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                var button = MakeButton(names[i], i == 0 ? Accent : Surface2, TextColor, i == 1 ? 132 : 112, 36);
                button.Location = new Point(x, 5);
                button.Click += (s, e) => ApplyEqPreset(presets[index]);
                body.Controls.Add(button);
                x += button.Width + 10;
            }
        }

        private void BuildPlayerCard()
        {
            Panel body;
            NewCard(
                "AUDIO PLAYER",
                "Open an audio file to hear the boost and equalizer. Supported: WAV, MP3, WMA, M4A and AAC.",
                148, out body);

            var open = MakeButton("Open audio file", Accent, Color.White, 144, 38);
            open.Location = new Point(6, 5);
            open.Click += (s, e) => OpenAudioFile();
            body.Controls.Add(open);

            _fileName = MakeLabel("No file loaded", 164, 13, TextColor, true);
            body.Controls.Add(_fileName);

            _playButton = MakeButton("Play", Accent2, Color.FromArgb(9, 22, 24), 92, 36);
            _playButton.Location = new Point(6, 58);
            _playButton.Click += (s, e) => TogglePlayback();
            body.Controls.Add(_playButton);

            var stop = MakeButton("Stop", Surface2, TextColor, 88, 36);
            stop.Location = new Point(108, 58);
            stop.Click += (s, e) => StopPlayback(true);
            body.Controls.Add(stop);

            _seekSlider = MakeTrackBar(0, 1000, 0, 222, 52, 570, 44);
            _seekSlider.MouseDown += (s, e) => _dragSeeking = true;
            _seekSlider.MouseUp += (s, e) =>
            {
                _dragSeeking = false;
                SeekToSlider();
            };
            _seekSlider.ValueChanged += (s, e) =>
            {
                if (_dragSeeking) SeekToSlider();
            };
            body.Controls.Add(_seekSlider);

            _timeLabel = MakeLabel("00:00 / 00:00", 805, 61, Muted, true);
            body.Controls.Add(_timeLabel);
        }

        private void BuildNoticeCard()
        {
            Panel body;
            NewCard("HOW IT WORKS", "", 76, out body);
            var note = MakeLabel(
                "Device volume changes Windows speaker level for every app. Boost and EQ process audio played inside SonicLift; no hidden system driver or background service is installed.",
                6, 0, Muted, false);
            note.MaximumSize = new Size(930, 44);
            note.AutoSize = true;
            body.Controls.Add(note);
        }

        private void ResizeCards()
        {
            if (_content == null || _header == null) return;
            int width = Math.Max(760, _content.ClientSize.Width - 34);

            foreach (Control control in _content.Controls)
            {
                control.Width = width;
                if (control is Panel card)
                {
                    foreach (Control child in card.Controls)
                    {
                        if (child is Panel body) body.Width = width - 36;
                    }
                }
            }

            var reset = _header.Controls.OfType<Button>().FirstOrDefault();
            if (reset != null)
                reset.SetBounds(Math.Max(0, _header.ClientSize.Width - 166), 16, 150, 42);

            if (_deviceCombo != null)
                _deviceCombo.Width = Math.Max(260, width - 390);

            if (_boostSlider != null)
            {
                Control boostBody = _boostSlider.Parent;
                int half = Math.Max(320, (boostBody.ClientSize.Width - 26) / 2);
                int leftSliderWidth = Math.Max(170, half - 105);

                _boostHeading.Location = new Point(8, 0);
                _boostSlider.Location = new Point(8, 23);
                _boostSlider.Width = leftSliderWidth;
                _boostValue.Location = new Point(half - 88, 33);
                _boostMinLabel.Location = new Point(8, 64);
                _boostMaxLabel.Location = new Point(half - 96, 64);

                _systemHeading.Location = new Point(half + 12, 0);
                _systemVolumeSlider.Location = new Point(half + 12, 23);
                _systemVolumeSlider.Width = Math.Max(125, half - 100);
                _systemVolumeValue.Location = new Point(half + 20 + _systemVolumeSlider.Width, 33);
                _systemHelpLabel.Location = new Point(half + 12, 64);
            }

            var eqGrid = _eqSliders.FirstOrDefault()?.Parent?.Parent as TableLayoutPanel;
            if (eqGrid != null)
                eqGrid.Width = Math.Max(700, eqGrid.Parent.ClientSize.Width - 4);

            if (_seekSlider != null)
            {
                Control playerBody = _seekSlider.Parent;
                int bodyWidth = playerBody.ClientSize.Width;
                _seekSlider.Location = new Point(222, 52);
                _seekSlider.Width = Math.Max(170, bodyWidth - 390);
                _timeLabel.Location = new Point(Math.Max(400, bodyWidth - 135), 61);
            }
        }

        private void MainForm_Resize(object sender, EventArgs e)
        {
            ResizeCards();
        }

        private void LoadAudioDevices()
        {
            string previous = SelectedDeviceId();
            _settingDevice = true;
            try
            {
                foreach (var device in _devices)
                    device.Dispose();
                _devices.Clear();
                _deviceCombo.Items.Clear();

                // Create Core Audio lazily inside this protected block. Some PCs have
                // the Windows Audio service stopped or no default endpoint configured.
                if (_enumerator == null)
                    _enumerator = new MMDeviceEnumerator();

                _initialDefaultDeviceId = null;
                try
                {
                    using (var defaults = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia))
                        _initialDefaultDeviceId = defaults.ID;
                }
                catch
                {
                    // Still list active endpoints; the user can choose one manually.
                }

                var endpoints = _enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);
                foreach (MMDevice device in endpoints)
                {
                    _devices.Add(device);
                    _deviceCombo.Items.Add(new DeviceItem(device.ID, device.FriendlyName));
                }

                int found = -1;
                for (int i = 0; i < _deviceCombo.Items.Count; i++)
                {
                    var item = (DeviceItem)_deviceCombo.Items[i];
                    if (item.Id == previous || item.Id == _initialDefaultDeviceId)
                    {
                        found = i;
                        if (item.Id == previous) break;
                    }
                }

                if (_deviceCombo.Items.Count > 0)
                    _deviceCombo.SelectedIndex = found >= 0 ? found : 0;
                if (_devices.Count == 0)
                    _deviceInfo.Text = "No active output device found. Connect speakers or headphones and refresh.";
            }
            catch (Exception ex)
            {
                _deviceInfo.Text = "Audio devices unavailable: " + ex.Message;
                SetStatus("SonicLift is open, but Windows audio devices could not be loaded.");
            }
            finally
            {
                _settingDevice = false;
            }

            if (_devices.Count > 0 && !_initialDefaultsCaptured)
                CaptureInitialDefaults();

            UpdateDeviceInfo();
        }

        private string SelectedDeviceId()
        {
            var item = _deviceCombo?.SelectedItem as DeviceItem;
            return item == null ? null : item.Id;
        }

        private MMDevice SelectedDevice()
        {
            string id = SelectedDeviceId();
            return _devices.FirstOrDefault(d => d.ID == id);
        }

        private void CaptureInitialDefaults()
        {
            try
            {
                var device = SelectedDevice();
                if (device == null) return;

                _initialVolume = device.AudioEndpointVolume.MasterVolumeLevelScalar;
                _systemVolumeSlider.Value = (int)Math.Round(_initialVolume * 100f);
                _initialDefaultsCaptured = true;
            }
            catch
            {
                // Keep the app open even when Windows denies endpoint-volume access.
                _initialVolume = 0.75f;
                _initialDefaultsCaptured = true;
            }
            UpdateSystemVolumeLabel();
        }

        private void DeviceCombo_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (_settingDevice) return;
            UpdateDeviceInfo();
            ApplySystemVolume();

            if (_output != null && _currentFile != null)
            {
                bool wasPlaying = _output.PlaybackState == PlaybackState.Playing;
                TimeSpan position = _reader == null ? TimeSpan.Zero : _reader.CurrentTime;
                string file = _currentFile;
                LoadTrack(file, position, wasPlaying);
            }
        }

        private void UpdateDeviceInfo()
        {
            var device = SelectedDevice();
            if (device == null)
            {
                if (_deviceInfo != null) _deviceInfo.Text = "No output device selected.";
                return;
            }

            try
            {
                _deviceInfo.Text = "Ready  •  " + device.FriendlyName + "  •  " +
                    (device.AudioEndpointVolume.Mute ? "Muted" : "Output active");
            }
            catch
            {
                _deviceInfo.Text = "Ready  •  " + device.FriendlyName;
            }

            try
            {
                int value = (int)Math.Round(device.AudioEndpointVolume.MasterVolumeLevelScalar * 100f);
                if (_systemVolumeSlider != null && !_systemVolumeSlider.Focused)
                    _systemVolumeSlider.Value = Math.Max(0, Math.Min(100, value));
                UpdateSystemVolumeLabel();
            }
            catch { }
        }

        private void ApplySystemVolume()
        {
            if (_systemVolumeSlider == null) return;
            var device = SelectedDevice();
            if (device == null) return;

            try
            {
                device.AudioEndpointVolume.MasterVolumeLevelScalar = _systemVolumeSlider.Value / 100f;
            }
            catch (Exception ex)
            {
                SetStatus("Windows rejected the device volume change: " + ex.Message);
            }
            UpdateSystemVolumeLabel();
        }

        private void UpdateSystemVolumeLabel()
        {
            if (_systemVolumeValue != null && _systemVolumeSlider != null)
                _systemVolumeValue.Text = _systemVolumeSlider.Value + "%";
        }

        private void UpdateBoostLabel()
        {
            if (_boostSlider == null || _boostValue == null) return;
            int percent = _boostSlider.Value;
            double db = percent <= 0 ? double.NegativeInfinity : 20.0 * Math.Log10(percent / 100.0);
            _boostValue.Text = percent + "%  •  " +
                (double.IsNegativeInfinity(db) ? "Muted" : (db >= 0 ? "+" : "") + db.ToString("0.0") + " dB");
        }

        private void OpenAudioFile()
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title = "Open audio for SonicLift enhancement";
                dialog.Filter = "Audio files|*.wav;*.mp3;*.wma;*.m4a;*.aac;*.aiff;*.aif|All files|*.*";
                dialog.CheckFileExists = true;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                LoadTrack(dialog.FileName, TimeSpan.Zero, false);
            }
        }

        private void LoadTrack(string path, TimeSpan startAt, bool autoplay)
        {
            StopAndDisposeOutput();
            try
            {
                var device = SelectedDevice();
                if (device == null)
                    throw new InvalidOperationException("Select an active playback device first.");

                _reader = new MediaFoundationReader(path);
                _equalizer = new EqualizerSampleProvider(_reader.ToSampleProvider());
                _equalizer.SetPreampPercent(_boostSlider.Value);
                for (int i = 0; i < 5; i++)
                    _equalizer.SetBandGain(i, _eqSliders[i].Value);

                _output = new WasapiOut(device, AudioClientShareMode.Shared, true, 100);
                _output.Init(_equalizer.ToWaveProvider());
                _output.PlaybackStopped += Output_PlaybackStopped;
                _currentFile = path;
                _fileName.Text = Path.GetFileName(path);
                _reader.CurrentTime = ClampTime(startAt, _reader.TotalTime);
                UpdateSeekUi();
                _playButton.Text = autoplay ? "Pause" : "Play";
                if (autoplay) _output.Play();
                SetStatus("Ready: " + Path.GetFileName(path));
            }
            catch (Exception ex)
            {
                StopAndDisposeOutput();
                _fileName.Text = "No file loaded";
                _currentFile = null;
                SetStatus("Could not open this file: " + ex.Message);
                MessageBox.Show(this,
                    "SonicLift could not open this audio file.\r\n\r\n" + ex.Message,
                    "Audio file error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static TimeSpan ClampTime(TimeSpan value, TimeSpan max)
        {
            if (value < TimeSpan.Zero) return TimeSpan.Zero;
            if (value > max) return max;
            return value;
        }

        private void TogglePlayback()
        {
            if (_output == null || _reader == null)
            {
                SetStatus("Open an audio file first. Boost and EQ apply to playback here.");
                return;
            }

            try
            {
                if (_output.PlaybackState == PlaybackState.Playing)
                {
                    _output.Pause();
                    _playButton.Text = "Play";
                    SetStatus("Paused");
                }
                else
                {
                    if (_reader.CurrentTime >= _reader.TotalTime)
                        _reader.Position = 0;
                    _output.Play();
                    _playButton.Text = "Pause";
                    SetStatus("Playing with current boost and EQ");
                }
            }
            catch (Exception ex)
            {
                SetStatus("Playback error: " + ex.Message);
            }
        }

        private void StopPlayback(bool rewind)
        {
            try
            {
                if (_output != null) _output.Stop();
                if (rewind && _reader != null) _reader.Position = 0;
            }
            catch { }

            if (_playButton != null) _playButton.Text = "Play";
            UpdateSeekUi();
            if (_currentFile != null) SetStatus("Stopped");
        }

        private void StopAndDisposeOutput()
        {
            try
            {
                if (_output != null)
                {
                    _output.PlaybackStopped -= Output_PlaybackStopped;
                    _output.Stop();
                    _output.Dispose();
                }
            }
            catch { }

            try
            {
                if (_reader != null) _reader.Dispose();
            }
            catch { }

            _output = null;
            _reader = null;
            _equalizer = null;
        }

        private void Output_PlaybackStopped(object sender, StoppedEventArgs e)
        {
            if (IsDisposed || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)(() =>
                {
                    if (_output != null && _output.PlaybackState == PlaybackState.Stopped &&
                        _reader != null && _reader.Position >= _reader.Length)
                    {
                        _playButton.Text = "Play";
                        UpdateSeekUi();
                        SetStatus("Playback finished");
                    }
                }));
            }
            catch { }
        }

        private void SeekToSlider()
        {
            if (_reader == null || _seekSlider == null) return;
            try
            {
                double fraction = _seekSlider.Value / 1000.0;
                _reader.CurrentTime = TimeSpan.FromSeconds(_reader.TotalTime.TotalSeconds * fraction);
                UpdateSeekUi();
            }
            catch { }
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (_reader != null && !_dragSeeking)
                UpdateSeekUi();
            if (_deviceInfo != null && SelectedDevice() != null && _output == null)
                UpdateDeviceInfo();
        }

        private void UpdateSeekUi()
        {
            if (_reader == null)
            {
                _timeLabel.Text = "00:00 / 00:00";
                _seekSlider.Value = 0;
                return;
            }

            TimeSpan pos = _reader.CurrentTime;
            TimeSpan total = _reader.TotalTime;
            try
            {
                _seekSlider.Value = total.TotalSeconds <= 0 ? 0 :
                    Math.Max(0, Math.Min(1000, (int)(pos.TotalSeconds / total.TotalSeconds * 1000)));
            }
            catch { }
            _timeLabel.Text = FormatTime(pos) + " / " + FormatTime(total);
        }

        private static string FormatTime(TimeSpan time)
        {
            return time.TotalHours >= 1 ? time.ToString(@"h\:mm\:ss") : time.ToString(@"m\:ss");
        }

        private void ApplyEqPreset(int[] values)
        {
            for (int i = 0; i < 5; i++)
                _eqSliders[i].Value = Math.Max(-12, Math.Min(12, values[i]));
            SetStatus("Equalizer preset applied");
        }

        private void ResetDefaults()
        {
            StopPlayback(false);

            _boostSlider.Value = 100;
            ApplyEqPreset(new[] { 0, 0, 0, 0, 0 });

            try
            {
                _systemVolumeSlider.Value = Math.Max(0, Math.Min(100, (int)Math.Round(_initialVolume * 100f)));
            }
            catch { }

            try
            {
                if (_enumerator != null)
                {
                    using (var defaultDevice = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia))
                    {
                        for (int i = 0; i < _deviceCombo.Items.Count; i++)
                        {
                            if (((DeviceItem)_deviceCombo.Items[i]).Id == defaultDevice.ID)
                            {
                                _deviceCombo.SelectedIndex = i;
                                break;
                            }
                        }
                        _initialDefaultDeviceId = defaultDevice.ID;
                    }
                }
            }
            catch { }

            ApplySystemVolume();
            UpdateBoostLabel();
            SetStatus("Defaults restored: Flat EQ, 100% playback gain, original device volume and Windows default output");
        }

        private void SetStatus(string message)
        {
            if (_status != null) _status.Text = message;
        }

        private static Label MakeLabel(string text, int x, int y, Color color, bool bold)
        {
            return new Label
            {
                Text = text,
                ForeColor = color,
                Font = new Font(bold ? "Segoe UI Semibold" : "Segoe UI",
                    bold ? 9f : 8.5f, bold ? FontStyle.Bold : FontStyle.Regular),
                AutoSize = true,
                Location = new Point(x, y)
            };
        }

        private static Button MakeButton(string text, Color background, Color foreground, int width, int height)
        {
            var button = new Button
            {
                Text = text,
                Size = new Size(width, height),
                BackColor = background,
                ForeColor = foreground,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                UseVisualStyleBackColor = false,
                TabStop = true
            };
            button.FlatAppearance.BorderColor = Color.FromArgb(55, 68, 87);
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(
                Math.Min(255, background.R + 16),
                Math.Min(255, background.G + 16),
                Math.Min(255, background.B + 16));
            button.FlatAppearance.MouseDownBackColor = Accent;
            return button;
        }

        private static TrackBar MakeTrackBar(int min, int max, int value, int x, int y, int width, int height)
        {
            return new TrackBar
            {
                Minimum = min,
                Maximum = max,
                Value = value,
                TickStyle = TickStyle.None,
                SmallChange = 1,
                LargeChange = 5,
                Orientation = Orientation.Horizontal,
                Location = new Point(x, y),
                Size = new Size(width, height),
                BackColor = Surface,
                AutoSize = false,
                TabStop = true
            };
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _timer.Stop();
            StopAndDisposeOutput();
            foreach (var device in _devices)
            {
                try { device.Dispose(); } catch { }
            }
            try { if (_enumerator != null) _enumerator.Dispose(); } catch { }
        }

        private sealed class DeviceItem
        {
            public string Id { get; private set; }
            private readonly string _name;

            public DeviceItem(string id, string name)
            {
                Id = id;
                _name = name;
            }

            public override string ToString() { return _name; }
        }
    }
}