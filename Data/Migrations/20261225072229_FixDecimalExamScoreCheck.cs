using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DemoMVC.Data.Migrations
{
    /// <inheritdoc />
    public partial class FixDecimalExamScoreCheck : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Exams_ScoreRange",
                table: "Exams");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Exams_ScoreRange",
                table: "Exams",
                sql: "CAST(MaximumScore AS REAL) > 0 AND CAST(PassingScore AS REAL) >= 0 AND CAST(PassingScore AS REAL) <= CAST(MaximumScore AS REAL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Exams_ScoreRange",
                table: "Exams");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Exams_ScoreRange",
                table: "Exams",
                sql: "MaximumScore > 0 AND PassingScore >= 0 AND PassingScore <= MaximumScore");
        }
    }
}
