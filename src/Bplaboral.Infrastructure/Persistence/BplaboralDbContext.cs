using Bplaboral.Application.Tenancy;
using Bplaboral.Domain.Benefits;
using Bplaboral.Domain.Companies;
using Bplaboral.Domain.Content;
using Bplaboral.Domain.Departments;
using Bplaboral.Domain.Etl;
using Bplaboral.Domain.Exports;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Payroll;
using Bplaboral.Domain.Performance;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Domain.Valuation;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Persistence;

/// <summary>
/// Persistence context for the modular monolith.
/// </summary>
/// <remarks>
/// <para>
/// The context now owns one approved target entity: the canonical valuation score snapshot
/// from T2-08-PERSISTENCE-001. It does not map any legacy table; legacy dispositions are
/// recorded separately in the signed T0-03 worklist.
/// </para>
/// <para>
/// Use this context directly from application use cases. Do not add a generic
/// `IRepository&lt;T&gt;` or a per-table repository (`constitution.md` §2).
/// </para>
/// </remarks>
public sealed class BplaboralDbContext : DbContext
{
    private readonly bool isAuthenticated;
    private readonly bool isPlatformAdmin;
    private readonly long tenantId;
    private readonly TenantKind? tenantKind;

    public BplaboralDbContext(
        DbContextOptions<BplaboralDbContext> options,
        ITenantContextAccessor? tenantContextAccessor = null)
        : base(options)
    {
        ITenantContext current = tenantContextAccessor?.Current ?? TenantContext.Anonymous;
        this.isAuthenticated = current.IsAuthenticated;
        this.isPlatformAdmin = current.IsPlatformAdmin;
        this.tenantId = current.TenantId ?? 0;
        this.tenantKind = current.Kind;
    }

    public DbSet<ValuationScoreSnapshot> ValuationScoreSnapshots => this.Set<ValuationScoreSnapshot>();

    public DbSet<Tenant> Tenants => this.Set<Tenant>();

    public DbSet<CatalogItem> CatalogItems => this.Set<CatalogItem>();

    public DbSet<AppUser> AppUsers => this.Set<AppUser>();

    public DbSet<Company> Companies => this.Set<Company>();

    public DbSet<CompanySector> CompanySectors => this.Set<CompanySector>();

    public DbSet<CompanyProductService> CompanyProductServices => this.Set<CompanyProductService>();

    public DbSet<CompanyMatrix> CompanyMatrices => this.Set<CompanyMatrix>();

    public DbSet<SalaryScale> SalaryScales => this.Set<SalaryScale>();

    public DbSet<SalaryScaleBand> SalaryScaleBands => this.Set<SalaryScaleBand>();

    public DbSet<CompanyProfileAudit> CompanyProfileAudits => this.Set<CompanyProfileAudit>();

    public DbSet<Department> Departments => this.Set<Department>();

    public DbSet<JobRole> JobRoles => this.Set<JobRole>();

    public DbSet<JobDescription> JobDescriptions => this.Set<JobDescription>();

    public DbSet<JobDescriptionItem> JobDescriptionItems => this.Set<JobDescriptionItem>();

    public DbSet<Period> Periods => this.Set<Period>();
    public DbSet<PeriodAudit> PeriodAudits => this.Set<PeriodAudit>();

    public DbSet<LegacyMonthCode> LegacyMonthCodes => this.Set<LegacyMonthCode>();

    public DbSet<ExportAudit> ExportAudits => this.Set<ExportAudit>();

    public DbSet<PayrollEntry> PayrollEntries => this.Set<PayrollEntry>();

    public DbSet<CompensationPeriodInput> CompensationPeriodInputs => this.Set<CompensationPeriodInput>();

    public DbSet<BenefitItem> Benefits => this.Set<BenefitItem>();
    public DbSet<OrganizationalLevel> OrganizationalLevels => this.Set<OrganizationalLevel>();
    public DbSet<BenefitLevelAssignment> BenefitLevelAssignments => this.Set<BenefitLevelAssignment>();
    public DbSet<BenefitLevelAudit> BenefitLevelAudits => this.Set<BenefitLevelAudit>();

    public DbSet<JobValuation> JobValuations => this.Set<JobValuation>();

    public DbSet<SalaryBandParameter> SalaryBandParameters => this.Set<SalaryBandParameter>();

    public DbSet<SalaryBandAudit> SalaryBandAudits => this.Set<SalaryBandAudit>();

    public DbSet<UserDepartmentAccess> UserDepartmentAccesses => this.Set<UserDepartmentAccess>();

    public DbSet<UserManagementAudit> UserManagementAudits => this.Set<UserManagementAudit>();

    public DbSet<GlossaryEntry> GlossaryEntries => this.Set<GlossaryEntry>();

    public DbSet<InterestLink> InterestLinks => this.Set<InterestLink>();

    public DbSet<StoredDocument> StoredDocuments => this.Set<StoredDocument>();

    public DbSet<LegacyImportBatch> LegacyImportBatches => this.Set<LegacyImportBatch>();

    public DbSet<LegacyImportStagingRow> LegacyImportStagingRows => this.Set<LegacyImportStagingRow>();

    public DbSet<LegacyQuarantineRecord> LegacyQuarantineRecords => this.Set<LegacyQuarantineRecord>();

    public DbSet<LegacyImportTarget> LegacyImportTargets => this.Set<LegacyImportTarget>();

    public DbSet<Slice2ImportStagingRow> Slice2ImportStagingRows => this.Set<Slice2ImportStagingRow>();

    public DbSet<Slice2QuarantineRecord> Slice2ImportQuarantineRecords => this.Set<Slice2QuarantineRecord>();

    public DbSet<ImportedValuation> ImportedValuations => this.Set<ImportedValuation>();

    public DbSet<BenefitsImportStagingRow> BenefitsImportStagingRows => this.Set<BenefitsImportStagingRow>();

    public DbSet<BenefitsQuarantineRecord> BenefitsImportQuarantineRecords => this.Set<BenefitsQuarantineRecord>();

    public DbSet<LegacyBenefitArchiveRow> LegacyBenefitArchiveRows => this.Set<LegacyBenefitArchiveRow>();

    public DbSet<PerformanceEvaluation> PerformanceEvaluations => this.Set<PerformanceEvaluation>();

    public DbSet<PerformanceObjective> PerformanceObjectives => this.Set<PerformanceObjective>();

    public DbSet<PerformanceTask> PerformanceTasks => this.Set<PerformanceTask>();
    public DbSet<PerformanceTaskRevision> PerformanceTaskRevisions => this.Set<PerformanceTaskRevision>();

