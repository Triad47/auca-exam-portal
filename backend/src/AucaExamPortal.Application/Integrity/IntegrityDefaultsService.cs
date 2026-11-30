using AucaExamPortal.Application.Abstractions;
using AucaExamPortal.Application.Auditing;
using AucaExamPortal.Domain.Integrity;
using AucaExamPortal.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace AucaExamPortal.Application.Integrity;

public sealed record IntegrityDefaultsDto(IntegrityPresetLevel DefaultPreset, string? CampusNetworkRange);

public sealed class IntegrityDefaultsService(IAppDbContext db, ICurrentUser currentUser, AuditLog auditLog)
{
    public async Task<IntegrityDefaultsDto> GetAsync(CancellationToken cancellationToken)
    {
        var defaults = await db.IntegrityDefaults.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        return defaults is null
            ? new IntegrityDefaultsDto(IntegrityPresetLevel.Low, null)
            : new IntegrityDefaultsDto(defaults.DefaultPreset, defaults.CampusNetworkRange);
    }

    // Sign in limits are looser on the campus network, where every student shares one address.
    public async Task<bool> IsCampusAddressAsync(System.Net.IPAddress? address, CancellationToken cancellationToken)
    {
        if (address is null) { return false; }
        var range = await db.IntegrityDefaults.AsNoTracking().Select(d => d.CampusNetworkRange).SingleOrDefaultAsync(cancellationToken);
        if (range is null || !IntegrityService.TryParseNetwork(range, out var network)) { return false; }
        return network.Contains(address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address);
    }

    public async Task<Result> SaveAsync(IntegrityDefaultsDto request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsInRole(Roles.Administrator))
        {
            return Result.Failure("Only an administrator can change portal settings.");
        }

        if (request.DefaultPreset is not (IntegrityPresetLevel.Low or IntegrityPresetLevel.Medium or IntegrityPresetLevel.High))
        {
            return Result.Failure("Choose Low, Medium or High as the default level.");
        }

        var range = string.IsNullOrWhiteSpace(request.CampusNetworkRange) ? null : request.CampusNetworkRange.Trim();
        if (range is not null && (range.Length > ExamIntegrityPolicy.MaxAllowedIpRangeLength || !IntegrityService.TryParseNetwork(range, out _)))
        {
            return Result.Failure("Enter the campus network as an address range such as 10.20.0.0/16, or leave it empty.");
        }

        var defaults = await db.IntegrityDefaults.SingleOrDefaultAsync(cancellationToken);
        if (defaults is null)
        {
            db.IntegrityDefaults.Add(new IntegrityDefaults(request.DefaultPreset, range));
        }
        else
        {
            defaults.Update(request.DefaultPreset, range);
        }

        auditLog.Record("IntegrityDefaultsChanged", nameof(IntegrityDefaults), IntegrityDefaults.SingletonId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            range is null ? $"Default {request.DefaultPreset}" : $"Default {request.DefaultPreset}, campus network {range}");
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
