using Asp.Versioning;
using Microsoft.Extensions.DependencyInjection;

namespace Rkd.SwaggerAndBearer.Versioning
{
    /// <summary>Configura versionamento de API com segmentos de URL e explorer.</summary>
    public static class ApiVersioningExtensions
    {
        public static IServiceCollection AddRkdApiVersioning(this IServiceCollection services)
        {
            services
                .AddApiVersioning(options =>
                {
                    options.DefaultApiVersion = new ApiVersion(1, 0);
                    options.AssumeDefaultVersionWhenUnspecified = true;
                    options.ReportApiVersions = true;
                    options.ApiVersionReader = new UrlSegmentApiVersionReader();
                })
                .AddApiExplorer(options =>
                {
                    options.GroupNameFormat = "'v'VVV";  // v1, v1.0, v2, etc.
                    options.SubstituteApiVersionInUrl = true;
                });

            return services;
        }
    }
}