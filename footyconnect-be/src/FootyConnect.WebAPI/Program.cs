using Asp.Versioning;
using FootyConnect.Application;
using FootyConnect.Application.Common.Results;
using FootyConnect.Infrastructure;
using FootyConnect.Infrastructure.ConfigurationOptions;
using FootyConnect.Persistence;
using FootyConnect.WebAPI;
using FootyConnect.WebAPI.Versioning;
using FootyConnect.WebAPI.Data;
using FootyConnect.WebAPI.Filters;
using FootyConnect.WebAPI.Idempotency;
using FootyConnect.WebAPI.OptionsSetup;
using FootyConnect.WebAPI.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var services = builder.Services;
var configuration = builder.Configuration;

var appSettings = configuration.Get<AppSettings>()!;

services.Configure<AppSettings>(configuration);

services.Configure<AdminOptions>(configuration.GetSection(AdminOptions.SectionName));

services.Configure<DiscoveryOptions>(configuration.GetSection(DiscoveryOptions.SectionName));
services.Configure<MatchRequestOptions>(configuration.GetSection(MatchRequestOptions.SectionName));
services.Configure<RateLimitingOptions>(configuration.GetSection(RateLimitingOptions.SectionName));
services.Configure<IdempotencyOptions>(configuration.GetSection(IdempotencyOptions.SectionName));

var corsOptions = configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>() ?? new CorsOptions();

services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(corsOptions.AllowedOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new ResultConverterFactory());
});

services.AddSingleton<IdempotencyLockProvider>();
services.AddScoped<IdempotencyFilter>();
services.AddV2RateLimiting();

// Keep the existing v1 document for the version-neutral routes. AV0029 expects all
// OpenAPI documents to be produced per API version, but v1 has no versioned routes.
services.AddOpenApi("v1", options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    options.ShouldInclude = description =>
        description.ActionDescriptor.EndpointMetadata
            .OfType<ApiVersionMetadata>()
            .Any(metadata => metadata.IsApiVersionNeutral);
});

services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(2, 0);
    options.ReportApiVersions = true;
    options.ApiVersionReader = new ApiPathVersionReader();
})
.AddMvc()
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
})
.AddOpenApi(options =>
{
    options.Document.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
});

services.AddPersistence(appSettings.ConnectionStrings.FootyConnectDb);

services.AddMemoryCache();

services.AddInfrastructure();

services.AddHandlers();

services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

services.ConfigureOptions<JwtBearerOptionsSetup>();

services.AddScoped<DbSeeder>();

var app = builder.Build();

// Apply pending migrations and seed the initial admin user.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<FootyConnectDbContext>();
    await dbContext.Database.MigrateAsync();

    var dbSeeder = scope.ServiceProvider.GetRequiredService<DbSeeder>();
    await dbSeeder.SeedAdminUserAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().WithDocumentPerVersion();
    app.MapScalarApiReference();
}

app.UseCors();

if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();

app.UseRateLimiter();

app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program { }
