using System;
using Microsoft.EntityFrameworkCore.Migrations;
using SporAkademi.Infrastructure.Persistence;

#nullable disable

namespace SporAkademi.Infrastructure.Migrations
{
    /// <summary>
    /// S-03 (DEC-714, DEC-720, DEC-731): school subscriptions, their period charges and manual payments, as platform tables
    /// only work without a school writes; and <c>tenancy.school_usage</c>, the narrow read across schools that counts what a
    /// school holds (DEC-718).
    /// </summary>
    public partial class AddSubscriptions : Migration
    {
        private static readonly string[] Tables = ["subscriptions", "subscription_charges", "subscription_payments"];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "subscriptions",
                schema: "tenancy",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    phase = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    trial_ends_on = table.Column<DateOnly>(type: "date", nullable: true),
                    period_start = table.Column<DateOnly>(type: "date", nullable: true),
                    period_end = table.Column<DateOnly>(type: "date", nullable: true),
                    auto_renew = table.Column<bool>(type: "boolean", nullable: false),
                    cancelled_on = table.Column<DateOnly>(type: "date", nullable: true),
                    suspended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    suspension_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    custom_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    revision = table.Column<int>(type: "integer", nullable: false),
                    anchor_day = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    custom_limits = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_subscriptions", x => x.id);
                    table.UniqueConstraint("ak_subscriptions_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_subscriptions_period", "period_start IS NULL OR period_end >= period_start");
                    table.ForeignKey(
                        name: "fk_subscriptions_plans_plan_id",
                        column: x => x.plan_id,
                        principalSchema: "tenancy",
                        principalTable: "plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_subscriptions_schools_tenant_id",
                        column: x => x.tenant_id,
                        principalSchema: "tenancy",
                        principalTable: "schools",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "subscription_charges",
                schema: "tenancy",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subscription_id = table.Column<Guid>(type: "uuid", nullable: false),
                    period_start = table.Column<DateOnly>(type: "date", nullable: false),
                    period_end = table.Column<DateOnly>(type: "date", nullable: false),
                    due_on = table.Column<DateOnly>(type: "date", nullable: false),
                    plan_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plan_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    active_students = table.Column<int>(type: "integer", nullable: false),
                    tier_up_to_students = table.Column<int>(type: "integer", nullable: true),
                    voided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    void_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_subscription_charges", x => x.id);
                    table.UniqueConstraint("ak_subscription_charges_tenant_id_id", x => new { x.tenant_id, x.id });
                    table.CheckConstraint("ck_subscription_charges_amount", "amount >= 0");
                    table.CheckConstraint("ck_subscription_charges_period", "period_end >= period_start");
                    table.ForeignKey(
                        name: "fk_subscription_charges_plans_plan_id",
                        column: x => x.plan_id,
                        principalSchema: "tenancy",
                        principalTable: "plans",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_subscription_charges_subscriptions_tenant_id_subscription_id",
                        columns: x => new { x.tenant_id, x.subscription_id },
                        principalSchema: "tenancy",
                        principalTable: "subscriptions",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "subscription_payments",
                schema: "tenancy",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    charge_id = table.Column<Guid>(type: "uuid", nullable: false),
                    paid_on = table.Column<DateOnly>(type: "date", nullable: false),
                    method = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    voided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    void_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true),
                    amount = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_subscription_payments", x => x.id);
                    table.CheckConstraint("ck_subscription_payments_amount", "amount > 0");
                    table.ForeignKey(
                        name: "fk_subscription_payments_subscription_charges_tenant_id_charge",
                        columns: x => new { x.tenant_id, x.charge_id },
                        principalSchema: "tenancy",
                        principalTable: "subscription_charges",
                        principalColumns: new[] { "tenant_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_subscription_charges_plan_id",
                schema: "tenancy",
                table: "subscription_charges",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_subscription_charges_tenant_id_subscription_id_period_start",
                schema: "tenancy",
                table: "subscription_charges",
                columns: new[] { "tenant_id", "subscription_id", "period_start" });

            migrationBuilder.CreateIndex(
                name: "ix_subscription_payments_tenant_id_charge_id",
                schema: "tenancy",
                table: "subscription_payments",
                columns: new[] { "tenant_id", "charge_id" });

            migrationBuilder.CreateIndex(
                name: "ix_subscriptions_plan_id",
                schema: "tenancy",
                table: "subscriptions",
                column: "plan_id");

            migrationBuilder.CreateIndex(
                name: "ix_subscriptions_tenant_id",
                schema: "tenancy",
                table: "subscriptions",
                column: "tenant_id",
                unique: true);

            foreach (var table in Tables)
            {
                migrationBuilder.Sql(RowLevelSecurity.ForPlatformTable("tenancy", table));
                migrationBuilder.Sql(RowLevelSecurity.PlatformWritesOnly("tenancy", table));
            }

            // Counts only, like the reads across schools of DEC-523. A school's scope gets its own row at most; work without
            // a school (the Platform Admin, platform jobs) gets every school's. The maintenance switch is transaction-local
            // and set only around the query.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION tenancy.school_usage(p_school uuid)
                    RETURNS TABLE (school_id uuid, active_students integer, active_coaches integer, active_groups integer, storage_bytes bigint)
                    LANGUAGE plpgsql VOLATILE SECURITY DEFINER
                    SET search_path = pg_catalog, pg_temp
                    AS $$
                    DECLARE
                        previous text := current_setting('app.maintenance', true);
                        platform boolean := tenancy.is_platform_scope();
                        caller uuid := tenancy.current_tenant_id();
                    BEGIN
                        PERFORM set_config('app.maintenance', 'on', true);
                        RETURN QUERY
                            SELECT s.id,
                                   (SELECT count(*)::int FROM students.students x WHERE x.tenant_id = s.id AND x.status = 'Active'),
                                   (SELECT count(*)::int FROM identity.users x WHERE x.tenant_id = s.id AND x.role = 'Coach' AND x.status = 'Active'),
                                   (SELECT count(*)::int FROM groups.groups x WHERE x.tenant_id = s.id AND x.status = 'Active'),
                                   (SELECT coalesce(sum(x.size_bytes), 0)::bigint FROM students.student_documents x WHERE x.tenant_id = s.id)
                            FROM tenancy.schools s
                            WHERE (p_school IS NULL OR s.id = p_school)
                              AND (platform OR s.id = caller);
                        PERFORM set_config('app.maintenance', coalesce(previous, ''), true);
                    END $$;
                REVOKE ALL ON FUNCTION tenancy.school_usage(uuid) FROM PUBLIC;
                GRANT EXECUTE ON FUNCTION tenancy.school_usage(uuid) TO spor_akademi_app;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS tenancy.school_usage(uuid);");
            foreach (var table in Tables)
            {
                migrationBuilder.Sql(RowLevelSecurity.DropPlatformWritesOnly("tenancy", table));
                migrationBuilder.Sql(RowLevelSecurity.Drop("tenancy", table));
            }

            migrationBuilder.DropTable(
                name: "subscription_payments",
                schema: "tenancy");

            migrationBuilder.DropTable(
                name: "subscription_charges",
                schema: "tenancy");

            migrationBuilder.DropTable(
                name: "subscriptions",
                schema: "tenancy");
        }
    }
}
