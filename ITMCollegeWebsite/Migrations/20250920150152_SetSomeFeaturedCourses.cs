using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ITMCollegeWebsite.Migrations
{
    /// <inheritdoc />
    public partial class SetSomeFeaturedCourses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Set first 3 courses as featured for homepage display
            migrationBuilder.Sql(@"
                UPDATE [Courses]
                SET [Featured] = 1
                WHERE [Id] IN (
                    SELECT TOP 3 [Id]
                    FROM [Courses]
                    ORDER BY [CreatedAtUtc]
                )
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
