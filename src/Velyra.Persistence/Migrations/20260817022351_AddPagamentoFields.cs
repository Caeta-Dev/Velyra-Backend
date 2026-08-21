using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Velyra.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPagamentoFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Acompanhamento",
                table: "Pagamentos",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DataRegistro",
                table: "Pagamentos",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DataVencimento",
                table: "Pagamentos",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Acompanhamento",
                table: "Pagamentos");

            migrationBuilder.DropColumn(
                name: "DataRegistro",
                table: "Pagamentos");

            migrationBuilder.DropColumn(
                name: "DataVencimento",
                table: "Pagamentos");
        }
    }
}
