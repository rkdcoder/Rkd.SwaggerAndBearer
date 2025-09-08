using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Rkd.SwaggerAndBearer.Middleware;
using Rkd.SwaggerAndBearer.Options;

namespace Rkd.SwaggerAndBearer.Extensions
{
    public static class ApplicationBuilderExtensions
    {
        /// <summary>
        /// Adiciona /swagger + proteção condicional da UI + endpoints por versão.
        /// Deve ser chamado após app.UseRouting() (se aplicável) e antes dos endpoints.
        /// </summary>
        public static IApplicationBuilder UseRkdSwagger(this IApplicationBuilder app)
        {
            // Proteção condicional do /swagger
            var uiOpts = app.ApplicationServices.GetRequiredService<IOptions<SwaggerUiProtectionOptions>>().Value;
            if (uiOpts.Enabled)
            {
                app.UseMiddleware<SwaggerUiAuthenticationMiddleware>();
            }

            var provider = app.ApplicationServices.GetRequiredService<IApiVersionDescriptionProvider>();
            var doc = app.ApplicationServices.GetRequiredService<IOptions<SwaggerDocumentOptions>>().Value;

            app.UseSwagger();
            app.UseSwaggerUI(c =>
            {
                // Ordena desc para mostrar versões mais novas primeiro
                foreach (var desc in provider.ApiVersionDescriptions.OrderByDescending(d => d.ApiVersion))
                {
                    c.SwaggerEndpoint($"{desc.GroupName}/swagger.json",
                        $"{(string.IsNullOrWhiteSpace(doc.Title) ? "API" : doc.Title)} {desc.ApiVersion}");
                }

                c.ConfigObject.AdditionalItems["tagsSorter"] = "alpha";

                c.DisplayRequestDuration();
                c.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
            });

            return app;
        }
    }
}