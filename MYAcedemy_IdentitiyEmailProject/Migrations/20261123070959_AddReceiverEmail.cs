using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MYAcedemy_IdentitiyEmailProject.Migrations
{
    /// <inheritdoc />
    public partial class AddReceiverEmail : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReceiverEmail",
                table: "Messages",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReceiverEmail",
                table: "Messages");
        }
    }
}
