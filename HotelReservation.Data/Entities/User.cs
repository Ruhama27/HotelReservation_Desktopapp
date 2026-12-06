using System.ComponentModel.DataAnnotations;

namespace HotelReservation.Data.Entities
{
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50, MinimumLength = 3)]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Required]
        [MaxLength(30)]
        public string Role { get; set; } = "Staff";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // One-to-One relationship: User -> UserProfile
        public UserProfile? Profile { get; set; }
    }
}
