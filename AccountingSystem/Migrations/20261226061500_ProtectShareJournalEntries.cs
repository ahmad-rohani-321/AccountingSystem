using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccountingSystem.Migrations
{
    public partial class ProtectShareJournalEntries : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsShareRelated",
                table: "JournalEntries",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE "JournalEntries" AS entry
                SET "IsShareRelated" = 1
                WHERE entry."TransactionTypeID" = 16
                   OR EXISTS (
                       SELECT 1
                       FROM "AccountBalances" AS balance
                       JOIN "Accounts" AS account ON account."ID" = balance."AccountID"
                       WHERE balance."ID" = entry."AccountBalanceID"
                         AND (account."AccountTypeID" = 8 OR
                              (entry."TransactionTypeID" = 11 AND account."AccountTypeID" IN (1, 2)))
                   )
                   OR (entry."Remarks" <> '' AND EXISTS (
                       SELECT 1
                       FROM "JournalEntries" AS paired
                       JOIN "AccountBalances" AS balance ON balance."ID" = paired."AccountBalanceID"
                       JOIN "Accounts" AS account ON account."ID" = balance."AccountID"
                       WHERE account."AccountTypeID" = 8
                         AND paired."CreatedByUserId" = entry."CreatedByUserId"
                         AND paired."CreationDate" = entry."CreationDate"
                         AND paired."Remarks" = entry."Remarks"
                   ));
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "IsShareRelated", table: "JournalEntries");
        }
    }
}
