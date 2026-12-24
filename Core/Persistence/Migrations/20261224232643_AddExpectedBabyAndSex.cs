using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GuardianAngel.Core.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddExpectedBabyAndSex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsExpected",
                table: "BabyProfiles",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Sex",
                table: "BabyProfiles",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsExpected",
                table: "BabyProfiles");

            migrationBuilder.DropColumn(
                name: "Sex",
                table: "BabyProfiles");
        }
    }
}
