using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace ProjectService.API.Extensions;

public static class AuthorizationExtension
{
    public static IServiceCollection AddProjectAuthorization(this IServiceCollection services, IConfiguration configuration)
    {
        var jwtSection = configuration.GetSection("Jwt");
        var issuer = jwtSection["Issuer"];
        var audience = jwtSection["Audience"];
        var secretKey = jwtSection["SecretKey"];

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = jwtSection.GetValue<bool>("ValidateIssuer"),
                    ValidIssuer = issuer,
                    ValidateAudience = jwtSection.GetValue<bool>("ValidateAudience"),
                    ValidAudience = audience,
                    ValidateLifetime = jwtSection.GetValue<bool>("ValidateLifetime"),
                    ClockSkew = TimeSpan.Zero,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey ?? string.Empty)),
                    RoleClaimType = System.Security.Claims.ClaimTypes.Role
                };


                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var token = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;

                        if (!string.IsNullOrEmpty(token) && (path.StartsWithSegments("/hubs/project") || path.StartsWithSegments("/hubs/collaboration")))
                        {
                            context.Token = token;
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy("AdminPolicy", policy => policy.RequireRole("Admin"));

            options.AddPolicy("ProjectOwnerPolicy", policy =>
                policy.Requirements.Add(new Authorization.ProjectAuthorizationRequirement("Owner")));

            options.AddPolicy("ProjectAdminPolicy", policy =>
                policy.Requirements.Add(new Authorization.ProjectAuthorizationRequirement("Admin")));

            options.AddPolicy("ProjectMemberPolicy", policy =>
                policy.Requirements.Add(new Authorization.ProjectAuthorizationRequirement("Member")));

            options.AddPolicy("ProjectViewerPolicy", policy =>
                policy.Requirements.Add(new Authorization.ProjectAuthorizationRequirement("Viewer")));
        });

        services.AddScoped<IAuthorizationHandler, Authorization.ProjectAuthorizationHandler>();

        return services;
    }
}

