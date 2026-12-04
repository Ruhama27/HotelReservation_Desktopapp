using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Text;
using System.Windows.Forms;

namespace HotelReservation
{
    public static class VoiceAssistant
    {
        private static readonly SpeechSynthesizer _synth = new SpeechSynthesizer();
        private static SpeechRecognitionEngine _recognizer;
        private static bool _recognizerStarted;
        private static readonly object _sync = new object();
        private static Func<string> _currentPageSummaryProvider;
        private static readonly Dictionary<string, Action> _activeCommands =
            new Dictionary<string, Action>(StringComparer.OrdinalIgnoreCase);

        public static bool IsEnabled { get; private set; } = false;
        public static bool IsVoiceRecognitionAvailable { get; private set; }

        public static event Action<bool> EnabledChanged;

        static VoiceAssistant()
        {
            try
            {
                _synth.SetOutputToDefaultAudioDevice();
                _synth.Rate = 0;
                _synth.Volume = 100;
            }
            catch
            {
                // Audio device may be unavailable in headless environments.
            }
        }

        private static void InitializeRecognizer()
        {
            try
            {
                _recognizer = new SpeechRecognitionEngine();
                var commands = new Choices(new string[]
                {
                    "go home",
                    "view rooms",
                    "book now",
                    "view location",
                    "read services",
                    "read page",
                    "show all rooms",
                    "detect my location",
                    "show route",
                    "center on hotel",
                    "stop speaking"
                });

                var builder = new GrammarBuilder(commands);
                _recognizer.LoadGrammar(new Grammar(builder));
                _recognizer.SetInputToDefaultAudioDevice();
                _recognizer.SpeechRecognized += Recognizer_SpeechRecognized;
                _recognizer.RecognizeAsync(RecognizeMode.Multiple);
                _recognizerStarted = true;
                IsVoiceRecognitionAvailable = true;
            }
            catch
            {
                // Microphone or Windows speech recognizer may not be configured.
                IsVoiceRecognitionAvailable = false;
                _recognizerStarted = false;
            }
        }

        private static void Recognizer_SpeechRecognized(object sender, SpeechRecognizedEventArgs e)
        {
            if (!IsEnabled || e.Result == null || e.Result.Confidence < 0.65f)
                return;

            string command = e.Result.Text.Trim();
            if (command.Equals("stop speaking", StringComparison.OrdinalIgnoreCase))
            {
                Stop();
                return;
            }

            Action action = null;
            lock (_sync)
            {
                _activeCommands.TryGetValue(command, out action);
            }

            if (action != null)
            {
                Form activeForm = Form.ActiveForm;
                if (activeForm != null && activeForm.IsHandleCreated)
                {
                    activeForm.BeginInvoke(action);
                }
                else
                {
                    action();
                }
            }
        }

        public static void Speak(string text)
        {
            if (!IsEnabled || string.IsNullOrWhiteSpace(text))
                return;

            try
            {
                _synth.SpeakAsyncCancelAll();
                _synth.SpeakAsync(text);
            }
            catch
            {
                // Ignore audio output errors.
            }
        }

        public static void Stop()
        {
            try
            {
                _synth.SpeakAsyncCancelAll();
            }
            catch
            {
                // Ignore audio output errors.
            }
        }

        public static bool Toggle()
        {
            IsEnabled = !IsEnabled;
            if (IsEnabled)
            {
                Speak("Voice assistance enabled. Press F1 to hear this page.");
                if (_recognizer == null)
                {
                    InitializeRecognizer();
                }
                else if (!_recognizerStarted)
                {
                    try
                    {
                        _recognizer.RecognizeAsync(RecognizeMode.Multiple);
                        _recognizerStarted = true;
                    }
                    catch
                    {
                        // Ignore if microphone unavailable.
                    }
                }
            }
            else
            {
                Stop();
            }

            EnabledChanged?.Invoke(IsEnabled);
            return IsEnabled;
        }

        public static void RegisterPage(Form form, Func<string> pageSummaryProvider, Dictionary<string, Action> commands)
        {
            if (form == null) return;

            form.KeyPreview = true;
            form.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.F1)
                {
                    e.Handled = true;
                    Speak(pageSummaryProvider?.Invoke());
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    Stop();
                }
                else if (e.Control && e.KeyCode == Keys.M)
                {
                    e.Handled = true;
                    Toggle();
                }
            };

