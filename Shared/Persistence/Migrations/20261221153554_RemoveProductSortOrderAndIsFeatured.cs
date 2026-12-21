using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Api.Shared.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveProductSortOrderAndIsFeatured : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_products_IsActive_IsFeatured_SortOrder",
                table: "products");

            migrationBuilder.DropIndex(
                name: "IX_product_prices_ProductId",
                table: "product_prices");

            migrationBuilder.DropCheckConstraint(
                name: "CK_product_color_variants_override_compare_at_non_negative",
                table: "product_color_variants");

            migrationBuilder.DropCheckConstraint(
                name: "CK_product_color_variants_override_price_non_negative",
                table: "product_color_variants");

            migrationBuilder.DropColumn(
                name: "IsFeatured",
                table: "products");

            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "products");

            migrationBuilder.DropColumn(
                name: "OverrideCompareAtPriceAmount",
                table: "product_color_variants");

            migrationBuilder.DropColumn(
                name: "OverridePriceAmount",
                table: "product_color_variants");

            migrationBuilder.AddColumn<Guid>(
                name: "ColorVariantId",
                table: "product_prices",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_products_IsActive_CreatedAtUtc",
                table: "products",
                columns: new[] { "IsActive", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_product_prices_ColorVariantId",
                table: "product_prices",
                column: "ColorVariantId");

            migrationBuilder.CreateIndex(
                name: "IX_product_prices_ProductId_base_active",
                table: "product_prices",
                column: "ProductId",
                unique: true,
                filter: "\"IsActive\" = true AND \"ColorVariantId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_product_prices_ProductId_ColorVariantId_active",
                table: "product_prices",
                columns: new[] { "ProductId", "ColorVariantId" },
                unique: true,
                filter: "\"IsActive\" = true AND \"ColorVariantId\" IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_product_prices_product_color_variants_ColorVariantId",
                table: "product_prices",
                column: "ColorVariantId",
                principalTable: "product_color_variants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_product_prices_product_color_variants_ColorVariantId",
                table: "product_prices");

            migrationBuilder.DropIndex(
                name: "IX_products_IsActive_CreatedAtUtc",
                table: "products");

            migrationBuilder.DropIndex(
                name: "IX_product_prices_ColorVariantId",
                table: "product_prices");

            migrationBuilder.DropIndex(
                name: "IX_product_prices_ProductId_base_active",
                table: "product_prices");

            migrationBuilder.DropIndex(
                name: "IX_product_prices_ProductId_ColorVariantId_active",
                table: "product_prices");

            migrationBuilder.DropColumn(
                name: "ColorVariantId",
                table: "product_prices");

            migrationBuilder.AddColumn<bool>(
                name: "IsFeatured",
                table: "products",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "products",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "OverrideCompareAtPriceAmount",
                table: "product_color_variants",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "OverridePriceAmount",
                table: "product_color_variants",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_products_IsActive_IsFeatured_SortOrder",
                table: "products",
                columns: new[] { "IsActive", "IsFeatured", "SortOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_product_prices_ProductId",
                table: "product_prices",
                column: "ProductId",
                unique: true,
                filter: "\"IsActive\" = true");

            migrationBuilder.AddCheckConstraint(
                name: "CK_product_color_variants_override_compare_at_non_negative",
                table: "product_color_variants",
                sql: "\"OverrideCompareAtPriceAmount\" IS NULL OR \"OverrideCompareAtPriceAmount\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_product_color_variants_override_price_non_negative",
                table: "product_color_variants",
                sql: "\"OverridePriceAmount\" IS NULL OR \"OverridePriceAmount\" >= 0");
        }
    }
}
