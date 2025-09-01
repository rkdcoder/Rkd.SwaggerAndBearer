using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Rkd.SwaggerAndBearer.Options;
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
            });

            return services;
        }
    }
}