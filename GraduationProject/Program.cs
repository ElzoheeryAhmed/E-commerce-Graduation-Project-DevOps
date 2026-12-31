using System.Reflection;
using GraduationProject.Configurations;
using GraduationProject.Data;
using GraduationProject.IRepository;
using GraduationProject.Models;
using GraduationProject.Repository;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;
using GraduationProject.Controllers.Helpers;
using GraduationProject.Services.SecurityServices;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi.Models;
using Amazon;                                            // RegionEndpoint
using Amazon.Extensions.NETCore.Setup;                   // AWSOptions
using Amazon.Extensions.Configuration.SystemsManager;    // AddAppConfig, AppConfigConfigurationSource
using Amazon.Extensions.Configuration.SystemsManager.AppConfig;
using Microsoft.Data.SqlClient;                          // SqlConnectionStringBuilder
using GraduationProject.HealthChecks;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

Console.WriteLine("Setting up the backend server...");

/* To get any configuration strings from the appsettings.json file.
IConfiguration _config = new ConfigurationBuilder()
	.SetBasePath(Directory.GetCurrentDirectory())
	.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
	.Build();
*/

// To get any configuration strings from the appsettings.json file.
IConfiguration _config = new ConfigurationBuilder()
	.SetBasePath(Directory.GetCurrentDirectory())
	.AddJsonFile("config/appsettings.override.json", optional: false, reloadOnChange: true)
	.Build();


// Add services to the container.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient();

// Adding Serilog for logging.
Log.Logger = new LoggerConfiguration()
	.WriteTo.Console()
    .WriteTo.File(
		path: _config.GetValue<string>("LogFilePath"),
		outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:1j}{NewLine}{Exception}",
		rollingInterval: RollingInterval.Day,
		restrictedToMinimumLevel: Serilog.Events.LogEventLevel.Warning
	).CreateLogger();

builder.Logging.ClearProviders();
builder.Logging.AddSerilog();

builder.Services.AddControllers()
	.AddNewtonsoftJson(op => {
		op.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore;
		op.SerializerSettings.NullValueHandling = Newtonsoft.Json.NullValueHandling.Ignore;
	});

// This line registers AutoMapper in the DI container and tells it to scan all assemblies loaded into the application domain for mapping configurations. This allows AutoMapper to automatically discover and register any mapping profiles that are defined in the application or its referenced assemblies.
// builder.Services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());
builder.Services.AddAutoMapper(typeof(MapperInitializer));

builder.Services.AddTransient<IUnitOfWork, UnitOfWork>();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen( options => {
	var xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFilename));
});


// Adding AWS AppConfig as a configuration source.

var appConfigAppId = builder.Configuration["AppConfig:ApplicationId"];
if (!string.IsNullOrWhiteSpace(appConfigAppId))
{
    builder.Configuration.AddAppConfig(new AppConfigConfigurationSource
    {
        ApplicationId   = builder.Configuration["AppConfig:ApplicationId"],
        EnvironmentId   = builder.Configuration["AppConfig:EnvironmentId"],
        ConfigProfileId = builder.Configuration["AppConfig:ProfileId"],
        AwsOptions      = new AWSOptions { Region = RegionEndpoint.USEast1 },
        ReloadAfter     = TimeSpan.FromMinutes(5),
        Optional        = builder.Environment.IsDevelopment()
    });
}

builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    var c = sp.GetRequiredService<IConfiguration>();

    var cs = new SqlConnectionStringBuilder
    {
        DataSource = c["Database:Host"],               // AppConfig (add ",1433" only if the port differs)
        InitialCatalog = c["Database:Name"],           // AppConfig
        MaxPoolSize = c.GetValue("Database:MaxPoolSize", 20),
        UserID = c["Database:Username"],               // Secrets Manager
        Password = c["Database:Password"],             // Secrets Manager
        Encrypt = true,
        TrustServerCertificate = true,                 // test only
        ConnectTimeout = 30
    };

    options.UseSqlServer(cs.ConnectionString, o =>
    {
        o.CommandTimeout(3600);
        o.EnableRetryOnFailure();
    });
});

