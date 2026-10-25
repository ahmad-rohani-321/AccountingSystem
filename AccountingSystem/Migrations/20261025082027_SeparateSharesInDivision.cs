using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccountingSystem.Migrations
{
    /// <inheritdoc />
    public partial class SeparateSharesInDivision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SharesDividers_SharesCalculatorID_AccountId",
                table: "SharesDividers");

            migrationBuilder.AddColumn<int>(
                name: "ShareId",
                table: "SharesDividers",
                type: "INTEGER",
                nullable: true);







            migrationBuilder.CreateIndex(
                name: "IX_SharesDividers_SharesCalculatorID_ShareId",
                table: "SharesDividers",
                columns: new[] { "SharesCalculatorID", "ShareId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SharesDividers_SharesCalculatorID_ShareId",
                table: "SharesDividers");

            migrationBuilder.DropColumn(
                name: "ShareId",
                table: "SharesDividers");







            migrationBuilder.CreateIndex(
                name: "IX_SharesDividers_SharesCalculatorID_AccountId",
                table: "SharesDividers",
                columns: new[] { "SharesCalculatorID", "AccountId" },
                unique: true);
        }
    }
}
