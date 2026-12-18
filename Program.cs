using Api.Features;
using Api.Shared.Extensions;

namespace Api;

public class Program
{
    public static void Main(string[] args)
    {
        DotEnvLoader.LoadIfExists();

        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddSharedServices(builder.Configuration);
        builder.Services.AddFeatureModules(builder.Configuration);
        builder.Services.AddControllers();
        builder.Services.AddOpenApi();

        var app = builder.Build();

        app.UseSharedPipeline();

        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
        }

        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();

        app.Run();
    }
}
