using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcclesiaCast.Data.Migrations
{
    /// <summary>
    /// Brightness and tint of a media were not drawn from 15/10/2026 to the
    /// 1.7.0, and a media never saved since still carries what it had. They
    /// start from zero, so nothing changes on screen by updating. No schema
    /// change.
    /// </summary>
    public partial class ResetMediaColour : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql("UPDATE MediaItems SET Brightness = 0, Tint = NULL, TintStrength = 0;");

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
