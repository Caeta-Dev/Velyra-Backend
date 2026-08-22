using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Velyra.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantIdToAluno : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // O valor default "11111111-1111-1111-1111-111111111111" é adotado temporariamente para preenchimento de
            // registros legados existentes no banco de dados e compatibilidade da migração.
            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "Alunos",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("11111111-1111-1111-1111-111111111111"));

            migrationBuilder.CreateIndex(
                name: "IX_Alunos_TenantId_CPF",
                table: "Alunos",
                columns: new[] { "TenantId", "CPF" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Alunos_TenantId_CPF",
                table: "Alunos");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "Alunos");
        }
    }
}
