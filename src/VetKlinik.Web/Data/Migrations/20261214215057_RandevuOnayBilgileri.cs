using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class RandevuOnayBilgileri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DurumGuncellemeTarihi",
                table: "Randevular",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RedNedeni",
                table: "Randevular",
                type: "TEXT",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DurumGuncellemeTarihi",
                table: "Randevular");

            migrationBuilder.DropColumn(
                name: "RedNedeni",
                table: "Randevular");
        }
    }
}
