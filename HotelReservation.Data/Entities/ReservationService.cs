using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelReservation.Data.Entities
{
    // Bridge entity for Many-to-Many relationship: Reservation <-> HotelService
    public class ReservationService
    {
        [Key]
        public int Id { get; set; }

        public int ReservationId { get; set; }
        public Reservation? Reservation { get; set; }

        public int HotelServiceId { get; set; }
        public HotelService? HotelService { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PriceAtBooking { get; set; }
    }
}
