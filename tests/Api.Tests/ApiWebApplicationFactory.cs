using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Api.Tests;

/// <summary>
/// Shared integration test host running in "Testing" environment (skips startup Identity seeding
/// and NBU background exchange-rate sync so PR/build checks do not require PostgreSQL or internet).
/// </summary>
public sealed class ApiWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        // UseSetting populates configuration before Program.Main reads builder.Configuration eagerly.
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Port=5432;Database=paradise_test;Username=postgres;Password=postgres");
        builder.UseSetting("Auth:Jwt:SecretKey", "integration-test-secret-key-min-32-characters-long");
        builder.UseSetting("CorsOrigins", "*");
        builder.UseSetting("Currencies:ExchangeRates:Enabled", "false");

        builder.ConfigureServices(services =>
        {
            var hostedServices = services.Where(d => d.ServiceType == typeof(IHostedService)).ToList();
            foreach (var service in hostedServices)
            {
                services.Remove(service);
            }
        });
    }
}
