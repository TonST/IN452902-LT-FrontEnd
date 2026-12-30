using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FoodCaoLanh.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDeliveryCodeAndQrVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeliveryCodeConfirmedAt",
                table: "Orders",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DeliveryCodeFailedAttempts",
                table: "Orders",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "DeliveryConfirmCode",
                table: "Orders",
                type: "TEXT",
                maxLength: 6,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "PickupQrVerifiedAt",
                table: "Orders",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeliveryCodeConfirmedAt",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryCodeFailedAttempts",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "DeliveryConfirmCode",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "PickupQrVerifiedAt",
                table: "Orders");
        }
    }
}
