namespace Bplaboral.Domain.Valuation;

public enum ValuationProvenance
{
    Detailed = 1,
    Direct = 2,
    Incomplete = 3,
}

/// <summary>
/// Immutable valuation record. Detailed rows carry the validated factor JSON and canonical
/// score; direct rows carry only a direct score and never fabricate a factor breakdown.
/// Legacy score/grade copies in the job aggregate are not overwritten.
/// </summary>
public sealed class JobValuation
{
    private JobValuation()
    {
    }

    private JobValuation(
        long tenantId,
        long companyId,
        long jobRoleId,
        ValuationCategory category,
        int? canonicalScore,
        int? directScore,
        string? grade,
        GradeDerivationStatus gradeStatus,
        string? factorsJson,
        ValuationProvenance provenance,
        bool acreditacion,
        string? reasonCode,
        long actorUserId,
        DateTimeOffset createdAt,
        uint scaleVersion,
        long? recalculatedFromId)
    {
        this.TenantId = tenantId;
        this.CompanyId = companyId;
        this.JobRoleId = jobRoleId;
        this.Category = category;
        this.CanonicalScore = canonicalScore;
        this.DirectScore = directScore;
        this.Grade = grade;
        this.GradeStatus = gradeStatus;
        this.FactorsJson = factorsJson;
        this.Provenance = provenance;
        this.Acreditacion = acreditacion;
        this.ReasonCode = reasonCode;
        this.ActorUserId = actorUserId;
        this.CreatedAt = createdAt;
        this.ScaleVersion = scaleVersion;
        this.RecalculatedFromId = recalculatedFromId;
    }

    public long Id { get; private set; }

    public long TenantId { get; private set; }

    public long CompanyId { get; private set; }

    public long JobRoleId { get; private set; }

    public ValuationCategory Category { get; private set; }

    public int? CanonicalScore { get; private set; }

    public int? DirectScore { get; private set; }

    public string? Grade { get; private set; }

    public GradeDerivationStatus GradeStatus { get; private set; }

    public string? FactorsJson { get; private set; }

    public ValuationProvenance Provenance { get; private set; }

    /// <summary>Independent boolean; never part of the score.</summary>
    public bool Acreditacion { get; private set; }

    public string? ReasonCode { get; private set; }

    public long ActorUserId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>PostgreSQL xmin of the scale used when the grade was derived.</summary>
    public uint ScaleVersion { get; private set; }

    public long? RecalculatedFromId { get; private set; }

    public static JobValuation CreateDetailed(
        long tenantId,
        long companyId,
        long jobRoleId,
        ValuationCategory category,
        int canonicalScore,
        string? grade,
        GradeDerivationStatus gradeStatus,
        string factorsJson,
        bool acreditacion,
        long actorUserId,
        DateTimeOffset now,
        uint scaleVersion = 0,
        long? recalculatedFromId = null)
    {
        ValidateKeys(tenantId, companyId, jobRoleId, actorUserId);
        if (canonicalScore is < 0 or > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(canonicalScore));
        }

        return new JobValuation(
            tenantId, companyId, jobRoleId, category, canonicalScore, null, grade, gradeStatus,
            factorsJson, ValuationProvenance.Detailed, acreditacion, null, actorUserId, now,
            scaleVersion, recalculatedFromId);
    }

    public static JobValuation CreateDirect(
        long tenantId,
        long companyId,
        long jobRoleId,
        ValuationCategory category,
        int directScore,
        string? grade,
        GradeDerivationStatus gradeStatus,
        bool acreditacion,
        long actorUserId,
        DateTimeOffset now,
        uint scaleVersion = 0,
        long? recalculatedFromId = null)
    {
        ValidateKeys(tenantId, companyId, jobRoleId, actorUserId);
        if (directScore is < 0 or > 1000)
        {
            throw new ArgumentOutOfRangeException(nameof(directScore));
        }

        return new JobValuation(
            tenantId, companyId, jobRoleId, category, null, directScore, grade, gradeStatus,
            null, ValuationProvenance.Direct, acreditacion, null, actorUserId, now,
            scaleVersion, recalculatedFromId);
    }

    public static JobValuation CreateIncomplete(
        long tenantId,
        long companyId,
        long jobRoleId,
        ValuationCategory category,
        string reasonCode,
        long actorUserId,
        DateTimeOffset now,
        uint scaleVersion = 0,
        long? recalculatedFromId = null)
    {
        ValidateKeys(tenantId, companyId, jobRoleId, actorUserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(reasonCode);
        return new JobValuation(
            tenantId, companyId, jobRoleId, category, null, null, null,
            GradeDerivationStatus.NotCalculable, null, ValuationProvenance.Incomplete, false,
            reasonCode, actorUserId, now, scaleVersion, recalculatedFromId);
    }

    private static void ValidateKeys(long tenantId, long companyId, long jobRoleId, long actorUserId)
    {
        if (tenantId <= 0 || companyId <= 0 || jobRoleId <= 0 || actorUserId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(tenantId));
        }
    }
}