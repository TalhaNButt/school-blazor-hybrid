using MyHybridApp2.Api.Endpoints;
using MyHybridApp2.Api.Infrastructure;
using MyHybridApp2.Application;
using MyHybridApp2.Infrastructure;
using Scalar.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var identity = builder.Configuration.GetSection("Identity");
var authority = identity["Authority"];
var metadataAddress = identity["MetadataAddress"];
var validIssuers = identity.GetSection("ValidIssuers").Get<string[]>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = authority;
        if (!string.IsNullOrWhiteSpace(metadataAddress))
        {
            options.MetadataAddress = metadataAddress;
        }

        options.Audience = identity["Audience"];
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            NameClaimType = "preferred_username",
            RoleClaimType = "roles",
            ValidIssuers = validIssuers
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("SchoolMember", policy => policy
        .RequireAuthenticatedUser()
        .RequireClaim("school_id"));
    options.AddPolicy("SchoolStaff", policy => policy
        .RequireAuthenticatedUser()
        .RequireRole("teacher", "admin"));
    options.AddPolicy("Teacher", policy => policy
        .RequireAuthenticatedUser()
        .RequireRole("teacher"));
    options.AddPolicy("Parent", policy => policy
        .RequireAuthenticatedUser()
        .RequireRole("parent"));
});

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddLocalChildAvatarStorage(
        builder.Configuration["Storage:ChildAvatarDirectory"]
            ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MyHybridApp2",
                "child-avatars"));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapCalendarEventEndpoints();
app.MapSectionRecordEndpoints();
app.MapSchoolSelectionEndpoints();
app.MapParentChildEndpoints();
app.MapParentProfileEndpoints();
app.MapPostEndpoints();
app.MapUserProfileEndpoints();

app.Run();

// Exposed for WebApplicationFactory in integration tests.
public partial class Program;
