using Asp.Versioning.ApiExplorer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Rkd.SwaggerAndBearer.Filters;
using Rkd.SwaggerAndBearer.Options;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Rkd.SwaggerAndBearer.Configuration
{
    public sealed class SwaggerGenConfigureOptions : IConfigureOptions<SwaggerGenOptions>
    {
        private readonly IApiVersionDescriptionProvider _provider;
        private readonly SwaggerDocumentOptions _doc;
        private readonly SwaggerRuntimeOptions _runtime;

        public SwaggerGenConfigureOptions(
            IApiVersionDescriptionProvider provider,
            IOptions<SwaggerDocumentOptions> doc,
            IOptions<SwaggerRuntimeOptions> runtime)
        {
            _provider = provider;
            _doc = doc.Value ?? new SwaggerDocumentOptions();
            _runtime = runtime.Value ?? new SwaggerRuntimeOptions();
        }

        public void Configure(SwaggerGenOptions options)
        {
            // Documentos por versão
            foreach (var desc in _provider.ApiVersionDescriptions)
            {
                options.SwaggerDoc(
                    desc.GroupName,
                    new OpenApiInfo
                    {
                        Title = string.IsNullOrWhiteSpace(_doc.Title) ? "API" : $"{_doc.Title} {desc.ApiVersion}",
                        Description = string.IsNullOrWhiteSpace(_doc.Description) ? null : $"{_doc.Description} {desc.ApiVersion}",
                        Version = desc.GroupName,
                        Contact = string.IsNullOrWhiteSpace(_doc.ContactEmail)
                            ? null
                            : new OpenApiContact { Email = _doc.ContactEmail }
                    });
            }

            // Filtros / Ordenação de Tags
            if (_runtime.AlphabeticalTags)
                options.DocumentFilter<AlphabeticalDocumentFilter>();

            // Filtros / XML comments
            if (_runtime.LowercasePaths)
                options.DocumentFilter<RouteLowercaseDocumentFilter>();

            if (_runtime.IncludeXmlComments)
            {
                var basePath = AppContext.BaseDirectory;
                foreach (var xmlFile in Directory.GetFiles(basePath, "*.xml", SearchOption.TopDirectoryOnly))
                {
                    options.IncludeXmlComments(xmlFile, includeControllerXmlComments: true);
                }
            }

            // Sempre expõe Bearer/JWT no Swagger
            const string BEARER = "bearer";
            options.AddSecurityDefinition(BEARER, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = string.IsNullOrWhiteSpace(_doc.BearerTokenDescription)
                    ? "JWT Bearer"
                    : _doc.BearerTokenDescription
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = BEARER }
                },
                Array.Empty<string>()
            }
        });
        }
    }
}