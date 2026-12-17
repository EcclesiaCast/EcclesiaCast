using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcclesiaCast.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddThemeGradientAndDesign : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "BackgroundAngle",
                table: "Themes",
                type: "REAL",
                nullable: false,
                defaultValue: 90.0);

            migrationBuilder.AddColumn<string>(
                name: "BackgroundColor2",
                table: "Themes",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DesignJson",
                table: "Themes",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BackgroundAngle",
                table: "Themes");

            migrationBuilder.DropColumn(
                name: "BackgroundColor2",
                table: "Themes");

            migrationBuilder.DropColumn(
                name: "DesignJson",
                table: "Themes");
        }
    }
}
