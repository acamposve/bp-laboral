namespace Bplaboral.Domain.Companies;

public enum CompanyMatrixType
{
    Results = 1,
    Hierarchy = 2,
}

/// <summary>
/// Default matrix row created atomically with a company. The JSON is a versioned placeholder
/// until the matrix slices implement their own domain payloads.
/// </summary>
public sealed class CompanyMatrix
{
    private CompanyMatrix()
    {
    }

    private CompanyMatrix(long companyId, CompanyMatrixType matrixType, string payloadJson, DateTimeOffset createdAt)
    {
        this.CompanyId = companyId;
        this.MatrixType = matrixType;
        this.PayloadJson = payloadJson;
        this.CreatedAt = createdAt;
    }

    public long Id { get; private set; }

    public long CompanyId { get; private set; }

    public CompanyMatrixType MatrixType { get; private set; }

    public string PayloadJson { get; private set; } = "{}";

    public DateTimeOffset CreatedAt { get; private set; }

    public static CompanyMatrix CreateDefault(long companyId, CompanyMatrixType matrixType, DateTimeOffset? createdAt = null)
    {
        if (companyId <= 0 || !Enum.IsDefined(matrixType))
        {
            throw new ArgumentOutOfRangeException(nameof(companyId));
        }

        return new CompanyMatrix(companyId, matrixType, "{}", createdAt ?? DateTimeOffset.UtcNow);
    }
}