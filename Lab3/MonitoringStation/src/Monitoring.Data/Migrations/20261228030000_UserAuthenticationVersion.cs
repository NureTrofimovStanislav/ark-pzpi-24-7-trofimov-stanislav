using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Monitoring.Data.Migrations;

[DbContext(typeof(MonitoringDbContext))]
[Migration("20261228030000_UserAuthenticationVersion")]
public sealed class UserAuthenticationVersion : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<long>(
            name: "AuthenticationVersion",
            table: "Users",
            type: "INTEGER",
            nullable: false,
            defaultValue: 1L
        );
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "AuthenticationVersion", table: "Users");
    }
}
