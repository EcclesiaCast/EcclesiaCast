using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcclesiaCast.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEnterExitTransitions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EnterTransition",
                table: "Themes",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<double>(
                name: "EnterTransitionMs",
                table: "Themes",
                type: "REAL",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<int>(
                name: "ExitTransition",
                table: "Themes",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<double>(
                name: "ExitTransitionMs",
                table: "Themes",
                type: "REAL",
                nullable: false,
                defaultValue: 0.0);

            // Until now a theme had one transition for the three moments:
            // every saved theme keeps looking exactly as it did.
            migrationBuilder.Sql(
                "UPDATE Themes SET EnterTransition = \"Transition\", EnterTransitionMs = TransitionMs, " +
                "ExitTransition = \"Transition\", ExitTransitionMs = TransitionMs;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EnterTransition",
                table: "Themes");

            migrationBuilder.DropColumn(
                name: "EnterTransitionMs",
                table: "Themes");

            migrationBuilder.DropColumn(
                name: "ExitTransition",
                table: "Themes");

            migrationBuilder.DropColumn(
                name: "ExitTransitionMs",
                table: "Themes");
        }
    }
}
