using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HotelReservation
{
    public enum RoomStatus
    {
        Available,
        Occupied,
        Cleaning
    }

    public class Room
    {
        public int ApiId { get; set; }
        public string RoomNumber { get; set; }
        public string RoomType { get; set; }
        public int NumberOfBeds { get; set; } = 1;
        public decimal NightlyRate { get; set; }
        public RoomStatus Status { get; set; } = RoomStatus.Available;
    }

    public class Reservation
    {
        public int ApiId { get; set; }
        public string Id { get; set; } = Guid.NewGuid().ToString().Substring(0, 6).ToUpper();
        public string GuestName { get; set; }
        public string PhoneNumber { get; set; }
        public string RoomNumber { get; set; }
        public string RoomType { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public int Nights => Math.Max(1, (CheckOut.Date - CheckIn.Date).Days);
        public decimal TotalPrice { get; set; }
        public string PaymentMethod { get; set; }
        public string TransactionRef { get; set; } = "N/A";
        public string PaymentStatus { get; set; } = "Pending Verification"; // "Paid (Verified)", "Pending Verification", "Rejected (Unpaid)"
        public string StayStatus { get; set; } = "Active"; // "Active", "Departed"
    }

    public class HotelService
    {
        public int ApiId { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public bool IsAvailable { get; set; } = true;
    }

    public static class DataStore
    {
        private static readonly ApiClient _api = new ApiClient();

        public static bool IsApiConnected { get; private set; }
        public static string LastApiError { get; private set; } = string.Empty;
        public static string CurrentUsername { get; set; } = "admin";
        public static string AdminRole { get; set; } = "Admin";
        public static string AdminFullName { get; set; } = "DB Hotel Administrator";
        public static string AdminPhoneNumber { get; set; } = "+251 91 234 5678";
        public static string AdminEmail { get; set; } = "DB@hotel.com";
        public static string AdminProfileImagePath { get; set; } = string.Empty;

        public static List<Room> Rooms { get; set; } = new List<Room>()
        {
            new Room { ApiId = 1, RoomNumber = "101", RoomType = "Standard Room", NightlyRate = 3200, Status = RoomStatus.Available },
            new Room { ApiId = 2, RoomNumber = "102", RoomType = "Standard Room", NightlyRate = 3200, Status = RoomStatus.Available },
            new Room { ApiId = 3, RoomNumber = "103", RoomType = "Standard Room", NightlyRate = 3200, Status = RoomStatus.Occupied },
            new Room { ApiId = 4, RoomNumber = "104", RoomType = "Standard Room", NightlyRate = 3200, Status = RoomStatus.Available },
            new Room { ApiId = 5, RoomNumber = "105", RoomType = "Standard Room", NightlyRate = 3200, Status = RoomStatus.Cleaning },
            new Room { ApiId = 6, RoomNumber = "106", RoomType = "Standard Room", NightlyRate = 3200, Status = RoomStatus.Available },
            new Room { ApiId = 7, RoomNumber = "107", RoomType = "Standard Room", NightlyRate = 3200, Status = RoomStatus.Occupied },
            new Room { ApiId = 8, RoomNumber = "108", RoomType = "Standard Room", NightlyRate = 3200, Status = RoomStatus.Available },

            new Room { ApiId = 9, RoomNumber = "201", RoomType = "Deluxe Room", NightlyRate = 4200, Status = RoomStatus.Available },
            new Room { ApiId = 10, RoomNumber = "202", RoomType = "Deluxe Room", NightlyRate = 4200, Status = RoomStatus.Occupied },
            new Room { ApiId = 11, RoomNumber = "203", RoomType = "Deluxe Room", NightlyRate = 4200, Status = RoomStatus.Available },
            new Room { ApiId = 12, RoomNumber = "204", RoomType = "Deluxe Room", NightlyRate = 4200, Status = RoomStatus.Cleaning },
            new Room { ApiId = 13, RoomNumber = "205", RoomType = "Deluxe Room", NightlyRate = 4200, Status = RoomStatus.Available },
            new Room { ApiId = 14, RoomNumber = "206", RoomType = "Deluxe Room", NightlyRate = 4200, Status = RoomStatus.Available },

            new Room { ApiId = 15, RoomNumber = "301", RoomType = "Family Suite", NightlyRate = 7200, Status = RoomStatus.Available },
            new Room { ApiId = 16, RoomNumber = "302", RoomType = "Family Suite", NightlyRate = 7200, Status = RoomStatus.Occupied },
            new Room { ApiId = 17, RoomNumber = "303", RoomType = "Family Suite", NightlyRate = 7200, Status = RoomStatus.Available },
            new Room { ApiId = 18, RoomNumber = "304", RoomType = "Executive Suite", NightlyRate = 7200, Status = RoomStatus.Available },
            new Room { ApiId = 19, RoomNumber = "305", RoomType = "Executive Suite", NightlyRate = 7200, Status = RoomStatus.Cleaning },
            new Room { ApiId = 20, RoomNumber = "306", RoomType = "Executive Suite", NightlyRate = 7200, Status = RoomStatus.Available }
        };

        public static List<HotelService> Services { get; set; } = new List<HotelService>()
        {
            new HotelService { ApiId = 1, Name = "Restaurant meals", Price = 900m },
            new HotelService { ApiId = 2, Name = "Laundry", Price = 500m },
            new HotelService { ApiId = 3, Name = "Spa", Price = 1200m },
            new HotelService { ApiId = 4, Name = "Airport pickup", Price = 1000m },
            new HotelService { ApiId = 5, Name = "Gym", Price = 300m }
        };

        public static List<Reservation> Reservations { get; set; } = new List<Reservation>()
        {
            new Reservation
            {
                ApiId = 1,
                Id = "RES101",
                GuestName = "Ruhama Nigusu",
                PhoneNumber = "+251 91 123 4567",
                RoomType = "Standard Room",
                RoomNumber = "103",
                CheckIn = DateTime.Today,
                CheckOut = DateTime.Today.AddDays(2),
                TotalPrice = 6400,
                PaymentMethod = "CBE",
                TransactionRef = "FT26305X89",
                PaymentStatus = "Paid (Verified)",
                StayStatus = "Active"
            },
            new Reservation
            {
                ApiId = 2,
                Id = "RES102",
                GuestName = "Kura",
                PhoneNumber = "+251 92 234 5678",
                RoomType = "Deluxe Room",
                RoomNumber = "202",
                CheckIn = DateTime.Today,
                CheckOut = DateTime.Today.AddDays(1),
                TotalPrice = 4200,
                PaymentMethod = "Telebirr",
                TransactionRef = "TB8923410",
                PaymentStatus = "Pending Verification",
                StayStatus = "Active"
            },
            new Reservation
            {
                ApiId = 3,
                Id = "RES103",
                GuestName = "Biniyam",
                PhoneNumber = "+251 93 345 6789",
                RoomType = "Family Suite",
                RoomNumber = "302",
                CheckIn = DateTime.Today,
                CheckOut = DateTime.Today.AddDays(3),
                TotalPrice = 21600,
                PaymentMethod = "CBE",
                TransactionRef = "FT26309Y11",
                PaymentStatus = "Pending Verification",
                StayStatus = "Active"
            }
        };

        public static ApiUserDto GetCurrentAdminProfile()
        {
            string username = string.IsNullOrWhiteSpace(CurrentUsername) ? "admin" : CurrentUsername.Trim();
            try
            {
                var profile = Task.Run(() => _api.GetUserProfileAsync(username)).GetAwaiter().GetResult();
                if (profile != null)
                {
                    IsApiConnected = true;
                    LastApiError = string.Empty;
                    AdminRole = string.IsNullOrWhiteSpace(profile.Role) ? AdminRole : profile.Role;
                    AdminFullName = profile.FullName ?? AdminFullName;
                    AdminPhoneNumber = profile.PhoneNumber ?? AdminPhoneNumber;
                    AdminEmail = profile.Email ?? AdminEmail;
                    return profile;
                }
            }
            catch (Exception ex)
            {
                IsApiConnected = false;
                LastApiError = ex.Message;
            }

            return new ApiUserDto
            {
                Username = username,
                Role = AdminRole,
                FullName = AdminFullName,
                PhoneNumber = AdminPhoneNumber,
                Email = AdminEmail
            };
        }

        public static bool UpdateCurrentAdminProfile(string fullName, string phoneNumber, string email, out string message)
        {
            string username = string.IsNullOrWhiteSpace(CurrentUsername) ? "admin" : CurrentUsername.Trim();
            AdminFullName = fullName.Trim();
            AdminPhoneNumber = phoneNumber.Trim();
            AdminEmail = email.Trim();

            try
            {
                var updated = Task.Run(() => _api.UpdateUserProfileAsync(username, AdminFullName, AdminPhoneNumber, AdminEmail))
                    .GetAwaiter().GetResult();
                IsApiConnected = true;
                LastApiError = string.Empty;
                if (updated != null)
                {
                    AdminFullName = updated.FullName ?? AdminFullName;
                    AdminPhoneNumber = updated.PhoneNumber ?? AdminPhoneNumber;
                    AdminEmail = updated.Email ?? AdminEmail;
                }
                message = "Admin profile updated in SQL Server.";
                return true;
            }
            catch (InvalidOperationException ex)
            {
                message = ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                IsApiConnected = false;
                LastApiError = ex.Message;
                message = "API offline: profile updated locally for this session.";
                return true;
            }
        }

        public static int TotalRooms => Rooms.Count;

        public static int GetDefaultBedsForRoomType(string roomType)
        {
            if (string.IsNullOrWhiteSpace(roomType)) return 1;
            string t = roomType.Trim();
            if (t.IndexOf("Suite", StringComparison.OrdinalIgnoreCase) >= 0 ||
                t.IndexOf("Family", StringComparison.OrdinalIgnoreCase) >= 0 ||
                t.IndexOf("Executive", StringComparison.OrdinalIgnoreCase) >= 0 ||
                t.IndexOf("Presidential", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return 3;
            }
            if (t.IndexOf("Deluxe", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return 2;
            }
            return 1;
        }

        public static bool SyncFromApi()
        {
            try
            {
                var existingBeds = Rooms
                    .Where(r => !string.IsNullOrWhiteSpace(r.RoomNumber) && r.NumberOfBeds > 0)
                    .ToDictionary(r => r.RoomNumber, r => r.NumberOfBeds, StringComparer.OrdinalIgnoreCase);

                Task.Run(async () =>
                {
                    var apiRooms = await _api.GetRoomsAsync().ConfigureAwait(false);
                    var apiServices = await _api.GetServicesAsync().ConfigureAwait(false);
                    var apiReservations = await _api.GetReservationsAsync().ConfigureAwait(false);

                    Rooms = apiRooms.Select(r => new Room
                    {
                        ApiId = r.Id,
                        RoomNumber = r.RoomNumber,
                        RoomType = r.RoomType,
                        NumberOfBeds = existingBeds.TryGetValue(r.RoomNumber ?? string.Empty, out int beds)
                            ? beds
                            : GetDefaultBedsForRoomType(r.RoomType),
                        NightlyRate = r.NightlyRate,
                        Status = Enum.TryParse(r.Status, true, out RoomStatus parsed) ? parsed : RoomStatus.Available
                    }).ToList();

                    Services = apiServices.Select(s => new HotelService
                    {
                        ApiId = s.Id,
                        Name = s.Name,
                        Price = s.Price,
                        IsAvailable = s.IsAvailable
                    }).ToList();

                    Reservations = apiReservations.Select(res => new Reservation
                    {
                        ApiId = res.Id,
                        Id = res.ReservationCode,
                        GuestName = res.GuestName,
                        PhoneNumber = res.PhoneNumber,
                        RoomNumber = res.RoomNumber,
                        RoomType = res.RoomType,
                        CheckIn = res.CheckIn,
                        CheckOut = res.CheckOut,
                        TotalPrice = res.TotalPrice,
                        PaymentMethod = res.PaymentMethod,
                        TransactionRef = res.TransactionRef,
                        PaymentStatus = res.PaymentStatus,
                        StayStatus = res.StayStatus
                    }).ToList();
                }).GetAwaiter().GetResult();

                IsApiConnected = true;
                LastApiError = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                IsApiConnected = false;
                LastApiError = ex.Message;
                CancelExpiredNoShowsLocally();
                return false;
            }
        }

        public static void CancelExpiredNoShowsLocally()
        {
            var cutoffDate = DateTime.Today.AddDays(-7);
            foreach (var res in Reservations)
            {
                if (res.StayStatus == "Active" &&
                    res.PaymentStatus == "Pending Verification" &&
                    res.CheckIn.Date < cutoffDate)
                {
                    res.StayStatus = "Cancelled";
                    var room = Rooms.FirstOrDefault(r => r.RoomNumber == res.RoomNumber);
                    if (room != null && room.Status == RoomStatus.Occupied)
                    {
                        room.Status = RoomStatus.Available;
                    }
                }
            }
        }

        public static bool AddRoom(string roomNumber, string roomType, decimal nightlyRate, RoomStatus status, out string message, int numberOfBeds = 0)
        {
            if (Rooms.Any(r => r.RoomNumber.Equals(roomNumber.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                message = $"Room #{roomNumber.Trim()} already exists.";
                return false;
            }

            int beds = numberOfBeds > 0 ? numberOfBeds : GetDefaultBedsForRoomType(roomType);

            try
            {
                Task.Run(() => _api.CreateRoomAsync(roomNumber.Trim(), roomType.Trim(), nightlyRate, status.ToString()))
                    .GetAwaiter().GetResult();
                IsApiConnected = true;
                SyncFromApi();
                var created = Rooms.FirstOrDefault(r => r.RoomNumber.Equals(roomNumber.Trim(), StringComparison.OrdinalIgnoreCase));
                if (created != null)
                {
                    created.NumberOfBeds = beds;
                }
                message = $"Room #{roomNumber.Trim()} added to SQL Server.";
                return true;
            }
            catch (InvalidOperationException ex)
            {
                message = ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                IsApiConnected = false;
                LastApiError = ex.Message;
                Rooms.Add(new Room
                {
                    RoomNumber = roomNumber.Trim(),
                    RoomType = roomType.Trim(),
                    NumberOfBeds = beds,
                    NightlyRate = nightlyRate,
                    Status = status
                });
                message = $"Room #{roomNumber.Trim()} added locally (API offline).";
                return true;
            }
        }

        public static bool RemoveRoom(Room room, out string message)
        {
            if (room == null)
            {
                message = "Please select a room to remove.";
                return false;
            }

            if (room.ApiId > 0)
            {
                try
                {
                    Task.Run(() => _api.DeleteRoomAsync(room.ApiId)).GetAwaiter().GetResult();
                    IsApiConnected = true;
                    SyncFromApi();
                    message = $"Room #{room.RoomNumber} removed.";
                    return true;
                }
                catch (InvalidOperationException ex)
                {
                    message = ex.Message;
                    return false;
                }
                catch (Exception ex)
                {
                    IsApiConnected = false;
                    LastApiError = ex.Message;
                }
            }

            Rooms.Remove(room);
            message = $"Room #{room.RoomNumber} removed locally.";
            return true;
        }

        public static bool AddService(string name, decimal price, bool isAvailable, out string message)
        {
            if (Services.Any(s => s.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase)))
            {
                message = $"Service '{name.Trim()}' already exists.";
                return false;
            }

            try
            {
                Task.Run(() => _api.CreateServiceAsync(name.Trim(), price, isAvailable))
                    .GetAwaiter().GetResult();
                IsApiConnected = true;
                SyncFromApi();
                message = $"Service '{name.Trim()}' added to SQL Server.";
                return true;
            }
            catch (InvalidOperationException ex)
            {
                message = ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                IsApiConnected = false;
                LastApiError = ex.Message;
                Services.Add(new HotelService
                {
                    Name = name.Trim(),
                    Price = price,
                    IsAvailable = isAvailable
                });
                message = $"Service '{name.Trim()}' added locally (API offline).";
                return true;
            }
        }

        public static bool RemoveService(HotelService service, out string message)
        {
            if (service == null)
            {
                message = "Please select a service to remove.";
                return false;
            }

            if (service.ApiId > 0)
            {
                try
                {
                    Task.Run(() => _api.DeleteServiceAsync(service.ApiId)).GetAwaiter().GetResult();
                    IsApiConnected = true;
                    SyncFromApi();
                    message = $"Service '{service.Name}' removed.";
                    return true;
                }
                catch (InvalidOperationException ex)
                {
                    message = ex.Message;
                    return false;
                }
                catch (Exception ex)
                {
                    IsApiConnected = false;
                    LastApiError = ex.Message;
                }
            }

            Services.Remove(service);
            message = $"Service '{service.Name}' removed locally.";
            return true;
        }

        public static Reservation CreateReservation(string guestName, string phone, string roomType, DateTime checkIn, DateTime checkOut, decimal totalPrice, string paymentMethod, string txnCode, List<int> serviceIds)
        {
            try
            {
                var created = Task.Run(() => _api.CreateReservationAsync(new ApiCreateReservationRequest
                {
                    GuestName = guestName,
                    PhoneNumber = phone,
                    RoomType = roomType,
                    CheckIn = checkIn,
                    CheckOut = checkOut,
                    PaymentMethod = paymentMethod,
                    TransactionRef = txnCode,
                    ServiceIds = serviceIds
                })).GetAwaiter().GetResult();

                IsApiConnected = true;
                LastApiError = string.Empty;
                SyncFromApi();

                return new Reservation
                {
                    ApiId = created.Id,
                    Id = created.ReservationCode,
                    GuestName = created.GuestName,
                    PhoneNumber = created.PhoneNumber,
                    RoomNumber = created.RoomNumber,
                    RoomType = created.RoomType,
                    CheckIn = created.CheckIn,
                    CheckOut = created.CheckOut,
                    TotalPrice = created.TotalPrice,
                    PaymentMethod = created.PaymentMethod,
                    TransactionRef = created.TransactionRef,
                    PaymentStatus = created.PaymentStatus,
                    StayStatus = created.StayStatus
                };
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                IsApiConnected = false;
                LastApiError = ex.Message;

                var assignedRoom = AllocateAvailableRoom(roomType);
                if (assignedRoom == null) return null;

                var fallback = new Reservation
                {
                    GuestName = guestName,
                    PhoneNumber = phone,
                    RoomType = assignedRoom.RoomType,
                    RoomNumber = assignedRoom.RoomNumber,
                    CheckIn = checkIn,
                    CheckOut = checkOut,
                    TotalPrice = totalPrice,
                    PaymentMethod = paymentMethod,
                    TransactionRef = txnCode,
                    PaymentStatus = "Pending Verification",
                    StayStatus = "Active"
                };
                Reservations.Insert(0, fallback);
                return fallback;
            }
        }

        public static void VerifyPayment(Reservation reservation)
        {
            if (reservation == null) return;
            reservation.PaymentStatus = "Paid (Verified)";
            if (reservation.ApiId > 0)
            {
                try
                {
                    Task.Run(() => _api.VerifyPaymentAsync(reservation.ApiId)).GetAwaiter().GetResult();
                    IsApiConnected = true;
                }
                catch (Exception ex)
                {
                    IsApiConnected = false;
                    LastApiError = ex.Message;
                }
            }
        }

        public static void RejectPayment(Reservation reservation)
        {
            if (reservation == null) return;
            reservation.PaymentStatus = "Rejected (Unpaid)";
            if (reservation.ApiId > 0)
            {
                try
                {
                    Task.Run(() => _api.RejectPaymentAsync(reservation.ApiId)).GetAwaiter().GetResult();
                    IsApiConnected = true;
                }
                catch (Exception ex)
                {
                    IsApiConnected = false;
                    LastApiError = ex.Message;
                }
            }
        }

        public static void DeleteReservation(Reservation reservation)
        {
            if (reservation == null) return;
            if (reservation.ApiId > 0)
            {
                try
                {
                    Task.Run(() => _api.DeleteReservationAsync(reservation.ApiId)).GetAwaiter().GetResult();
                    IsApiConnected = true;
                    SyncFromApi();
                    return;
                }
                catch (Exception ex)
                {
                    IsApiConnected = false;
                    LastApiError = ex.Message;
                }
            }

            Reservations.Remove(reservation);
            MakeRoomAvailable(reservation.RoomNumber);
        }

        public static bool SaveRoomAndServiceSettings()
        {
            try
            {
                Task.Run(async () =>
                {
                    foreach (var room in Rooms.Where(r => r.ApiId > 0))
                    {
                        await _api.UpdateRoomAsync(room.ApiId, room.RoomType, room.NightlyRate, room.Status.ToString()).ConfigureAwait(false);
                    }
                    foreach (var svc in Services.Where(s => s.ApiId > 0))
                    {
                        await _api.UpdateServiceAsync(svc.ApiId, svc.Name, svc.Price, svc.IsAvailable).ConfigureAwait(false);
                    }
                }).GetAwaiter().GetResult();

                IsApiConnected = true;
                LastApiError = string.Empty;
                return true;
            }
            catch (Exception ex)
            {
                IsApiConnected = false;
                LastApiError = ex.Message;
                return false;
            }
        }

        public static Room AllocateAvailableRoom(string requestedType)
        {
            var match = Rooms.FirstOrDefault(r => r.Status == RoomStatus.Available &&
                        (r.RoomType.IndexOf(requestedType, StringComparison.OrdinalIgnoreCase) >= 0 ||
                         requestedType.IndexOf(r.RoomType, StringComparison.OrdinalIgnoreCase) >= 0));

            if (match == null) match = Rooms.FirstOrDefault(r => r.Status == RoomStatus.Available);
            if (match != null) match.Status = RoomStatus.Occupied;
            return match;
        }

        public static void CheckOutGuest(string roomNumber)
        {
            var reservation = Reservations.FirstOrDefault(r => r.RoomNumber == roomNumber && r.StayStatus == "Active");
            if (reservation != null && reservation.ApiId > 0)
            {
                try
                {
                    Task.Run(() => _api.CheckOutReservationAsync(reservation.ApiId)).GetAwaiter().GetResult();
                    IsApiConnected = true;
                    SyncFromApi();
                    return;
                }
                catch (Exception ex)
                {
                    IsApiConnected = false;
                    LastApiError = ex.Message;
                }
            }

            var room = Rooms.FirstOrDefault(r => r.RoomNumber == roomNumber);
            if (room != null) room.Status = RoomStatus.Cleaning;
            if (reservation != null) reservation.StayStatus = "Departed";
        }

        public static void MakeRoomAvailable(string roomNumber)
        {
            if (!string.IsNullOrWhiteSpace(roomNumber))
            {
                try
                {
                    Task.Run(() => _api.MakeRoomAvailableAsync(roomNumber)).GetAwaiter().GetResult();
                    IsApiConnected = true;
                    SyncFromApi();
                    return;
                }
                catch (Exception ex)
                {
                    IsApiConnected = false;
                    LastApiError = ex.Message;
                }
            }

            var room = Rooms.FirstOrDefault(r => r.RoomNumber == roomNumber);
            if (room != null) room.Status = RoomStatus.Available;
        }
    }
}