/* Old
// Configuring Entity Framework Core.
builder.Services.AddDbContext<AppDbContext>(options => {
	options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"), sqlServerOptions => sqlServerOptions.CommandTimeout(3600));
});
*/


// Configuring Identity.
builder.Services.AddIdentity<User, IdentityRole>()
	.AddEntityFrameworkStores<AppDbContext>();

//
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo 
    {
        Version = "v1",
        Title = "EcommerceGraduationProject",
        Description = "Our GraduationProject",
        Contact = new OpenApiContact 
        {
            Name = "Elzoheery_Ahmed&Ahmed_Tarek",
            Email = "Elzoheery_Tarek@ecommerce.com"
            
        }
       
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme 
    {
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT Authorization header using the Bearer scheme. \r\n\r\n Enter 'Bearer' [space] and then your token in the text input below.\r\n\r\nExample: \"Bearer 12345abcdef\""
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement 
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                },
                Name = "Bearer",
                In = ParameterLocation.Header
            },
            new List<string>()
        }
    });
});

//cors policy
builder.Services.AddCors();
//map JWT home Settings
builder.Services.Configure<JWT>(_config.GetSection("JWT"));

//register AuthService class in service container
builder.Services.AddScoped<IAuthService, AuthService>();

/* Old Authentication configuration for JWT Bearer tokens. This was replaced with a default configuration for the authentication schema to avoid explicitly defining it for each endpoint.
//add default configuration for authentication schema rather than explict define for each end point
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
                .AddJwtBearer(o =>
                {
                    o.RequireHttpsMetadata = false;
                    o.SaveToken = false;
                    o.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuerSigningKey = true,
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidIssuer = _config["JWT:Issuer"],
                        ValidAudience = _config["JWT:Audience"],
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["JWT:Key"]))
                    };
                });

*/
// New Authentication configuration for JWT Bearer tokens with support for key rotation.
var jwtKey = builder.Configuration["JWT:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException("JWT:Key is missing or shorter than 32 bytes.");
var jwtPrev = builder.Configuration["JWT:PreviousKey"];

static SecurityKey MakeKey(string k) => new SymmetricSecurityKey(Encoding.UTF8.GetBytes(k));
var signingKey = MakeKey(jwtKey);
var validationKeys = new List<SecurityKey> { signingKey };
if (!string.IsNullOrWhiteSpace(jwtPrev) && jwtPrev != jwtKey) validationKeys.Add(MakeKey(jwtPrev));

builder.Services.AddSingleton(new JwtSigning(signingKey));
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o => o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = builder.Configuration["JWT:Issuer"],
        ValidateAudience = true, ValidAudience = builder.Configuration["JWT:Audience"],
        ValidateLifetime = true, ValidateIssuerSigningKey = true,
        IssuerSigningKeys = validationKeys,
        ClockSkew = TimeSpan.FromMinutes(1)
    });

builder.Services.AddSingleton<DatabaseHealthCheck>();
builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: new[] { "ready" });


var app = builder.Build();

Log.Information("The backend server has started.");
Console.WriteLine("The backend server has started at: https://localhost:7185/swagger/index.html");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment()) {
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors(c=>c.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin());
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false,   // no dependency checks
    ResponseWriter = (context, _) =>
    {
        context.Response.ContentType = "text/plain";
        return context.Response.WriteAsync("Live");
    }
}).AllowAnonymous();

app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = (context, report) =>
    {
        context.Response.ContentType = "text/plain";
        return context.Response.WriteAsync(
            report.Status == HealthStatus.Healthy ? "Ready" : "Not Ready");
    }
}).AllowAnonymous();

app.Run();

Log.Information("The backend server has stopped.");


public record JwtSigning(SecurityKey Key);
