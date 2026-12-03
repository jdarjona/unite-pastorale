using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Amazon.Runtime;
using Amazon.S3;
using UnidadPastoral.Api.Data;
using UnidadPastoral.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var neonBranch = builder.Configuration["NEON_BRANCH"];
if (builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(neonBranch))
{
    throw new InvalidOperationException("Set NEON_BRANCH before starting the API in Development.");
}

if (builder.Environment.IsDevelopment() &&
    string.Equals(neonBranch, "production", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException("The local API cannot run against the Neon production branch.");
}

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});
builder.Services.AddOpenApi();
var configuredConnectionString = builder.Configuration["DATABASE_URL"]
    ?? builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(configuredConnectionString))
{
    throw new InvalidOperationException("Configure DATABASE_URL with a PostgreSQL connection string.");
}

var connectionString = PostgresConnectionString.Normalize(configuredConnectionString);
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

var jwtKey = builder.Configuration["Jwt:Key"];
var auth0Domain = builder.Configuration["Auth0:Domain"];
var auth0Audience = builder.Configuration["Auth0:Audience"];
var hasAuth0Domain = !string.IsNullOrWhiteSpace(auth0Domain);
var hasAuth0Audience = !string.IsNullOrWhiteSpace(auth0Audience);
if (hasAuth0Domain != hasAuth0Audience)
{
    throw new InvalidOperationException("Configure both Auth0:Domain and Auth0:Audience.");
}

var useAuth0 = hasAuth0Domain && hasAuth0Audience;
if (!useAuth0 && !builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException("Configure Auth0:Domain and Auth0:Audience before starting outside Development.");
}

if (useAuth0)
{
    var authority = auth0Domain!.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
        ? auth0Domain.TrimEnd('/')
        : $"https://{auth0Domain.TrimEnd('/')}";
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.Authority = authority;
            options.Audience = auth0Audience;
            options.MapInboundClaims = false;
        });
}
else
{
    jwtKey ??= "dev-key-change-me-please-use-32chars";
    if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
    {
        throw new InvalidOperationException("Jwt:Key must contain at least 32 bytes.");
    }

    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "unidad-pastoral",
                ValidAudience = builder.Configuration["Jwt:Audience"] ?? "unidad-pastoral",
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
            };
        });
}
builder.Services.AddAuthorization();
var allowedOrigins = builder.Configuration["Cors:AllowedOrigins"]?
    .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries) ?? [];
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(new[] { "http://localhost:5173" }.Concat(allowedOrigins).ToArray())
            .AllowAnyHeader()
            .AllowAnyMethod()));
builder.Services.AddSingleton<TokenService>();
builder.Services.AddScoped<IPublisherAccessService, PublisherAccessService>();
var storageEndpoint = builder.Configuration["AWS_ENDPOINT_URL_S3"];
var storageAccessKey = builder.Configuration["AWS_ACCESS_KEY_ID"];
var storageSecretKey = builder.Configuration["AWS_SECRET_ACCESS_KEY"];
IAmazonS3? neonStorage = null;
if (!string.IsNullOrWhiteSpace(storageEndpoint))
{
    if (string.IsNullOrWhiteSpace(storageAccessKey) || string.IsNullOrWhiteSpace(storageSecretKey))
    {
        throw new InvalidOperationException("Neon Object Storage endpoint is configured but its S3 credentials are missing.");
    }

    neonStorage = new AmazonS3Client(
        new BasicAWSCredentials(storageAccessKey, storageSecretKey),
        new AmazonS3Config
        {
            ServiceURL = storageEndpoint,
            AuthenticationRegion = builder.Configuration["AWS_REGION"],
            ForcePathStyle = true
        });
    builder.Services.AddSingleton<IAmazonS3>(neonStorage);
}

builder.Services.AddSingleton<UploadService>(services =>
    new UploadService(
        services.GetRequiredService<IWebHostEnvironment>(),
        services.GetRequiredService<IConfiguration>(),
        services.GetService<IAmazonS3>()));
builder.Services.AddScoped<IPastoraleActivityService, PastoraleActivityService>();

var app = builder.Build();

var uploads = Path.Combine(app.Environment.ContentRootPath, "uploads");
Directory.CreateDirectory(uploads);

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var migrationConnectionString = PostgresConnectionString.Normalize(builder.Configuration["DATABASE_URL_UNPOOLED"]
        ?? builder.Configuration.GetConnectionString("Migration")
        ?? connectionString);
    var migrationOptions = new DbContextOptionsBuilder<AppDbContext>()
        .UseNpgsql(migrationConnectionString)
        .Options;
    await using (var migrationContext = new AppDbContext(migrationOptions))
    {
        await migrationContext.Database.MigrateAsync();
    }

    if (builder.Configuration.GetValue<bool>("Demo:ImportSnapshot"))
    {
        var storage = scope.ServiceProvider.GetRequiredService<IAmazonS3>();
        var snapshotPath = Path.Combine(app.Environment.ContentRootPath, "demo-data", "snapshot.json");
        var imported = await DemoDataImporter.ImportIfEmptyAsync(
            db,
            snapshotPath,
            Path.Combine(app.Environment.ContentRootPath, "demo-data", "uploads"),
            storage,
            builder.Configuration["Neon:ObjectStorage:Bucket"] ?? "assets",
            CancellationToken.None);
        app.Logger.LogInformation("Demo snapshot import result: {Imported}", imported ? "imported" : "skipped; database already has data");
    }
    var seedDevelopmentAdmin = app.Environment.IsDevelopment() && !useAuth0;
    var initialAdminPassword = builder.Configuration["Admin:InitialPassword"];
    if (seedDevelopmentAdmin && string.IsNullOrWhiteSpace(initialAdminPassword))
    {
        initialAdminPassword = "CambiaEsto1";
    }

    DbSeeder.Seed(
        db,
        builder.Configuration["Admin:Username"] ?? "admin",
        initialAdminPassword ?? "",
        seedDevelopmentAdmin);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploads),
    RequestPath = "/uploads"
});
app.MapControllers();
app.Run();
