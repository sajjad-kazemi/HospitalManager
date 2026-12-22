using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdentityService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRolePermissions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RolePermissionSets",
                columns: table => new
                {
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolePermissionSets", x => x.RoleId);
                    table.ForeignKey(
                        name: "FK_RolePermissionSets_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RolePermissions",
                columns: table => new
                {
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PermissionKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolePermissions", x => new { x.RoleId, x.PermissionKey });
                    table.ForeignKey(
                        name: "FK_RolePermissions_RolePermissionSets_RoleId",
                        column: x => x.RoleId,
                        principalTable: "RolePermissionSets",
                        principalColumn: "RoleId",
                        onDelete: ReferentialAction.Cascade);
                });
            migrationBuilder.Sql("""
                INSERT INTO RolePermissionSets (RoleId, Version)
                SELECT Id, NEWID() FROM AspNetRoles WHERE Name IN ('Receptionist','Doctor','Nurse');
                INSERT INTO RolePermissions (RoleId, PermissionKey)
                SELECT r.Id, defaults.PermissionKey FROM AspNetRoles r
                JOIN (VALUES
                    ('Receptionist', 'patients.read'),
                    ('Receptionist', 'patients.create'),
                    ('Receptionist', 'patients.edit'),
                    ('Receptionist', 'admissions.read'),
                    ('Receptionist', 'admissions.create'),
                    ('Receptionist', 'admissions.assign'),
                    ('Receptionist', 'discharges.read'),
                    ('Receptionist', 'discharges.complete'),
                    ('Receptionist', 'departments.read'),
                    ('Doctor', 'patients.read'),
                    ('Doctor', 'admissions.read'),
                    ('Doctor', 'records.read'),
                    ('Doctor', 'records.create'),
                    ('Doctor', 'transfers.read'),
                    ('Doctor', 'transfers.approve'),
                    ('Doctor', 'transfers.reject'),
                    ('Doctor', 'discharges.read'),
                    ('Doctor', 'discharges.approve'),
                    ('Doctor', 'discharges.reject'),
                    ('Doctor', 'departments.read'),
                    ('Nurse', 'patients.read'),
                    ('Nurse', 'admissions.read'),
                    ('Nurse', 'transfers.read'),
                    ('Nurse', 'transfers.request'),
                    ('Nurse', 'transfers.complete'),
                    ('Nurse', 'discharges.read'),
                    ('Nurse', 'discharges.request'),
                    ('Nurse', 'departments.read')
                ) defaults(RoleName, PermissionKey) ON r.Name = defaults.RoleName;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RolePermissions");

            migrationBuilder.DropTable(
                name: "RolePermissionSets");
        }
    }
}
