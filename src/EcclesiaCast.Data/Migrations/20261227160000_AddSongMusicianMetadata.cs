using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EcclesiaCast.Data.Migrations;

[DbContext(typeof(Persistence.AppDbContext))]
[Migration("20261227160000_AddSongMusicianMetadata")]
public partial class AddSongMusicianMetadata : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Key",
            table: "Songs",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "TimeSignature",
            table: "Songs",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "Bpm",
            table: "Songs",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Mode",
            table: "Songs",
            type: "TEXT",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "BeatsPerChord",
            table: "Songs",
            type: "INTEGER",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "TransposeSemitones",
            table: "PlaylistItems",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "Key", table: "Songs");
        migrationBuilder.DropColumn(name: "TimeSignature", table: "Songs");
        migrationBuilder.DropColumn(name: "Bpm", table: "Songs");
        migrationBuilder.DropColumn(name: "Mode", table: "Songs");
        migrationBuilder.DropColumn(name: "BeatsPerChord", table: "Songs");
        migrationBuilder.DropColumn(name: "TransposeSemitones", table: "PlaylistItems");
    }
}
