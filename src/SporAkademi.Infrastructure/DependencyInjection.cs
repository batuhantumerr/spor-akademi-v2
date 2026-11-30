using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SporAkademi.Application.Abstractions.Auditing;
using SporAkademi.Application.Abstractions.Authentication;
using SporAkademi.Application.Abstractions.Data;
using SporAkademi.Application.Abstractions.Outbox;
using SporAkademi.Application.Abstractions.Storage;
using SporAkademi.Application.Announcements;
using SporAkademi.Application.Attendance;
using SporAkademi.Application.Audit;
using SporAkademi.Application.Billing;
using SporAkademi.Application.Billing.Contracts;
using SporAkademi.Application.Enrollments;
using SporAkademi.Application.Enrollments.Contracts;
using SporAkademi.Application.Groups;
using SporAkademi.Application.Groups.Contracts;
using SporAkademi.Application.Identity;
using SporAkademi.Application.Identity.Contracts;
using SporAkademi.Application.Organization;
using SporAkademi.Application.Organization.Contracts;
using SporAkademi.Application.Students;
using SporAkademi.Application.Students.Contracts;
using SporAkademi.Application.Students.Documents;
using SporAkademi.Application.Tenancy;
using SporAkademi.Application.Tenancy.Contracts;
using SporAkademi.Infrastructure.Announcements;
using SporAkademi.Infrastructure.Attendance;
using SporAkademi.Infrastructure.Audit;
using SporAkademi.Infrastructure.Billing;
using SporAkademi.Infrastructure.Caching;
using SporAkademi.Infrastructure.Enrollments;
using SporAkademi.Infrastructure.Groups;
using SporAkademi.Infrastructure.Identity;
using SporAkademi.Infrastructure.Jobs;
using SporAkademi.Infrastructure.Messaging;
using SporAkademi.Infrastructure.Notifications;
using SporAkademi.Infrastructure.Organization;
using SporAkademi.Infrastructure.Outbox;
using SporAkademi.Infrastructure.Persistence;
using SporAkademi.Infrastructure.Storage;
using SporAkademi.Infrastructure.Students;
using SporAkademi.Infrastructure.Tenancy;

namespace SporAkademi.Infrastructure;

/// <summary>Which pieces of the infrastructure a host needs.</summary>
public enum InfrastructureProfile
{
    /// <summary>The API and tools that act like it (the demo seeder): everything, including the MFA key.</summary>
    Full,

