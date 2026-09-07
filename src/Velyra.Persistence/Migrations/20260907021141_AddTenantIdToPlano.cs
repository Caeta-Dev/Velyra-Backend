using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Velyra.Persistence.Migrations
{
    public partial class AddTenantIdToPlano : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "Planos",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE Planos
                SET TenantId = '11111111-1111-1111-1111-111111111111'
                WHERE TenantId IS NULL
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantId",
                table: "Planos",
                type: "uniqueidentifier",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Planos");
        }
    }
}