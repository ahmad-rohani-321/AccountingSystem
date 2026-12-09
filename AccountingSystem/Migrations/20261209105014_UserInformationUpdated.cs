using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccountingSystem.Migrations
{
    /// <inheritdoc />
    public partial class UserInformationUpdated : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AccountContacts",
                keyColumn: "ID",
                keyValue: 1,
                column: "CreationDate",
                value: new DateTime(2026, 12, 9, 15, 20, 13, 462, DateTimeKind.Local).AddTicks(4160));

            migrationBuilder.UpdateData(
                table: "Accounts",
                keyColumn: "ID",
                keyValue: 1,
                column: "CreationDate",
                value: new DateTime(2026, 12, 9, 15, 20, 13, 462, DateTimeKind.Local).AddTicks(2875));

            migrationBuilder.UpdateData(
                table: "Currencies",
                keyColumn: "ID",
                keyValue: 1,
                column: "CreationDate",
                value: new DateTime(2026, 12, 9, 15, 20, 13, 462, DateTimeKind.Local).AddTicks(7929));

            migrationBuilder.UpdateData(
                table: "Currencies",
                keyColumn: "ID",
                keyValue: 2,
                column: "CreationDate",
                value: new DateTime(2026, 12, 9, 15, 20, 13, 462, DateTimeKind.Local).AddTicks(7936));

            migrationBuilder.UpdateData(
                table: "User",
                keyColumn: "Id",
                keyValue: "f5b9b7e7-2d3a-4b4d-a1b5-1b3f2a7a9e01",
                columns: new[] { "PasswordHash", "RecoveryCode" },
                values: new object[] { "AQAAAAIAAYagAAAAEL62dX5QJDufxVt+onp+RlIB5yAKL+dYsJUTmCDof86k4QyQrgo9Z+8Zs1JU3dic2Q==", "123456789" });

            migrationBuilder.UpdateData(
                table: "UserRole",
                keyColumns: new[] { "RoleId", "UserId" },
                keyValues: new object[] { "65a02658-9b8d-4505-95af-5edd8634bb35", "f5b9b7e7-2d3a-4b4d-a1b5-1b3f2a7a9e01" },
                column: "CreationDate",
                value: new DateTime(2026, 12, 9, 15, 20, 13, 460, DateTimeKind.Local).AddTicks(4856));

            migrationBuilder.UpdateData(
                table: "WareHouses",
                keyColumn: "ID",
                keyValue: 1,
                column: "CreationDate",
                value: new DateTime(2026, 12, 9, 15, 20, 13, 461, DateTimeKind.Local).AddTicks(9434));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "AccountContacts",
                keyColumn: "ID",
                keyValue: 1,
                column: "CreationDate",
                value: new DateTime(2026, 12, 9, 15, 15, 52, 776, DateTimeKind.Local).AddTicks(4664));

            migrationBuilder.UpdateData(
                table: "Accounts",
                keyColumn: "ID",
                keyValue: 1,
                column: "CreationDate",
                value: new DateTime(2026, 12, 9, 15, 15, 52, 776, DateTimeKind.Local).AddTicks(2572));

            migrationBuilder.UpdateData(
                table: "Currencies",
                keyColumn: "ID",
                keyValue: 1,
                column: "CreationDate",
                value: new DateTime(2026, 12, 9, 15, 15, 52, 777, DateTimeKind.Local).AddTicks(387));

            migrationBuilder.UpdateData(
                table: "Currencies",
                keyColumn: "ID",
                keyValue: 2,
                column: "CreationDate",
                value: new DateTime(2026, 12, 9, 15, 15, 52, 777, DateTimeKind.Local).AddTicks(397));

            migrationBuilder.UpdateData(
                table: "User",
                keyColumn: "Id",
                keyValue: "f5b9b7e7-2d3a-4b4d-a1b5-1b3f2a7a9e01",
                columns: new[] { "PasswordHash", "RecoveryCode" },
                values: new object[] { "AQAAAAIAAYagAAAAEGdcck/tQd5BYpSpZEsZeT++Qw9qmJuV3zHTI/R65T5iAcl3FnpigpVg/dt/Em5s5A==", "" });

            migrationBuilder.UpdateData(
                table: "UserRole",
                keyColumns: new[] { "RoleId", "UserId" },
                keyValues: new object[] { "65a02658-9b8d-4505-95af-5edd8634bb35", "f5b9b7e7-2d3a-4b4d-a1b5-1b3f2a7a9e01" },
                column: "CreationDate",
                value: new DateTime(2026, 12, 9, 15, 15, 52, 773, DateTimeKind.Local).AddTicks(4741));

            migrationBuilder.UpdateData(
                table: "WareHouses",
                keyColumn: "ID",
                keyValue: 1,
                column: "CreationDate",
                value: new DateTime(2026, 12, 9, 15, 15, 52, 775, DateTimeKind.Local).AddTicks(7258));
        }
    }
}
