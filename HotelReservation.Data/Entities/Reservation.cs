using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelReservation.Data.Entities
{
    public class Reservation
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        public string ReservationCode { get; set; } = Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

        [Required]
        [MaxLength(120)]
        public string GuestName { get; set; } = string.Empty;

        [Required]
        [MaxLength(40)]
        public string PhoneNumber { get; set; } = string.Empty;

        // Foreign key for One-to-Many relationship: Room -> Reservations
        public int RoomId { get; set; }
        public Room? Room { get; set; }

        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPrice { get; set; }

        [Required]
        [MaxLength(40)]
        public string PaymentMethod { get; set; } = "CBE";

        [Required]
        [MaxLength(60)]
        public string TransactionRef { get; set; } = "N/A";

        [Required]
        [MaxLength(40)]
        public string PaymentStatus { get; set; } = "Pending Verification";

        [Required]
        [MaxLength(30)]
        public string StayStatus { get; set; } = "Active";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Many-to-Many relationship via bridge entity ReservationService
        public ICollection<ReservationService> ReservationServices { get; set; } = new List<ReservationService>();
    }
}