    /// <summary>A background worker that signs nobody in (the notifications worker, P5-04): no MFA key or policy.</summary>
    Worker,
}

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        InfrastructureProfile profile = InfrastructureProfile.Full)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        // Read lazily below, but still fail at startup when it is missing.
        services.AddOptions<DatabaseConfigurationCheck>()
            .Validate<IConfiguration>(
                (_, config) => !string.IsNullOrWhiteSpace(config.GetConnectionString("App")),
                "Connection string 'App' is not configured.")
            .ValidateOnStart();

        services.TryAddScoped<ICurrentUser, AnonymousCurrentUser>();
        // Background work (outbox handlers, P2-F2 jobs) acts for a school without an HTTP request.
        services.AddScoped<BackgroundTenantContext>();
        services.Decorate<ICurrentUser, BackgroundAwareCurrentUser>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<AuditingInterceptor>();
        // P4-05: the personal data audit log. The API supplies the request's correlation id first.
        services.TryAddScoped<IRequestCorrelation, NoRequestCorrelation>();
        services.AddScoped<AuditTrailBuffer>();
        services.AddScoped<PersonalDataAuditInterceptor>();
        services.AddScoped<IAuditTrail, AuditTrail>();
        services.AddScoped<IAuditLogReadModel, AuditLogReadModel>();
        services.AddScoped<TenantWriteGuardInterceptor>();
        services.AddScoped<PlatformDataScope>();
        services.AddScoped<TenantSessionInterceptor>();
        services.AddTenantCache();
        // The connection string is read when the first context is built, not at registration,
        // so hosts and test factories can supply it through any configuration source.
        services.AddDbContext<AppDbContext>((provider, options) => options
            .UseNpgsql(
                provider.GetRequiredService<IConfiguration>().GetConnectionString("App")
                    ?? throw new InvalidOperationException("Connection string 'App' is not configured."), npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", "public"))
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(
                provider.GetRequiredService<TenantSessionInterceptor>(),
                // Before the write guard, so the audit entries it adds are guarded like any other row.
                provider.GetRequiredService<PersonalDataAuditInterceptor>(),
                provider.GetRequiredService<TenantWriteGuardInterceptor>(),
                provider.GetRequiredService<AuditingInterceptor>(),
                provider.GetRequiredService<CacheInvalidationInterceptor>(),
                provider.GetRequiredService<PanelSessionRevocationInterceptor>()));

        services.AddScoped<DomainEventDispatcher>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<ITenancyModule, TenancyModule>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddSingleton<IPasswordHasher, AspNetPasswordHasher>();
        services.AddSingleton<IRefreshTokenFactory, RefreshTokenFactory>();
        services.AddScoped<ISchoolRepository, SchoolRepository>();
        services.AddScoped<ISchoolFeatureRepository, SchoolFeatureRepository>();
        services.AddScoped<IPlanRepository, PlanRepository>();
        services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
        services.AddScoped<ISchoolUsageReader, SchoolUsageReader>();
        services.AddSingleton<ISubscriptionSettings, ConfiguredSubscriptionSettings>();
        services.AddOptions<SubscriptionOptions>()
            .Bind(configuration.GetSection(SubscriptionOptions.Section))
            .Validate(o => o.GraceDays is >= 0 and <= 60, "Subscriptions:GraceDays must be between 0 and 60.")
            .ValidateOnStart();
        services.AddSingleton<IFeatureDefaults, ConfiguredFeatureDefaults>();
        services.AddOptions<FeatureOptions>()
            .Bind(configuration.GetSection(FeatureOptions.Section))
            .Validate(o => o.IsValid(), "Features:Defaults must name known feature flags with true or false.")
            .ValidateOnStart();
        services.AddScoped<ICoachDirectory, CoachDirectory>();
        // P5-04: a host that never signs anyone in (the notifications worker) neither needs nor validates the MFA key.
        if (profile == InfrastructureProfile.Worker)
        {
            services.AddMfaUnavailable();
        }
        else
        {
            services.AddMfa();
        }

        // P5-02: defaults apply when unset; registered for every host so session-starting handlers resolve.
        services.AddSessionPolicies();

        services.AddSingleton<PlatformAdminSeed>();
        services.AddHostedService(provider => provider.GetRequiredService<PlatformAdminSeed>());
        services.AddScoped<ISportRepository, SportRepository>();
        services.AddScoped<IFacilityRepository, FacilityRepository>();
        services.AddScoped<IOrganizationDirectory, OrganizationDirectory>();
        services.AddScoped<IGroupRepository, GroupRepository>();
        services.AddScoped<ICoachGroups, CoachGroups>();
        services.AddScoped<IAnnouncementRepository, AnnouncementRepository>();
        services.AddScoped<IGroupLocks, GroupLocks>();
        services.AddScoped<IGroupUsage, GroupUsage>();
        services.AddScoped<IGroupDirectory, GroupDirectory>();
        services.AddScoped<IGroupFeeSchedule, GroupFeeSchedule>();
        services.AddScoped<IEnrollmentDirectory, EnrollmentDirectory>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IEnrollmentRepository, EnrollmentRepository>();
        services.AddScoped<IEnrollmentLocks, EnrollmentLocks>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<Application.Attendance.Contracts.IAttendanceSummary, Attendance.AttendanceSummary>();
        services.AddScoped<Application.Dashboard.IDashboardReadModel, Dashboard.DashboardReadModel>();
        services.AddScoped<Application.Reports.IReportsReadModel, Reports.ReportsReadModel>();
        services.AddScoped<ISessionLocks, SessionLocks>();
        services.AddScoped<IStudentDirectory, StudentDirectory>();
        services.AddScoped<IStudentRepository, StudentRepository>();
        services.AddScoped<IGuardianRepository, GuardianRepository>();
        services.AddScoped<IAnonymizationRunRepository, AnonymizationRunRepository>();
        services.AddScoped<IStudentDocumentRepository, StudentDocumentRepository>();
        services.AddScoped<Application.Students.Privacy.IStudentDataExportReadModel, StudentDataExportReadModel>();
        services.AddScoped<IStudentPaymentActivity, StudentPaymentActivity>();
        services.AddDocumentStorage(configuration);
        services.AddScoped<IStudentReminderContacts, StudentReminderContacts>();
        services.AddScoped<IStudentSiblings, StudentSiblings>();
        services.AddScoped<IParentChildren, ParentChildren>();
        services.AddScoped<IStudentParentAccounts, StudentParentAccounts>();
        // P3-08: the API registers its SignalR notifier first; other hosts notify nobody.
        services.TryAddSingleton<Application.Abstractions.Realtime.IRealtimeNotifier, NoRealtimeNotifier>();
        services.AddScoped<IBillingRulesRepository, BillingRulesRepository>();
        services.AddScoped<IChargeSnapshotRepository, ChargeSnapshotRepository>();
        services.AddScoped<IDuesReminderRepository, DuesReminderRepository>();
        services.AddSingleton<IPasswordTokenFactory, PasswordTokenFactory>();
        services.AddOptions<DuesReminderSettings>()
            .BindConfiguration(DuesReminderSettings.Section)
            .Validate(o => o.IsValid(), "The Billing:DuesReminders configuration section has an invalid value.")
            .ValidateOnStart();
        services.AddSingleton(provider => provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<DuesReminderSettings>>().Value);
        services.AddEmail();

        services.AddOutbox(configuration);
        services.AddPaymentProviders(configuration);
        services.AddJobs();
        services.AddSingleton(new HeartbeatClock(TimeProvider.System));

        services.AddHealthChecks()
            .AddDbContextCheck<AppDbContext>("database", tags: ["ready"])
            .AddCheck<DocumentStorageHealthCheck>("storage", HealthStatus.Degraded, tags: ["ready"])
            // A broken outbox degrades readiness but never fails it; the database check covers outages.
            .AddCheck<OutboxHealthCheck>("outbox", failureStatus: HealthStatus.Degraded, tags: ["ready"])
            // An unreachable broker (when configured) degrades readiness; the outbox keeps the messages (P5-03).
            .AddCheck<RabbitMqHealthCheck>("rabbitmq", failureStatus: HealthStatus.Degraded, tags: ["ready"])
            // A stopped job server degrades readiness too (DEC-335).
            .AddCheck<JobsHealthCheck>("jobs", failureStatus: HealthStatus.Degraded, tags: ["ready"])
            // A school's past month left open by a failing close job degrades readiness (DEC-375).
            .AddCheck<BillingCloseHealthCheck>("billing-close", failureStatus: HealthStatus.Degraded, tags: ["ready"]);

        return services;
    }
}

