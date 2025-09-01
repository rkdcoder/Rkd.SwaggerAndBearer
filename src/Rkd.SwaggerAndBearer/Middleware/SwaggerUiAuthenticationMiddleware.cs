using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Rkd.SwaggerAndBearer.Options;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Rkd.SwaggerAndBearer.Middleware
{
    /// <summary>Protege /swagger com Basic Auth com base em Swagger:SwaggerUiProtection.</summary>
    public sealed class SwaggerUiAuthenticationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<SwaggerUiAuthenticationMiddleware> _logger;
        private readonly SwaggerUiProtectionOptions _opts;

        public SwaggerUiAuthenticationMiddleware(
            RequestDelegate next,
            ILogger<SwaggerUiAuthenticationMiddleware> logger,
            IOptions<SwaggerUiProtectionOptions> opts)
        {
            _next = next;
            _logger = logger;
            _opts = opts.Value ?? new SwaggerUiProtectionOptions();
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (!_opts.Enabled || !context.Request.Path.StartsWithSegments("/swagger"))
            {
                await _next(context);
                return;
            }

            if (!context.Request.Headers.TryGetValue("Authorization", out var auth) ||
                !auth.ToString().StartsWith("Basic ", StringComparison.OrdinalIgnoreCase))
            {
                await WriteUnauthorized(context, "Authentication is required to access Swagger UI.");
                return;
            }

            var encoded = auth.ToString().Substring("Basic ".Length).Trim();
            if (!TryDecodeBasic(encoded, out var user, out var pass))
            {
                await WriteUnauthorized(context, "Invalid Basic Authorization header.");
                return;
            }

            var expectedUser = (_opts.UiUsername ?? string.Empty).Trim();
            var expectedPass = _opts.UiPassword ?? string.Empty;

            var userOk = string.Equals((user ?? string.Empty).Trim(), expectedUser, StringComparison.OrdinalIgnoreCase);
            var passOk = FixedTimeEquals(pass ?? string.Empty, expectedPass);

            if (!userOk || !passOk)
            {
                _logger.LogWarning("Swagger access blocked: invalid credentials from {RemoteIpAddress} | LogType={LogType}",
                    context.Connection.RemoteIpAddress, "application");
                await WriteUnauthorized(context, "Authentication is required to access Swagger UI.");
                return;
            }

            _logger.LogInformation("Swagger access granted to user {User} from {RemoteIpAddress} | LogType={LogType}",
                user, context.Connection.RemoteIpAddress, "application");

            await _next(context);
        }

        private static bool TryDecodeBasic(string base64, out string? user, out string? pass)
        {
            user = null; pass = null;
            try
            {
                var bytes = Convert.FromBase64String(base64);
                var decoded = Encoding.UTF8.GetString(bytes);
                var idx = decoded.IndexOf(':');
                if (idx < 0) return false;

                user = decoded[..idx];
                pass = decoded[(idx + 1)..];
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool FixedTimeEquals(string a, string b)
        {
            var ab = Encoding.UTF8.GetBytes(a);
            var bb = Encoding.UTF8.GetBytes(b);
            if (ab.Length != bb.Length) return false;
            return CryptographicOperations.FixedTimeEquals(ab, bb);
        }

        private static async Task WriteUnauthorized(HttpContext ctx, string message)
        {
            ctx.Response.Headers["WWW-Authenticate"] = "Basic";
            ctx.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
            ctx.Response.ContentType = "text/plain";
            await ctx.Response.WriteAsync(message);
        }
    }
}