            void ActivateContext()
            {
                lock (_sync)
                {
                    _currentPageSummaryProvider = pageSummaryProvider;
                    _activeCommands.Clear();
                    if (commands != null)
                    {
                        foreach (var kv in commands)
                        {
                            _activeCommands[kv.Key] = kv.Value;
                        }
                    }

                    if (!_activeCommands.ContainsKey("read page") && pageSummaryProvider != null)
                    {
                        _activeCommands["read page"] = () => Speak(_currentPageSummaryProvider?.Invoke());
                    }
                    if (!_activeCommands.ContainsKey("read services"))
                    {
                        _activeCommands["read services"] = () => Speak(GetServicesSummary());
                    }
                }
            }

            form.Activated += (s, e) => ActivateContext();
            form.Shown += (s, e) =>
            {
                ActivateContext();
                Speak(pageSummaryProvider?.Invoke());
            };
        }

        public static void AttachSpeech(Control control, string accessibleName, string description = null)
        {
            AttachSpeech(control, accessibleName, () => description ?? accessibleName);
        }

        public static void AttachSpeech(Control control, string accessibleName, Func<string> speechProvider)
        {
            if (control == null) return;

            control.AccessibleName = accessibleName;
            control.AccessibleDescription = speechProvider?.Invoke();

            control.GotFocus += (s, e) => Speak(speechProvider?.Invoke());
            control.MouseEnter += (s, e) => Speak(speechProvider?.Invoke());
        }

        public static Button CreateVoiceToggleButton()
        {
            Button btn = new Button
            {
                Text = IsEnabled ? "Voice: ON" : "Voice: OFF",
                BackColor = IsEnabled ? Color.FromArgb(122, 31, 62) : Color.FromArgb(140, 125, 128),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Georgia", 8.5F, FontStyle.Bold),
                Size = new Size(92, 32),
                Cursor = Cursors.Hand,
                AccessibleName = "Toggle Voice Assistance",
                AccessibleDescription = "Turns voice assistance on or off. Shortcut Control M."
            };
            btn.FlatAppearance.BorderSize = 0;

            void RefreshAppearance(bool enabled)
            {
                if (btn.IsDisposed) return;
                if (btn.InvokeRequired)
                {
                    btn.BeginInvoke(new Action(() => RefreshAppearance(enabled)));
                    return;
                }
                btn.Text = enabled ? "Voice: ON" : "Voice: OFF";
                btn.BackColor = enabled ? Color.FromArgb(122, 31, 62) : Color.FromArgb(140, 125, 128);
            }

            EnabledChanged += RefreshAppearance;
            btn.Disposed += (s, e) => EnabledChanged -= RefreshAppearance;
            btn.Click += (s, e) => Toggle();
            btn.GotFocus += (s, e) => Speak(IsEnabled ? "Voice assistance is on. Press Enter to mute." : "Voice assistance is off. Press Enter to enable.");

            btn.Resize += (s, e) => ApplyRoundedRegion(btn, 10);
            ApplyRoundedRegion(btn, 10);

            return btn;
        }

        public static string GetServicesSummary()
        {
            var sb = new StringBuilder();
            sb.Append("Available hotel services: ");
            var parts = DataStore.Services.Select(s =>
                s.IsAvailable
                    ? $"{s.Name} for {s.Price:N0} Birr"
                    : $"{s.Name} is currently unavailable");
            sb.Append(string.Join(", ", parts));
            sb.Append(".");
            return sb.ToString();
        }

        private static void ApplyRoundedRegion(Control control, int radius)
        {
            if (control.Width <= 0 || control.Height <= 0) return;

            int diameter = radius * 2;
            using (GraphicsPath path = new GraphicsPath())
            {
                Rectangle bounds = control.ClientRectangle;
                Rectangle arc = new Rectangle(bounds.Location, new Size(diameter, diameter));
                path.AddArc(arc, 180, 90);
                arc.X = bounds.Right - diameter;
                path.AddArc(arc, 270, 90);
                arc.Y = bounds.Bottom - diameter;
                path.AddArc(arc, 0, 90);
                arc.X = bounds.Left;
                path.AddArc(arc, 90, 90);
                path.CloseFigure();
                control.Region = new Region(path);
            }
        }
    }
}
