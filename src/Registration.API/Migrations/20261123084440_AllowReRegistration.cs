using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Registration.API.Migrations
{
    /// <inheritdoc />
    public partial class AllowReRegistration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CourseRegistrations_StudentId_CourseSectionId",
                table: "CourseRegistrations");

            migrationBuilder.CreateIndex(
                name: "IX_CourseRegistrations_StudentId_CourseSectionId",
                table: "CourseRegistrations",
                columns: new[] { "StudentId", "CourseSectionId" },
                unique: true,
                filter: "\"Status\" = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CourseRegistrations_StudentId_CourseSectionId",
                table: "CourseRegistrations");

            migrationBuilder.CreateIndex(
                name: "IX_CourseRegistrations_StudentId_CourseSectionId",
                table: "CourseRegistrations",
                columns: new[] { "StudentId", "CourseSectionId" },
                unique: true);
        }
    }
}
