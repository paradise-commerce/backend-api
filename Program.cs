using System.Threading.RateLimiting;
using Api.Features;
using Api.Shared.Extensions;
using Api.Shared.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Api;

public class Program
{
    public static async Task Main(string[] args)
    {
        DotEnvLoader.LoadIfExists();

        var builder = WebApplication.CreateBuilder(args);
        var configuration = builder.Configuration;

        var corsOrigins = configuration.GetValue<string>("CorsOrigins")?.Trim();
        if (builder.Environment.IsProduction() && (string.IsNullOrEmpty(corsOrigins) || corsOrigins == "*"))
        {
            throw new InvalidOperationException(
                "CorsOrigins must be explicitly configured (not empty or '*') in Production.");
        }

        builder.Services.AddCors(options =>
        {
            options.AddPolicy("AllowSpecified", policy =>
            {
                if (string.IsNullOrEmpty(corsOrigins) || corsOrigins == "*")
                {
                    policy.AllowAnyOrigin()
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                }
                else
                {
                    policy.WithOrigins(corsOrigins.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                          .AllowCredentials();
                }
            });
        });

        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.ContentType = "application/problem+json";
                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "Too many requests",
                    Detail = "Rate limit exceeded. Please try again later.",
                    Instance = context.HttpContext.Request.Path
                };
                problem.Extensions["errorCode"] = "rate_limit_exceeded";
                await context.HttpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
            };
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                var key = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 80,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
            });
        });

        builder.Services.AddHttpLogging(o => {});
        builder.Services.AddSharedServices(configuration);
        builder.Services.AddFeatureModules(configuration);
        builder.Services.AddControllers();
        builder.Services.AddOpenApi();

        var app = builder.Build();

        app.UseHttpLogging();
        app.UseSharedPipeline();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }
        else
        {
            app.UseHttpsRedirection();
        }

        app.UseCors("AllowSpecified");
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        if (!app.Environment.IsEnvironment("Testing"))
        {
            await IdentitySeeder.SeedAsync(app);
        }

        await app.RunAsync();
    }
}
