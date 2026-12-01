using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Audex.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SimplifyCurrencyRateHistoryToSingleCurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CurrencyRateHistory_Currency_BaseCurrencyId",
                table: "CurrencyRateHistory");

            migrationBuilder.DropForeignKey(
                name: "FK_CurrencyRateHistory_Currency_QuoteCurrencyId",
                table: "CurrencyRateHistory");

            migrationBuilder.DropIndex(
                name: "IX_CurrencyRateHistory_BaseCurrencyId_QuoteCurrencyId_Date",
                table: "CurrencyRateHistory");

            migrationBuilder.DropIndex(
                name: "IX_CurrencyRateHistory_QuoteCurrencyId",
                table: "CurrencyRateHistory");

            migrationBuilder.DropColumn(
                name: "QuoteCurrencyId",
                table: "CurrencyRateHistory");

            migrationBuilder.RenameColumn(
                name: "BaseCurrencyId",
                table: "CurrencyRateHistory",
                newName: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IX_CurrencyRateHistory_CurrencyId_Date",
                table: "CurrencyRateHistory",
                columns: new[] { "CurrencyId", "Date" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CurrencyRateHistory_Currency_CurrencyId",
                table: "CurrencyRateHistory",
                column: "CurrencyId",
                principalTable: "Currency",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CurrencyRateHistory_Currency_CurrencyId",
                table: "CurrencyRateHistory");

            migrationBuilder.DropIndex(
                name: "IX_CurrencyRateHistory_CurrencyId_Date",
                table: "CurrencyRateHistory");

            migrationBuilder.RenameColumn(
                name: "CurrencyId",
                table: "CurrencyRateHistory",
                newName: "BaseCurrencyId");

            migrationBuilder.AddColumn<Guid>(
                name: "QuoteCurrencyId",
                table: "CurrencyRateHistory",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_CurrencyRateHistory_BaseCurrencyId_QuoteCurrencyId_Date",
                table: "CurrencyRateHistory",
                columns: new[] { "BaseCurrencyId", "QuoteCurrencyId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurrencyRateHistory_QuoteCurrencyId",
                table: "CurrencyRateHistory",
                column: "QuoteCurrencyId");

            migrationBuilder.AddForeignKey(
                name: "FK_CurrencyRateHistory_Currency_BaseCurrencyId",
                table: "CurrencyRateHistory",
                column: "BaseCurrencyId",
                principalTable: "Currency",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_CurrencyRateHistory_Currency_QuoteCurrencyId",
                table: "CurrencyRateHistory",
                column: "QuoteCurrencyId",
                principalTable: "Currency",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
