using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AccountingSystem.Migrations
{
    /// <inheritdoc />
    public partial class LinkMessageDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MessageId",
                table: "MessageDetails",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MessageDetails_MessageId",
                table: "MessageDetails",
                column: "MessageId");

            migrationBuilder.AddForeignKey(
                name: "FK_MessageDetails_Messages_MessageId",
                table: "MessageDetails",
                column: "MessageId",
                principalTable: "Messages",
                principalColumn: "ID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MessageDetails_Messages_MessageId",
                table: "MessageDetails");

            migrationBuilder.DropIndex(
                name: "IX_MessageDetails_MessageId",
                table: "MessageDetails");

            migrationBuilder.DropColumn(
                name: "MessageId",
                table: "MessageDetails");
        }
    }
}