    public DbSet<PerformanceCompetency> PerformanceCompetencies => this.Set<PerformanceCompetency>();
    public DbSet<PerformanceRevision> PerformanceRevisions => this.Set<PerformanceRevision>();
    public DbSet<PerformanceImportStagingRow> PerformanceImportStagingRows => this.Set<PerformanceImportStagingRow>();
    public DbSet<PerformanceQuarantineRecord> PerformanceQuarantineRecords => this.Set<PerformanceQuarantineRecord>();
    public DbSet<PayrollImportStagingRow> PayrollImportStagingRows => this.Set<PayrollImportStagingRow>();
    public DbSet<PayrollQuarantineRecord> PayrollQuarantineRecords => this.Set<PayrollQuarantineRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var snapshot = modelBuilder.Entity<ValuationScoreSnapshot>();
        snapshot.ToTable("valuation_score_snapshots");
        snapshot.HasKey(entity => entity.Id);
        snapshot.Property(entity => entity.Category).HasConversion<int>();
        snapshot.Property(entity => entity.Provenance).HasMaxLength(32).IsRequired();
        snapshot.Property(entity => entity.Status).HasMaxLength(32).IsRequired();
        snapshot.Property(entity => entity.ReasonCode).HasMaxLength(64);
        snapshot.Property(entity => entity.FactorsJson).HasColumnType("jsonb");

        var tenant = modelBuilder.Entity<Tenant>();
        tenant.ToTable("tenants");
        tenant.HasKey(entity => entity.Id);
        tenant.Property(entity => entity.Id).ValueGeneratedNever();
        tenant.Property(entity => entity.Name).HasMaxLength(200).IsRequired();
        tenant.Property(entity => entity.Kind).HasConversion<int>();
        tenant.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        tenant.HasIndex(entity => entity.Kind);

