using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using HotelReservation.Data.Context;

#nullable disable

namespace HotelReservation.Data.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261213120000_ImproveReservationAllocationAndStatuses")]
    public partial class ImproveReservationAllocationAndStatuses : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Normalize legacy string statuses to match PaymentStatus and StayStatus enum names.
            migrationBuilder.Sql(@"
UPDATE [Reservations]
SET [PaymentStatus] = CASE
    WHEN [PaymentStatus] = N'Pending Verification' THEN N'PendingVerification'
    WHEN [PaymentStatus] = N'Paid (Verified)' THEN N'Paid'
    WHEN [PaymentStatus] = N'Rejected (Unpaid)' THEN N'Rejected'
    ELSE [PaymentStatus]
END;

UPDATE [Reservations]
SET [StayStatus] = CASE
    WHEN [StayStatus] = N'Active' THEN N'Booked'
    WHEN [StayStatus] = N'Departed' THEN N'CheckedOut'
    ELSE [StayStatus]
END;
");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Rooms",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Reservations",
                type: "rowversion",
                rowVersion: true,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reservations_RoomId_StayStatus_CheckIn_CheckOut",
                table: "Reservations",
                columns: new[] { "RoomId", "StayStatus", "CheckIn", "CheckOut" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Room_NightlyRate",
                table: "Rooms",
                sql: "[NightlyRate] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Reservation_Dates",
                table: "Reservations",
                sql: "[CheckOut] > [CheckIn]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Reservation_TotalPrice",
                table: "Reservations",
                sql: "[TotalPrice] >= 0");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Room_NightlyRate",
                table: "Rooms");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Reservation_Dates",
                table: "Reservations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Reservation_TotalPrice",
                table: "Reservations");

            migrationBuilder.DropIndex(
                name: "IX_Reservations_RoomId_StayStatus_CheckIn_CheckOut",
                table: "Reservations");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Reservations");

            migrationBuilder.Sql(@"
UPDATE [Reservations]
SET [PaymentStatus] = CASE
    WHEN [PaymentStatus] = N'PendingVerification' THEN N'Pending Verification'
    WHEN [PaymentStatus] = N'Paid' THEN N'Paid (Verified)'
    WHEN [PaymentStatus] = N'Rejected' THEN N'Rejected (Unpaid)'
    ELSE [PaymentStatus]
END;

UPDATE [Reservations]
SET [StayStatus] = CASE
    WHEN [StayStatus] = N'Booked' THEN N'Active'
    WHEN [StayStatus] = N'CheckedOut' THEN N'Departed'
    ELSE [StayStatus]
END;
");
        }
    }
}
