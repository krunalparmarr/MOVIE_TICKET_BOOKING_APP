using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ShowService.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Movies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    DurationMinutes = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Movies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Shows",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MovieId = table.Column<int>(type: "int", nullable: false),
                    StartTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TheaterName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Shows", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Shows_Movies_MovieId",
                        column: x => x.MovieId,
                        principalTable: "Movies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ShowSeats",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShowId = table.Column<int>(type: "int", nullable: false),
                    SeatNumber = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Price = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    HoldToken = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    HoldExpiresAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShowSeats", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ShowSeats_Shows_ShowId",
                        column: x => x.ShowId,
                        principalTable: "Shows",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Movies",
                columns: new[] { "Id", "Description", "DurationMinutes", "Title" },
                values: new object[,]
                {
                    { 1, "A team of explorers travels through a wormhole in space in an attempt to ensure humanity's survival.", 169, "Interstellar" },
                    { 2, "Batman raises the stakes in his war on crime when the Joker plunges Gotham into chaos.", 152, "The Dark Knight" },
                    { 3, "A thief who steals corporate secrets through dream-sharing technology is given a chance at redemption.", 148, "Inception" }
                });

            migrationBuilder.InsertData(
                table: "Shows",
                columns: new[] { "Id", "MovieId", "StartTime", "TheaterName" },
                values: new object[,]
                {
                    { 1, 1, new DateTime(2027, 2, 12, 12, 30, 0, 0, DateTimeKind.Utc), "PVR Grand - Screen 1" },
                    { 2, 1, new DateTime(2027, 2, 12, 15, 30, 0, 0, DateTimeKind.Utc), "PVR Grand - Screen 2" },
                    { 3, 2, new DateTime(2027, 2, 13, 9, 0, 0, 0, DateTimeKind.Utc), "PVR Grand - Screen 1" },
                    { 4, 2, new DateTime(2027, 2, 13, 13, 0, 0, 0, DateTimeKind.Utc), "PVR Grand - Screen 3" },
                    { 5, 3, new DateTime(2027, 2, 14, 11, 30, 0, 0, DateTimeKind.Utc), "PVR Grand - Screen 1" },
                    { 6, 3, new DateTime(2027, 2, 14, 15, 0, 0, 0, DateTimeKind.Utc), "PVR Grand - Screen 2" }
                });

            migrationBuilder.InsertData(
                table: "ShowSeats",
                columns: new[] { "Id", "HoldExpiresAt", "HoldToken", "Price", "SeatNumber", "ShowId" },
                values: new object[,]
                {
                    { 1001, null, null, 200m, "A1", 1 },
                    { 1002, null, null, 200m, "A2", 1 },
                    { 1003, null, null, 200m, "A3", 1 },
                    { 1004, null, null, 200m, "A4", 1 },
                    { 1005, null, null, 200m, "A5", 1 },
                    { 1006, null, null, 200m, "A6", 1 },
                    { 1007, null, null, 200m, "A7", 1 },
                    { 1008, null, null, 200m, "A8", 1 },
                    { 1009, null, null, 200m, "B1", 1 },
                    { 1010, null, null, 200m, "B2", 1 },
                    { 1011, null, null, 200m, "B3", 1 },
                    { 1012, null, null, 200m, "B4", 1 },
                    { 1013, null, null, 200m, "B5", 1 },
                    { 1014, null, null, 200m, "B6", 1 },
                    { 1015, null, null, 200m, "B7", 1 },
                    { 1016, null, null, 200m, "B8", 1 },
                    { 1017, null, null, 200m, "C1", 1 },
                    { 1018, null, null, 200m, "C2", 1 },
                    { 1019, null, null, 200m, "C3", 1 },
                    { 1020, null, null, 200m, "C4", 1 },
                    { 1021, null, null, 200m, "C5", 1 },
                    { 1022, null, null, 200m, "C6", 1 },
                    { 1023, null, null, 200m, "C7", 1 },
                    { 1024, null, null, 200m, "C8", 1 },
                    { 1025, null, null, 200m, "D1", 1 },
                    { 1026, null, null, 200m, "D2", 1 },
                    { 1027, null, null, 200m, "D3", 1 },
                    { 1028, null, null, 200m, "D4", 1 },
                    { 1029, null, null, 200m, "D5", 1 },
                    { 1030, null, null, 200m, "D6", 1 },
                    { 1031, null, null, 200m, "D7", 1 },
                    { 1032, null, null, 200m, "D8", 1 },
                    { 1033, null, null, 200m, "E1", 1 },
                    { 1034, null, null, 200m, "E2", 1 },
                    { 1035, null, null, 200m, "E3", 1 },
                    { 1036, null, null, 200m, "E4", 1 },
                    { 1037, null, null, 200m, "E5", 1 },
                    { 1038, null, null, 200m, "E6", 1 },
                    { 1039, null, null, 200m, "E7", 1 },
                    { 1040, null, null, 200m, "E8", 1 },
                    { 1041, null, null, 200m, "F1", 1 },
                    { 1042, null, null, 200m, "F2", 1 },
                    { 1043, null, null, 200m, "F3", 1 },
                    { 1044, null, null, 200m, "F4", 1 },
                    { 1045, null, null, 200m, "F5", 1 },
                    { 1046, null, null, 200m, "F6", 1 },
                    { 1047, null, null, 200m, "F7", 1 },
                    { 1048, null, null, 200m, "F8", 1 },
                    { 2001, null, null, 200m, "A1", 2 },
                    { 2002, null, null, 200m, "A2", 2 },
                    { 2003, null, null, 200m, "A3", 2 },
                    { 2004, null, null, 200m, "A4", 2 },
                    { 2005, null, null, 200m, "A5", 2 },
                    { 2006, null, null, 200m, "A6", 2 },
                    { 2007, null, null, 200m, "A7", 2 },
                    { 2008, null, null, 200m, "A8", 2 },
                    { 2009, null, null, 200m, "B1", 2 },
                    { 2010, null, null, 200m, "B2", 2 },
                    { 2011, null, null, 200m, "B3", 2 },
                    { 2012, null, null, 200m, "B4", 2 },
                    { 2013, null, null, 200m, "B5", 2 },
                    { 2014, null, null, 200m, "B6", 2 },
                    { 2015, null, null, 200m, "B7", 2 },
                    { 2016, null, null, 200m, "B8", 2 },
                    { 2017, null, null, 200m, "C1", 2 },
                    { 2018, null, null, 200m, "C2", 2 },
                    { 2019, null, null, 200m, "C3", 2 },
                    { 2020, null, null, 200m, "C4", 2 },
                    { 2021, null, null, 200m, "C5", 2 },
                    { 2022, null, null, 200m, "C6", 2 },
                    { 2023, null, null, 200m, "C7", 2 },
                    { 2024, null, null, 200m, "C8", 2 },
                    { 2025, null, null, 200m, "D1", 2 },
                    { 2026, null, null, 200m, "D2", 2 },
                    { 2027, null, null, 200m, "D3", 2 },
                    { 2028, null, null, 200m, "D4", 2 },
                    { 2029, null, null, 200m, "D5", 2 },
                    { 2030, null, null, 200m, "D6", 2 },
                    { 2031, null, null, 200m, "D7", 2 },
                    { 2032, null, null, 200m, "D8", 2 },
                    { 2033, null, null, 200m, "E1", 2 },
                    { 2034, null, null, 200m, "E2", 2 },
                    { 2035, null, null, 200m, "E3", 2 },
                    { 2036, null, null, 200m, "E4", 2 },
                    { 2037, null, null, 200m, "E5", 2 },
                    { 2038, null, null, 200m, "E6", 2 },
                    { 2039, null, null, 200m, "E7", 2 },
                    { 2040, null, null, 200m, "E8", 2 },
                    { 2041, null, null, 200m, "F1", 2 },
                    { 2042, null, null, 200m, "F2", 2 },
                    { 2043, null, null, 200m, "F3", 2 },
                    { 2044, null, null, 200m, "F4", 2 },
                    { 2045, null, null, 200m, "F5", 2 },
                    { 2046, null, null, 200m, "F6", 2 },
                    { 2047, null, null, 200m, "F7", 2 },
                    { 2048, null, null, 200m, "F8", 2 },
                    { 3001, null, null, 200m, "A1", 3 },
                    { 3002, null, null, 200m, "A2", 3 },
                    { 3003, null, null, 200m, "A3", 3 },
                    { 3004, null, null, 200m, "A4", 3 },
                    { 3005, null, null, 200m, "A5", 3 },
                    { 3006, null, null, 200m, "A6", 3 },
                    { 3007, null, null, 200m, "A7", 3 },
                    { 3008, null, null, 200m, "A8", 3 },
                    { 3009, null, null, 200m, "B1", 3 },
                    { 3010, null, null, 200m, "B2", 3 },
                    { 3011, null, null, 200m, "B3", 3 },
                    { 3012, null, null, 200m, "B4", 3 },
                    { 3013, null, null, 200m, "B5", 3 },
                    { 3014, null, null, 200m, "B6", 3 },
                    { 3015, null, null, 200m, "B7", 3 },
                    { 3016, null, null, 200m, "B8", 3 },
                    { 3017, null, null, 200m, "C1", 3 },
                    { 3018, null, null, 200m, "C2", 3 },
                    { 3019, null, null, 200m, "C3", 3 },
                    { 3020, null, null, 200m, "C4", 3 },
                    { 3021, null, null, 200m, "C5", 3 },
                    { 3022, null, null, 200m, "C6", 3 },
                    { 3023, null, null, 200m, "C7", 3 },
                    { 3024, null, null, 200m, "C8", 3 },
                    { 3025, null, null, 200m, "D1", 3 },
                    { 3026, null, null, 200m, "D2", 3 },
                    { 3027, null, null, 200m, "D3", 3 },
                    { 3028, null, null, 200m, "D4", 3 },
                    { 3029, null, null, 200m, "D5", 3 },
                    { 3030, null, null, 200m, "D6", 3 },
                    { 3031, null, null, 200m, "D7", 3 },
                    { 3032, null, null, 200m, "D8", 3 },
                    { 3033, null, null, 200m, "E1", 3 },
                    { 3034, null, null, 200m, "E2", 3 },
                    { 3035, null, null, 200m, "E3", 3 },
                    { 3036, null, null, 200m, "E4", 3 },
                    { 3037, null, null, 200m, "E5", 3 },
                    { 3038, null, null, 200m, "E6", 3 },
                    { 3039, null, null, 200m, "E7", 3 },
                    { 3040, null, null, 200m, "E8", 3 },
                    { 3041, null, null, 200m, "F1", 3 },
                    { 3042, null, null, 200m, "F2", 3 },
                    { 3043, null, null, 200m, "F3", 3 },
                    { 3044, null, null, 200m, "F4", 3 },
                    { 3045, null, null, 200m, "F5", 3 },
                    { 3046, null, null, 200m, "F6", 3 },
                    { 3047, null, null, 200m, "F7", 3 },
                    { 3048, null, null, 200m, "F8", 3 },
                    { 4001, null, null, 200m, "A1", 4 },
                    { 4002, null, null, 200m, "A2", 4 },
                    { 4003, null, null, 200m, "A3", 4 },
                    { 4004, null, null, 200m, "A4", 4 },
                    { 4005, null, null, 200m, "A5", 4 },
                    { 4006, null, null, 200m, "A6", 4 },
                    { 4007, null, null, 200m, "A7", 4 },
                    { 4008, null, null, 200m, "A8", 4 },
                    { 4009, null, null, 200m, "B1", 4 },
                    { 4010, null, null, 200m, "B2", 4 },
                    { 4011, null, null, 200m, "B3", 4 },
                    { 4012, null, null, 200m, "B4", 4 },
                    { 4013, null, null, 200m, "B5", 4 },
                    { 4014, null, null, 200m, "B6", 4 },
                    { 4015, null, null, 200m, "B7", 4 },
                    { 4016, null, null, 200m, "B8", 4 },
                    { 4017, null, null, 200m, "C1", 4 },
                    { 4018, null, null, 200m, "C2", 4 },
                    { 4019, null, null, 200m, "C3", 4 },
                    { 4020, null, null, 200m, "C4", 4 },
                    { 4021, null, null, 200m, "C5", 4 },
                    { 4022, null, null, 200m, "C6", 4 },
                    { 4023, null, null, 200m, "C7", 4 },
                    { 4024, null, null, 200m, "C8", 4 },
                    { 4025, null, null, 200m, "D1", 4 },
                    { 4026, null, null, 200m, "D2", 4 },
                    { 4027, null, null, 200m, "D3", 4 },
                    { 4028, null, null, 200m, "D4", 4 },
                    { 4029, null, null, 200m, "D5", 4 },
                    { 4030, null, null, 200m, "D6", 4 },
                    { 4031, null, null, 200m, "D7", 4 },
                    { 4032, null, null, 200m, "D8", 4 },
                    { 4033, null, null, 200m, "E1", 4 },
                    { 4034, null, null, 200m, "E2", 4 },
                    { 4035, null, null, 200m, "E3", 4 },
                    { 4036, null, null, 200m, "E4", 4 },
                    { 4037, null, null, 200m, "E5", 4 },
                    { 4038, null, null, 200m, "E6", 4 },
                    { 4039, null, null, 200m, "E7", 4 },
                    { 4040, null, null, 200m, "E8", 4 },
                    { 4041, null, null, 200m, "F1", 4 },
                    { 4042, null, null, 200m, "F2", 4 },
                    { 4043, null, null, 200m, "F3", 4 },
                    { 4044, null, null, 200m, "F4", 4 },
                    { 4045, null, null, 200m, "F5", 4 },
                    { 4046, null, null, 200m, "F6", 4 },
                    { 4047, null, null, 200m, "F7", 4 },
                    { 4048, null, null, 200m, "F8", 4 },
                    { 5001, null, null, 200m, "A1", 5 },
                    { 5002, null, null, 200m, "A2", 5 },
                    { 5003, null, null, 200m, "A3", 5 },
                    { 5004, null, null, 200m, "A4", 5 },
                    { 5005, null, null, 200m, "A5", 5 },
                    { 5006, null, null, 200m, "A6", 5 },
                    { 5007, null, null, 200m, "A7", 5 },
                    { 5008, null, null, 200m, "A8", 5 },
                    { 5009, null, null, 200m, "B1", 5 },
                    { 5010, null, null, 200m, "B2", 5 },
                    { 5011, null, null, 200m, "B3", 5 },
                    { 5012, null, null, 200m, "B4", 5 },
                    { 5013, null, null, 200m, "B5", 5 },
                    { 5014, null, null, 200m, "B6", 5 },
                    { 5015, null, null, 200m, "B7", 5 },
                    { 5016, null, null, 200m, "B8", 5 },
                    { 5017, null, null, 200m, "C1", 5 },
                    { 5018, null, null, 200m, "C2", 5 },
                    { 5019, null, null, 200m, "C3", 5 },
                    { 5020, null, null, 200m, "C4", 5 },
                    { 5021, null, null, 200m, "C5", 5 },
                    { 5022, null, null, 200m, "C6", 5 },
                    { 5023, null, null, 200m, "C7", 5 },
                    { 5024, null, null, 200m, "C8", 5 },
                    { 5025, null, null, 200m, "D1", 5 },
                    { 5026, null, null, 200m, "D2", 5 },
                    { 5027, null, null, 200m, "D3", 5 },
                    { 5028, null, null, 200m, "D4", 5 },
                    { 5029, null, null, 200m, "D5", 5 },
                    { 5030, null, null, 200m, "D6", 5 },
                    { 5031, null, null, 200m, "D7", 5 },
                    { 5032, null, null, 200m, "D8", 5 },
                    { 5033, null, null, 200m, "E1", 5 },
                    { 5034, null, null, 200m, "E2", 5 },
                    { 5035, null, null, 200m, "E3", 5 },
                    { 5036, null, null, 200m, "E4", 5 },
                    { 5037, null, null, 200m, "E5", 5 },
                    { 5038, null, null, 200m, "E6", 5 },
                    { 5039, null, null, 200m, "E7", 5 },
                    { 5040, null, null, 200m, "E8", 5 },
                    { 5041, null, null, 200m, "F1", 5 },
                    { 5042, null, null, 200m, "F2", 5 },
                    { 5043, null, null, 200m, "F3", 5 },
                    { 5044, null, null, 200m, "F4", 5 },
                    { 5045, null, null, 200m, "F5", 5 },
                    { 5046, null, null, 200m, "F6", 5 },
                    { 5047, null, null, 200m, "F7", 5 },
                    { 5048, null, null, 200m, "F8", 5 },
                    { 6001, null, null, 200m, "A1", 6 },
                    { 6002, null, null, 200m, "A2", 6 },
                    { 6003, null, null, 200m, "A3", 6 },
                    { 6004, null, null, 200m, "A4", 6 },
                    { 6005, null, null, 200m, "A5", 6 },
                    { 6006, null, null, 200m, "A6", 6 },
                    { 6007, null, null, 200m, "A7", 6 },
                    { 6008, null, null, 200m, "A8", 6 },
                    { 6009, null, null, 200m, "B1", 6 },
                    { 6010, null, null, 200m, "B2", 6 },
                    { 6011, null, null, 200m, "B3", 6 },
                    { 6012, null, null, 200m, "B4", 6 },
                    { 6013, null, null, 200m, "B5", 6 },
                    { 6014, null, null, 200m, "B6", 6 },
                    { 6015, null, null, 200m, "B7", 6 },
                    { 6016, null, null, 200m, "B8", 6 },
                    { 6017, null, null, 200m, "C1", 6 },
                    { 6018, null, null, 200m, "C2", 6 },
                    { 6019, null, null, 200m, "C3", 6 },
                    { 6020, null, null, 200m, "C4", 6 },
                    { 6021, null, null, 200m, "C5", 6 },
                    { 6022, null, null, 200m, "C6", 6 },
                    { 6023, null, null, 200m, "C7", 6 },
                    { 6024, null, null, 200m, "C8", 6 },
                    { 6025, null, null, 200m, "D1", 6 },
                    { 6026, null, null, 200m, "D2", 6 },
                    { 6027, null, null, 200m, "D3", 6 },
                    { 6028, null, null, 200m, "D4", 6 },
                    { 6029, null, null, 200m, "D5", 6 },
                    { 6030, null, null, 200m, "D6", 6 },
                    { 6031, null, null, 200m, "D7", 6 },
                    { 6032, null, null, 200m, "D8", 6 },
                    { 6033, null, null, 200m, "E1", 6 },
                    { 6034, null, null, 200m, "E2", 6 },
                    { 6035, null, null, 200m, "E3", 6 },
                    { 6036, null, null, 200m, "E4", 6 },
                    { 6037, null, null, 200m, "E5", 6 },
                    { 6038, null, null, 200m, "E6", 6 },
                    { 6039, null, null, 200m, "E7", 6 },
                    { 6040, null, null, 200m, "E8", 6 },
                    { 6041, null, null, 200m, "F1", 6 },
                    { 6042, null, null, 200m, "F2", 6 },
                    { 6043, null, null, 200m, "F3", 6 },
                    { 6044, null, null, 200m, "F4", 6 },
                    { 6045, null, null, 200m, "F5", 6 },
                    { 6046, null, null, 200m, "F6", 6 },
                    { 6047, null, null, 200m, "F7", 6 },
                    { 6048, null, null, 200m, "F8", 6 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Shows_MovieId",
                table: "Shows",
                column: "MovieId");

            migrationBuilder.CreateIndex(
                name: "IX_Shows_StartTime",
                table: "Shows",
                column: "StartTime");

            migrationBuilder.CreateIndex(
                name: "IX_ShowSeats_Status_HoldExpiresAt",
                table: "ShowSeats",
                columns: new[] { "Status", "HoldExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "UX_ShowSeats_ShowId_SeatNumber",
                table: "ShowSeats",
                columns: new[] { "ShowId", "SeatNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ShowSeats");

            migrationBuilder.DropTable(
                name: "Shows");

            migrationBuilder.DropTable(
                name: "Movies");
        }
    }
}
