using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlbumsWebApp.Migrations
{
    /// <inheritdoc />
    public partial class EnforceDiscogsEventOneToOne : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Albums_DiscogsEvents_DiscogsEventId",
                table: "Albums");

            migrationBuilder.DropIndex(
                name: "IX_Albums_DiscogsEventId",
                table: "Albums");

            migrationBuilder.CreateIndex(
                name: "IX_Albums_DiscogsEventId",
                table: "Albums",
                column: "DiscogsEventId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Albums_DiscogsEvents_DiscogsEventId",
                table: "Albums",
                column: "DiscogsEventId",
                principalTable: "DiscogsEvents",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Albums_DiscogsEvents_DiscogsEventId",
                table: "Albums");

            migrationBuilder.DropIndex(
                name: "IX_Albums_DiscogsEventId",
                table: "Albums");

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
    }
}
