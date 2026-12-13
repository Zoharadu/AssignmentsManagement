using Assignments.Api.Swagger;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

namespace Assignments.Api.Configuration;

public static class ApiServiceCollectionExtensions
{
    private const string CorsConfigurationSection = "Cors:AllowedOrigins";

    public static IServiceCollection AddConfiguredCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var allowedOrigins = GetAllowedOrigins(configuration);

        services.AddCors(options =>
        {
            options.AddPolicy(PolicyNames.AngularClient, policy =>
            {
                if (allowedOrigins.Length > 0)
                {
                    policy.WithOrigins(allowedOrigins);
                }

                policy
                    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
                    .WithHeaders("Accept", "Authorization", "Content-Type");
            });
        });

        return services;
    }

    public static IServiceCollection AddJwtSecurity(this IServiceCollection services)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.IncludeErrorDetails = false;
                options.TokenValidationParameters.ValidateIssuerSigningKey = true;
                options.TokenValidationParameters.ValidateIssuer = true;
                options.TokenValidationParameters.ValidateAudience = true;
                options.TokenValidationParameters.ValidateLifetime = true;
                options.TokenValidationParameters.RequireSignedTokens = true;
                options.TokenValidationParameters.RequireExpirationTime = true;
                options.TokenValidationParameters.ClockSkew = TimeSpan.FromMinutes(1);
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(PolicyNames.MoagEmail, policy =>
            {
                policy.RequireAuthenticatedUser();
                policy.RequireAssertion(context => HasMoagEmailClaim(context.User));
            });
        });

        return services;
    }

    public static IServiceCollection AddApiDocumentation(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Assignments Management API",
                Version = "v1",
                Description =
                    "API for managing assignments, task types, completion status, and archiving. " +
                    "The MoagEmailPolicy is a course-assignment demonstration and is not a " +
                    "recommended authorization model for an enterprise system."
            });

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Paste the JWT only. Swagger adds the Bearer prefix automatically."
            });

            options.OperationFilter<AuthorizeOperationFilter>();
        });

        return services;
    }

    private static string[] GetAllowedOrigins(IConfiguration configuration)
    {
        var origins = configuration
            .GetSection(CorsConfigurationSection)
            .Get<string[]>() ?? [];

        var normalizedOrigins = origins
            .Where(origin => !string.IsNullOrWhiteSpace(origin))
            .Select(origin => origin.Trim().TrimEnd('/'))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        foreach (var origin in normalizedOrigins)
        {
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
                !string.Equals(
                    uri.GetLeftPart(UriPartial.Authority).TrimEnd('/'),
                    origin,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"The configured CORS origin '{origin}' is not a valid HTTP or HTTPS origin.");
            }
        }

        return normalizedOrigins;
    }

    private static bool HasMoagEmailClaim(System.Security.Claims.ClaimsPrincipal user)
    {
        return user
            .FindAll("email")
            .Any(claim => claim.Value.Contains("moag", StringComparison.OrdinalIgnoreCase));
    }

}
