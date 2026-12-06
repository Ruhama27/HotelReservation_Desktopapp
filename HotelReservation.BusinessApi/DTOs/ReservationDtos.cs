using System.ComponentModel.DataAnnotations;

namespace HotelReservation.BusinessApi.DTOs
{
    public class ReservationDto
    {
        public int Id { get; set; }
        public string ReservationCode { get; set; } = string.Empty;
        public string GuestName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string RoomNumber { get; set; } = string.Empty;
        public string RoomType { get; set; } = string.Empty;
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public decimal TotalPrice { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string TransactionRef { get; set; } = string.Empty;
        public string PaymentStatus { get; set; } = string.Empty;
        public string StayStatus { get; set; } = string.Empty;
        public List<string> SelectedServices { get; set; } = new();
    }

    public class CreateReservationDto
    {
        [Required, MaxLength(120)]
        public string GuestName { get; set; } = string.Empty;

        [Required, MaxLength(40)]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required, MaxLength(80)]
        public string RoomType { get; set; } = "Deluxe Room";

        [Required]
        public DateTime CheckIn { get; set; }

        [Required]
        public DateTime CheckOut { get; set; }

        [Required, MaxLength(40)]
        public string PaymentMethod { get; set; } = "CBE";

        [Required, MaxLength(60)]
        public string TransactionRef { get; set; } = "N/A";

        public List<int> ServiceIds { get; set; } = new();
    }

    public class UpdateReservationDto
    {
        [Required, MaxLength(120)]
        public string GuestName { get; set; } = string.Empty;

        [Required, MaxLength(40)]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required, MaxLength(40)]
        public string PaymentStatus { get; set; } = "Pending Verification";

        [Required, MaxLength(30)]
        public string StayStatus { get; set; } = "Active";
    }

    public class RoomTypeSummaryDto
    {
        public string RoomType { get; set; } = string.Empty;
        public int Total { get; set; }
        public int Available { get; set; }
        public int Occupied { get; set; }
        public int Cleaning { get; set; }
    }

    public class DashboardSummaryDto
    {
        public int TotalRooms { get; set; }
        public int OccupiedRooms { get; set; }
        public int ArrivesToday { get; set; }
        public int DeparturesToday { get; set; }
        public int PendingPayments { get; set; }
        public decimal TotalRevenue { get; set; }
        public List<RoomTypeSummaryDto> RoomBreakdown { get; set; } = new();
    }
}
