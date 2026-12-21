using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDropsModule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "drops",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    BannerImageUrl = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    ReleaseDateUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Description = table.Column<string>(type: "jsonb", nullable: true),
                    Title = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_drops", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "product_drops",
                columns: table => new
                {
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    DropId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_product_drops", x => new { x.ProductId, x.DropId });
                    table.ForeignKey(
                        name: "FK_product_drops_drops_DropId",
                        column: x => x.DropId,
                        principalTable: "drops",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_product_drops_products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_drops_IsActive_ReleaseDateUtc",
                table: "drops",
                columns: new[] { "IsActive", "ReleaseDateUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_drops_Slug",
                table: "drops",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_product_drops_DropId",
                table: "product_drops",
                column: "DropId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "product_drops");

            migrationBuilder.DropTable(
                name: "drops");
        }
    }
}
