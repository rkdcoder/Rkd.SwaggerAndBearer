using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Rkd.SwaggerAndBearer.Configuration;
using Rkd.SwaggerAndBearer.Options;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Rkd.SwaggerAndBearer.Extensions
{
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Registra Swagger (SwaggerGen + opções), lendo de:
        /// - Swagger
        /// - Swagger:SwaggerUiProtection
        /// Requer que AddRkdApiVersioning() tenha sido chamado antes.
        /// </summary>
        public static IServiceCollection AddRkdSwagger(
            this IServiceCollection services,
            IConfiguration configuration,
            Action<SwaggerBuilder>? configure = null)
        {
            // Bind das opções que vêm do appsettings
            services.Configure<SwaggerDocumentOptions>(configuration.GetSection("Swagger"));
            services.Configure<SwaggerUiProtectionOptions>(configuration.GetSection("Swagger:SwaggerUiProtection"));

            // Explorer e SwaggerGen
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen();

            // Fluent overrides
            var builder = new SwaggerBuilder();
            configure?.Invoke(builder);
            services.Configure<SwaggerRuntimeOptions>(opts =>
            {
                opts.AlphabeticalTags = builder.Runtime.AlphabeticalTags;
                opts.LowercasePaths = builder.Runtime.LowercasePaths;
                opts.IncludeXmlComments = builder.Runtime.IncludeXmlComments;
            });

            // Configurador do SwaggerGen
            services.AddSingleton<IConfigureOptions<SwaggerGenOptions>, SwaggerGenConfigureOptions>();

            return services;
        }
    }
}
