using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelReservation.Data.Entities
{
    public enum RoomStatus
    {
        Available = 0,
        Occupied = 1,
        Cleaning = 2
    }

    public class Room
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(20)]
        public string RoomNumber { get; set; } = string.Empty;

        [Required]
        [MaxLength(80)]
        public string RoomType { get; set; } = string.Empty;

        [Range(0, 1000000)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal NightlyRate { get; set; }

        public RoomStatus Status { get; set; } = RoomStatus.Available;

        [Timestamp]
        public byte[]? RowVersion { get; set; }

        // One-to-Many relationship: Room -> Reservations
        public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}
