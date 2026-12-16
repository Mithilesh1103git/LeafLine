using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LeafLine.Migrations;

/// <inheritdoc />
public partial class _20261215142314_InitialUser : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Password",
            table: "AspNetUsers");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Password",
            table: "AspNetUsers",
            type: "text",
            nullable: false,
            defaultValue: "");
    }
}
