using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCategoryShowOnHome : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "ShowOnHome",
                table: "categories",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ShowOnHome",
                table: "categories");
        }
    }
}
