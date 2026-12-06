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
    public enum VoiceLanguage
    {
        English,
        Amharic
    }

    public static class VoiceAssistant
    {
        private static readonly SpeechSynthesizer _synth = new SpeechSynthesizer();
        private static SpeechRecognitionEngine _recognizer;
        private static bool _recognizerStarted;
        private static volatile bool _isSpeaking;
        private static DateTime _lastSpokeEndedUtc = DateTime.MinValue;
        private static bool _hasNativeAmharicVoice;
        private static string _englishVoiceName;
        private static string _amharicVoiceName;
        private static readonly object _sync = new object();
        private static Func<string> _currentPageSummaryProvider;
        private static readonly Dictionary<string, Action> _activeCommands =
            new Dictionary<string, Action>(StringComparer.OrdinalIgnoreCase);

        private static VoiceAssistantPanel _panel;

        public static bool IsEnabled { get; private set; } = false;
        public static VoiceLanguage CurrentLanguage { get; private set; } = VoiceLanguage.English;
        public static bool IsVoiceRecognitionAvailable { get; private set; }
        public static string LastRecognitionStatus { get; private set; } = "Microphone not started.";

        public static event Action<bool> EnabledChanged;
        public static event Action<VoiceLanguage> LanguageChanged;

        static VoiceAssistant()
        {
            try
            {
                _synth.SetOutputToDefaultAudioDevice();
                _synth.Rate = 0;
                _synth.Volume = 100;
                _synth.SpeakStarted += (s, e) => _isSpeaking = true;
                _synth.SpeakCompleted += (s, e) =>
                {
                    _isSpeaking = false;
                    _lastSpokeEndedUtc = DateTime.UtcNow;
                };

                DetectInstalledVoices();
            }
            catch
            {
                // Audio device may be unavailable in headless environments.
            }
        }

        private static void DetectInstalledVoices()
        {
            try
            {
                foreach (InstalledVoice v in _synth.GetInstalledVoices())
                {
                    if (!v.Enabled) continue;
                    string culture = v.VoiceInfo.Culture?.Name ?? "";
                    if (_amharicVoiceName == null && culture.StartsWith("am", StringComparison.OrdinalIgnoreCase))
                    {
                        _amharicVoiceName = v.VoiceInfo.Name;
                        _hasNativeAmharicVoice = true;
                    }
                    else if (_englishVoiceName == null && culture.StartsWith("en", StringComparison.OrdinalIgnoreCase))
                    {
                        _englishVoiceName = v.VoiceInfo.Name;
                    }
                }
            }
            catch
            {
                // Ignore voice enumeration errors.
            }
        }

        private static void InitializeRecognizer()
        {
            DisposeRecognizer();

            try
            {
                RecognizerInfo selectedRecognizer = null;
                var installed = SpeechRecognitionEngine.InstalledRecognizers();

                if (CurrentLanguage == VoiceLanguage.Amharic)
                {
                    selectedRecognizer = installed.FirstOrDefault(r =>
                        r.Culture != null && r.Culture.Name.StartsWith("am", StringComparison.OrdinalIgnoreCase));
                }

                if (selectedRecognizer == null)
                {
                    selectedRecognizer = installed.FirstOrDefault(r =>
                        r.Culture != null && r.Culture.Name.StartsWith("en", StringComparison.OrdinalIgnoreCase));
                }

                _recognizer = selectedRecognizer != null
                    ? new SpeechRecognitionEngine(selectedRecognizer.Culture)
                    : new SpeechRecognitionEngine();

                bool isAmharicRecognizer = selectedRecognizer != null &&
                    selectedRecognizer.Culture.Name.StartsWith("am", StringComparison.OrdinalIgnoreCase);

                var phrases = new List<string>
                {
                    // English navigation commands
                    "go home", "view rooms", "book now", "view location",
                    "read services", "read page", "show all rooms",
                    "detect my location", "show route", "center on hotel", "stop speaking",
                    "switch to amharic", "switch to english", "amharic", "english",

                    // English client questions
                    "where is the hotel", "what is the location", "how do i get to the hotel",
                    "what services do you have", "what services are available",
                    "how much are the rooms", "what rooms are available",
                    "how much is a standard room", "how much is a deluxe room", "how much is a suite",
                    "how do i book a room", "how can i reserve a room",
                    "what payment methods do you accept", "how can i pay",
                    "what is the phone number", "what is the email", "how can i contact the hotel",
                    "do you have airport pickup", "do you have restaurant", "do you have laundry",
                    "do you have spa", "do you have gym", "help", "what can i ask",

                    // Phonetic Amharic commands & questions
                    "selam", "hotelu yet new", "kifloch", "waga sint new",
                    "agelgelot", "bota", "erdata", "befelig", "meseret",
                    "standard kifil", "deluxe kifil", "suite kifil"
                };

                if (isAmharicRecognizer)
                {
                    phrases.AddRange(new[]
                    {
                        "ዋና ገጽ", "ክፍሎች", "ቦታ ማስያዝ", "አካባቢ", "አገልግሎቶች",
                        "ሆቴሉ የት ነው", "ዋጋ ስንት ነው", "እርዳታ", "አቁም"
                    });
                }

                var commandGrammar = new Grammar(new GrammarBuilder(new Choices(phrases.ToArray())))
                {
                    Name = "HotelCommandsAndQA",
                    Priority = 10
                };
                _recognizer.LoadGrammar(commandGrammar);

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
                _recognizer.AudioLevelUpdated += (s, e) =>
                {
                    RunOnUiThread(() => _panel?.UpdateAudioLevel(e.AudioLevel));
                };
                _recognizer.SpeechDetected += (s, e) =>
                {
                    if (!IsEnabled || _isSpeaking) return;
                    RunOnUiThread(() => _panel?.SetStatus("Hearing speech..."));
                };
                _recognizer.SpeechRecognized += Recognizer_SpeechRecognized;
                _recognizer.SpeechRecognitionRejected += Recognizer_SpeechRecognitionRejected;
                _recognizer.RecognizeAsync(RecognizeMode.Multiple);

                _recognizerStarted = true;
                IsVoiceRecognitionAvailable = true;
                LastRecognitionStatus = $"Listening ({selectedRecognizer?.Culture?.Name ?? "default"})";
                RunOnUiThread(() => _panel?.SetStatus(LastRecognitionStatus));
            }
            catch (Exception ex)
            {
                IsVoiceRecognitionAvailable = false;
                _recognizerStarted = false;
                LastRecognitionStatus = $"Microphone unavailable: {ex.Message}";
                RunOnUiThread(() => _panel?.SetStatus(LastRecognitionStatus));
            }
        }

        private static void DisposeRecognizer()
        {
            if (_recognizer == null) return;
            try
            {
                _recognizer.RecognizeAsyncCancel();
                _recognizer.SpeechRecognized -= Recognizer_SpeechRecognized;
                _recognizer.SpeechRecognitionRejected -= Recognizer_SpeechRecognitionRejected;
                _recognizer.Dispose();
            }
            catch
            {
                // Ignore cleanup errors.
            }
            finally
            {
                _recognizer = null;
                _recognizerStarted = false;
            }
        }

        private static void Recognizer_SpeechRecognized(object sender, SpeechRecognizedEventArgs e)
        {
            if (!IsEnabled || _isSpeaking || (DateTime.UtcNow - _lastSpokeEndedUtc).TotalMilliseconds < 350 || e.Result == null)
                return;

            bool isCommandGrammar = e.Result.Grammar != null && e.Result.Grammar.Name == "HotelCommandsAndQA";
            float minConfidence = isCommandGrammar ? 0.25f : 0.15f;

            if (e.Result.Confidence < minConfidence)
            {
                TryHandleAlternates(e.Result);
                return;
            }

            ProcessRecognizedText(e.Result.Text);
        }

        private static void Recognizer_SpeechRecognitionRejected(object sender, SpeechRecognitionRejectedEventArgs e)
        {
            if (!IsEnabled || _isSpeaking || (DateTime.UtcNow - _lastSpokeEndedUtc).TotalMilliseconds < 350 || e.Result == null)
                return;

            if (!TryHandleAlternates(e.Result))
            {
                RunOnUiThread(() => _panel?.SetStatus("Didn't catch that. Please speak clearly or type below."));
            }
        }

        private static bool TryHandleAlternates(RecognitionResult result)
        {
            if (result?.Alternates == null) return false;

            foreach (var alt in result.Alternates)
            {
                if (alt.Confidence < 0.15f) continue;
                string text = alt.Text?.Trim();
                if (string.IsNullOrWhiteSpace(text)) continue;

                lock (_sync)
                {
                    if (_activeCommands.ContainsKey(text))
                    {
                        ProcessRecognizedText(text);
                        return true;
                    }
                }

                if (AnswerClientQuestion(text) != null)
                {
                    ProcessRecognizedText(text);
                    return true;
                }
            }

            return false;
        }

        public static void ProcessRecognizedText(string rawText)
        {
            string spokenText = rawText?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(spokenText))
                return;

            RunOnUiThread(() => _panel?.SetHeardText(spokenText));

            if (spokenText.Equals("stop speaking", StringComparison.OrdinalIgnoreCase) || spokenText == "አቁም")
            {
                Stop();
                return;
            }

            if (spokenText.Equals("switch to amharic", StringComparison.OrdinalIgnoreCase) ||
                spokenText.Equals("amharic", StringComparison.OrdinalIgnoreCase))
            {
                RunOnUiThread(() => SetLanguage(VoiceLanguage.Amharic));
                return;
            }

            if (spokenText.Equals("switch to english", StringComparison.OrdinalIgnoreCase) ||
                spokenText.Equals("english", StringComparison.OrdinalIgnoreCase))
            {
                RunOnUiThread(() => SetLanguage(VoiceLanguage.English));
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
                RunOnUiThread(() => SpeakRaw(answer));
            }
            else
            {
                string fallback = Localize(
                    "Sorry, I did not understand that. Ask about rooms, prices, services, booking, payment, or hotel location.",
                    "ይቅርታ አልገባኝም። ስለ ክፍሎች፣ ዋጋ፣ አገልግሎቶች፣ ቦታ ማስያዝ ወይም የሆቴሉ አካባቢ ይጠይቁ።",
                    "Yikirta algebanyim. Sile kifloch, waga, agelgelotoch, bota masyaz weyim hotelu yet endehone yiteyiku.");
                RunOnUiThread(() => SpeakRaw(fallback));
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
            else if (_panel != null && !_panel.IsDisposed && _panel.IsHandleCreated)
            {
                _panel.BeginInvoke(action);
            }
        }

        private static string Localize(string englishText, string amharicNativeText, string amharicPhoneticText)
        {
            if (CurrentLanguage == VoiceLanguage.English)
                return englishText;

            return _hasNativeAmharicVoice ? amharicNativeText : amharicPhoneticText;
        }

        public static string AnswerClientQuestion(string question)
        {
            if (string.IsNullOrWhiteSpace(question))
                return null;

            string q = question.ToLowerInvariant();

            if (q.Contains("where") || q.Contains("location") || q.Contains("address") ||
                q.Contains("university") || q.Contains("get to the hotel") ||
                q.Contains("yet") || q.Contains("bota") || q.Contains("የት") || q.Contains("አካባቢ"))
            {
                return Localize(
                    "DB Hotel is located at Debre Berhan University, Debre Berhan, Ethiopia. Say View Location to open the map and check the distance from your city.",
                    "ዲቢ ሆቴል በደብረ ብርሃን ዩኒቨርሲቲ፣ ደብረ ብርሃን፣ ኢትዮጵያ ይገኛል። ካርታውን ለመክፈት እና ርቀቱን ለማየት ቪው ሎኬሽን ይበሉ።",
                    "D B Hotel be Debre Berhan University, Debre Berhan, Ethiopia yigenyal. Kartawun lemekfet ena riketun lemayet View Location yibelu.");
            }

            if (q.Contains("airport") || q.Contains("pickup"))
                return DescribeSingleService("Airport pickup");

            if (q.Contains("restaurant") || q.Contains("meal") || q.Contains("food") || q.Contains("breakfast"))
                return DescribeSingleService("Restaurant meals");

            if (q.Contains("laundry") || q.Contains("wash"))
                return DescribeSingleService("Laundry");

            if (q.Contains("spa") || q.Contains("massage"))
                return DescribeSingleService("Spa");

            if (q.Contains("gym") || q.Contains("fitness"))
                return DescribeSingleService("Gym");

            if (q.Contains("service") || q.Contains("agelgelot") || q.Contains("አገልግሎት"))
                return GetServicesSummary();

            if (q.Contains("standard"))
            {
                int free = DataStore.Rooms.Count(r => r.RoomType.IndexOf("Standard", StringComparison.OrdinalIgnoreCase) >= 0 && r.Status == RoomStatus.Available);
                return Localize(
                    $"Standard Rooms cost 3,200 Birr per night. There are currently {free} Standard Rooms available.",
                    $"መደበኛ ክፍል በአንድ ሌሊት 3,200 ብር ነው። አሁን {free} ክፍሎች አሉ።",
                    $"Standard kifil be and lelit 3,200 Birr new. Ahun {free} kifloch allu.");
            }

            if (q.Contains("deluxe"))
            {
                int free = DataStore.Rooms.Count(r => r.RoomType.IndexOf("Deluxe", StringComparison.OrdinalIgnoreCase) >= 0 && r.Status == RoomStatus.Available);
                return Localize(
                    $"Deluxe Rooms cost 4,200 Birr per night. There are currently {free} Deluxe Rooms available.",
                    $"ዲላክስ ክፍል በአንድ ሌሊት 4,200 ብር ነው። አሁን {free} ክፍሎች አሉ።",
                    $"Deluxe kifil be and lelit 4,200 Birr new. Ahun {free} kifloch allu.");
            }

            if (q.Contains("suite") || q.Contains("family") || q.Contains("executive"))
            {
                int free = DataStore.Rooms.Count(r => r.RoomType.IndexOf("Suite", StringComparison.OrdinalIgnoreCase) >= 0 && r.Status == RoomStatus.Available);
                return Localize(
                    $"Suites cost 7,200 Birr per night. There are currently {free} Suites available.",
                    $"ስዊት ክፍል በአንድ ሌሊት 7,200 ብር ነው። አሁን {free} ክፍሎች አሉ።",
                    $"Suite kifil be and lelit 7,200 Birr new. Ahun {free} kifloch allu.");
            }

            if (q.Contains("room") || q.Contains("price") || q.Contains("cost") || q.Contains("available") ||
                q.Contains("how much") || q.Contains("kifil") || q.Contains("kifloch") || q.Contains("waga") ||
                q.Contains("ክፍል") || q.Contains("ዋጋ"))
            {
                int freeStandard = DataStore.Rooms.Count(r => r.RoomType.IndexOf("Standard", StringComparison.OrdinalIgnoreCase) >= 0 && r.Status == RoomStatus.Available);
                int freeDeluxe = DataStore.Rooms.Count(r => r.RoomType.IndexOf("Deluxe", StringComparison.OrdinalIgnoreCase) >= 0 && r.Status == RoomStatus.Available);
                int freeSuite = DataStore.Rooms.Count(r => r.RoomType.IndexOf("Suite", StringComparison.OrdinalIgnoreCase) >= 0 && r.Status == RoomStatus.Available);

                return Localize(
                    $"We have {freeStandard} Standard Rooms at 3,200 Birr, {freeDeluxe} Deluxe Rooms at 4,200 Birr, and {freeSuite} Suites at 7,200 Birr per night. Say View Rooms to browse them.",
                    $"አሁን {freeStandard} መደበኛ ክፍሎች በ3,200 ብር፣ {freeDeluxe} ዲላክስ ክፍሎች በ4,200 ብር፣ እና {freeSuite} ስዊት ክፍሎች በ7,200 ብር አሉ። ለማየት ቪው ሩምስ ይበሉ።",
                    $"Ahun {freeStandard} Standard kifloch be 3,200 Birr, {freeDeluxe} Deluxe kifloch be 4,200 Birr, ena {freeSuite} Suite kifloch be 7,200 Birr allu. Lemayet View Rooms yibelu.");
            }

            if (q.Contains("book") || q.Contains("reserve") || q.Contains("reservation") || q.Contains("ቦታ"))
            {
                return Localize(
                    "To book a room, say Book Now or View Rooms, choose your check-in and check-out dates, select your services, enter your name and phone number, and confirm your booking.",
                    "ክፍል ለማስያዝ ቡክ ናው ወይም ቪው ሩምስ ይበሉ፣ ቀኖችንና አገልግሎቶችን ይምረጡ፣ ስምዎን እና ስልክዎን ያስገቡ እና ያረጋግጡ።",
                    "Kifil lemasyaz Book Now weyim View Rooms yibelu, kenochin ena agelgelotochin yimretu, simiwon ena silkiwon yasgebu ena yaregagitu.");
            }

            if (q.Contains("pay") || q.Contains("payment") || q.Contains("cbe") || q.Contains("telebirr") || q.Contains("cash"))
            {
                return Localize(
                    "We accept Commercial Bank of Ethiopia transfer, Telebirr mobile payment, and cash on arrival at the front desk.",
                    "ክፍያ በኢትዮጵያ ንግድ ባንክ፣ በቴሌብር ወይም ሲደርሱ በጥሬ ገንዘብ እንቀበላለን።",
                    "Kifiya be Ethiopia Nigd Bank, be Telebirr, weyim sidersu be tire genzeb enikebelalen.");
            }

            if (q.Contains("phone") || q.Contains("email") || q.Contains("contact") || q.Contains("call"))
            {
                return Localize(
                    "You can contact DB Hotel by phone at plus 251 91 234 5678, or by email at DB@hotel.com.",
                    "ዲቢ ሆቴልን በስልክ ቁጥር +251 91 234 5678 ወይም በኢሜይል DB@hotel.com ማግኘት ይችላሉ።",
                    "D B Hotelin be silk kutir plus 251 91 234 5678 weyim be email D B at hotel dot com magnyet yichilalu.");
            }

            if (q.Contains("help") || q.Contains("what can i ask") || q.Contains("selam") || q.Contains("erdata") || q.Contains("እርዳታ"))
            {
                return Localize(
                    "You can ask me where the hotel is, what services are available, room prices and availability, how to book, payment methods, or contact details. Say Switch to Amharic anytime.",
                    "ሆቴሉ የት እንደሚገኝ፣ ስለ አገልግሎቶች፣ ስለ ክፍል ዋጋ፣ ስለ ቦታ ማስያዝ፣ ወይም ስለ ክፍያ መጠየቅ ይችላሉ።",
                    "Selam! Hotelu yet endemigeny, sile agelgelotoch, sile kifil waga, sile bota masyaz, weyim sile kifiya meteyek yichilalu.");
            }

            return null;
        }

        private static string DescribeSingleService(string serviceName)
        {
            var svc = DataStore.Services.FirstOrDefault(s => s.Name.Equals(serviceName, StringComparison.OrdinalIgnoreCase));
            if (svc == null)
                return Localize($"{serviceName} information is currently unavailable.", $"{serviceName} መረጃ የለም።", $"{serviceName} mereja yelem.");

            if (!svc.IsAvailable)
                return Localize($"{svc.Name} is currently unavailable.", $"{svc.Name} አሁን አይገኝም።", $"{svc.Name} ahun ayigenyim.");

            return Localize(
                $"Yes, {svc.Name} is available for {svc.Price:N0} Birr.",
                $"አዎ፣ {svc.Name} በ {svc.Price:N0} ብር ይገኛል።",
                $"Awo, {svc.Name} be {svc.Price:N0} Birr yigenyal.");
        }

        public static void Speak(string text)
        {
            SpeakRaw(text);
        }

        private static void SpeakRaw(string text)
        {
            if (!IsEnabled || string.IsNullOrWhiteSpace(text))
                return;

            _panel?.SetReplyText(text);

            try
            {
                if (CurrentLanguage == VoiceLanguage.Amharic && _hasNativeAmharicVoice)
                {
                    _synth.SelectVoice(_amharicVoiceName);
                }
                else if (!string.IsNullOrEmpty(_englishVoiceName))
                {
                    _synth.SelectVoice(_englishVoiceName);
                }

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
                _lastSpokeEndedUtc = DateTime.UtcNow;
            }
            catch
            {
                // Ignore audio output errors.
            }
        }

        public static VoiceLanguage SetLanguage(VoiceLanguage language)
        {
            CurrentLanguage = language;
            if (IsEnabled)
            {
                InitializeRecognizer();
                string confirmation = Localize(
                    "Voice language set to English. You can ask questions in English.",
                    "የድምጽ ቋንቋ ወደ አማርኛ ተቀይሯል። ጥያቄዎን በአማርኛ መጠየቅ ይችላሉ።",
                    "Ye dimts quanqua wede Amharic tekeyirwal. Tiyakewon be Amharic weyim be English meteyek yichilalu.");
                SpeakRaw(confirmation);
            }

            LanguageChanged?.Invoke(CurrentLanguage);
            return CurrentLanguage;
        }

        public static VoiceLanguage ToggleLanguage()
        {
            return SetLanguage(CurrentLanguage == VoiceLanguage.English ? VoiceLanguage.Amharic : VoiceLanguage.English);
        }

        private static void EnsurePanelVisible()
        {
            if (_panel == null || _panel.IsDisposed)
            {
                _panel = new VoiceAssistantPanel();
            }

            if (!_panel.Visible)
            {
                _panel.Show(Form.ActiveForm);
            }
            _panel.SetStatus(LastRecognitionStatus);
        }

        private static void HidePanel()
        {
            if (_panel != null && !_panel.IsDisposed && _panel.Visible)
            {
                _panel.Hide();
            }
        }

        public static bool Toggle()
        {
            IsEnabled = !IsEnabled;
            if (IsEnabled)
            {
                EnsurePanelVisible();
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
                        _panel?.SetStatus(LastRecognitionStatus);
                    }
                    catch
                    {
                        IsVoiceRecognitionAvailable = false;
                    }
                }

                string micNotice = IsVoiceRecognitionAvailable
                    ? Localize(
                        "Voice assistance enabled. I am listening. Ask a question or press F1 to hear this page.",
                        "የድምጽ እገዛ ተከፍቷል። እያዳመጥኩ ነው። ጥያቄ ይጠይቁ ወይም F1 ይጫኑ።",
                        "Ye dimts egeza tekefitwal. Eyadametku new. Tiyake yiteyiku weyim F1 yichanu.")
                    : Localize(
                        "Voice assistance enabled. Microphone is unavailable on this device, so you can type your question in the assistant box or press F1.",
                        "የድምጽ እገዛ ተከፍቷል። ማይክሮፎን አልተገኘም። ጥያቄዎን በሳጥኑ ውስጥ መጻፍ ይችላሉ።",
                        "Ye dimts egeza tekefitwal. Microphone altegenyem. Tiyakewon be satinu wust metsaf yichilalu.");
                SpeakRaw(micNotice);
            }
            else
            {
                Stop();
                HidePanel();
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
                    SpeakRaw(pageSummaryProvider?.Invoke());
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
                else if (e.Control && e.KeyCode == Keys.L)
                {
                    e.Handled = true;
                    ToggleLanguage();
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
                        _activeCommands["read page"] = () => SpeakRaw(_currentPageSummaryProvider?.Invoke());
                    }
                    if (!_activeCommands.ContainsKey("read services"))
                    {
                        _activeCommands["read services"] = () => SpeakRaw(GetServicesSummary());
                    }
                }
            }

            form.Activated += (s, e) => ActivateContext();
            form.Shown += (s, e) =>
            {
                ActivateContext();
                SpeakRaw(pageSummaryProvider?.Invoke());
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

            // Speak on keyboard focus (Tab) so moving the mouse doesn't interrupt microphone listening
            control.GotFocus += (s, e) => SpeakRaw(speechProvider?.Invoke());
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
            btn.GotFocus += (s, e) => SpeakRaw(IsEnabled ? "Voice assistance is on. Press Enter to mute." : "Voice assistance is off. Press Enter to enable.");

            btn.Resize += (s, e) => ApplyRoundedRegion(btn, 10);
            ApplyRoundedRegion(btn, 10);

            return btn;
        }

        public static Button CreateLanguageToggleButton()
        {
            Button btn = new Button
            {
                Text = CurrentLanguage == VoiceLanguage.English ? "Lang: EN" : "ቋንቋ: አማ",
                BackColor = Color.FromArgb(185, 123, 46),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                Size = new Size(84, 32),
                Cursor = Cursors.Hand,
                AccessibleName = "Voice Language",
                AccessibleDescription = "Switch voice language between English and Amharic. Shortcut Control L."
            };
            btn.FlatAppearance.BorderSize = 0;

            void RefreshLang(VoiceLanguage lang)
            {
                if (btn.IsDisposed) return;
                if (btn.InvokeRequired)
                {
                    btn.BeginInvoke(new Action(() => RefreshLang(lang)));
                    return;
                }
                btn.Text = lang == VoiceLanguage.English ? "Lang: EN" : "ቋንቋ: አማ";
            }

            LanguageChanged += RefreshLang;
            btn.Disposed += (s, e) => LanguageChanged -= RefreshLang;
            btn.Click += (s, e) => ToggleLanguage();
            btn.GotFocus += (s, e) => SpeakRaw(Localize(
                $"Current voice language is {CurrentLanguage}. Press Enter to switch.",
                "የአሁኑ ቋንቋ አማርኛ ነው። ለመቀየር Enter ይጫኑ።",
                "Ye ahunu quanqua Amharic new. Lemekeyer Enter yichanu."));

            btn.Resize += (s, e) => ApplyRoundedRegion(btn, 10);
            ApplyRoundedRegion(btn, 10);

            return btn;
        }

        public static string GetServicesSummary()
        {
            if (CurrentLanguage == VoiceLanguage.Amharic)
            {
                if (_hasNativeAmharicVoice)
                {
                    var partsAm = DataStore.Services.Select(s =>
                        s.IsAvailable ? $"{s.Name} {s.Price:N0} ብር" : $"{s.Name} አይገኝም");
                    return "የሆቴል አገልግሎቶች: " + string.Join("፣ ", partsAm) + "።";
                }
                else
                {
                    var partsPh = DataStore.Services.Select(s =>
                        s.IsAvailable ? $"{s.Name} be {s.Price:N0} Birr" : $"{s.Name} ayigenyim");
                    return "Ye hotel agelgelotoch: " + string.Join(", ", partsPh) + ".";
                }
            }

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

        private class VoiceAssistantPanel : Form
        {
            private readonly Label lblStatus;
            private readonly ProgressBar barAudio;
            private readonly Label lblHeard;
            private readonly Label lblReply;
            private readonly TextBox txtAsk;
            private readonly Button btnAsk;

            public VoiceAssistantPanel()
            {
                Text = "DB Hotel Voice Assistant";
                FormBorderStyle = FormBorderStyle.FixedToolWindow;
                ShowInTaskbar = false;
                TopMost = true;
                StartPosition = FormStartPosition.Manual;
                ClientSize = new Size(370, 235);
                BackColor = Color.FromArgb(247, 243, 240);

                var area = Screen.PrimaryScreen.WorkingArea;
                Location = new Point(area.Right - Width - 20, area.Bottom - Height - 20);

                lblStatus = new Label
                {
                    Text = "Initializing microphone...",
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(122, 31, 62),
                    Location = new Point(12, 10),
                    Size = new Size(235, 20)
                };

                barAudio = new ProgressBar
                {
                    Location = new Point(252, 11),
                    Size = new Size(105, 16),
                    Minimum = 0,
                    Maximum = 100
                };

                lblHeard = new Label
                {
                    Text = "Heard: (waiting for your voice...)",
                    Font = new Font("Segoe UI", 8.5F, FontStyle.Italic),
                    ForeColor = Color.FromArgb(80, 70, 72),
                    Location = new Point(12, 36),
                    Size = new Size(345, 34)
                };

                lblReply = new Label
                {
                    Text = "Ask about rooms, prices, services, booking, or hotel location.",
                    Font = new Font("Segoe UI", 9F),
                    ForeColor = Color.FromArgb(45, 35, 38),
                    BackColor = Color.White,
                    Padding = new Padding(8),
                    Location = new Point(12, 74),
                    Size = new Size(345, 108)
                };

                txtAsk = new TextBox
                {
                    Location = new Point(12, 192),
                    Size = new Size(270, 26),
                    Font = new Font("Segoe UI", 9.5F)
                };

                btnAsk = new Button
                {
                    Text = "Ask",
                    Location = new Point(288, 190),
                    Size = new Size(69, 28),
                    BackColor = Color.FromArgb(122, 31, 62),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Georgia", 9F, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                btnAsk.FlatAppearance.BorderSize = 0;

                btnAsk.Click += (s, e) => SubmitTextQuestion();
                AcceptButton = btnAsk;

                Controls.AddRange(new Control[] { lblStatus, barAudio, lblHeard, lblReply, txtAsk, btnAsk });
            }

            private void SubmitTextQuestion()
            {
                string q = txtAsk.Text.Trim();
                if (string.IsNullOrEmpty(q)) return;
                txtAsk.Clear();
                ProcessRecognizedText(q);
            }

            public void UpdateAudioLevel(int level)
            {
                if (IsDisposed) return;
                barAudio.Value = Math.Max(0, Math.Min(100, level));
            }

            public void SetStatus(string status)
            {
                if (IsDisposed) return;
                lblStatus.Text = status;
            }

            public void SetHeardText(string text)
            {
                if (IsDisposed) return;
                lblHeard.Text = $"Heard: \"{text}\"";
            }

            public void SetReplyText(string text)
            {
                if (IsDisposed) return;
                lblReply.Text = text;
            }

            protected override void OnFormClosing(FormClosingEventArgs e)
            {
                if (e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    Hide();
                    return;
                }
                base.OnFormClosing(e);
            }
        }
    }
}
