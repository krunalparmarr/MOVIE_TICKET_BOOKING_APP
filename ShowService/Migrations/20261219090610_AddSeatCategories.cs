using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShowService.Migrations
{
    /// <inheritdoc />
    public partial class AddSeatCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing seats default to Regular (0) - no rows are deleted or rebuilt.
            migrationBuilder.AddColumn<int>(
                name: "Category",
                table: "ShowSeats",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Rows E-F are Premium and get the Premium price; all other seats stay Regular at 200.
            migrationBuilder.Sql("""
                UPDATE [ShowSeats]
                SET [Category] = 1, [Price] = 350.00
                WHERE LEFT([SeatNumber], 1) IN ('E', 'F');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE [ShowSeats]
                SET [Price] = 200.00
                WHERE [Category] = 1;
                """);

            migrationBuilder.DropColumn(
                name: "Category",
                table: "ShowSeats");
        }
    }
}
