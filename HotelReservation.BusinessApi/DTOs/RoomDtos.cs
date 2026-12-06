using System.ComponentModel.DataAnnotations;

namespace HotelReservation.BusinessApi.DTOs
{
    public class RoomDto
    {
        public int Id { get; set; }
        public string RoomNumber { get; set; } = string.Empty;
        public string RoomType { get; set; } = string.Empty;
        public decimal NightlyRate { get; set; }
        public string Status { get; set; } = "Available";
    }

    public class CreateRoomDto
    {
        [Required, MaxLength(20)]
        public string RoomNumber { get; set; } = string.Empty;

        [Required, MaxLength(80)]
        public string RoomType { get; set; } = string.Empty;

        [Range(0, 1000000)]
        public decimal NightlyRate { get; set; }

        public string Status { get; set; } = "Available";
    }

    public class UpdateRoomDto
    {
        [Required, MaxLength(80)]
        public string RoomType { get; set; } = string.Empty;

        [Range(0, 1000000)]
        public decimal NightlyRate { get; set; }

        [Required]
        public string Status { get; set; } = "Available";
    }
}
