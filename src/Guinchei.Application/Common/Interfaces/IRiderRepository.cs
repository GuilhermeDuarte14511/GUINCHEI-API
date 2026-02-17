using Guinchei.Domain.Riders;

namespace Guinchei.Application.Common.Interfaces;

public interface IRiderRepository
{
    Task<Rider?> GetByAccountIdAsync(Guid accountId, CancellationToken cancellationToken);

    Task<Rider> EnsureCreatedAsync(Guid accountId, CancellationToken cancellationToken);

    Task UpdateAsync(Rider rider, CancellationToken cancellationToken);
}

