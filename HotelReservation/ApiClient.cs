using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace HotelReservation
{
    public class ApiAuthResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string Username { get; set; }
        public string Role { get; set; }
    }

    public class ApiUserDto
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string Role { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string PhoneNumber { get; set; }
    }

    public class ApiRoomDto
    {
        public int Id { get; set; }
        public string RoomNumber { get; set; }
        public string RoomType { get; set; }
        public decimal NightlyRate { get; set; }
        public string Status { get; set; }
    }

    public class ApiServiceDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class ApiReservationDto
    {
        public int Id { get; set; }
        public string ReservationCode { get; set; }
        public string GuestName { get; set; }
        public string PhoneNumber { get; set; }
        public string RoomNumber { get; set; }
        public string RoomType { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public decimal TotalPrice { get; set; }
        public string PaymentMethod { get; set; }
        public string TransactionRef { get; set; }
        public string PaymentStatus { get; set; }
        public string StayStatus { get; set; }
        public List<string> SelectedServices { get; set; }
    }

    public class ApiCreateReservationRequest
    {
        public string GuestName { get; set; }
        public string PhoneNumber { get; set; }
        public string RoomType { get; set; }
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public string PaymentMethod { get; set; }
        public string TransactionRef { get; set; }
        public List<int> ServiceIds { get; set; } = new List<int>();
    }

    internal class ApiClient
    {
        private static readonly HttpClient _httpClient;
        private static readonly JavaScriptSerializer _json = new JavaScriptSerializer();
        //converts c# to json and vice versa
        static ApiClient()  //initialization of the code
        {
            ServicePointManager.ServerCertificateValidationCallback += (sender, cert, chain, errors) =>
            {
                if (sender is HttpWebRequest req && req.RequestUri.IsLoopback)
                    return true;
                return errors == System.Net.Security.SslPolicyErrors.None;
            };

            string baseUrl = ConfigurationManager.AppSettings["ApiBaseUrl"];
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                baseUrl = "http://localhost:5050/";
            }
            if (!baseUrl.EndsWith("/"))
            {
                baseUrl += "/";
            }

            _httpClient = new HttpClient  //creats HttpClient
            {
                BaseAddress = new Uri(baseUrl),
                Timeout = TimeSpan.FromSeconds(8)
            };
        }

        public static string BaseUrl => _httpClient.BaseAddress?.ToString() ?? "http://localhost:5050/";

        public async Task<bool> IsHealthyAsync()  //successful commumication between API and desktop app
        {
            try
            {
                var resp = await _httpClient.GetAsync("api/health").ConfigureAwait(false);
                return resp.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<ApiAuthResponse> LoginAsync(string username, string password)
        {
            var body = new { Username = username, Password = password }; //creates object
            var resp = await PostJsonAsync("api/users/login", body).ConfigureAwait(false); //sends POST request to login end point
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false); //reads the API respons as text
            return Deserialize<ApiAuthResponse>(json); //converts JSON into objrct
        }

        public async Task<ApiAuthResponse> RegisterAsync(string username, string password, string fullName, string phoneNumber, string email)
        {
            var body = new
            {
                Username = username,
                Password = password,
                FullName = fullName,
                PhoneNumber = phoneNumber,
                Email = email
            };
            var resp = await PostJsonAsync("api/users/register", body).ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            return Deserialize<ApiAuthResponse>(json);
        }

        public async Task<ApiUserDto> GetUserProfileAsync(string username)
        {
            var resp = await _httpClient.GetAsync($"api/users/{Uri.EscapeDataString(username)}").ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(ExtractErrorMessage(json, "Could not load profile."));
            }
            return Deserialize<ApiUserDto>(json);
        }

        public async Task<ApiUserDto> UpdateUserProfileAsync(string username, string fullName, string phoneNumber, string email)
        {
            var body = new
            {
                Username = username,
                FullName = fullName,
                PhoneNumber = phoneNumber,
                Email = email
            };
            var resp = await PutJsonAsync("api/users/profile", body).ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(ExtractErrorMessage(json, "Could not update profile."));
            }
            return Deserialize<ApiUserDto>(json);
        }

        public async Task ChangePasswordAsync(string username, string currentPassword, string newPassword)
        {
            var body = new
            {
                Username = username,
                CurrentPassword = currentPassword,
                NewPassword = newPassword
            };
            var resp = await PostJsonAsync("api/users/change-password", body).ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(ExtractErrorMessage(json, "Could not update password."));
            }
        }

        public async Task<List<ApiRoomDto>> GetRoomsAsync()
        {
            var resp = await _httpClient.GetAsync("api/rooms").ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            return Deserialize<List<ApiRoomDto>>(json) ?? new List<ApiRoomDto>();
        }

        public async Task<ApiRoomDto> CreateRoomAsync(string roomNumber, string roomType, decimal nightlyRate, string status)
        {
            var body = new { RoomNumber = roomNumber, RoomType = roomType, NightlyRate = nightlyRate, Status = status };
            var resp = await PostJsonAsync("api/rooms", body).ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(ExtractErrorMessage(json, "Could not add room."));
            }
            return Deserialize<ApiRoomDto>(json);
        }

        public async Task UpdateRoomAsync(int id, string roomType, decimal nightlyRate, string status)
        {
            var body = new { RoomType = roomType, NightlyRate = nightlyRate, Status = status };
            var resp = await PutJsonAsync($"api/rooms/{id}", body).ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();
        }

        public async Task DeleteRoomAsync(int id)
        {
            var resp = await _httpClient.DeleteAsync($"api/rooms/{id}").ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(ExtractErrorMessage(json, "Could not remove room."));
            }
        }

        public async Task MakeRoomAvailableAsync(string roomNumber)
        {
            var req = new HttpRequestMessage(new HttpMethod("PATCH"), $"api/rooms/{Uri.EscapeDataString(roomNumber)}/available");
            var resp = await _httpClient.SendAsync(req).ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(ExtractErrorMessage(json, "Could not mark room as available."));
            }
        }

        public async Task<List<ApiServiceDto>> GetServicesAsync()
        {
            var resp = await _httpClient.GetAsync("api/services").ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            return Deserialize<List<ApiServiceDto>>(json) ?? new List<ApiServiceDto>();
        }

        public async Task<ApiServiceDto> CreateServiceAsync(string name, decimal price, bool isAvailable)
        {
            var body = new { Name = name, Price = price, IsAvailable = isAvailable };
            var resp = await PostJsonAsync("api/services", body).ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(ExtractErrorMessage(json, "Could not add service."));
            }
            return Deserialize<ApiServiceDto>(json);
        }

        public async Task UpdateServiceAsync(int id, string name, decimal price, bool isAvailable)
        {
            var body = new { Name = name, Price = price, IsAvailable = isAvailable };
            var resp = await PutJsonAsync($"api/services/{id}", body).ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();
        }

        public async Task DeleteServiceAsync(int id)
        {
            var resp = await _httpClient.DeleteAsync($"api/services/{id}").ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(ExtractErrorMessage(json, "Could not remove service."));
            }
        }

        public async Task<List<ApiReservationDto>> GetReservationsAsync()
        {
            var resp = await _httpClient.GetAsync("api/reservations").ConfigureAwait(false);
            resp.EnsureSuccessStatusCode();
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            return Deserialize<List<ApiReservationDto>>(json) ?? new List<ApiReservationDto>();
        }

        public async Task<ApiReservationDto> CreateReservationAsync(ApiCreateReservationRequest request)
        {
            // JavaScriptSerializer writes DateTime as /Date(...)/ which ASP.NET Core System.Text.Json rejects;
            // send ISO-8601 strings so model binding parses CheckIn/CheckOut reliably.
            var payload = new
            {
                request.GuestName,
                request.PhoneNumber,
                request.RoomType,
                CheckIn = request.CheckIn.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
                CheckOut = request.CheckOut.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
                request.PaymentMethod,
                request.TransactionRef,
                ServiceIds = request.ServiceIds ?? new List<int>()
            };
            var resp = await PostJsonAsync("api/reservations", payload).ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(ExtractErrorMessage(json, "Could not create reservation."));
            }
            return Deserialize<ApiReservationDto>(json);
        }

        public async Task VerifyPaymentAsync(int id)
        {
            var req = new HttpRequestMessage(new HttpMethod("PATCH"), $"api/reservations/{id}/verify-payment");
            var resp = await _httpClient.SendAsync(req).ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(ExtractErrorMessage(json, "Could not verify payment."));
            }
        }

        public async Task RejectPaymentAsync(int id)
        {
            var req = new HttpRequestMessage(new HttpMethod("PATCH"), $"api/reservations/{id}/reject-payment");
            var resp = await _httpClient.SendAsync(req).ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(ExtractErrorMessage(json, "Could not reject payment."));
            }
        }

        public async Task CheckInReservationAsync(int id)
        {
            var req = new HttpRequestMessage(new HttpMethod("PATCH"), $"api/reservations/{id}/checkin");
            var resp = await _httpClient.SendAsync(req).ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(ExtractErrorMessage(json, "Could not check in guest."));
            }
        }

        public async Task CheckOutReservationAsync(int id)
        {
            var req = new HttpRequestMessage(new HttpMethod("PATCH"), $"api/reservations/{id}/checkout");
            var resp = await _httpClient.SendAsync(req).ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(ExtractErrorMessage(json, "Could not check out guest."));
            }
        }

        public async Task CancelReservationAsync(int id)
        {
            var req = new HttpRequestMessage(new HttpMethod("PATCH"), $"api/reservations/{id}/cancel");
            var resp = await _httpClient.SendAsync(req).ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(ExtractErrorMessage(json, "Could not cancel reservation."));
            }
        }

        public async Task DeleteReservationAsync(int id)
        {
            var resp = await _httpClient.DeleteAsync($"api/reservations/{id}").ConfigureAwait(false);
            string json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(ExtractErrorMessage(json, "Could not cancel/delete reservation."));
            }
        }

        private static async Task<HttpResponseMessage> PostJsonAsync(string url, object payload)
        {
            string json = _json.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            return await _httpClient.PostAsync(url, content).ConfigureAwait(false);
        }

        private static async Task<HttpResponseMessage> PutJsonAsync(string url, object payload)
        {
            string json = _json.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            return await _httpClient.PutAsync(url, content).ConfigureAwait(false);
        }

        private static T Deserialize<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            return _json.Deserialize<T>(json);
        }

        private static string ExtractErrorMessage(string json, string fallback)
        {
            try
            {
                var dict = _json.Deserialize<Dictionary<string, object>>(json);
                if (dict != null)
                {
                    if (dict.TryGetValue("message", out object msg) && msg != null)
                    {
                        return msg.ToString();
                    }

                    if (dict.TryGetValue("errors", out object errorsObj) && errorsObj is Dictionary<string, object> errors)
                    {
                        foreach (var entry in errors.Values)
                        {
                            if (entry is System.Collections.IEnumerable list)
                            {
                                foreach (var item in list)
                                {
                                    if (item != null && !string.IsNullOrWhiteSpace(item.ToString()))
                                    {
                                        return item.ToString();
                                    }
                                }
                            }
                        }
                    }

                    if (dict.TryGetValue("title", out object title) && title != null)
                    {
                        return title.ToString();
                    }
                }
            }
            catch
            {
                // Ignore JSON parse errors on error bodies.
            }
            return fallback;
        }
    }
}
