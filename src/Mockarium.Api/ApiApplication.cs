using System.Net;
using System.Text.Json.Serialization;
using Mockarium.Api.Middleware;
using Mockarium.Api.Services;
using Mockarium.Core.Mcp;
using Mockarium.Core.Storage;

namespace Mockarium.Api;

public static class ApiApplication
{
    public static WebApplication Build(string[] args)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(ApiApplication).Assembly.GetName().Name,
            Args = args
        });
        var port = builder.Configuration.GetValue("Port", 5150);
        if (port is < 0 or > 65535)
            throw new ArgumentOutOfRangeException(nameof(port), "Port must be between 0 and 65535.");
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, port));
        builder.Services.AddSingleton(_ => new MockariumStore(
            builder.Configuration["DatabasePath"] ?? MockariumStore.DefaultDatabasePath()));
        builder.Services.AddSingleton<McpRuntime>();
        builder.Services.AddSingleton<IApplicationService, ApplicationService>();
        builder.Services.AddSingleton<IDatabaseSetupService, DatabaseSetupService>();
        builder.Services.AddSingleton<IEmailStudioService, EmailStudioService>();
        builder.Services.AddSingleton<ICalendarStudioService, CalendarStudioService>();
        builder.Services.AddValidation();
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<ApiExceptionHandler>();
        builder.Services.AddOpenApi();
        builder.Services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
            options.SerializerOptions.AllowDuplicateProperties = false;
        });

        var app = builder.Build();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.Use(async (context, next) =>
        {
            // This management API is for scripts, not browser-origin requests.
            if (!McpRuntime.IsAllowedHost(context.Request.Host.Host) ||
                context.Request.Headers.ContainsKey("Origin") ||
                (context.Request.Headers.TryGetValue("Sec-Fetch-Site", out var site) && site != "none"))
            {
                await TypedResults.Problem(statusCode: StatusCodes.Status403Forbidden,
                    title: "Forbidden host or browser request.").ExecuteAsync(context);
                return;
            }
            await next(context);
        });
        app.MapOpenApi();
        app.MapApplication();
        app.MapDatabaseSetup();
        app.MapEmail();
        app.MapCalendar();
        return app;
    }
}
