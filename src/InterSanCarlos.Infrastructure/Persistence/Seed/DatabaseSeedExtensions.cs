using Microsoft.Extensions.DependencyInjection;

namespace InterSanCarlos.Infrastructure.Persistence.Seed;

public static class DatabaseSeedExtensions
{
    public static async Task SeedInitialDataAsync(
        this IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        await using var scope = serviceProvider.CreateAsyncScope();

        var seeder = scope.ServiceProvider
            .GetRequiredService<InitialDataSeeder>();

        await seeder.SeedAsync(cancellationToken);
    }
}
