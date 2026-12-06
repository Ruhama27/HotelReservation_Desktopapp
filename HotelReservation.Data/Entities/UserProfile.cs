using System.ComponentModel.DataAnnotations;

namespace HotelReservation.Data.Entities
{
    public class UserProfile
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [MaxLength(30)]
        public string PhoneNumber { get; set; } = string.Empty;

        [EmailAddress]
        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;

        // Foreign Key for One-to-One relationship
        public int UserId { get; set; }
        public User? User { get; set; }
    }
}
