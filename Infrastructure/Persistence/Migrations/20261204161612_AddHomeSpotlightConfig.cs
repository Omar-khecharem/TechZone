using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TechZone.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHomeSpotlightConfig : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DealDiscountPercent",
                table: "HomeMedia",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DealEndsAt",
                table: "HomeMedia",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DealProductId",
                table: "HomeMedia",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DealText",
                table: "HomeMedia",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DealTitle",
                table: "HomeMedia",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HeroProductId",
                table: "HomeMedia",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DealDiscountPercent",
                table: "HomeMedia");

            migrationBuilder.DropColumn(
                name: "DealEndsAt",
                table: "HomeMedia");

            migrationBuilder.DropColumn(
                name: "DealProductId",
                table: "HomeMedia");

            migrationBuilder.DropColumn(
                name: "DealText",
                table: "HomeMedia");

            migrationBuilder.DropColumn(
                name: "DealTitle",
                table: "HomeMedia");

            migrationBuilder.DropColumn(
                name: "HeroProductId",
                table: "HomeMedia");
        }
    }
}
