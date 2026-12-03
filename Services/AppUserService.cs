using Dapper;
using DiveMarketplace.Data;
using DiveMarketplace.Models;
using DiveMarketplace.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
namespace DiveMarketplace.Services;

public partial class AppUserService(
    SqlConnectionFactory factory,
    IPasswordHasher<AppUser> hasher,
    TimeProvider timeProvider,
    ILogger<AppUserService> logger)
{
    private const string UserColumns = "Id,FirstName,LastName,Email,PasswordHash,Role,Phone,IsActive,FailedLoginCount,LockoutEndUtc,LastLoginAtUtc";

    public async Task<bool> SaveProfileAsync(int userId, ProfileViewModel model, CancellationToken cancellationToken = default)
    {
        await using var db = factory.CreateConnection();
        try
        {
            var command = new CommandDefinition(
                "UPDATE dbo.AppUsers SET FirstName=@first,LastName=@last,Email=@email,Phone=@phone WHERE Id=@userId AND IsActive=1",
                new
                {
                    userId,
                    first = model.FirstName.Trim(),
                    last = model.LastName.Trim(),
                    email = model.Email.Trim().ToLowerInvariant(),
                    phone = model.Phone?.Trim()
                }, cancellationToken: cancellationToken);
            return await db.ExecuteAsync(command) == 1;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return false; }
    }

    public async Task<AppUser?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = factory.CreateConnection();
        var command = new CommandDefinition($"SELECT {UserColumns} FROM dbo.AppUsers WHERE Id=@id", new { id }, cancellationToken: cancellationToken);
        return await db.QuerySingleOrDefaultAsync<AppUser>(command);
    }

    public async Task<AppUser?> AuthenticateAsync(string email, string password, CancellationToken cancellationToken = default)
    {
        await using var db = factory.CreateConnection();
        await db.OpenAsync(cancellationToken);
        await using var transaction = await db.BeginTransactionAsync(cancellationToken);
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var query = new CommandDefinition(
            $"SELECT {UserColumns} FROM dbo.AppUsers WITH (UPDLOCK,ROWLOCK) WHERE Email=@email AND IsActive=1",
            new { email = normalizedEmail }, transaction, cancellationToken: cancellationToken);
        var user = await db.QuerySingleOrDefaultAsync<AppUser>(query);
        if (user is null)
        {
            AuthenticationFailedUnknown(logger);
            return null;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (user.LockoutEndUtc > now)
        {
            AuthenticationRejectedLocked(logger, user.Id);
            return null;
        }

        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed)
        {
            var previousFailures = user.LockoutEndUtc.HasValue ? 0 : user.FailedLoginCount;
            var failures = previousFailures + 1;
            var lockoutEndUtc = failures >= 5 ? now.AddMinutes(15) : (DateTime?)null;
            var failedCommand = new CommandDefinition("""
                UPDATE dbo.AppUsers
                SET FailedLoginCount=@failures,LockoutEndUtc=@lockoutEndUtc
                WHERE Id=@id
                """, new { failures, lockoutEndUtc, id = user.Id }, transaction, cancellationToken: cancellationToken);
            await db.ExecuteAsync(failedCommand);
            await transaction.CommitAsync(cancellationToken);
            AuthenticationFailed(logger, user.Id, lockoutEndUtc.HasValue);
            return null;
        }

        var passwordHash = result == PasswordVerificationResult.SuccessRehashNeeded
            ? hasher.HashPassword(user, password)
            : user.PasswordHash;
        var successCommand = new CommandDefinition("""
            UPDATE dbo.AppUsers
            SET PasswordHash=@passwordHash,FailedLoginCount=0,LockoutEndUtc=NULL,LastLoginAtUtc=@now
            WHERE Id=@id
            """, new { passwordHash, now, id = user.Id }, transaction, cancellationToken: cancellationToken);
        await db.ExecuteAsync(successCommand);
        await transaction.CommitAsync(cancellationToken);
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            user.PasswordHash = passwordHash;
        user.FailedLoginCount = 0;
        user.LockoutEndUtc = null;
        user.LastLoginAtUtc = now;
        AuthenticationSucceeded(logger, user.Id);
        return user;
    }

    public async Task<AppUser?> RegisterAsync(RegisterViewModel model, CancellationToken cancellationToken = default)
    {
        var user = new AppUser { FirstName = model.FirstName.Trim(), LastName = model.LastName.Trim(), Email = model.Email.Trim().ToLowerInvariant(), Phone = model.Phone, IsActive = true };
        user.PasswordHash = hasher.HashPassword(user, model.Password);
        await using var db = factory.CreateConnection();
        try
        {
            var command = new CommandDefinition("""
                INSERT dbo.AppUsers(FirstName,LastName,Email,PasswordHash,Role,Phone)
                OUTPUT INSERTED.Id
                VALUES(@FirstName,@LastName,@Email,@PasswordHash,N'Customer',@Phone)
                """, user, cancellationToken: cancellationToken);
            user.Id = await db.QuerySingleAsync<int>(command);
            return user;
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627) { return null; }
    }

    public async Task<List<AppUser>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var db = factory.CreateConnection();
        var command = new CommandDefinition("SELECT Id,FirstName,LastName,Email,Role,Phone,IsActive,FailedLoginCount,LockoutEndUtc,LastLoginAtUtc FROM dbo.AppUsers ORDER BY Email", cancellationToken: cancellationToken);
        return (await db.QueryAsync<AppUser>(command)).ToList();
    }

    public async Task<bool> UpdateAsync(UserEditViewModel model, int currentUserId, CancellationToken cancellationToken = default)
    {
        await using var db = factory.CreateConnection();
        var command = new CommandDefinition("""
            UPDATE dbo.AppUsers
            SET Role=@Role,IsActive=@IsActive,FailedLoginCount=CASE WHEN @IsActive=1 THEN 0 ELSE FailedLoginCount END,
                LockoutEndUtc=CASE WHEN @IsActive=1 THEN NULL ELSE LockoutEndUtc END
            WHERE Id=@Id AND Id<>@currentUserId
            """, new { model.Role, model.IsActive, model.Id, currentUserId }, cancellationToken: cancellationToken);
        return await db.ExecuteAsync(command) == 1;
    }

    [LoggerMessage(1001, LogLevel.Warning, "Authentication failed for an unknown or inactive account")]
    private static partial void AuthenticationFailedUnknown(ILogger logger);

    [LoggerMessage(1002, LogLevel.Warning, "Authentication rejected for locked account {UserId}")]
    private static partial void AuthenticationRejectedLocked(ILogger logger, int userId);

    [LoggerMessage(1003, LogLevel.Warning, "Authentication failed for account {UserId}; locked={Locked}")]
    private static partial void AuthenticationFailed(ILogger logger, int userId, bool locked);

    [LoggerMessage(1004, LogLevel.Information, "Authentication succeeded for account {UserId}")]
    private static partial void AuthenticationSucceeded(ILogger logger, int userId);
}
