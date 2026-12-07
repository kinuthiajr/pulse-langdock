using Microsoft.Extensions.DependencyInjection;

namespace Pulse.Contracts.Extensions;

public static class ContractsServiceCollectionExtensions
{
    public static IServiceCollection AddPulseContracts(this IServiceCollection services)
    {
        // Marker extension so Pulse.Api has a clean registration hook if needed.
        return services;
    }
}