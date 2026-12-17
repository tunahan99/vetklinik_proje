using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VetKlinik.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class ApiAnahtarlari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ApiAnahtarlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KullaniciId = table.Column<string>(type: "TEXT", nullable: false),
                    Ad = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    Onek = table.Column<string>(type: "TEXT", maxLength: 12, nullable: false),
                    AnahtarOzeti = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SonKullanimTarihi = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApiAnahtarlari", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApiAnahtarlari_AspNetUsers_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApiAnahtarlari_AnahtarOzeti",
                table: "ApiAnahtarlari",
                column: "AnahtarOzeti",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApiAnahtarlari_KullaniciId",
                table: "ApiAnahtarlari",
                column: "KullaniciId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApiAnahtarlari");
        }
    }
}
