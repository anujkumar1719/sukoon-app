using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace dotnetapp.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipTypesIncluded : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MembershipPlanMassageTypes",
                columns: table => new
                {
                    MembershipPlanMassageTypeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    MembershipPlanId = table.Column<int>(type: "int", nullable: false),
                    MassageTypeId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MembershipPlanMassageTypes", x => x.MembershipPlanMassageTypeId);
                    table.ForeignKey(
                        name: "FK_MembershipPlanMassageTypes_MassageTypes_MassageTypeId",
                        column: x => x.MassageTypeId,
                        principalTable: "MassageTypes",
                        principalColumn: "MassageTypeId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MembershipPlanMassageTypes_MembershipPlans_MembershipPlanId",
                        column: x => x.MembershipPlanId,
                        principalTable: "MembershipPlans",
                        principalColumn: "MembershipPlanId",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_MembershipPlanMassageTypes_MassageTypeId",
                table: "MembershipPlanMassageTypes",
                column: "MassageTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_MembershipPlanMassageTypes_MembershipPlanId_MassageTypeId",
                table: "MembershipPlanMassageTypes",
                columns: new[] { "MembershipPlanId", "MassageTypeId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MembershipPlanMassageTypes");
        }
    }
}
