using Bplaboral.Application.Identity;
using Bplaboral.Domain.Identity;
using Bplaboral.Domain.Tenancy;
using Bplaboral.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;

namespace Bplaboral.Infrastructure.Identity;

/// <summary>
/// Creates a least-privilege 30-day trial account and its customer tenant atomically. The trial
/// role has no company/user/catalog administration grants.
/// </summary>
public sealed class RegistrationService : IRegistrationService
{
    private readonly BplaboralDbContext context;
    private readonly IPasswordHasher passwordHasher;
    private readonly ITenantIdGenerator tenantIdGenerator;
    private readonly TimeProvider timeProvider;

    public RegistrationService(
        BplaboralDbContext context,
        IPasswordHasher passwordHasher,
        ITenantIdGenerator tenantIdGenerator,
        TimeProvider timeProvider)
    {
        this.context = context;
        this.passwordHasher = passwordHasher;
        this.tenantIdGenerator = tenantIdGenerator;
        this.timeProvider = timeProvider;
    }

    public async Task<RegistrationResult> RegisterTrialAsync(
        string email,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidEmail(email))
        {
            return new RegistrationResult(RegistrationOutcome.InvalidEmail, null);
        }

        if (!PasswordPolicy.IsAcceptable(password))
        {
            return new RegistrationResult(RegistrationOutcome.WeakPassword, null);
        }

        string normalizedEmail = email.Trim().ToLowerInvariant();
        bool duplicate = await this.context.AppUsers
            .IgnoreQueryFilters()
            .AnyAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken);
        if (duplicate)
        {
            return new RegistrationResult(RegistrationOutcome.DuplicateEmail, null);
        }

        long tenantId = await this.tenantIdGenerator.NextAsync(cancellationToken);
        Tenant tenant = Tenant.CreateCustomer(tenantId, "Cuenta de prueba");
        AppUser user = AppUser.CreateTrial(
            tenantId,
            email.Trim(),
            normalizedEmail,
            this.passwordHasher.Hash(password),
            this.timeProvider.GetUtcNow());

        var strategy = this.context.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await this.context.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                this.context.Tenants.Add(tenant);
                this.context.AppUsers.Add(user);
                await this.context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return new RegistrationResult(RegistrationOutcome.Created, user);
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync(cancellationToken);
                return new RegistrationResult(RegistrationOutcome.DuplicateEmail, null);
            }
        });
    }

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 320)
        {
            return false;
        }

        try
        {
            var address = new System.Net.Mail.MailAddress(email.Trim());
            return string.Equals(address.Address, email.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}