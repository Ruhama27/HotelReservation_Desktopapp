using System.ComponentModel.DataAnnotations;

namespace HotelReservation.BusinessApi.DTOs
{
    public class ServiceDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public bool IsAvailable { get; set; }
    }

    public class CreateServiceDto
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Range(0, 1000000)]
        public decimal Price { get; set; }

        public bool IsAvailable { get; set; } = true;
    }

    public class UpdateServiceDto
    {
        [Required, MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [Range(0, 1000000)]
        public decimal Price { get; set; }

        public bool IsAvailable { get; set; }
    }
}
