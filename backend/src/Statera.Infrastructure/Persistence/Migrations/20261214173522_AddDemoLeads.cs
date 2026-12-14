using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Statera.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDemoLeads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DemoLeads",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SubmittedUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    Phone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Facility = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FacilityType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Employees = table.Column<int>(type: "int", nullable: false),
                    Message = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Ref = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: true),
                    UtmSource = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    UtmMedium = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    UtmCampaign = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    UtmTerm = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    UtmContent = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DemoLeads", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DemoLeads");
        }
    }
}
