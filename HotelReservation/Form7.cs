using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using GMap.NET;
using GMap.NET.MapProviders;
using GMap.NET.WindowsForms;
using GMap.NET.WindowsForms.Markers;

namespace HotelReservation
{
    public partial class Form7 : Form
    {
        private static readonly PointLatLng HotelLocation = new PointLatLng(9.6572, 39.5206); // Debre Berhan University, Ethiopia
        private const string HotelName = "DB Hotel";
        private const string HotelAddress = "Debre Berhan University, Ethiopia";

        private static readonly Dictionary<string, PointLatLng> KnownLocations =
            new Dictionary<string, PointLatLng>(StringComparer.OrdinalIgnoreCase)
            {
                { "Addis Ababa", new PointLatLng(9.0320, 38.7469) },
                { "Bole International Airport", new PointLatLng(8.9779, 38.7993) },
                { "Debre Berhan Town Center", new PointLatLng(9.6795, 39.5326) },
                { "Debre Sina", new PointLatLng(9.8492, 39.7603) },
                { "Shewa Robit", new PointLatLng(10.0056, 39.8986) },
                { "Adama", new PointLatLng(8.5400, 39.2700) },
                { "Bahir Dar", new PointLatLng(11.5742, 37.3614) },
                { "Hawassa", new PointLatLng(7.0621, 38.4763) },
                { "Gondar", new PointLatLng(12.6030, 37.4521) },
                { "Mekelle", new PointLatLng(13.4967, 39.4753) },
                { "Dire Dawa", new PointLatLng(9.6009, 41.8501) }
            };

        private Label lblDashboard;
        private Label lblViewLocation;
        private Button btnBookNow;
        private Button btnVoiceAssist;
        private Button btnVoiceLanguage;

        private Panel sidePanel;
        private ComboBox cmbOrigin;
        private Button btnFindRoute;
        private Button btnUseMyLocation;
        private Button btnCenterHotel;
        private Button btnOpenGoogleMaps;
        private Button btnZoomIn;
        private Button btnZoomOut;
        private Label lblRouteResult;
        private Label lblStatus;

        private GMapOverlay markersOverlay;
        private GMapOverlay routesOverlay;
        private PointLatLng? currentOrigin;

        public Form7()
        {
            InitializeComponent();
            this.AutoSize = false;
            this.AutoScroll = false;
            this.WindowState = FormWindowState.Maximized;
            this.Text = "DB Hotel - Location & Directions";
            this.BackColor = Color.FromArgb(247, 243, 240);

            SetupHeaderNavigation();
            SetupMapWorkspace();
            SetupDirectionsPanel();
            InitializeMap();
            SetupVoiceAssistance();
            ArrangeLayout();

            this.Resize += (s, e) => ArrangeLayout();
        }

