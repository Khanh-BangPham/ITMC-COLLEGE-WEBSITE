using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITMCollegeWebsite.Migrations
{
    /// <inheritdoc />
    public partial class UpdatePaymentAndUserModels_Safe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "StudentId",
                table: "Payments",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64);

            // Add temporary column for status conversion
            migrationBuilder.AddColumn<int>(
                name: "StatusTemp",
                table: "Payments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Convert existing string values to enum integers
            migrationBuilder.Sql(@"
                UPDATE Payments
                SET StatusTemp = CASE
                    WHEN Status = 'Pending' OR Status = 'Created' THEN 0
                    WHEN Status = 'Completed' THEN 1
                    WHEN Status = 'Failed' THEN 2
                    WHEN Status = 'Refunded' THEN 3
                    WHEN Status = 'Cancelled' THEN 4
                    ELSE 0
                END");

            // Drop the old Status column
            migrationBuilder.DropColumn(
                name: "Status",
                table: "Payments");

            // Rename the temporary column to Status
            migrationBuilder.RenameColumn(
                name: "StatusTemp",
                table: "Payments",
                newName: "Status");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Payments",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Payments",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "Payments",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PaymentId",
                table: "Payments",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "PaymentMethod",
                table: "Payments",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FirstName",
                table: "AspNetUsers",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "LastName",
                table: "AspNetUsers",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "PaymentId",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "PaymentMethod",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "FirstName",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "LastName",
                table: "AspNetUsers");

            // Convert Status back to string column
            migrationBuilder.AddColumn<string>(
                name: "StatusTemp",
                table: "Payments",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");

            // Convert integer values back to strings
            migrationBuilder.Sql(@"
                UPDATE Payments
                SET StatusTemp = CASE
                    WHEN Status = 0 THEN 'Pending'
                    WHEN Status = 1 THEN 'Completed'
                    WHEN Status = 2 THEN 'Failed'
                    WHEN Status = 3 THEN 'Refunded'
                    WHEN Status = 4 THEN 'Cancelled'
                    ELSE 'Pending'
                END");

            // Drop the integer Status column
            migrationBuilder.DropColumn(
                name: "Status",
                table: "Payments");

            // Rename temp column back to Status
            migrationBuilder.RenameColumn(
                name: "StatusTemp",
                table: "Payments",
                newName: "Status");

            migrationBuilder.AlterColumn<string>(
                name: "StudentId",
                table: "Payments",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64,
                oldNullable: true);
        }
    }
}