internal sealed class DatabaseConfigurationCheck;

internal static class DocumentStorageRegistration
{
    /// <summary>
    /// DEC-326: validated when first used, not at start, so hosts without document storage (CI smoke test, demo
    /// seeder) still start; the readiness check reports the store as Degraded until it is configured.
    /// </summary>
    public static IServiceCollection AddDocumentStorage(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DocumentStorageOptions>()
            .Bind(configuration.GetSection(DocumentStorageOptions.Section));
        services.AddSingleton<Microsoft.Extensions.Options.IValidateOptions<DocumentStorageOptions>, DocumentStorageOptionsValidator>();
        services.AddHostedService<DocumentStorageStartupCheck>();
        services.AddSingleton(new StorageClock(TimeProvider.System));
        services.AddSingleton<S3Clients>();
        services.AddSingleton<S3DocumentStorage>();
        services.AddSingleton(provider => AzureBlobClients.Create(
            provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<DocumentStorageOptions>>(), provider.GetRequiredService<StorageClock>()));
        services.AddSingleton<AzureBlobDocumentStorage>();
        // P5-06 (DEC-650): the provider is read when a store is first needed, so tests and hosts can still change it by configuration.
        services.AddSingleton<IDocumentStorage>(provider =>
            provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<DocumentStorageOptions>>().Value.Provider == DocumentStorageProvider.AzureBlob
                ? provider.GetRequiredService<AzureBlobDocumentStorage>()
                : provider.GetRequiredService<S3DocumentStorage>());
        // P4-06 (DEC-548): resolved only when a link is needed, so work without documents runs without a configured store.
        services.AddTransient(provider => new Lazy<IDocumentStorage>(provider.GetRequiredService<IDocumentStorage>));
        return services;
    }
}

internal static class OutboxRegistration
{
    /// <summary>P2-F3: the outbox, its message types from the application layer and the polling worker (DEC-300 – DEC-303).</summary>
    public static IServiceCollection AddOutbox(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<OutboxOptions>()
            .Bind(configuration.GetSection(OutboxOptions.Section))
            .Validate(o => o.IsValid(), "The Outbox configuration section has an invalid value.")
            .ValidateOnStart();

        foreach (var type in typeof(IOutboxMessage).Assembly.GetTypes()
                     .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IOutboxMessage).IsAssignableFrom(t)))
        {
            services.AddOutboxMessageType(type);
        }

        services.AddSingleton<OutboxMessageTypes>();
        services.AddScoped<IOutbox, EfOutbox>();
        services.AddSingleton<OutboxProcessor>();

        // Always registered; it returns at once unless Outbox:Scheduler is Worker (read at start, so test hosts can set it).
        services.AddHostedService<OutboxWorker>();

        services.AddRabbitMq(configuration);

        return services;
    }

    /// <summary>
    /// P5-03: the broker connection, the consumers and their catalog. Always registered and inert without
    /// <c>ConnectionStrings:RabbitMq</c> (read when first used, so test hosts can set it); the outbox then delivers in process.
    /// </summary>
    public static IServiceCollection AddRabbitMq(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<RabbitMqOptions>()
            .Bind(configuration.GetSection(RabbitMqOptions.Section))
            .PostConfigure<IConfiguration>((options, root) => options.ConnectionString = root.GetConnectionString(RabbitMqOptions.ConnectionStringName))
            .Validate(o => o.IsValid(), "The RabbitMq configuration section or ConnectionStrings:RabbitMq has an invalid value.")
            .ValidateOnStart();
        // Reads the registrations (the collection stays valid after the container is built); see ConsumerCatalog.
        services.AddSingleton(provider => new ConsumerCatalog(
            provider.GetRequiredService<OutboxMessageTypes>(), provider.GetRequiredService<IServiceScopeFactory>(), services));
        services.AddSingleton<ConsumerState>();
        services.AddSingleton<RabbitMqBroker>();

        // Selectable by host: a process without consumers (Consumers:Enabled=false) or with some modules only (P5-04).
        services.AddHostedService<RabbitMqConsumerService>();
        return services;
    }

    public static IServiceCollection AddOutboxMessageType(this IServiceCollection services, Type messageType)
    {
        services.AddSingleton(new OutboxMessageRegistration(messageType));
        return services;
    }
}