        // Customers see only their own tenant; the platform admin sees all reference/test rows.
        tenant.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.Id == this.tenantId));

        var catalog = modelBuilder.Entity<CatalogItem>();
        catalog.ToTable("catalog_items");
        catalog.HasKey(entity => entity.Id);
        catalog.Property(entity => entity.Name).HasMaxLength(200).IsRequired();
        catalog.Property(entity => entity.NormalizedName).HasMaxLength(200).IsRequired();
        catalog.Property(entity => entity.CatalogType).HasConversion<int>();
        catalog.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        catalog.HasIndex(entity => new { entity.TenantId, entity.CatalogType });
        catalog.HasIndex(entity => new { entity.TenantId, entity.CatalogType, entity.NormalizedName }).IsUnique();
        catalog.HasIndex(entity => entity.IsShared);
        catalog.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        // Customer rows are own-tenant only; shared rows are the four approved catalogs owned
        // by a reference tenant. Reference/test operational rows are visible only to the
        // platform reference administrator.
        catalog.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && entity.IsActive
                && (entity.IsShared
                    || (this.tenantKind == TenantKind.Customer
                        && entity.TenantId == this.tenantId))));

        var user = modelBuilder.Entity<AppUser>();
        user.ToTable("app_users");
        user.HasKey(entity => entity.Id);
        // M-3: optimistic concurrency via the PostgreSQL system column.
        user.Property<uint>("xmin").IsRowVersion();
        user.Property(entity => entity.Email).HasMaxLength(320).IsRequired();
        user.Property(entity => entity.NormalizedEmail).HasMaxLength(320).IsRequired();
        user.Property(entity => entity.PasswordHash).HasMaxLength(500).IsRequired();
        user.Property(entity => entity.Role).HasConversion<int>();
        user.Property(entity => entity.Status).HasConversion<int>();
        user.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        user.Property(entity => entity.UpdatedAt).HasColumnType("timestamptz");
        user.Property(entity => entity.TrialEndsAtUtc).HasColumnType("timestamptz");
        user.Property(entity => entity.LockoutEndUtc).HasColumnType("timestamptz");
        user.Property(entity => entity.LastLoginAtUtc).HasColumnType("timestamptz");
        user.Property(entity => entity.SecurityStamp).HasDefaultValue(1);
        user.HasIndex(entity => entity.NormalizedEmail).IsUnique();
        user.HasAlternateKey(entity => new { entity.TenantId, entity.Id });
        user.HasIndex(entity => new { entity.TenantId, entity.Status });
        user.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);

        var company = modelBuilder.Entity<Company>();
        company.ToTable("companies");
        company.HasKey(entity => entity.Id);
        // M-3: optimistic concurrency via the PostgreSQL system column; a stale save throws.
        company.Property<uint>("xmin").IsRowVersion();
        company.Property(entity => entity.Name).HasMaxLength(200).IsRequired();
        company.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        company.Property(entity => entity.UpdatedAt).HasColumnType("timestamptz");
        company.HasIndex(entity => entity.TenantId).IsUnique();
        company.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        company.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(entity => entity.AdminUserId)
            .OnDelete(DeleteBehavior.Restrict);
        company.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var companySector = modelBuilder.Entity<CompanySector>();
        companySector.ToTable("company_sectors");
        companySector.HasKey(entity => entity.Id);
        companySector.HasIndex(entity => new { entity.CompanyId, entity.CatalogItemId }).IsUnique();
        companySector.HasOne<Company>()
            .WithMany()
            .HasForeignKey(entity => entity.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
        companySector.HasOne<CatalogItem>()
            .WithMany()
            .HasForeignKey(entity => entity.CatalogItemId)
            .OnDelete(DeleteBehavior.Restrict);

        var companyProduct = modelBuilder.Entity<CompanyProductService>();
        companyProduct.ToTable("company_product_services");
        companyProduct.HasKey(entity => entity.Id);
        companyProduct.HasIndex(entity => new { entity.CompanyId, entity.CatalogItemId }).IsUnique();
        companyProduct.HasOne<Company>()
            .WithMany()
            .HasForeignKey(entity => entity.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
        companyProduct.HasOne<CatalogItem>()
            .WithMany()
            .HasForeignKey(entity => entity.CatalogItemId)
            .OnDelete(DeleteBehavior.Restrict);

        var companyMatrix = modelBuilder.Entity<CompanyMatrix>();
        companyMatrix.ToTable("company_matrices");
        companyMatrix.HasKey(entity => entity.Id);
        companyMatrix.Property(entity => entity.MatrixType).HasConversion<int>();
        companyMatrix.Property(entity => entity.PayloadJson).HasColumnType("jsonb").IsRequired();
        companyMatrix.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        companyMatrix.HasIndex(entity => new { entity.CompanyId, entity.MatrixType }).IsUnique();
        companyMatrix.HasOne<Company>()
            .WithMany()
            .HasForeignKey(entity => entity.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        var salaryScale = modelBuilder.Entity<SalaryScale>();
        salaryScale.ToTable("company_salary_scales");
        salaryScale.HasKey(entity => entity.Id);
        // M-3: optimistic concurrency via the PostgreSQL system column.
        salaryScale.Property<uint>("xmin").IsRowVersion();
        salaryScale.Property(entity => entity.Category).HasConversion<int>();
        salaryScale.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        salaryScale.Property(entity => entity.UpdatedAt).HasColumnType("timestamptz");
        salaryScale.HasIndex(entity => new { entity.CompanyId, entity.Category }).IsUnique();
        salaryScale.HasOne<Company>()
            .WithMany()
            .HasForeignKey(entity => entity.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);

        var salaryBand = modelBuilder.Entity<SalaryScaleBand>();
        salaryBand.ToTable("company_salary_scale_bands");
        salaryBand.HasKey(entity => entity.Id);
        salaryBand.Property(entity => entity.MonthlySalary).HasPrecision(18, 2);
        salaryBand.HasIndex(entity => new { entity.SalaryScaleId, entity.FromPoints }).IsUnique();
        salaryBand.HasOne<SalaryScale>()
            .WithMany()
            .HasForeignKey(entity => entity.SalaryScaleId)
            .OnDelete(DeleteBehavior.Cascade);

        var profileAudit = modelBuilder.Entity<CompanyProfileAudit>();
        profileAudit.ToTable("company_profile_audits");
        profileAudit.HasKey(entity => entity.Id);
        profileAudit.Property(entity => entity.Action).HasMaxLength(64).IsRequired();
        profileAudit.Property(entity => entity.OldValue).HasMaxLength(200);
        profileAudit.Property(entity => entity.NewValue).HasMaxLength(200);
        profileAudit.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        profileAudit.HasIndex(entity => new { entity.CompanyId, entity.CreatedAt });
        profileAudit.HasOne<Company>()
            .WithMany()
            .HasForeignKey(entity => entity.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
        profileAudit.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(entity => entity.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);

        var department = modelBuilder.Entity<Department>();
        department.ToTable("departments");
        department.HasKey(entity => entity.Id);
        // M-3: optimistic concurrency via the PostgreSQL system column.
        department.Property<uint>("xmin").IsRowVersion();
        department.HasAlternateKey(entity => new { entity.TenantId, entity.Id });
        department.Property(entity => entity.Name).HasMaxLength(200).IsRequired();
        department.Property(entity => entity.NormalizedName).HasMaxLength(200).IsRequired();
        department.Property(entity => entity.Category).HasConversion<int>();
        department.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        // T2-01: uniqueness is tenant + category + normalized name.
        department.HasIndex(entity => new { entity.TenantId, entity.Category, entity.NormalizedName }).IsUnique();
        department.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        department.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var access = modelBuilder.Entity<UserDepartmentAccess>();
        access.ToTable("user_department_access");
        access.HasKey(entity => entity.Id);
        access.HasIndex(entity => new { entity.TenantId, entity.UserId, entity.DepartmentId }).IsUnique();
        access.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.UserId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Cascade);
        access.HasOne<Department>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.DepartmentId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Cascade);
        access.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var jobRole = modelBuilder.Entity<JobRole>();
        jobRole.ToTable("job_roles");
        jobRole.HasKey(entity => entity.Id);
        // M-3: optimistic concurrency via the PostgreSQL system column.
        jobRole.Property<uint>("xmin").IsRowVersion();
        jobRole.HasAlternateKey(entity => new { entity.TenantId, entity.Id });
        jobRole.Property(entity => entity.Name).HasMaxLength(200).IsRequired();
        jobRole.Property(entity => entity.NormalizedName).HasMaxLength(200).IsRequired();
        jobRole.Property(entity => entity.Category).HasConversion<int>();
        jobRole.Property(entity => entity.Grade).HasMaxLength(JobRole.MaxGradeLength);
        jobRole.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        jobRole.Property(entity => entity.UpdatedAt).HasColumnType("timestamptz");
        // T2-05: uniqueness is tenant + department + category + normalized name.
        jobRole.HasIndex(entity => new { entity.TenantId, entity.DepartmentId, entity.Category, entity.NormalizedName })
            .IsUnique();
        // T2-05: the department reference is composite by tenant so a job can never point at
        // another tenant's department; the category match is enforced in the domain service.
        jobRole.HasOne<Department>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.DepartmentId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);
        jobRole.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        // Reporting line: a job can only report to a job of the same tenant (composite FK).
        jobRole.HasOne<JobRole>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.ParentJobRoleId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);
        jobRole.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var jobDescription = modelBuilder.Entity<JobDescription>();
        jobDescription.ToTable("job_descriptions");
        jobDescription.HasKey(entity => entity.Id);
        // M-3: optimistic concurrency via the PostgreSQL system column.
        jobDescription.Property<uint>("xmin").IsRowVersion();
        jobDescription.HasAlternateKey(entity => new { entity.TenantId, entity.Id });
        // T2-06: one description per job, composite by tenant.
        jobDescription.HasIndex(entity => new { entity.TenantId, entity.JobRoleId }).IsUnique();
        jobDescription.Property(entity => entity.Status).HasConversion<int>();
        jobDescription.Property(entity => entity.Category).HasConversion<int>();
        jobDescription.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        jobDescription.Property(entity => entity.UpdatedAt).HasColumnType("timestamptz");
        jobDescription.HasMany(entity => entity.Items)
            .WithOne()
            .HasForeignKey(entity => new { entity.TenantId, entity.DescriptionId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Cascade);
        jobDescription.HasOne<JobRole>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.JobRoleId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Cascade);
        jobDescription.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        jobDescription.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var jobDescriptionItem = modelBuilder.Entity<JobDescriptionItem>();
        jobDescriptionItem.ToTable("job_description_items");
        jobDescriptionItem.HasKey(entity => entity.Id);
        jobDescriptionItem.Property(entity => entity.Section).HasConversion<int>();
        jobDescriptionItem.Property(entity => entity.Text).HasMaxLength(JobDescriptionItem.MaxTextLength).IsRequired();
        // T2-06: order inside a section is explicit and preserved.
        jobDescriptionItem.HasIndex(entity => new { entity.DescriptionId, entity.Section, entity.Position }).IsUnique();
        jobDescriptionItem.HasOne<JobDescription>()
            .WithMany(entity => entity.Items)
            .HasForeignKey(entity => new { entity.TenantId, entity.DescriptionId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Cascade);
        jobDescriptionItem.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var period = modelBuilder.Entity<Period>();
        period.ToTable("periods");
        period.HasKey(entity => entity.Id);
        // M-3: optimistic concurrency via the PostgreSQL system column.
        period.Property<uint>("xmin").IsRowVersion();
        period.HasAlternateKey(entity => new { entity.TenantId, entity.Id });
        period.Property(entity => entity.Kind).HasConversion<int>();
        period.Property(entity => entity.Status).HasConversion<int>();
        period.Property(entity => entity.Name).HasMaxLength(Period.MaxNameLength).IsRequired();
        period.Property(entity => entity.NormalizedName).HasMaxLength(Period.MaxNameLength).IsRequired();
        // PER-4: one period name per tenant and kind.
        period.HasIndex(entity => new { entity.TenantId, entity.Kind, entity.NormalizedName }).IsUnique();
        period.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        period.Property(entity => entity.UpdatedAt).HasColumnType("timestamptz");
        period.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        period.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        // T3-13: explicit tenant-scoped legacy month-code mapping. The code is opaque data, not
        // a formula; an unmapped code is reported by the backfill service and never guessed.
        var legacyMonthCode = modelBuilder.Entity<LegacyMonthCode>();
        legacyMonthCode.ToTable("legacy_month_codes");
        legacyMonthCode.HasKey(entity => entity.Id);
        legacyMonthCode.Property(entity => entity.Code).IsRequired();
        legacyMonthCode.Property(entity => entity.Year).IsRequired();
        legacyMonthCode.Property(entity => entity.Month).IsRequired();
        legacyMonthCode.Property(entity => entity.Label)
            .HasMaxLength(LegacyMonthCode.MaxLabelLength)
            .IsRequired();
        legacyMonthCode.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        legacyMonthCode.HasIndex(entity => new { entity.TenantId, entity.Code }).IsUnique();
        legacyMonthCode.HasIndex(entity => new { entity.TenantId, entity.Year, entity.Month });
        legacyMonthCode.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        legacyMonthCode.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var periodAudit = modelBuilder.Entity<PeriodAudit>();
        periodAudit.ToTable("period_audits");
        periodAudit.HasKey(entity => entity.Id);
        periodAudit.Property(entity => entity.Action).HasConversion<int>();
        periodAudit.Property(entity => entity.PreviousStatus).HasConversion<int>();
        periodAudit.Property(entity => entity.NewStatus).HasConversion<int>();
        periodAudit.Property(entity => entity.CreatedAtUtc).HasColumnType("timestamptz");
        periodAudit.HasIndex(entity => new { entity.TenantId, entity.PeriodId, entity.CreatedAtUtc });
        periodAudit.HasOne<Period>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.PeriodId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Cascade);
        periodAudit.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var payrollEntry = modelBuilder.Entity<PayrollEntry>();
        payrollEntry.ToTable("payroll_entries");
        payrollEntry.HasKey(entity => entity.Id);
        payrollEntry.Property<uint>("xmin").IsRowVersion();
        payrollEntry.HasAlternateKey(entity => new { entity.TenantId, entity.Id });
        // GE-6: money is numeric(18,2), never float.
        payrollEntry.Property(entity => entity.BaseSalary).HasColumnType("numeric(18,2)");
        payrollEntry.Property(entity => entity.MonthlySalary).HasColumnType("numeric(18,2)");
        payrollEntry.Property(entity => entity.AnnualPackage).HasColumnType("numeric(18,2)");
        payrollEntry.Property(entity => entity.ForeignCurrencyMonthly).HasColumnType("numeric(18,2)");
        payrollEntry.Property(entity => entity.Factor).HasColumnType("numeric(9,2)");
        payrollEntry.Property(entity => entity.DeactivatedAtUtc).HasColumnType("timestamptz");
        payrollEntry.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        payrollEntry.Property(entity => entity.UpdatedAt).HasColumnType("timestamptz");
        // One payroll entry per job per period (NOM-7: monthly snapshot with history).
        payrollEntry.HasIndex(entity => new { entity.TenantId, entity.PeriodId, entity.JobRoleId }).IsUnique();
        // FK audit 2026-12-11: navigation FKs must be Restrict so deleting a parent with
        // payroll history is blocked instead of cascading (mirrors the composite FKs below).
        payrollEntry.HasOne(entity => entity.Period)
            .WithMany()
            .HasForeignKey(entity => entity.PeriodId)
            .OnDelete(DeleteBehavior.Restrict);
        payrollEntry.HasOne(entity => entity.Department)
            .WithMany()
            .HasForeignKey(entity => entity.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict);
        payrollEntry.HasOne(entity => entity.JobRole)
            .WithMany()
            .HasForeignKey(entity => entity.JobRoleId)
            .OnDelete(DeleteBehavior.Restrict);
        payrollEntry.HasOne<Period>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.PeriodId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);
        payrollEntry.HasOne<Department>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.DepartmentId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);
        payrollEntry.HasOne<JobRole>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.JobRoleId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);
        payrollEntry.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        payrollEntry.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var jobValuation = modelBuilder.Entity<JobValuation>();
        jobValuation.ToTable("job_valuations");
        jobValuation.HasKey(entity => entity.Id);
        jobValuation.Property(entity => entity.Category).HasConversion<int>();
        jobValuation.Property(entity => entity.Provenance).HasConversion<int>();
        jobValuation.Property(entity => entity.GradeStatus).HasConversion<int>();
        jobValuation.Property(entity => entity.Grade).HasMaxLength(20);
        jobValuation.Property(entity => entity.FactorsJson).HasColumnType("jsonb");
        jobValuation.Property(entity => entity.ReasonCode).HasMaxLength(64);
        jobValuation.Property(entity => entity.ScaleVersion).IsRequired();
        jobValuation.Property(entity => entity.RecalculatedFromId);
        jobValuation.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        jobValuation.HasIndex(entity => new { entity.TenantId, entity.JobRoleId, entity.CreatedAt });
        jobValuation.HasOne<JobRole>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.JobRoleId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);
        jobValuation.HasOne<Company>()
            .WithMany()
            .HasForeignKey(entity => entity.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
        jobValuation.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.ActorUserId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);
        jobValuation.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var bandParameter = modelBuilder.Entity<SalaryBandParameter>();
        bandParameter.ToTable("salary_band_parameters");
        bandParameter.HasKey(entity => entity.Id);
        bandParameter.Property<uint>("xmin").IsRowVersion();
        bandParameter.Property(entity => entity.Category).HasConversion<int>();
        bandParameter.Property(entity => entity.MinimumSalary).HasPrecision(18, 2);
        bandParameter.Property(entity => entity.GrowthRate).HasPrecision(18, 4);
        bandParameter.Property(entity => entity.ProgressionRate).HasPrecision(18, 4);
        bandParameter.Property(entity => entity.AnnualMinimumSalary).HasPrecision(18, 2);
        bandParameter.Property(entity => entity.AnnualGrowthRate).HasPrecision(18, 4);
        bandParameter.Property(entity => entity.AnnualProgressionRate).HasPrecision(18, 4);
        bandParameter.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        bandParameter.Property(entity => entity.UpdatedAt).HasColumnType("timestamptz");
        bandParameter.HasIndex(entity => new { entity.TenantId, entity.Category }).IsUnique();
        bandParameter.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        bandParameter.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var bandAudit = modelBuilder.Entity<SalaryBandAudit>();
        bandAudit.ToTable("salary_band_audits");
        bandAudit.HasKey(entity => entity.Id);
        bandAudit.Property(entity => entity.Category).HasConversion<int>();
        bandAudit.Property(entity => entity.Action).HasMaxLength(32).IsRequired();
        bandAudit.Property(entity => entity.OldMinimumSalary).HasPrecision(18, 2);
        bandAudit.Property(entity => entity.OldAnnualMinimumSalary).HasPrecision(18, 2);
        bandAudit.Property(entity => entity.NewMinimumSalary).HasPrecision(18, 2);
        bandAudit.Property(entity => entity.NewAnnualMinimumSalary).HasPrecision(18, 2);
        bandAudit.Property(entity => entity.OldGrowthRate).HasPrecision(18, 4);
        bandAudit.Property(entity => entity.OldProgressionRate).HasPrecision(18, 4);
        bandAudit.Property(entity => entity.OldAnnualGrowthRate).HasPrecision(18, 4);
        bandAudit.Property(entity => entity.OldAnnualProgressionRate).HasPrecision(18, 4);
        bandAudit.Property(entity => entity.NewGrowthRate).HasPrecision(18, 4);
        bandAudit.Property(entity => entity.NewProgressionRate).HasPrecision(18, 4);
        bandAudit.Property(entity => entity.NewAnnualGrowthRate).HasPrecision(18, 4);
        bandAudit.Property(entity => entity.NewAnnualProgressionRate).HasPrecision(18, 4);
        bandAudit.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        bandAudit.HasIndex(entity => new { entity.TenantId, entity.Category, entity.CreatedAt });
        bandAudit.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        bandAudit.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(entity => entity.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);
        bandAudit.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var benefit = modelBuilder.Entity<BenefitItem>();
        benefit.ToTable("benefits");
        benefit.HasKey(entity => entity.Id);
        benefit.HasAlternateKey(entity => new { entity.TenantId, entity.Id });
        benefit.Property<uint>("xmin").IsRowVersion();
        benefit.Property(entity => entity.Name).HasMaxLength(BenefitItem.MaxNameLength).IsRequired();
        benefit.Property(entity => entity.Amount).HasPrecision(18, 2);
        benefit.Property(entity => entity.Budget).HasPrecision(18, 2);
        benefit.Property(entity => entity.Frequency).HasConversion<int>();
        benefit.Property(entity => entity.Kind).HasConversion<int>();
        benefit.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        benefit.Property(entity => entity.UpdatedAt).HasColumnType("timestamptz");
        benefit.HasIndex(entity => new { entity.TenantId, entity.PeriodId, entity.Name });
        // FK audit 2026-12-11: navigation FK must be Restrict so deleting a benefits period
        // with items is blocked instead of cascading (mirrors the composite FK below).
        benefit.HasOne(entity => entity.Period)
            .WithMany()
            .HasForeignKey(entity => entity.PeriodId)
            .OnDelete(DeleteBehavior.Restrict);
        benefit.HasOne<Period>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.PeriodId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);
        benefit.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var resultInput = modelBuilder.Entity<CompensationPeriodInput>();
        resultInput.ToTable("compensation_period_inputs");
        resultInput.HasKey(entity => entity.Id);
        resultInput.Property<uint>("xmin").IsRowVersion();
        resultInput.Property(entity => entity.Sales).HasPrecision(18, 2);
        resultInput.Property(entity => entity.Budget).HasPrecision(18, 2);
        resultInput.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        resultInput.Property(entity => entity.UpdatedAt).HasColumnType("timestamptz");
        resultInput.HasIndex(entity => new { entity.TenantId, entity.PeriodId }).IsUnique();
        resultInput.HasOne<Period>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.PeriodId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Cascade);
        resultInput.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var userAudit = modelBuilder.Entity<UserManagementAudit>();
        userAudit.ToTable("user_management_audits");
        userAudit.HasKey(entity => entity.Id);
        userAudit.Property(entity => entity.Action).HasMaxLength(64).IsRequired();
        userAudit.Property(entity => entity.OldValue).HasMaxLength(200);
        userAudit.Property(entity => entity.NewValue).HasMaxLength(200);
        userAudit.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        userAudit.HasIndex(entity => new { entity.TenantId, entity.CreatedAt });
        userAudit.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.ActorUserId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);
        userAudit.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.TargetUserId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);

        var glossary = modelBuilder.Entity<GlossaryEntry>();
        glossary.ToTable("glossary_entries");
        glossary.HasKey(entity => entity.Id);
        // M-3: optimistic concurrency via the PostgreSQL system column.
        glossary.Property<uint>("xmin").IsRowVersion();
        glossary.Property(entity => entity.Term).HasMaxLength(200).IsRequired();
        glossary.Property(entity => entity.NormalizedTerm).HasMaxLength(200).IsRequired();
        glossary.Property(entity => entity.Definition).HasMaxLength(4000).IsRequired();
        glossary.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        glossary.Property(entity => entity.UpdatedAt).HasColumnType("timestamptz");
        glossary.HasIndex(entity => new { entity.TenantId, entity.NormalizedTerm }).IsUnique();
        glossary.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        glossary.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var interestLink = modelBuilder.Entity<InterestLink>();
        interestLink.ToTable("interest_links");
        interestLink.HasKey(entity => entity.Id);
        // M-3: optimistic concurrency via the PostgreSQL system column.
        interestLink.Property<uint>("xmin").IsRowVersion();
        interestLink.Property(entity => entity.Title).HasMaxLength(200).IsRequired();
        interestLink.Property(entity => entity.NormalizedTitle).HasMaxLength(200).IsRequired();
        interestLink.Property(entity => entity.Url).HasMaxLength(2048).IsRequired();
        interestLink.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        interestLink.Property(entity => entity.UpdatedAt).HasColumnType("timestamptz");
        interestLink.HasIndex(entity => new { entity.TenantId, entity.NormalizedTitle }).IsUnique();
        interestLink.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        interestLink.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var storedDocument = modelBuilder.Entity<StoredDocument>();
        storedDocument.ToTable("stored_documents");
        storedDocument.HasKey(entity => entity.Id);
        // M-3: optimistic concurrency via the PostgreSQL system column.
        storedDocument.Property<uint>("xmin").IsRowVersion();
        storedDocument.Property(entity => entity.OriginalName).HasMaxLength(255).IsRequired();
        storedDocument.Property(entity => entity.StoredName).HasMaxLength(64).IsRequired();
        storedDocument.Property(entity => entity.ContentType).HasMaxLength(128).IsRequired();
        storedDocument.Property(entity => entity.Sha256).HasMaxLength(64).IsRequired();
        storedDocument.Property(entity => entity.UploadedAtUtc).HasColumnType("timestamptz");
        storedDocument.HasIndex(entity => entity.StoredName).IsUnique();
        storedDocument.HasIndex(entity => new { entity.TenantId, entity.UploadedAtUtc });
        storedDocument.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        storedDocument.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        // Customer users are visible only inside their tenant; the platform admin may inspect
        // reference/test users. Login uses IgnoreQueryFilters because no tenant is resolved yet.
        user.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        // ETL tables (T1-15) are platform-admin operational data: no tenant query filter, the
        // import service always reads them with IgnoreQueryFilters and the API gates access.
        var legacyImportBatch = modelBuilder.Entity<LegacyImportBatch>();
        legacyImportBatch.ToTable("legacy_import_batches");
        legacyImportBatch.HasKey(entity => entity.Id);
        legacyImportBatch.Property(entity => entity.BatchId).IsRequired();
        legacyImportBatch.Property(entity => entity.SourceTable).HasMaxLength(100).IsRequired();
        legacyImportBatch.Property(entity => entity.InputSha256).HasMaxLength(64).IsRequired();
        legacyImportBatch.Property(entity => entity.StartedAtUtc).HasColumnType("timestamptz");
        legacyImportBatch.Property(entity => entity.CompletedAtUtc).HasColumnType("timestamptz");
        legacyImportBatch.HasIndex(entity => new { entity.SourceTable, entity.InputSha256, entity.Status });
        legacyImportBatch.HasIndex(entity => entity.BatchId).IsUnique();

        var slice2Staging = modelBuilder.Entity<Slice2ImportStagingRow>();
        slice2Staging.ToTable("slice2_import_staging_rows");
        slice2Staging.HasKey(entity => entity.Id);
        slice2Staging.Property(entity => entity.EntityType).HasConversion<int>();
        slice2Staging.Property(entity => entity.LegacyRowId).HasMaxLength(100).IsRequired();
        slice2Staging.Property(entity => entity.ParentLegacyRowId).HasMaxLength(100);
        slice2Staging.Property(entity => entity.Name).HasMaxLength(200).IsRequired();
        slice2Staging.Property(entity => entity.Grade).HasMaxLength(20);
        slice2Staging.HasIndex(entity => new { entity.BatchId, entity.EntityType, entity.LegacyRowId }).IsUnique();
        slice2Staging.HasOne<LegacyImportBatch>()
            .WithMany()
            .HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Cascade);

        var slice2Quarantine = modelBuilder.Entity<Slice2QuarantineRecord>();
        slice2Quarantine.ToTable("slice2_import_quarantine");
        slice2Quarantine.HasKey(entity => entity.Id);
        slice2Quarantine.Property(entity => entity.EntityType).HasConversion<int>();
        slice2Quarantine.Property(entity => entity.LegacyRowId).HasMaxLength(100);
        slice2Quarantine.Property(entity => entity.Reason).HasConversion<int>();
        slice2Quarantine.Property(entity => entity.RawPayload).HasMaxLength(4000).IsRequired();
        slice2Quarantine.HasIndex(entity => new { entity.BatchId, entity.RowNumber });
        slice2Quarantine.HasOne<LegacyImportBatch>()
            .WithMany()
            .HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Cascade);

        var importedValuation = modelBuilder.Entity<ImportedValuation>();
        importedValuation.ToTable("imported_valuations");
        importedValuation.HasKey(entity => entity.Id);
        importedValuation.Property(entity => entity.LegacyGrade).HasMaxLength(20);
        importedValuation.Property(entity => entity.ImportedAtUtc).HasColumnType("timestamptz");
        importedValuation.HasIndex(entity => new { entity.TenantId, entity.JobRoleId, entity.SourceBatchId }).IsUnique();
        importedValuation.HasOne<JobRole>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.JobRoleId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);

        var legacyImportStagingRow = modelBuilder.Entity<LegacyImportStagingRow>();
        legacyImportStagingRow.ToTable("legacy_import_staging_rows");
        legacyImportStagingRow.HasKey(entity => entity.Id);
        legacyImportStagingRow.Property(entity => entity.RowId).HasMaxLength(100).IsRequired();
        legacyImportStagingRow.Property(entity => entity.ReferenceId).HasMaxLength(100).IsRequired();
        legacyImportStagingRow.Property(entity => entity.Label).HasMaxLength(LegacyImportStagingRow.MaxLabelLength).IsRequired();
        legacyImportStagingRow.HasIndex(entity => new { entity.BatchId, entity.RowId }).IsUnique();
        legacyImportStagingRow.HasOne<LegacyImportBatch>()
            .WithMany()
            .HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Cascade);

        var legacyQuarantineRecord = modelBuilder.Entity<LegacyQuarantineRecord>();
        legacyQuarantineRecord.ToTable("legacy_quarantine_records");
        legacyQuarantineRecord.HasKey(entity => entity.Id);
        legacyQuarantineRecord.Property(entity => entity.RowId).HasMaxLength(100);
        legacyQuarantineRecord.Property(entity => entity.RawPayload).HasMaxLength(LegacyQuarantineRecord.MaxRawPayloadLength).IsRequired();
        legacyQuarantineRecord.Property(entity => entity.QuarantinedAtUtc).HasColumnType("timestamptz");
        legacyQuarantineRecord.HasIndex(entity => new { entity.BatchId, entity.RowNumber });
        legacyQuarantineRecord.HasOne<LegacyImportBatch>()
            .WithMany()
            .HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);

        var legacyImportTarget = modelBuilder.Entity<LegacyImportTarget>();
        legacyImportTarget.ToTable("legacy_import_targets");
        legacyImportTarget.HasKey(entity => entity.Id);
        legacyImportTarget.Property(entity => entity.ReferenceId).HasMaxLength(100).IsRequired();
        legacyImportTarget.Property(entity => entity.Label).HasMaxLength(LegacyImportTarget.MaxLabelLength).IsRequired();
        legacyImportTarget.Property(entity => entity.MergedAtUtc).HasColumnType("timestamptz");
        legacyImportTarget.HasIndex(entity => new { entity.TenantId, entity.ReferenceId }).IsUnique();
        legacyImportTarget.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        legacyImportTarget.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var organizationalLevel = modelBuilder.Entity<OrganizationalLevel>();
        organizationalLevel.ToTable("organizational_levels");
        organizationalLevel.HasKey(entity => entity.Id);
        organizationalLevel.HasAlternateKey(entity => new { entity.TenantId, entity.Id });
        organizationalLevel.Property(entity => entity.Name).HasMaxLength(OrganizationalLevel.MaxNameLength).IsRequired();
        organizationalLevel.Property(entity => entity.NormalizedName).HasMaxLength(OrganizationalLevel.MaxNameLength).IsRequired();
        organizationalLevel.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        organizationalLevel.Property(entity => entity.UpdatedAt).HasColumnType("timestamptz");
        // T4-01: names and display order are unique per tenant.
        organizationalLevel.HasIndex(entity => new { entity.TenantId, entity.NormalizedName }).IsUnique();
        organizationalLevel.HasIndex(entity => new { entity.TenantId, entity.Order }).IsUnique();
        organizationalLevel.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        organizationalLevel.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var benefitLevelAssignment = modelBuilder.Entity<BenefitLevelAssignment>();
        benefitLevelAssignment.ToTable("benefit_level_assignments");
        benefitLevelAssignment.HasKey(entity => entity.Id);
        benefitLevelAssignment.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        // T4-04: one assignment per (tenant, benefit, level); the period comes from the benefit.
        benefitLevelAssignment.HasIndex(entity => new { entity.TenantId, entity.BenefitId, entity.LevelId }).IsUnique();
        benefitLevelAssignment.HasIndex(entity => new { entity.TenantId, entity.LevelId });
        benefitLevelAssignment.HasOne<BenefitItem>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.BenefitId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);
        benefitLevelAssignment.HasOne<OrganizationalLevel>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.LevelId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);
        benefitLevelAssignment.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var benefitLevelAudit = modelBuilder.Entity<BenefitLevelAudit>();
        benefitLevelAudit.ToTable("benefit_level_audits");
        benefitLevelAudit.HasKey(entity => entity.Id);
        benefitLevelAudit.Property(entity => entity.Action).HasConversion<int>();
        benefitLevelAudit.Property(entity => entity.CreatedAtUtc).HasColumnType("timestamptz");
        benefitLevelAudit.HasIndex(entity => new { entity.TenantId, entity.BenefitId, entity.CreatedAtUtc });
        benefitLevelAudit.HasOne<BenefitItem>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.BenefitId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);
        benefitLevelAudit.HasOne<OrganizationalLevel>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.LevelId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);
        benefitLevelAudit.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var benefitsStaging = modelBuilder.Entity<BenefitsImportStagingRow>();
        benefitsStaging.ToTable("benefits_import_staging_rows");
        benefitsStaging.HasKey(entity => entity.Id);
        benefitsStaging.Property(entity => entity.LegacyRowId).HasMaxLength(100).IsRequired();
        benefitsStaging.Property(entity => entity.LegacyPeriodId).HasMaxLength(100);
        benefitsStaging.Property(entity => entity.LegacyPeriodName).HasMaxLength(Period.MaxNameLength);
        benefitsStaging.Property(entity => entity.Name).HasMaxLength(BenefitsImportStagingRow.MaxNameLength).IsRequired();
        benefitsStaging.Property(entity => entity.Amount).HasPrecision(18, 2);
        benefitsStaging.Property(entity => entity.Budget).HasPrecision(18, 2);
        benefitsStaging.HasIndex(entity => new { entity.BatchId, entity.RowNumber });
        benefitsStaging.HasOne<LegacyImportBatch>()
            .WithMany()
            .HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);

        var benefitsQuarantine = modelBuilder.Entity<BenefitsQuarantineRecord>();
        benefitsQuarantine.ToTable("benefits_import_quarantine_records");
        benefitsQuarantine.HasKey(entity => entity.Id);
        benefitsQuarantine.Property(entity => entity.Reason).HasConversion<int>();
        benefitsQuarantine.Property(entity => entity.LegacyRowId).HasMaxLength(100);
        benefitsQuarantine.Property(entity => entity.RawPayload).HasMaxLength(BenefitsQuarantineRecord.MaxRawPayloadLength).IsRequired();
        benefitsQuarantine.HasIndex(entity => new { entity.BatchId, entity.RowNumber });
        benefitsQuarantine.HasOne<LegacyImportBatch>()
            .WithMany()
            .HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);

        var benefitsArchive = modelBuilder.Entity<LegacyBenefitArchiveRow>();
        benefitsArchive.ToTable("benefits_legacy_archive");
        benefitsArchive.HasKey(entity => entity.Id);
        benefitsArchive.Property(entity => entity.LegacyRowId).HasMaxLength(100).IsRequired();
        benefitsArchive.Property(entity => entity.LegacyTenantId).HasMaxLength(20).IsRequired();
        benefitsArchive.Property(entity => entity.LegacyPeriodId).HasMaxLength(100);
        benefitsArchive.Property(entity => entity.Name).HasMaxLength(BenefitItem.MaxNameLength);
        benefitsArchive.Property(entity => entity.RawAmount).HasMaxLength(64);
        benefitsArchive.Property(entity => entity.RawHeadcount).HasMaxLength(64);
        benefitsArchive.Property(entity => entity.RawFrequency).HasMaxLength(64);
        benefitsArchive.Property(entity => entity.RawBudget).HasMaxLength(64);
        benefitsArchive.Property(entity => entity.ArchivedAtUtc).HasColumnType("timestamptz");
        benefitsArchive.HasIndex(entity => new { entity.BatchId, entity.RowNumber });
        benefitsArchive.HasOne<LegacyImportBatch>()
            .WithMany()
            .HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);

        var performanceEvaluation = modelBuilder.Entity<PerformanceEvaluation>();
        performanceEvaluation.ToTable("performance_evaluations");
        performanceEvaluation.HasKey(entity => entity.Id);
        performanceEvaluation.Property<uint>("xmin").IsRowVersion();
        performanceEvaluation.HasAlternateKey(entity => new { entity.TenantId, entity.Id });
        performanceEvaluation.Property(entity => entity.Status).HasConversion<int>();
        performanceEvaluation.Property(entity => entity.ObjectiveScore).HasColumnType("numeric(7,2)");
        performanceEvaluation.Property(entity => entity.CompetencyScore).HasColumnType("numeric(7,2)");
        performanceEvaluation.Property(entity => entity.SalaryBaseSnapshot).HasColumnType("numeric(18,2)");
        performanceEvaluation.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        performanceEvaluation.Property(entity => entity.UpdatedAt).HasColumnType("timestamptz");
        // DES-7: one evaluation per payroll entry per period.
        performanceEvaluation.HasIndex(entity => new { entity.TenantId, entity.PeriodId, entity.PayrollEntryId }).IsUnique();
        performanceEvaluation.HasOne(entity => entity.Period)
            .WithMany()
            .HasForeignKey(entity => entity.PeriodId)
            .OnDelete(DeleteBehavior.Restrict);
        performanceEvaluation.HasOne<Period>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.PeriodId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);
        performanceEvaluation.HasOne(entity => entity.PayrollEntry)
            .WithMany()
            .HasForeignKey(entity => entity.PayrollEntryId)
            .OnDelete(DeleteBehavior.Restrict);
        performanceEvaluation.HasOne<PayrollEntry>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.PayrollEntryId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Restrict);
        performanceEvaluation.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var performanceObjective = modelBuilder.Entity<PerformanceObjective>();
        performanceObjective.ToTable("performance_objectives");
        performanceObjective.HasKey(entity => entity.Id);
        performanceObjective.Property(entity => entity.Name).HasMaxLength(PerformanceObjective.MaxNameLength).IsRequired();
        performanceObjective.HasIndex(entity => new { entity.TenantId, entity.EvaluationId });
        performanceObjective.HasOne<PerformanceEvaluation>()
            .WithMany(evaluation => evaluation.Objectives)
            .HasForeignKey(entity => new { entity.TenantId, entity.EvaluationId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Cascade);
        performanceObjective.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var performanceTask = modelBuilder.Entity<PerformanceTask>();
        performanceTask.ToTable("performance_tasks");
        performanceTask.HasKey(entity => entity.Id);
        performanceTask.Property(entity => entity.Description).HasMaxLength(PerformanceTask.MaxDescriptionLength).IsRequired();
        performanceTask.Property(entity => entity.StartDate).HasColumnType("date");
        performanceTask.Property(entity => entity.DueDate).HasColumnType("date");
        performanceTask.Property(entity => entity.EvaluatedOpinion).HasMaxLength(PerformanceTask.MaxOpinionLength);
        performanceTask.Property(entity => entity.SupervisorOpinion).HasMaxLength(PerformanceTask.MaxOpinionLength);
        performanceTask.Property(entity => entity.ImprovementPlan).HasMaxLength(PerformanceTask.MaxOpinionLength);
        performanceTask.HasIndex(entity => new { entity.TenantId, entity.ObjectiveId });
        performanceTask.HasOne<PerformanceObjective>()
            .WithMany(objective => objective.Tasks)
            .HasForeignKey(entity => new { entity.TenantId, entity.ObjectiveId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Cascade);
        performanceTask.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var performanceTaskRevision = modelBuilder.Entity<PerformanceTaskRevision>();
        performanceTaskRevision.ToTable("performance_task_revisions");
        performanceTaskRevision.HasKey(entity => entity.Id);
        performanceTaskRevision.Property(entity => entity.ReviewDate).HasColumnType("date");
        performanceTaskRevision.Property(entity => entity.Comment).HasMaxLength(PerformanceTaskRevision.MaxCommentLength);
        performanceTaskRevision.Property(entity => entity.CreatedAtUtc).HasColumnType("timestamptz");
        performanceTaskRevision.Property(entity => entity.UpdatedAtUtc).HasColumnType("timestamptz");
        // H-04: the three legacy slots are unique per task.
        performanceTaskRevision.HasIndex(entity => new { entity.TenantId, entity.TaskId, entity.Sequence }).IsUnique();
        performanceTaskRevision.HasOne<PerformanceTask>()
            .WithMany(task => task.Revisions)
            .HasForeignKey(entity => new { entity.TenantId, entity.TaskId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Cascade);
        performanceTaskRevision.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var performanceCompetency = modelBuilder.Entity<PerformanceCompetency>();
        performanceCompetency.ToTable("performance_competencies");
        performanceCompetency.HasKey(entity => entity.Id);
        performanceCompetency.Property(entity => entity.Name).HasMaxLength(PerformanceCompetency.MaxNameLength).IsRequired();
        performanceCompetency.HasIndex(entity => new { entity.TenantId, entity.EvaluationId });
        performanceCompetency.HasOne<PerformanceEvaluation>()
            .WithMany(evaluation => evaluation.Competencies)
            .HasForeignKey(entity => new { entity.TenantId, entity.EvaluationId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Cascade);
        performanceCompetency.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var performanceRevision = modelBuilder.Entity<PerformanceRevision>();
        performanceRevision.ToTable("performance_evaluation_revisions");
        performanceRevision.HasKey(entity => entity.Id);
        performanceRevision.Property<uint>("xmin").IsRowVersion();
        performanceRevision.HasAlternateKey(entity => new { entity.TenantId, entity.Id });
        performanceRevision.Property(entity => entity.ObjectiveScore).HasColumnType("numeric(7,2)");
        performanceRevision.Property(entity => entity.CompetencyScore).HasColumnType("numeric(7,2)");
        performanceRevision.Property(entity => entity.SalaryBaseSnapshot).HasColumnType("numeric(18,2)");
        performanceRevision.Property(entity => entity.Comment).HasMaxLength(PerformanceRevision.MaxCommentLength);
        performanceRevision.Property(entity => entity.CreatedAtUtc).HasColumnType("timestamptz");
        // DES-8: one revision per sequence within an evaluation.
        performanceRevision.HasIndex(entity => new { entity.TenantId, entity.EvaluationId, entity.Sequence }).IsUnique();
        performanceRevision.HasOne<PerformanceEvaluation>()
            .WithMany()
            .HasForeignKey(entity => new { entity.TenantId, entity.EvaluationId })
            .HasPrincipalKey(entity => new { entity.TenantId, entity.Id })
            .OnDelete(DeleteBehavior.Cascade);
        performanceRevision.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        var performanceImportStaging = modelBuilder.Entity<PerformanceImportStagingRow>();
        performanceImportStaging.ToTable("performance_import_staging_rows");
        performanceImportStaging.HasKey(entity => entity.Id);
        performanceImportStaging.Property(entity => entity.LegacyRowId).HasMaxLength(100).IsRequired();
        performanceImportStaging.Property(entity => entity.ObjectiveScore).HasColumnType("numeric(7,2)");
        performanceImportStaging.Property(entity => entity.CompetencyScore).HasColumnType("numeric(7,2)");
        performanceImportStaging.HasIndex(entity => new { entity.BatchId, entity.RowNumber });
        performanceImportStaging.HasOne<LegacyImportBatch>()
            .WithMany()
            .HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);

        var performanceQuarantine = modelBuilder.Entity<PerformanceQuarantineRecord>();
        performanceQuarantine.ToTable("performance_import_quarantine_records");
        performanceQuarantine.HasKey(entity => entity.Id);
        performanceQuarantine.Property(entity => entity.LegacyRowId).HasMaxLength(100);
        performanceQuarantine.Property(entity => entity.Reason).HasConversion<int>();
        performanceQuarantine.Property(entity => entity.RawPayload).HasMaxLength(PerformanceQuarantineRecord.MaxRawPayloadLength).IsRequired();
        performanceQuarantine.HasIndex(entity => new { entity.BatchId, entity.RowNumber });
        performanceQuarantine.HasOne<LegacyImportBatch>()
            .WithMany()
            .HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);

        var payrollImportStaging = modelBuilder.Entity<PayrollImportStagingRow>();
        payrollImportStaging.ToTable("payroll_import_staging_rows");
        payrollImportStaging.HasKey(entity => entity.Id);
        payrollImportStaging.Property(entity => entity.LegacyRowId).HasMaxLength(100).IsRequired();
        payrollImportStaging.Property(entity => entity.BaseSalary).HasColumnType("numeric(18,2)");
        payrollImportStaging.Property(entity => entity.MonthlySalary).HasColumnType("numeric(18,2)");
        payrollImportStaging.Property(entity => entity.AnnualPackage).HasColumnType("numeric(18,2)");
        payrollImportStaging.Property(entity => entity.ForeignCurrencyMonthly).HasColumnType("numeric(18,2)");
        payrollImportStaging.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        payrollImportStaging.HasIndex(entity => new { entity.BatchId, entity.RowNumber });
        payrollImportStaging.HasOne<LegacyImportBatch>()
            .WithMany()
            .HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);

        var payrollQuarantine = modelBuilder.Entity<PayrollQuarantineRecord>();
        payrollQuarantine.ToTable("payroll_import_quarantine_records");
        payrollQuarantine.HasKey(entity => entity.Id);
        payrollQuarantine.Property(entity => entity.LegacyRowId).HasMaxLength(100);
        payrollQuarantine.Property(entity => entity.Reason).HasConversion<int>();
        payrollQuarantine.Property(entity => entity.RawPayload).HasMaxLength(PayrollQuarantineRecord.MaxRawPayloadLength).IsRequired();
        payrollQuarantine.HasIndex(entity => new { entity.BatchId, entity.RowNumber });
        payrollQuarantine.HasOne<LegacyImportBatch>()
            .WithMany()
            .HasForeignKey(entity => entity.BatchId)
            .OnDelete(DeleteBehavior.Restrict);

        // T3-15: append-only CSV download audit. No file content or salary value is stored.
        var exportAudit = modelBuilder.Entity<ExportAudit>();
        exportAudit.ToTable("export_audits");
        exportAudit.HasKey(entity => entity.Id);
        exportAudit.Property(entity => entity.Kind).HasConversion<int>();
        exportAudit.Property(entity => entity.FileName).HasMaxLength(ExportAudit.MaxFileNameLength).IsRequired();
        exportAudit.Property(entity => entity.CreatedAt).HasColumnType("timestamptz");
        exportAudit.HasIndex(entity => new { entity.TenantId, entity.Kind, entity.CreatedAt });
        exportAudit.HasOne<Tenant>()
            .WithMany()
            .HasForeignKey(entity => entity.TenantId)
            .OnDelete(DeleteBehavior.Restrict);
        exportAudit.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(entity => entity.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict);
        exportAudit.HasQueryFilter(entity =>
            this.isPlatformAdmin
            || (this.isAuthenticated
                && this.tenantKind == TenantKind.Customer
                && entity.TenantId == this.tenantId));

        base.OnModelCreating(modelBuilder);
    }
}