        private void SetupHeaderNavigation()
        {
            label5.Cursor = Cursors.Hand;
            label6.Cursor = Cursors.Hand;
            label7.Cursor = Cursors.Hand;

            // Highlight "View Location" as active in header
            lblViewLocation = new Label
            {
                Text = "View Location",
                Font = new Font("Georgia", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(122, 31, 62),
                AutoSize = true,
                Cursor = Cursors.Hand
            };

            label5.ForeColor = Color.FromArgb(61, 42, 48);

            lblDashboard = new Label
            {
                Text = "Dashboard",
                Font = new Font("Georgia", 10F, FontStyle.Regular),
                ForeColor = Color.FromArgb(61, 42, 48),
                AutoSize = true,
                Cursor = Cursors.Hand
            };

            btnBookNow = new Button
            {
                Text = "Book Now",
                BackColor = Color.FromArgb(247, 227, 200),
                ForeColor = Color.FromArgb(61, 42, 48),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Georgia", 10.5F, FontStyle.Bold),
                Size = new Size(140, 52),
                Cursor = Cursors.Hand
            };
            btnBookNow.FlatAppearance.BorderSize = 0;
            ApplyRoundedRegion(btnBookNow, 16);

            groupBox2.Controls.Add(lblViewLocation);
            groupBox2.Controls.Add(lblDashboard);
            groupBox2.Controls.Add(btnBookNow);

            btnVoiceAssist = VoiceAssistant.CreateVoiceToggleButton();
            groupBox2.Controls.Add(btnVoiceAssist);

            btnVoiceLanguage = VoiceAssistant.CreateLanguageToggleButton();
            groupBox2.Controls.Add(btnVoiceLanguage);

            label5.Click += (s, e) => NavigateToHome();
            label7.Click += (s, e) => OpenForm(new Form2());
            label6.Click += (s, e) => OpenForm(new Form3());
            btnBookNow.Click += (s, e) => OpenForm(new Form3());
            lblDashboard.Click += (s, e) => AdminLoginForm.OpenDashboard(this);
        }

        private void SetupVoiceAssistance()
        {
            VoiceAssistant.AttachSpeech(cmbOrigin, "Your Current Location", () => $"Starting location box. Currently set to {cmbOrigin.Text}.");
            VoiceAssistant.AttachSpeech(btnFindRoute, "Show Route and Distance", "Show Route and Distance from your selected location to DB Hotel.");
            VoiceAssistant.AttachSpeech(btnUseMyLocation, "Detect My Location", "Detect my current location automatically.");
            VoiceAssistant.AttachSpeech(btnCenterHotel, "Center on DB Hotel", "Center map on DB Hotel at Debre Berhan University.");
            VoiceAssistant.AttachSpeech(btnZoomIn, "Zoom In", "Zoom in on the map.");
            VoiceAssistant.AttachSpeech(btnZoomOut, "Zoom Out", "Zoom out on the map.");
            VoiceAssistant.AttachSpeech(btnOpenGoogleMaps, "Open Directions in Google Maps", "Open turn-by-turn directions in Google Maps in your browser.");
            VoiceAssistant.AttachSpeech(label5, "Home", "Return to Home page.");
            VoiceAssistant.AttachSpeech(label7, "Rooms and Suites", "Browse Rooms and Suites.");
            VoiceAssistant.AttachSpeech(label6, "Services", "Reservation and Services page.");
            VoiceAssistant.AttachSpeech(lblViewLocation, "View Location", "View Location page.");
            VoiceAssistant.AttachSpeech(btnBookNow, "Book Now", "Book Now. Open reservation page.");
            VoiceAssistant.AttachSpeech(lblDashboard, "Dashboard", "Admin Dashboard.");

            var commands = new Dictionary<string, Action>(StringComparer.OrdinalIgnoreCase)
            {
                { "go home", NavigateToHome },
                { "view rooms", () => OpenForm(new Form2()) },
                { "book now", () => OpenForm(new Form3()) },
                { "show route", () => BtnFindRoute_Click(this, EventArgs.Empty) },
                { "detect my location", async () => await DetectCurrentLocationAsync() },
                { "center on hotel", CenterOnHotel }
            };

            VoiceAssistant.RegisterPage(
                this,
                () => $"Location and Directions page. DB Hotel is located at {HotelAddress}. Phone plus 251 91 234 5678. Select your city or say Detect My Location or Show Route to hear the distance and travel time.",
                commands);
        }

        private void SetupMapWorkspace()
        {
            if (gMapControl1 != null)
            {
                gMapControl1.Visible = false;
            }

            groupBox3.Dock = DockStyle.Fill;
            groupBox3.Text = "";
            groupBox3.Padding = new Padding(16);
            groupBox3.BringToFront();

            gMapControl2.Dock = DockStyle.Fill;
            gMapControl2.BringToFront();
        }

        private void SetupDirectionsPanel()
        {
            sidePanel = new Panel
            {
                Dock = DockStyle.Left,
                Width = 350,
                BackColor = Color.White,
                Padding = new Padding(20)
            };

            Label lblTitle = new Label
            {
                Text = "Find DB Hotel",
                Font = new Font("Georgia", 18F, FontStyle.Bold | FontStyle.Italic),
                ForeColor = Color.FromArgb(61, 42, 48),
                Location = new Point(20, 20),
                AutoSize = true
            };

            Label lblHotelInfo = new Label
            {
                Text = $"{HotelAddress}\nPhone: +251 91 234 5678\nEmail: DB@hotel.com",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(95, 80, 84),
                Location = new Point(22, 58),
                Size = new Size(305, 62)
            };

            Panel divider = new Panel
            {
                BackColor = Color.FromArgb(235, 225, 220),
                Location = new Point(20, 128),
                Size = new Size(310, 2)
            };

            Label lblPrompt = new Label
            {
                Text = "Your Current Location / City:",
                Font = new Font("Georgia", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(61, 42, 48),
                Location = new Point(20, 146),
                AutoSize = true
            };

            cmbOrigin = new ComboBox
            {
                Font = new Font("Segoe UI", 10F),
                Location = new Point(20, 174),
                Size = new Size(310, 28),
                DropDownStyle = ComboBoxStyle.DropDown
            };
            foreach (string place in KnownLocations.Keys)
            {
                cmbOrigin.Items.Add(place);
            }
            cmbOrigin.Text = "Addis Ababa";

            Label lblHint = new Label
            {
                Text = "Pick a city, type an address, or enter lat, lng",
                Font = new Font("Segoe UI", 8.2F, FontStyle.Italic),
                ForeColor = Color.FromArgb(120, 105, 108),
                Location = new Point(20, 206),
                AutoSize = true
            };

            btnFindRoute = CreateActionButton("Show Route && Distance", Color.FromArgb(122, 31, 62), Color.White, new Point(20, 236), new Size(310, 42));
            btnFindRoute.Click += BtnFindRoute_Click;

            btnUseMyLocation = CreateActionButton("Detect My Location", Color.FromArgb(247, 227, 200), Color.FromArgb(61, 42, 48), new Point(20, 288), new Size(310, 38));
            btnUseMyLocation.Click += async (s, e) => await DetectCurrentLocationAsync();

            btnCenterHotel = CreateActionButton("Center on DB Hotel", Color.FromArgb(185, 123, 46), Color.White, new Point(20, 336), new Size(180, 38));
            btnCenterHotel.Click += (s, e) => CenterOnHotel();

            btnZoomIn = CreateActionButton("+", Color.FromArgb(61, 42, 48), Color.White, new Point(210, 336), new Size(55, 38));
            btnZoomIn.Click += (s, e) =>
            {
                if (gMapControl2.Zoom < gMapControl2.MaxZoom)
                    gMapControl2.Zoom += 1;
            };

            btnZoomOut = CreateActionButton("-", Color.FromArgb(61, 42, 48), Color.White, new Point(275, 336), new Size(55, 38));
            btnZoomOut.Click += (s, e) =>
            {
                if (gMapControl2.Zoom > gMapControl2.MinZoom)
                    gMapControl2.Zoom -= 1;
            };

            btnOpenGoogleMaps = CreateActionButton("Open Directions in Google Maps", Color.FromArgb(34, 110, 75), Color.White, new Point(20, 384), new Size(310, 38));
            btnOpenGoogleMaps.Click += BtnOpenGoogleMaps_Click;

            lblRouteResult = new Label
            {
                Text = "Select your starting location and click 'Show Route && Distance' to see how far you are from DB Hotel.",
                Font = new Font("Segoe UI", 9.5F),
                ForeColor = Color.FromArgb(61, 42, 48),
                BackColor = Color.FromArgb(247, 243, 240),
                Location = new Point(20, 438),
                Size = new Size(310, 125),
                Padding = new Padding(12)
            };

            lblStatus = new Label
            {
                Text = $"Hotel Coordinates: {HotelLocation.Lat:F4}, {HotelLocation.Lng:F4}",
                Font = new Font("Segoe UI", 8.5F),
                ForeColor = Color.FromArgb(110, 95, 98),
                Location = new Point(20, 576),
                Size = new Size(310, 40)
            };

            sidePanel.Controls.AddRange(new Control[]
            {
                lblTitle, lblHotelInfo, divider, lblPrompt, cmbOrigin, lblHint,
                btnFindRoute, btnUseMyLocation, btnCenterHotel, btnZoomIn, btnZoomOut,
                btnOpenGoogleMaps, lblRouteResult, lblStatus
            });

            groupBox3.Controls.Add(sidePanel);
            gMapControl2.BringToFront();
        }

        private Button CreateActionButton(string text, Color backColor, Color foreColor, Point location, Size size)
        {
            Button btn = new Button
            {
                Text = text,
                BackColor = backColor,
                ForeColor = foreColor,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Georgia", 9.5F, FontStyle.Bold),
                Location = location,
                Size = size,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            ApplyRoundedRegion(btn, 10);
            return btn;
        }

        private void InitializeMap()
        {
            try
            {
                GMapProvider.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) HotelReservation/1.0";
                GMaps.Instance.Mode = AccessMode.ServerAndCache;
                gMapControl2.MapProvider = GMapProviders.GoogleMap;
                gMapControl2.MinZoom = 2;
                gMapControl2.MaxZoom = 18;
                gMapControl2.Zoom = 15;
                gMapControl2.Position = HotelLocation;
                gMapControl2.ShowCenter = false;
                gMapControl2.DragButton = MouseButtons.Left;
                gMapControl2.MarkersEnabled = true;
                gMapControl2.RoutesEnabled = true;

                markersOverlay = new GMapOverlay("markers");
                routesOverlay = new GMapOverlay("routes");
                gMapControl2.Overlays.Add(routesOverlay);
                gMapControl2.Overlays.Add(markersOverlay);

                AddHotelMarker();
            }
            catch (Exception ex)
            {
                lblStatus.Text = $"Map initialization notice: {ex.Message}";
            }
        }

        private void AddHotelMarker()
        {
            markersOverlay.Markers.Clear();
            var hotelMarker = new GMarkerGoogle(HotelLocation, GMarkerGoogleType.red_dot)
            {
                ToolTipText = $"{HotelName}\n{HotelAddress}\n+251 91 234 5678",
                ToolTipMode = MarkerTooltipMode.Always
            };
            markersOverlay.Markers.Add(hotelMarker);
        }

        private void CenterOnHotel()
        {
            gMapControl2.Position = HotelLocation;
            gMapControl2.Zoom = 15;
            lblStatus.Text = $"Centered on {HotelName} ({HotelAddress}).";
            VoiceAssistant.Speak($"Centered map on {HotelName} at {HotelAddress}.");
        }

        private void BtnFindRoute_Click(object sender, EventArgs e)
        {
            string query = cmbOrigin.Text.Trim();
            if (string.IsNullOrWhiteSpace(query))
            {
                MessageBox.Show("Please enter or select your current location.", "Location Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
                cmbOrigin.Focus();
                return;
            }

            if (TryResolveLocation(query, out PointLatLng originPoint, out string resolvedLabel))
            {
                ShowOriginAndRoute(originPoint, resolvedLabel);
            }
            else
            {
                MessageBox.Show(
                    "Could not find that location. Try a city name (e.g., Addis Ababa, Debre Sina), or enter latitude, longitude (e.g., 9.0320, 38.7469).",
                    "Location Not Found",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }

        private bool TryResolveLocation(string input, out PointLatLng point, out string label)
        {
            // 1. Check built-in Ethiopian locations first
            if (KnownLocations.TryGetValue(input, out point))
            {
                label = input;
                return true;
            }

            // 2. Check "lat, lng" coordinate input
            string[] parts = input.Split(',');
            if (parts.Length == 2 &&
                double.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double lat) &&
                double.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double lng) &&
                lat >= -90 && lat <= 90 && lng >= -180 && lng <= 180)
            {
                point = new PointLatLng(lat, lng);
                label = $"{lat:F4}, {lng:F4}";
                return true;
            }

            // 3. Try GMap.NET geocoder
            try
            {
                GeoCoderStatusCode status;
                PointLatLng? geocoded = GMapProviders.GoogleMap.GetPoint(input, out status);
                if (status == GeoCoderStatusCode.G_GEO_SUCCESS && geocoded.HasValue)
                {
                    point = geocoded.Value;
                    label = input;
                    return true;
                }
            }
            catch
            {
                // Geocoder may fail offline or when rate-limited; handled by returning false below.
            }

            point = PointLatLng.Empty;
            label = string.Empty;
            return false;
        }

        private void ShowOriginAndRoute(PointLatLng originPoint, string originLabel)
        {
            currentOrigin = originPoint;

            AddHotelMarker();
            var originMarker = new GMarkerGoogle(originPoint, GMarkerGoogleType.blue_dot)
            {
                ToolTipText = $"Your Location: {originLabel}",
                ToolTipMode = MarkerTooltipMode.Always
            };
            markersOverlay.Markers.Add(originMarker);

            routesOverlay.Routes.Clear();
            var route = new GMapRoute(new List<PointLatLng> { originPoint, HotelLocation }, "RouteToHotel")
            {
                Stroke = new Pen(Color.FromArgb(122, 31, 62), 3.5f)
            };
            routesOverlay.Routes.Add(route);

            gMapControl2.ZoomAndCenterMarkers("markers");
            if (gMapControl2.Zoom > 15)
            {
                gMapControl2.Zoom = 15;
            }

            double straightKm = CalculateDistanceKm(originPoint, HotelLocation);
            double estimatedRoadKm = straightKm * 1.25;
            double estimatedHours = estimatedRoadKm / 55.0;
            int totalMinutes = (int)Math.Round(estimatedHours * 60);
            string timeText = totalMinutes >= 60
                ? $"{totalMinutes / 60} hr {totalMinutes % 60} min"
                : $"{Math.Max(1, totalMinutes)} min";

            lblRouteResult.Text =
                $"From: {originLabel}\n" +
                $"To: {HotelName} ({HotelAddress})\n\n" +
                $"Direct Distance: {straightKm:F1} km\n" +
                $"Est. Driving Distance: ~{estimatedRoadKm:F1} km\n" +
                $"Est. Travel Time: ~{timeText}";

            lblStatus.Text = $"Showing route from {originLabel} to {HotelName}.";
            VoiceAssistant.Speak(
                $"Route from {originLabel} to {HotelName} at {HotelAddress}. " +
                $"Direct distance is {straightKm:F1} kilometers. " +
                $"Estimated driving distance is {estimatedRoadKm:F1} kilometers. " +
                $"Estimated travel time is {timeText}.");
        }

        private async Task DetectCurrentLocationAsync()
        {
            btnUseMyLocation.Enabled = false;
            btnUseMyLocation.Text = "Detecting...";
            lblStatus.Text = "Looking up your approximate location...";

            try
            {
                using (HttpClient client = new HttpClient { Timeout = TimeSpan.FromSeconds(4) })
                {
                    string json = await client.GetStringAsync("http://ip-api.com/json/");
                    var latMatch = Regex.Match(json, "\"lat\"\\s*:\\s*(-?\\d+(?:\\.\\d+)?)");
                    var lonMatch = Regex.Match(json, "\"lon\"\\s*:\\s*(-?\\d+(?:\\.\\d+)?)");
                    var cityMatch = Regex.Match(json, "\"city\"\\s*:\\s*\"([^\"]+)\"");

                    if (latMatch.Success && lonMatch.Success &&
                        double.TryParse(latMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double lat) &&
                        double.TryParse(lonMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double lng))
                    {
                        string city = cityMatch.Success ? cityMatch.Groups[1].Value : $"{lat:F4}, {lng:F4}";
                        cmbOrigin.Text = city;
                        ShowOriginAndRoute(new PointLatLng(lat, lng), city);
                        return;
                    }
                }
            }
            catch
            {
                // Network unavailable or blocked; fall back to manual selection.
            }
            finally
            {
                btnUseMyLocation.Enabled = true;
                btnUseMyLocation.Text = "Detect My Location";
            }

            lblStatus.Text = "Could not auto-detect location. Please select or type your city above.";
            MessageBox.Show(
                "Automatic location detection requires an internet connection. Please select or type your city or coordinates in the box above.",
                "Location Detection Unavailable",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void BtnOpenGoogleMaps_Click(object sender, EventArgs e)
        {
            string destination = $"{HotelLocation.Lat.ToString(CultureInfo.InvariantCulture)},{HotelLocation.Lng.ToString(CultureInfo.InvariantCulture)}";
            string url = $"https://www.google.com/maps/dir/?api=1&destination={destination}";

            if (currentOrigin.HasValue)
            {
                string origin = $"{currentOrigin.Value.Lat.ToString(CultureInfo.InvariantCulture)},{currentOrigin.Value.Lng.ToString(CultureInfo.InvariantCulture)}";
                url += $"&origin={origin}";
            }

            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Unable to open browser: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private static double CalculateDistanceKm(PointLatLng p1, PointLatLng p2)
        {
            const double earthRadiusKm = 6371.0;
            double dLat = DegreesToRadians(p2.Lat - p1.Lat);
            double dLon = DegreesToRadians(p2.Lng - p1.Lng);

            double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                       Math.Cos(DegreesToRadians(p1.Lat)) * Math.Cos(DegreesToRadians(p2.Lat)) *
                       Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return earthRadiusKm * c;
        }

        private static double DegreesToRadians(double deg) => deg * Math.PI / 180.0;

        private void ArrangeLayout()
        {
            int rightMargin = groupBox2.ClientSize.Width - 40;
            int headerCenterY = Math.Max(20, (groupBox2.ClientSize.Height - label5.Height) / 2);

            btnBookNow.Left = rightMargin - btnBookNow.Width;
            btnBookNow.Top = Math.Max(16, (groupBox2.ClientSize.Height - btnBookNow.Height) / 2);

            lblDashboard.Top = headerCenterY;
            lblViewLocation.Top = headerCenterY;
            label6.Top = headerCenterY;
            label7.Top = headerCenterY;
            label5.Top = headerCenterY;

            lblDashboard.Left = btnBookNow.Left - lblDashboard.Width - 24;
            lblViewLocation.Left = lblDashboard.Left - lblViewLocation.Width - 24;
            label6.Left = lblViewLocation.Left - label6.Width - 24;
            label7.Left = label6.Left - label7.Width - 24;
            label5.Left = label7.Left - label5.Width - 24;

            if (btnVoiceAssist != null)
            {
                btnVoiceAssist.Left = label5.Left - btnVoiceAssist.Width - 20;
                btnVoiceAssist.Top = label5.Top - 6;
                if (btnVoiceLanguage != null)
                {
                    btnVoiceLanguage.Left = btnVoiceAssist.Left - btnVoiceLanguage.Width - 10;
                    btnVoiceLanguage.Top = btnVoiceAssist.Top;
                }
            }
        }

        private void NavigateToHome()
        {
            Home homeForm = null;
            foreach (Form openForm in Application.OpenForms)
            {
                if (openForm is Home)
                {
                    homeForm = (Home)openForm;
                    break;
                }
            }

            if (homeForm != null)
            {
                homeForm.Show();
                homeForm.BringToFront();
            }
            else
            {
                new Home().Show();
            }

            this.Close();
        }

        private void OpenForm(Form nextForm)
        {
            this.Hide();
            nextForm.FormClosed += (s, args) => this.Show();
            nextForm.Show();
        }

        private void ApplyRoundedRegion(Control control, int radius)
        {
            if (control == null) return;
            control.Resize += (s, e) => UpdateControlRegion(control, radius);
            UpdateControlRegion(control, radius);
        }

        private void UpdateControlRegion(Control control, int radius)
        {
            if (control.Width <= 0 || control.Height <= 0) return;

            using (GraphicsPath path = GetRoundedRectanglePath(control.ClientRectangle, radius))
            {
                control.Region = new Region(path);
            }
        }

        private GraphicsPath GetRoundedRectanglePath(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            GraphicsPath path = new GraphicsPath();

            if (radius <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            Rectangle arc = new Rectangle(bounds.Location, new Size(diameter, diameter));
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
