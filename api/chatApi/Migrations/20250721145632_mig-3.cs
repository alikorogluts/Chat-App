using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace chatApi.Migrations
{
    public partial class mig3 : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CodeExpireTime",
                table: "Users");

            migrationBuilder.RenameColumn(
                name: "LightMode",
                table: "Backgrounds",
                newName: "Web");

            migrationBuilder.RenameColumn(
                name: "DarkMode",
                table: "Backgrounds",
                newName: "Mobil");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Web",
                table: "Backgrounds",
                newName: "LightMode");

            migrationBuilder.RenameColumn(
                name: "Mobil",
                table: "Backgrounds",
                newName: "DarkMode");

            migrationBuilder.AddColumn<DateTime>(
                name: "CodeExpireTime",
                table: "Users",
                type: "datetime2",
                nullable: true);
        }
    }
}
