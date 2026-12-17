using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Registration.API.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueRegistrationIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CourseRegistrations_StudentId",
                table: "CourseRegistrations");

            migrationBuilder.CreateIndex(
                name: "IX_CourseRegistrations_StudentId_CourseSectionId",
                table: "CourseRegistrations",
                columns: new[] { "StudentId", "CourseSectionId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CourseRegistrations_StudentId_CourseSectionId",
                table: "CourseRegistrations");

            migrationBuilder.CreateIndex(
                name: "IX_CourseRegistrations_StudentId",
                table: "CourseRegistrations",
                column: "StudentId");
        }
    }
}
