using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace HotelReservation
{
    public partial class Form6 : Form
    {
        private DataGridView roomsGrid;
        private DataGridView servicesGrid;
        private Button btnAddRoom;
        private Button btnRemoveRoom;
        private Button btnAddService;
        private Button btnRemoveService;

        public Form6()
        {
            InitializeComponent();
            WindowState = FormWindowState.Maximized;
            AutoScroll = false;
            Text = "Room & Service Management";
            BuildManagementTables();
        }

        private void BuildManagementTables()
        {
            groupBox3.Controls.Clear();
            groupBox3.Location = new Point(0, 115);
            groupBox3.Size = new Size(ClientSize.Width, ClientSize.Height - 115);
            groupBox3.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            Label title = new Label
            {
                Text = "Room and Service Management",
                Font = new Font("Georgia", 24f, FontStyle.Bold | FontStyle.Italic),
                ForeColor = Color.FromArgb(61, 42, 48),
                AutoSize = true,
                Location = new Point(38, 20)
            };
            Label hint = new Label
            {
                Text = "Add, remove, or edit rooms and services, then select Save Changes.",
                ForeColor = Color.FromArgb(100, 85, 88),
                AutoSize = true,
                Location = new Point(42, 62)
            };

            Label roomTitle = CreateSectionLabel("Rooms", 38, 100);
            btnAddRoom = CreateSmallButton("+ Add Room", Color.FromArgb(122, 31, 62), 130);
            btnAddRoom.Click += BtnAddRoom_Click;
            btnRemoveRoom = CreateSmallButton("Remove Room", Color.FromArgb(178, 34, 34), 140);
            btnRemoveRoom.Click += BtnRemoveRoom_Click;

            roomsGrid = CreateGrid(new Point(38, 140), new Size(850, 290));
            roomsGrid.Columns.Add("RoomNumber", "Room #");
            roomsGrid.Columns["RoomNumber"].ReadOnly = true;
            roomsGrid.Columns.Add("RoomType", "Room Type");
            roomsGrid.Columns.Add("NumberOfBeds", "Number of Beds");
            roomsGrid.Columns.Add("NightlyRate", "Nightly Price (ETB)");
            roomsGrid.Columns.Add(new DataGridViewComboBoxColumn
            {
                Name = "Status",
                HeaderText = "Status",
                DataSource = Enum.GetNames(typeof(RoomStatus))
            });

            Label serviceTitle = CreateSectionLabel("Services", 38, 452);
            btnAddService = CreateSmallButton("+ Add Service", Color.FromArgb(122, 31, 62), 140);
            btnAddService.Click += BtnAddService_Click;
            btnRemoveService = CreateSmallButton("Remove Service", Color.FromArgb(178, 34, 34), 150);
            btnRemoveService.Click += BtnRemoveService_Click;

            servicesGrid = CreateGrid(new Point(38, 492), new Size(850, 145));
            servicesGrid.Columns.Add("Name", "Service");
            servicesGrid.Columns.Add("Price", "Price (ETB)");
            servicesGrid.Columns.Add(new DataGridViewCheckBoxColumn
            {
                Name = "Available",
                HeaderText = "Available"
            });

            Button save = CreateButton("Save Changes", Color.FromArgb(122, 31, 62), new Point(38, 652), 145);
            save.Click += SaveChanges_Click;
            ApplyRoundedRegion(save, 10);

            Button close = CreateButton("Close", Color.FromArgb(185, 123, 46), new Point(198, 652), 105);
            close.Click += (s, e) => Close();
            ApplyRoundedRegion(close, 10);

            groupBox3.Controls.AddRange(new Control[]
            {
                title, hint,
                roomTitle, btnAddRoom, btnRemoveRoom, roomsGrid,
                serviceTitle, btnAddService, btnRemoveService, servicesGrid,
                save, close
            });
            groupBox3.Resize += (s, e) => ResizeManagementTables();
            ResizeManagementTables();
            LoadTables();
        }

        private Label CreateSectionLabel(string text, int x, int y)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Georgia", 16f, FontStyle.Bold | FontStyle.Italic),
                ForeColor = Color.FromArgb(122, 31, 62),
                AutoSize = true,
                Location = new Point(x, y)
            };
        }

        private Button CreateSmallButton(string text, Color color, int width)
        {
            Button button = new Button
            {
                Text = text,
                Size = new Size(width, 32),
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Georgia", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            ApplyRoundedRegion(button, 8);
            return button;
        }

        private DataGridView CreateGrid(Point location, Size size)
        {
            DataGridView grid = new DataGridView
            {
                Location = location,
                Size = size,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                EnableHeadersVisualStyles = false,
                Font = new Font("Segoe UI", 9.5f),
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(122, 31, 62);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Georgia", 9.5f, FontStyle.Bold);
            grid.ColumnHeadersHeight = 34;
            grid.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(253, 251, 250);
            return grid;
        }

        private Button CreateButton(string text, Color color, Point location, int width)
        {
            Button button = new Button
            {
                Text = text,
                Location = location,
                Size = new Size(width, 38),
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Georgia", 9f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            return button;
        }

        private void LoadTables()
        {
            DataStore.SyncFromApi();
            roomsGrid.Rows.Clear();
            servicesGrid.Rows.Clear();

            foreach (Room room in DataStore.Rooms)
            {
                int idx = roomsGrid.Rows.Add(room.RoomNumber, room.RoomType, room.NumberOfBeds, room.NightlyRate, room.Status.ToString());
                roomsGrid.Rows[idx].Tag = room;
            }

            foreach (HotelService service in DataStore.Services)
            {
                int idx = servicesGrid.Rows.Add(service.Name, service.Price, service.IsAvailable);
                servicesGrid.Rows[idx].Tag = service;
            }
        }

        private void BtnAddRoom_Click(object sender, EventArgs e)
        {
            using (var dlg = new AddRoomDialog())
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                if (DataStore.AddRoom(dlg.RoomNumber, dlg.RoomType, dlg.NightlyRate, dlg.Status, out string message, dlg.NumberOfBeds))
                {
                    LoadTables();
                    MessageBox.Show(message, "Room Added", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(message, "Could Not Add Room", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void BtnRemoveRoom_Click(object sender, EventArgs e)
        {
            if (roomsGrid.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a room row to remove.", "Select Room", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Room room = roomsGrid.SelectedRows[0].Tag as Room;
            if (room == null) return;

            DialogResult confirm = MessageBox.Show(
                $"Remove Room #{room.RoomNumber} ({room.RoomType})?",
                "Confirm Remove Room",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            if (DataStore.RemoveRoom(room, out string message))
            {
                LoadTables();
                MessageBox.Show(message, "Room Removed", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(message, "Could Not Remove Room", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnAddService_Click(object sender, EventArgs e)
        {
            using (var dlg = new AddServiceDialog())
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;

                if (DataStore.AddService(dlg.ServiceName, dlg.ServicePrice, dlg.ServiceAvailable, out string message))
                {
                    LoadTables();
                    MessageBox.Show(message, "Service Added", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(message, "Could Not Add Service", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void BtnRemoveService_Click(object sender, EventArgs e)
        {
            if (servicesGrid.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a service row to remove.", "Select Service", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            HotelService service = servicesGrid.SelectedRows[0].Tag as HotelService;
            if (service == null) return;

            DialogResult confirm = MessageBox.Show(
                $"Remove service '{service.Name}'?",
                "Confirm Remove Service",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            if (DataStore.RemoveService(service, out string message))
            {
                LoadTables();
                MessageBox.Show(message, "Service Removed", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show(message, "Could Not Remove Service", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SaveChanges_Click(object sender, EventArgs e)
        {
            roomsGrid.EndEdit();
            servicesGrid.EndEdit();

            if (!ValidateBedCounts(roomsGrid, "NumberOfBeds") || !ValidatePrices(roomsGrid, "NightlyRate") || !ValidatePrices(servicesGrid, "Price"))
                return;

            foreach (DataGridViewRow row in roomsGrid.Rows)
            {
                Room room = row.Tag as Room ?? DataStore.Rooms.FirstOrDefault(r => r.RoomNumber == Convert.ToString(row.Cells["RoomNumber"].Value));
                if (room == null) continue;
                room.RoomType = Convert.ToString(row.Cells["RoomType"].Value)?.Trim() ?? room.RoomType;
                room.NumberOfBeds = Convert.ToInt32(row.Cells["NumberOfBeds"].Value);
                room.NightlyRate = Convert.ToDecimal(row.Cells["NightlyRate"].Value);
                room.Status = (RoomStatus)Enum.Parse(typeof(RoomStatus), Convert.ToString(row.Cells["Status"].Value));
            }

            foreach (DataGridViewRow row in servicesGrid.Rows)
            {
                HotelService service = row.Tag as HotelService;
                if (service == null) continue;
                string updatedName = Convert.ToString(row.Cells["Name"].Value)?.Trim();
                if (!string.IsNullOrWhiteSpace(updatedName))
                {
                    service.Name = updatedName;
                }
                service.Price = Convert.ToDecimal(row.Cells["Price"].Value);
                service.IsAvailable = Convert.ToBoolean(row.Cells["Available"].Value);
            }

            bool savedToApi = DataStore.SaveRoomAndServiceSettings();
            string note = savedToApi
                ? "Room and service settings saved to SQL Server via API."
                : "API offline: settings saved locally in memory.";
            MessageBox.Show(note, "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private bool ValidateBedCounts(DataGridView grid, string columnName)
        {
            foreach (DataGridViewRow row in grid.Rows)
            {
                int beds;
                if (!int.TryParse(Convert.ToString(row.Cells[columnName].Value), out beds) || beds < 1)
                {
                    MessageBox.Show("Number of beds must be a whole number of at least 1.", "Invalid Bed Count", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    grid.CurrentCell = row.Cells[columnName];
                    grid.BeginEdit(true);
                    return false;
                }
            }
            return true;
        }

        private bool ValidatePrices(DataGridView grid, string columnName)
        {
            foreach (DataGridViewRow row in grid.Rows)
            {
                decimal price;
                if (!decimal.TryParse(Convert.ToString(row.Cells[columnName].Value), out price) || price < 0)
                {
                    MessageBox.Show("Prices must be valid non-negative numbers.", "Invalid Price", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    grid.CurrentCell = row.Cells[columnName];
                    grid.BeginEdit(true);
                    return false;
                }
            }
            return true;
        }

        private void ResizeManagementTables()
        {
            if (roomsGrid == null || servicesGrid == null) return;
            int width = Math.Max(600, groupBox3.ClientSize.Width - 76);
            roomsGrid.Width = width;
            servicesGrid.Width = width;

            int gridRight = roomsGrid.Left + width;
            if (btnRemoveRoom != null && btnAddRoom != null)
            {
                btnRemoveRoom.Left = gridRight - btnRemoveRoom.Width;
                btnRemoveRoom.Top = 100;
                btnAddRoom.Left = btnRemoveRoom.Left - btnAddRoom.Width - 12;
                btnAddRoom.Top = 100;
            }

            if (btnRemoveService != null && btnAddService != null)
            {
                btnRemoveService.Left = gridRight - btnRemoveService.Width;
                btnRemoveService.Top = 452;
                btnAddService.Left = btnRemoveService.Left - btnAddService.Width - 12;
                btnAddService.Top = 452;
            }
        }

        private void ApplyRoundedRegion(Control control, int radius)
        {
            if (control == null) return;
            control.Resize += (s, e) => UpdateRoundedRegion(control, radius);
            UpdateRoundedRegion(control, radius);
        }

        private void UpdateRoundedRegion(Control control, int radius)
        {
            if (control.Width <= 0 || control.Height <= 0) return;

            using (GraphicsPath path = new GraphicsPath())
            {
                int diameter = Math.Min(radius * 2, Math.Min(control.Width, control.Height));
                Rectangle bounds = new Rectangle(0, 0, control.Width - 1, control.Height - 1);
                path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
                path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
                path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
                path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
                path.CloseFigure();
                control.Region = new Region(path);
            }
        }

        private void groupBox3_Enter(object sender, EventArgs e) { }

        private class AddRoomDialog : Form
        {
            private readonly TextBox txtRoomNumber;
            private readonly ComboBox cmbRoomType;
            private readonly NumericUpDown numBeds;
            private readonly TextBox txtRate;
            private readonly ComboBox cmbStatus;

            public string RoomNumber => txtRoomNumber.Text.Trim();
            public string RoomType => cmbRoomType.Text.Trim();
            public int NumberOfBeds => (int)numBeds.Value;
            public decimal NightlyRate { get; private set; }
            public RoomStatus Status { get; private set; } = RoomStatus.Available;

            public AddRoomDialog()
            {
                Text = "Add New Room";
                StartPosition = FormStartPosition.CenterParent;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                ShowInTaskbar = false;
                ClientSize = new Size(420, 352);
                BackColor = Color.FromArgb(247, 243, 240);
                Font = new Font("Segoe UI", 9.5f);

                Label title = new Label { Text = "Add New Room", Font = new Font("Georgia", 18f, FontStyle.Bold | FontStyle.Italic), ForeColor = Color.FromArgb(61, 42, 48), AutoSize = true, Location = new Point(110, 20) };

                Label lblNum = new Label { Text = "Room #", Font = new Font("Georgia", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(61, 42, 48), AutoSize = true, Location = new Point(35, 76) };
                txtRoomNumber = new TextBox { Location = new Point(165, 72), Size = new Size(210, 26) };

                Label lblType = new Label { Text = "Room Type", Font = new Font("Georgia", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(61, 42, 48), AutoSize = true, Location = new Point(35, 118) };
                cmbRoomType = new ComboBox { Location = new Point(165, 114), Size = new Size(210, 26), DropDownStyle = ComboBoxStyle.DropDown };
                cmbRoomType.Items.AddRange(new object[] { "Standard Room", "Deluxe Room", "Family Suite", "Executive Suite", "Presidential Suite" });

                Label lblBeds = new Label { Text = "Number of Beds", Font = new Font("Georgia", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(61, 42, 48), AutoSize = true, Location = new Point(35, 160) };
                numBeds = new NumericUpDown { Location = new Point(165, 156), Size = new Size(210, 26), Minimum = 1, Maximum = 10, Value = 1 };

                cmbRoomType.SelectedIndexChanged += (s, e) =>
                {
                    numBeds.Value = DataStore.GetDefaultBedsForRoomType(cmbRoomType.Text);
                };
                cmbRoomType.SelectedIndex = 0;

                Label lblRate = new Label { Text = "Nightly Rate", Font = new Font("Georgia", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(61, 42, 48), AutoSize = true, Location = new Point(35, 202) };
                txtRate = new TextBox { Location = new Point(165, 198), Size = new Size(210, 26), Text = "3200" };

                Label lblStatus = new Label { Text = "Status", Font = new Font("Georgia", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(61, 42, 48), AutoSize = true, Location = new Point(35, 244) };
                cmbStatus = new ComboBox { Location = new Point(165, 240), Size = new Size(210, 26), DropDownStyle = ComboBoxStyle.DropDownList };
                cmbStatus.Items.AddRange(Enum.GetNames(typeof(RoomStatus)));
                cmbStatus.SelectedIndex = 0;

                Button btnSave = new Button { Text = "Add Room", Location = new Point(165, 290), Size = new Size(100, 36), BackColor = Color.FromArgb(122, 31, 62), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Georgia", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand };
                btnSave.FlatAppearance.BorderSize = 0;
                btnSave.Click += Save_Click;

                Button btnCancel = new Button { Text = "Cancel", Location = new Point(275, 290), Size = new Size(100, 36), BackColor = Color.White, ForeColor = Color.FromArgb(61, 42, 48), FlatStyle = FlatStyle.Flat, Font = new Font("Georgia", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand, DialogResult = DialogResult.Cancel };
                btnCancel.FlatAppearance.BorderColor = Color.FromArgb(185, 123, 46);

                Controls.AddRange(new Control[] { title, lblNum, txtRoomNumber, lblType, cmbRoomType, lblBeds, numBeds, lblRate, txtRate, lblStatus, cmbStatus, btnSave, btnCancel });
                AcceptButton = btnSave;
                CancelButton = btnCancel;
            }

            private void Save_Click(object sender, EventArgs e)
            {
                if (string.IsNullOrWhiteSpace(RoomNumber) || string.IsNullOrWhiteSpace(RoomType))
                {
                    MessageBox.Show("Please enter both Room # and Room Type.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!decimal.TryParse(txtRate.Text.Trim(), out decimal rate) || rate < 0)
                {
                    MessageBox.Show("Please enter a valid non-negative nightly rate.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                NightlyRate = rate;
                Status = (RoomStatus)Enum.Parse(typeof(RoomStatus), cmbStatus.SelectedItem.ToString());
                DialogResult = DialogResult.OK;
                Close();
            }
        }

        private class AddServiceDialog : Form
        {
            private readonly TextBox txtName;
            private readonly TextBox txtPrice;
            private readonly CheckBox chkAvailable;

            public string ServiceName => txtName.Text.Trim();
            public decimal ServicePrice { get; private set; }
            public bool ServiceAvailable => chkAvailable.Checked;

            public AddServiceDialog()
            {
                Text = "Add New Service";
                StartPosition = FormStartPosition.CenterParent;
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                ShowInTaskbar = false;
                ClientSize = new Size(420, 265);
                BackColor = Color.FromArgb(247, 243, 240);
                Font = new Font("Segoe UI", 9.5f);

                Label title = new Label { Text = "Add New Service", Font = new Font("Georgia", 18f, FontStyle.Bold | FontStyle.Italic), ForeColor = Color.FromArgb(61, 42, 48), AutoSize = true, Location = new Point(100, 20) };

                Label lblName = new Label { Text = "Service Name", Font = new Font("Georgia", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(61, 42, 48), AutoSize = true, Location = new Point(35, 76) };
                txtName = new TextBox { Location = new Point(165, 72), Size = new Size(210, 26) };

                Label lblPrice = new Label { Text = "Price (ETB)", Font = new Font("Georgia", 9.5f, FontStyle.Bold), ForeColor = Color.FromArgb(61, 42, 48), AutoSize = true, Location = new Point(35, 118) };
                txtPrice = new TextBox { Location = new Point(165, 114), Size = new Size(210, 26), Text = "500" };

                chkAvailable = new CheckBox { Text = "Available for booking", Checked = true, AutoSize = true, Location = new Point(165, 156), ForeColor = Color.FromArgb(61, 42, 48), Font = new Font("Georgia", 9.5f) };

                Button btnSave = new Button { Text = "Add Service", Location = new Point(165, 200), Size = new Size(105, 36), BackColor = Color.FromArgb(122, 31, 62), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Georgia", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand };
                btnSave.FlatAppearance.BorderSize = 0;
                btnSave.Click += Save_Click;

                Button btnCancel = new Button { Text = "Cancel", Location = new Point(280, 200), Size = new Size(95, 36), BackColor = Color.White, ForeColor = Color.FromArgb(61, 42, 48), FlatStyle = FlatStyle.Flat, Font = new Font("Georgia", 9.5f, FontStyle.Bold), Cursor = Cursors.Hand, DialogResult = DialogResult.Cancel };
                btnCancel.FlatAppearance.BorderColor = Color.FromArgb(185, 123, 46);

                Controls.AddRange(new Control[] { title, lblName, txtName, lblPrice, txtPrice, chkAvailable, btnSave, btnCancel });
                AcceptButton = btnSave;
                CancelButton = btnCancel;
            }

            private void Save_Click(object sender, EventArgs e)
            {
                if (string.IsNullOrWhiteSpace(ServiceName))
                {
                    MessageBox.Show("Please enter a service name.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!decimal.TryParse(txtPrice.Text.Trim(), out decimal price) || price < 0)
                {
                    MessageBox.Show("Please enter a valid non-negative price.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                ServicePrice = price;
                DialogResult = DialogResult.OK;
                Close();
            }
        }
    }
}
