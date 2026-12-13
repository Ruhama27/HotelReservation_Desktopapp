using HotelReservation.Data.Context;
using HotelReservation.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.BusinessApi.Seed
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(AppDbContext context, IPasswordHasher<User> passwordHasher, ILogger logger)
        {
            await context.Database.MigrateAsync();

            if (!await context.Users.AnyAsync())
            {
                var admin = new User
                {
                    Username = "admin",
                    Role = "Admin",
                    CreatedAt = DateTime.UtcNow
                };
                admin.PasswordHash = passwordHasher.HashPassword(admin, "admin123");
                admin.Profile = new UserProfile
                {
                    FullName = "DB Hotel Administrator",
                    PhoneNumber = "+251 91 234 5678",
                    Email = "DB@hotel.com"
                };

                context.Users.Add(admin);
                await context.SaveChangesAsync();
                logger.LogInformation("Seeded default administrator account.");
            }

            if (!await context.Rooms.AnyAsync())
            {
                var rooms = new List<Room>
                {
                    new() { RoomNumber = "101", RoomType = "Standard Room", NightlyRate = 3200m, Status = RoomStatus.Available },
                    new() { RoomNumber = "102", RoomType = "Standard Room", NightlyRate = 3200m, Status = RoomStatus.Available },
                    new() { RoomNumber = "103", RoomType = "Standard Room", NightlyRate = 3200m, Status = RoomStatus.Occupied },
                    new() { RoomNumber = "104", RoomType = "Standard Room", NightlyRate = 3200m, Status = RoomStatus.Available },
                    new() { RoomNumber = "105", RoomType = "Standard Room", NightlyRate = 3200m, Status = RoomStatus.Cleaning },
                    new() { RoomNumber = "106", RoomType = "Standard Room", NightlyRate = 3200m, Status = RoomStatus.Available },
                    new() { RoomNumber = "107", RoomType = "Standard Room", NightlyRate = 3200m, Status = RoomStatus.Occupied },
                    new() { RoomNumber = "108", RoomType = "Standard Room", NightlyRate = 3200m, Status = RoomStatus.Available },

                    new() { RoomNumber = "201", RoomType = "Deluxe Room", NightlyRate = 4200m, Status = RoomStatus.Available },
                    new() { RoomNumber = "202", RoomType = "Deluxe Room", NightlyRate = 4200m, Status = RoomStatus.Occupied },
                    new() { RoomNumber = "203", RoomType = "Deluxe Room", NightlyRate = 4200m, Status = RoomStatus.Available },
                    new() { RoomNumber = "204", RoomType = "Deluxe Room", NightlyRate = 4200m, Status = RoomStatus.Cleaning },
                    new() { RoomNumber = "205", RoomType = "Deluxe Room", NightlyRate = 4200m, Status = RoomStatus.Available },
                    new() { RoomNumber = "206", RoomType = "Deluxe Room", NightlyRate = 4200m, Status = RoomStatus.Available },

                    new() { RoomNumber = "301", RoomType = "Family Suite", NightlyRate = 7200m, Status = RoomStatus.Available },
                    new() { RoomNumber = "302", RoomType = "Family Suite", NightlyRate = 7200m, Status = RoomStatus.Occupied },
                    new() { RoomNumber = "303", RoomType = "Family Suite", NightlyRate = 7200m, Status = RoomStatus.Available },
                    new() { RoomNumber = "304", RoomType = "Executive Suite", NightlyRate = 7200m, Status = RoomStatus.Available },
                    new() { RoomNumber = "305", RoomType = "Executive Suite", NightlyRate = 7200m, Status = RoomStatus.Cleaning },
                    new() { RoomNumber = "306", RoomType = "Executive Suite", NightlyRate = 7200m, Status = RoomStatus.Available }
                };

                context.Rooms.AddRange(rooms);
                await context.SaveChangesAsync();
                logger.LogInformation("Seeded {Count} rooms.", rooms.Count);
            }

            if (!await context.Services.AnyAsync())
            {
                var services = new List<HotelService>
                {
                    new() { Name = "Restaurant meals", Price = 900m, IsAvailable = true },
                    new() { Name = "Laundry", Price = 500m, IsAvailable = true },
                    new() { Name = "Spa", Price = 1200m, IsAvailable = true },
                    new() { Name = "Airport pickup", Price = 1000m, IsAvailable = true },
                    new() { Name = "Gym", Price = 300m, IsAvailable = true }
                };

                context.Services.AddRange(services);
                await context.SaveChangesAsync();
                logger.LogInformation("Seeded {Count} hotel services.", services.Count);
            }

            if (!await context.Reservations.AnyAsync())
            {
                var room103 = await context.Rooms.FirstAsync(r => r.RoomNumber == "103");
                var room202 = await context.Rooms.FirstAsync(r => r.RoomNumber == "202");
                var room302 = await context.Rooms.FirstAsync(r => r.RoomNumber == "302");
                var mealService = await context.Services.FirstAsync(s => s.Name == "Restaurant meals");

                var reservations = new List<Reservation>
                {
                    new()
                    {
                        ReservationCode = "RES101",
                        GuestName = "Ruhama Nigusu",
                        PhoneNumber = "+251 91 123 4567",
                        RoomId = room103.Id,
                        CheckIn = DateTime.Today,
                        CheckOut = DateTime.Today.AddDays(2),
                        TotalPrice = 6400m,
                        PaymentMethod = "CBE",
                        TransactionRef = "FT26305X89",
                        PaymentStatus = PaymentStatus.Paid,
                        StayStatus = StayStatus.CheckedIn
                    },
                    new()
                    {
                        ReservationCode = "RES102",
                        GuestName = "Kura",
                        PhoneNumber = "+251 92 234 5678",
                        RoomId = room202.Id,
                        CheckIn = DateTime.Today,
                        CheckOut = DateTime.Today.AddDays(1),
                        TotalPrice = 4200m,
                        PaymentMethod = "Telebirr",
                        TransactionRef = "TB8923410",
                        PaymentStatus = PaymentStatus.PendingVerification,
                        StayStatus = StayStatus.Booked
                    },
                    new()
                    {
                        ReservationCode = "RES103",
                        GuestName = "Biniyam",
                        PhoneNumber = "+251 93 345 6789",
                        RoomId = room302.Id,
                        CheckIn = DateTime.Today,
                        CheckOut = DateTime.Today.AddDays(3),
                        TotalPrice = 22500m,
                        PaymentMethod = "CBE",
                        TransactionRef = "FT26309Y11",
                        PaymentStatus = PaymentStatus.PendingVerification,
                        StayStatus = StayStatus.Booked,
                        ReservationServices = new List<ReservationService>
                        {
                            new() { HotelServiceId = mealService.Id, PriceAtBooking = mealService.Price }
                        }
                    }
                };

                context.Reservations.AddRange(reservations);
                await context.SaveChangesAsync();
                logger.LogInformation("Seeded {Count} sample reservations.", reservations.Count);
            }
        }
    }
}
