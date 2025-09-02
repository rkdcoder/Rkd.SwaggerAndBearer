using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Rkd.SwaggerAndBearer.Options;
using System.Diagnostics;
using System.Text;

namespace Rkd.SwaggerAndBearer.Extensions
{
    public static class JwtAuthenticationExtensions
    {
        /// <summary>Habilita autenticação JWT a partir da seção "Jwt" do appsettings.</summary>
        public static IServiceCollection AddRkdJwtAuthFromConfig(this IServiceCollection services, IConfiguration configuration)
        {
            var jwt = configuration.GetSection("Jwt").Get<JwtOptions>()
                      ?? throw new InvalidOperationException("Seção 'Jwt' não encontrada.");

            if (string.IsNullOrWhiteSpace(jwt.Secret))
                throw new InvalidOperationException("Jwt:Secret não configurado.");

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret));

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.RequireHttpsMetadata = true;
                options.SaveToken = true;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = key,

                    ValidateIssuer = !string.IsNullOrWhiteSpace(jwt.Authority),
                    ValidIssuer = jwt.Authority,

                    ValidateAudience = !string.IsNullOrWhiteSpace(jwt.Audience),
                    ValidAudience = jwt.Audience,

                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1)
                };

                options.Events = new JwtBearerEvents
                {
                    OnChallenge = context =>
                    {
                        context.HandleResponse();
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        context.Response.ContentType = "application/json";
                        var response = new
                        {
                            success = false,
                            message = "Unauthorized: Access token is missing or invalid.",
                            infoCode= "AUTH.UNAUTHORIZED",
                            details= "This API requires Bearer Token Authentication, which means every request to secured endpoints must include a valid JWT in the Authorization header using the format Authorization: Bearer <your_token_here>. If the token is missing, expired, or invalid, the server will return 401 Unauthorized and deny access. Tokens are issued by the authentication server after a successful login, contain an expiration time, and must always be sent over HTTPS for security. Without providing this header with a valid token, the request cannot be processed.",
                            path = (string?)null,
                            traceId= (string?)null
                        };
                        var json = System.Text.Json.JsonSerializer.Serialize(response);
                        return context.Response.WriteAsync(json);
                    }
                };
            });

            return services;
        }
    }
}