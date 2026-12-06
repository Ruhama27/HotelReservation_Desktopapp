using HotelReservation.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HotelReservation.Data.Context
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users => Set<User>();
        public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
        public DbSet<Room> Rooms => Set<Room>();
        public DbSet<Reservation> Reservations => Set<Reservation>();
        public DbSet<HotelService> Services => Set<HotelService>();
        public DbSet<ReservationService> ReservationServices => Set<ReservationService>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // User & UserProfile (One-to-One)
            modelBuilder.Entity<User>(entity =>
            {
                entity.Property(u => u.Username).IsRequired().HasMaxLength(50);
                entity.HasIndex(u => u.Username).IsUnique();
                entity.Property(u => u.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(u => u.Profile)
                      .WithOne(p => p.User)
                      .HasForeignKey<UserProfile>(p => p.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<UserProfile>(entity =>
            {
                entity.HasIndex(p => p.UserId).IsUnique();
            });

            // Room & Reservation (One-to-Many)
            modelBuilder.Entity<Room>(entity =>
            {
                entity.Property(r => r.RoomNumber).IsRequired().HasMaxLength(20);
                entity.HasIndex(r => r.RoomNumber).IsUnique();
                entity.Property(r => r.RoomType).IsRequired().HasMaxLength(80);
                entity.Property(r => r.NightlyRate).HasColumnType("decimal(18,2)");
            });

            modelBuilder.Entity<Reservation>(entity =>
            {
                entity.Property(r => r.ReservationCode).IsRequired().HasMaxLength(20);
                entity.HasIndex(r => r.ReservationCode).IsUnique();
                entity.Property(r => r.TotalPrice).HasColumnType("decimal(18,2)");
                entity.Property(r => r.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(r => r.Room)
                      .WithMany(rm => rm.Reservations)
                      .HasForeignKey(r => r.RoomId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // HotelService
            modelBuilder.Entity<HotelService>(entity =>
            {
                entity.Property(s => s.Name).IsRequired().HasMaxLength(100);
                entity.HasIndex(s => s.Name).IsUnique();
                entity.Property(s => s.Price).HasColumnType("decimal(18,2)");
            });

            // ReservationService (Many-to-Many bridge)
            modelBuilder.Entity<ReservationService>(entity =>
            {
                entity.Property(rs => rs.PriceAtBooking).HasColumnType("decimal(18,2)");
                entity.HasIndex(rs => new { rs.ReservationId, rs.HotelServiceId }).IsUnique();

                entity.HasOne(rs => rs.Reservation)
                      .WithMany(r => r.ReservationServices)
                      .HasForeignKey(rs => rs.ReservationId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(rs => rs.HotelService)
                      .WithMany(s => s.ReservationServices)
                      .HasForeignKey(rs => rs.HotelServiceId)
                      .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
