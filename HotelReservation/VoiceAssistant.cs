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
        private static volatile bool _isSpeaking;
        private static readonly object _sync = new object();
        private static Func<string> _currentPageSummaryProvider;
        private static readonly Dictionary<string, Action> _activeCommands =
            new Dictionary<string, Action>(StringComparer.OrdinalIgnoreCase);

        public static bool IsEnabled { get; private set; } = false;
        public static bool IsVoiceRecognitionAvailable { get; private set; }
        public static string LastRecognitionStatus { get; private set; } = "Microphone not started.";

        public static event Action<bool> EnabledChanged;

        static VoiceAssistant()
        {
            try
            {
                _synth.SetOutputToDefaultAudioDevice();
                _synth.Rate = 0;
                _synth.Volume = 100;
                _synth.SpeakStarted += (s, e) => _isSpeaking = true;
                _synth.SpeakCompleted += (s, e) => _isSpeaking = false;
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

                var commandsAndQuestions = new Choices(new string[]
                {
                    // Navigation commands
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
                    "stop speaking",

                    // Client questions
                    "where is the hotel",
                    "what is the location",
                    "how do i get to the hotel",
                    "what services do you have",
                    "what services are available",
                    "how much are the rooms",
                    "what rooms are available",
                    "how much is a standard room",
                    "how much is a deluxe room",
                    "how much is a suite",
                    "how do i book a room",
                    "how can i reserve a room",
                    "what payment methods do you accept",
                    "how can i pay",
                    "what is the phone number",
                    "what is the email",
                    "how can i contact the hotel",
                    "do you have airport pickup",
                    "do you have restaurant",
                    "do you have laundry",
                    "do you have spa",
                    "do you have gym",
                    "help",
                    "what can i ask"
                });

                var commandGrammar = new Grammar(new GrammarBuilder(commandsAndQuestions))
                {
                    Name = "HotelCommandsAndQA",
                    Priority = 10
                };
                _recognizer.LoadGrammar(commandGrammar);

                // Also load dictation grammar so external free-form questions can be heard
                try
                {
                    var dictation = new DictationGrammar
                    {
                        Name = "ClientDictation",
                        Priority = 1
                    };
                    _recognizer.LoadGrammar(dictation);
                }
                catch
                {
                    // Dictation grammar may not be supported on all Windows configurations.
                }

                _recognizer.SetInputToDefaultAudioDevice();
                _recognizer.SpeechRecognized += Recognizer_SpeechRecognized;
                _recognizer.RecognizeAsync(RecognizeMode.Multiple);
                _recognizerStarted = true;
                IsVoiceRecognitionAvailable = true;
                LastRecognitionStatus = "Listening to microphone.";
            }
            catch (Exception ex)
            {
                IsVoiceRecognitionAvailable = false;
                _recognizerStarted = false;
                LastRecognitionStatus = $"Microphone unavailable: {ex.Message}";
            }
        }

        private static void Recognizer_SpeechRecognized(object sender, SpeechRecognizedEventArgs e)
        {
            if (!IsEnabled || _isSpeaking || e.Result == null)
                return;

            bool isCommandGrammar = e.Result.Grammar != null && e.Result.Grammar.Name == "HotelCommandsAndQA";
            float minConfidence = isCommandGrammar ? 0.60f : 0.45f;
            if (e.Result.Confidence < minConfidence)
                return;

            string spokenText = e.Result.Text.Trim();
            if (string.IsNullOrWhiteSpace(spokenText))
                return;

            if (spokenText.Equals("stop speaking", StringComparison.OrdinalIgnoreCase))
            {
                Stop();
                return;
            }

            Action action = null;
            lock (_sync)
            {
                _activeCommands.TryGetValue(spokenText, out action);
            }

            if (action != null)
            {
                RunOnUiThread(action);
                return;
            }

            string answer = AnswerClientQuestion(spokenText);
            if (!string.IsNullOrEmpty(answer))
            {
                RunOnUiThread(() => Speak(answer));
            }
        }

        private static void RunOnUiThread(Action action)
        {
            if (action == null) return;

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

        public static string AnswerClientQuestion(string question)
        {
            if (string.IsNullOrWhiteSpace(question))
                return null;

            string q = question.ToLowerInvariant();

            if (q.Contains("where") || q.Contains("location") || q.Contains("address") || q.Contains("university") || q.Contains("get to the hotel"))
            {
                return "DB Hotel is located at Debre Berhan University, Debre Berhan, Ethiopia. You can say View Location to open the map and check the distance from your city.";
            }

            if (q.Contains("airport") || q.Contains("pickup"))
            {
                return DescribeSingleService("Airport pickup");
            }

            if (q.Contains("restaurant") || q.Contains("meal") || q.Contains("food") || q.Contains("breakfast"))
            {
                return DescribeSingleService("Restaurant meals");
            }

            if (q.Contains("laundry") || q.Contains("wash"))
            {
                return DescribeSingleService("Laundry");
            }

            if (q.Contains("spa") || q.Contains("massage"))
            {
                return DescribeSingleService("Spa");
            }

            if (q.Contains("gym") || q.Contains("fitness"))
            {
                return DescribeSingleService("Gym");
            }

            if (q.Contains("service"))
            {
                return GetServicesSummary();
            }

            if (q.Contains("standard"))
            {
                int free = DataStore.Rooms.Count(r => r.RoomType.IndexOf("Standard", StringComparison.OrdinalIgnoreCase) >= 0 && r.Status == RoomStatus.Available);
                return $"Standard Rooms cost 3,200 Birr per night. There are currently {free} Standard Rooms available.";
            }

            if (q.Contains("deluxe"))
            {
                int free = DataStore.Rooms.Count(r => r.RoomType.IndexOf("Deluxe", StringComparison.OrdinalIgnoreCase) >= 0 && r.Status == RoomStatus.Available);
                return $"Deluxe Rooms cost 4,200 Birr per night. There are currently {free} Deluxe Rooms available.";
            }

            if (q.Contains("suite") || q.Contains("family") || q.Contains("executive"))
            {
                int free = DataStore.Rooms.Count(r => r.RoomType.IndexOf("Suite", StringComparison.OrdinalIgnoreCase) >= 0 && r.Status == RoomStatus.Available);
                return $"Suites cost 7,200 Birr per night. There are currently {free} Suites available.";
            }

            if (q.Contains("room") || q.Contains("price") || q.Contains("cost") || q.Contains("available") || q.Contains("how much"))
            {
                int freeStandard = DataStore.Rooms.Count(r => r.RoomType.IndexOf("Standard", StringComparison.OrdinalIgnoreCase) >= 0 && r.Status == RoomStatus.Available);
                int freeDeluxe = DataStore.Rooms.Count(r => r.RoomType.IndexOf("Deluxe", StringComparison.OrdinalIgnoreCase) >= 0 && r.Status == RoomStatus.Available);
                int freeSuite = DataStore.Rooms.Count(r => r.RoomType.IndexOf("Suite", StringComparison.OrdinalIgnoreCase) >= 0 && r.Status == RoomStatus.Available);

                return $"We have {freeStandard} Standard Rooms at 3,200 Birr, {freeDeluxe} Deluxe Rooms at 4,200 Birr, and {freeSuite} Suites at 7,200 Birr per night. Say View Rooms to browse them.";
            }

            if (q.Contains("book") || q.Contains("reserve") || q.Contains("reservation"))
            {
                return "To book a room, say Book Now or View Rooms, choose your check-in and check-out dates, select your services, enter your name and phone number, and confirm your booking.";
            }

            if (q.Contains("pay") || q.Contains("payment") || q.Contains("cbe") || q.Contains("telebirr") || q.Contains("cash"))
            {
                return "We accept Commercial Bank of Ethiopia transfer, Telebirr mobile payment, and cash on arrival at the front desk.";
            }

            if (q.Contains("phone") || q.Contains("email") || q.Contains("contact") || q.Contains("call"))
            {
                return "You can contact DB Hotel by phone at plus 251 91 234 5678, or by email at DB@hotel.com.";
            }

            if (q.Contains("help") || q.Contains("what can i ask"))
            {
                return "You can ask me where the hotel is, what services are available, room prices and availability, how to book, payment methods, or contact details. You can also say Go Home, View Rooms, Book Now, or View Location.";
            }

            return null;
        }

        private static string DescribeSingleService(string serviceName)
        {
            var svc = DataStore.Services.FirstOrDefault(s => s.Name.Equals(serviceName, StringComparison.OrdinalIgnoreCase));
            if (svc == null)
                return $"{serviceName} information is currently unavailable.";

            return svc.IsAvailable
                ? $"Yes, {svc.Name} is available for {svc.Price:N0} Birr."
                : $"{svc.Name} is currently unavailable.";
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
                _isSpeaking = false;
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
                        IsVoiceRecognitionAvailable = true;
                        LastRecognitionStatus = "Listening to microphone.";
                    }
                    catch
                    {
                        IsVoiceRecognitionAvailable = false;
                    }
                }

                string micNotice = IsVoiceRecognitionAvailable
                    ? "Voice assistance enabled. I am listening. You can ask questions or press F1 to hear this page."
                    : "Voice assistance enabled for screen reading. Microphone speech recognition is not available on this device. Press F1 to hear this page.";
                Speak(micNotice);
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
                AccessibleDescription = "Turns voice assistance and microphone listening on or off. Shortcut Control M."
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
