using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SporAkademi.Infrastructure.Persistence;

#nullable disable

namespace SporAkademi.Infrastructure.Migrations
{
    /// <summary>S-02 (DEC-712, DEC-731): the SaaS plan catalog. Every scope reads it; only work without a school writes it.</summary>
    public partial class AddPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "plans",
                schema: "tenancy",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    billing_period = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    features = table.Column<string[]>(type: "text[]", maxLength: 64, nullable: false),
                    trial_days = table.Column<int>(type: "integer", nullable: false),
                    is_default = table.Column<bool>(type: "boolean", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    base_price_amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    base_price_currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    limit_coaches = table.Column<int>(type: "integer", nullable: true),
                    limit_groups = table.Column<int>(type: "integer", nullable: true),
                    limit_storage_mb = table.Column<int>(type: "integer", nullable: true),
                    limit_students = table.Column<int>(type: "integer", nullable: true),
                    tiers = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_plans", x => x.id);
                    table.CheckConstraint("ck_plans_base_price", "base_price_amount >= 0");
                    table.CheckConstraint("ck_plans_trial_days", "trial_days BETWEEN 0 AND 90");
                });

            migrationBuilder.CreateIndex(
                name: "ix_plans_code",
                schema: "tenancy",
                table: "plans",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_plans_is_default",
                schema: "tenancy",
                table: "plans",
                column: "is_default",
                unique: true,
                filter: "is_default");

            migrationBuilder.Sql(RowLevelSecurity.ForCatalogTable("tenancy", "plans"));
            migrationBuilder.Sql(RowLevelSecurity.PlatformWritesOnly("tenancy", "plans"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(RowLevelSecurity.DropPlatformWritesOnly("tenancy", "plans"));
            migrationBuilder.Sql(RowLevelSecurity.Drop("tenancy", "plans"));

            migrationBuilder.DropTable(
                name: "plans",
                schema: "tenancy");
        }
    }
}
