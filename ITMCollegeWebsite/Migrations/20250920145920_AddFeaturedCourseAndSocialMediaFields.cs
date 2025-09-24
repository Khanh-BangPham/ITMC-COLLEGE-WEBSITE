using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITMCollegeWebsite.Migrations
{
    /// <inheritdoc />
    public partial class AddFeaturedCourseAndSocialMediaFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LinkedInUrl",
                table: "Faculties",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PersonalWebsite",
                table: "Faculties",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TwitterUrl",
                table: "Faculties",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Location",
                table: "Facilities",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Featured",
                table: "Courses",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApplicationDate",
                table: "Admissions",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<decimal>(
                name: "Score",
                table: "Admissions",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "Admissions",
                type: "nvarchar(450)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Admissions_UserId",
                table: "Admissions",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Admissions_AspNetUsers_UserId",
                table: "Admissions",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Admissions_AspNetUsers_UserId",
                table: "Admissions");

            migrationBuilder.DropIndex(
                name: "IX_Admissions_UserId",
                table: "Admissions");

            migrationBuilder.DropColumn(
                name: "LinkedInUrl",
                table: "Faculties");

            migrationBuilder.DropColumn(
                name: "PersonalWebsite",
                table: "Faculties");

            migrationBuilder.DropColumn(
                name: "TwitterUrl",
                table: "Faculties");

            migrationBuilder.DropColumn(
                name: "Location",
                table: "Facilities");

            migrationBuilder.DropColumn(
                name: "Featured",
                table: "Courses");

            migrationBuilder.DropColumn(
                name: "ApplicationDate",
                table: "Admissions");

            migrationBuilder.DropColumn(
                name: "Score",
                table: "Admissions");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "Admissions");
        }
    }
}
