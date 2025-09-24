using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITMCollegeWebsite.Migrations
{
    /// <inheritdoc />
    public partial class UpdateExistingAdmissionDates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Update existing admission records where ApplicationDate is default value
            migrationBuilder.Sql(@"
                UPDATE [Admissions]
                SET [ApplicationDate] = [CreatedAtUtc]
                WHERE [ApplicationDate] = '0001-01-01T00:00:00.0000000'
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
