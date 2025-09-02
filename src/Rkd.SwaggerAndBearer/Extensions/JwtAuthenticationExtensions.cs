using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Rkd.SwaggerAndBearer.Options;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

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

                var jsonOptions = new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    WriteIndented = false,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.Create(
                    System.Text.Unicode.UnicodeRanges.BasicLatin,
                    System.Text.Unicode.UnicodeRanges.Latin1Supplement
                ),
                    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
                };

                options.Events = new JwtBearerEvents
                {
                    // Sem credenciais ou header malformado
                    OnChallenge = context =>
                    {
                        context.HandleResponse();
                        var http = context.HttpContext;

                        if (HttpMethods.IsOptions(http.Request.Method))
                            return Task.CompletedTask;

                        if (http.Response.HasStarted)
                            return Task.CompletedTask;

                        http.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        http.Response.ContentType = "application/json";


                        http.Response.Headers["WWW-Authenticate"] = "Bearer error=\"invalid_request\", error_description=\"Authorization header is missing or malformed.\"";

                        var payload = new
                        {
                            success = false,
                            message = "Unauthorized: Access token is missing or invalid.",
                            infoCode = "AUTH.UNAUTHORIZED",
                            details =
                                "This API requires Bearer Token Authentication, which means every request to secured endpoints must include a valid JWT in the Authorization header using the format Authorization: Bearer <your_token_here>. If the token is missing, expired, or invalid, the server will return 401 Unauthorized and deny access. Tokens are issued by the authentication server after a successful login, contain an expiration time, and must always be sent over HTTPS for security. Without providing this header with a valid token, the request cannot be processed.",
                            path = http.Request.Path.HasValue ? http.Request.Path.Value : null,
                            traceId = http.TraceIdentifier
                        };

                        var json = JsonSerializer.Serialize(payload, jsonOptions);
                        return http.Response.WriteAsync(json);
                    },

                    // Token presente mas inválido/expirado
                    OnAuthenticationFailed = context =>
                    {
                        var http = context.HttpContext;

                        if (http.Response.HasStarted)
                            return Task.CompletedTask;

                        http.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        http.Response.ContentType = "application/json";

                        // RFC 6750 — invalid_token
                        var description = context.Exception switch
                        {
                            SecurityTokenExpiredException => "The access token is expired.",
                            SecurityTokenInvalidSignatureException => "The access token signature is invalid.",
                            SecurityTokenValidationException => "The access token failed validation.",
                            _ => "The access token is invalid."
                        };

                        http.Response.Headers["WWW-Authenticate"] =
                            $"Bearer error=\"invalid_token\", error_description=\"{description}\"";

                        var payload = new
                        {
                            success = false,
                            message = "Unauthorized: The token is invalid or expired.",
                            infoCode = "AUTH.INVALID_TOKEN",
                            details = description,
                            path = http.Request.Path.HasValue ? http.Request.Path.Value : null,
                            traceId = http.TraceIdentifier
                        };

                        var json = JsonSerializer.Serialize(payload, jsonOptions);
                        return http.Response.WriteAsync(json);
                    },

                    // Token válido, mas sem escopo/permissão
                    OnForbidden = context =>
                    {
                        var http = context.HttpContext;

                        if (http.Response.HasStarted)
                            return Task.CompletedTask;

                        http.Response.StatusCode = StatusCodes.Status403Forbidden;
                        http.Response.ContentType = "application/json";

                        // RFC 6750 — insufficient_scope para 403
                        http.Response.Headers["WWW-Authenticate"] =
                            "Bearer error=\"insufficient_scope\", error_description=\"The token does not grant access to this resource.\"";

                        var payload = new
                        {
                            success = false,
                            message = "Forbidden: You do not have permission to access this resource.",
                            infoCode = "AUTH.FORBIDDEN",
                            details = "The token was validated, but it does not grant access to this resource.",
                            path = http.Request.Path.HasValue ? http.Request.Path.Value : null,
                            traceId = http.TraceIdentifier
                        };

                        var json = JsonSerializer.Serialize(payload, jsonOptions);
                        return http.Response.WriteAsync(json);
                    }
                };
            });

            return services;
        }
    }
}