using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AlbumsWebApp.Migrations
{
    /// <inheritdoc />
    public partial class LinkAlbumToDiscogsEvent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DiscogsEventId",
                table: "Albums",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DiscogsEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DiscogsId = table.Column<int>(type: "integer", nullable: true),
                    DiscogsEventId = table.Column<int>(type: "integer", nullable: true),
                    DiscogsData = table.Column<JsonDocument>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DiscogsEvents", x => x.Id);
                });

            migrationBuilder.UpdateData(
                table: "Albums",
                keyColumn: "Id",
                keyValue: 1,
                column: "DiscogsEventId",
                value: null);

            migrationBuilder.UpdateData(
                table: "Albums",
                keyColumn: "Id",
                keyValue: 2,
                column: "DiscogsEventId",
                value: null);

            migrationBuilder.CreateIndex(
                name: "IX_Albums_DiscogsEventId",
                table: "Albums",
                column: "DiscogsEventId");

            migrationBuilder.AddForeignKey(
                name: "FK_Albums_DiscogsEvents_DiscogsEventId",
                table: "Albums",
                column: "DiscogsEventId",
                principalTable: "DiscogsEvents",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Albums_DiscogsEvents_DiscogsEventId",
                table: "Albums");

            migrationBuilder.DropTable(
                name: "DiscogsEvents");

            migrationBuilder.DropIndex(
                name: "IX_Albums_DiscogsEventId",
                table: "Albums");

            migrationBuilder.DropColumn(
                name: "DiscogsEventId",
                table: "Albums");
        }
    }
}
