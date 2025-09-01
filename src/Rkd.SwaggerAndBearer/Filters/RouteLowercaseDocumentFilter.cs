using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Rkd.SwaggerAndBearer.Filters
{
    /// <summary>Força os caminhos do Swagger a ficarem em lowercase, preservando parâmetros {camelCase}.</summary>
    public sealed class RouteLowercaseDocumentFilter : IDocumentFilter
    {
        public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
        {
            var newPaths = new OpenApiPaths();
            foreach (var (key, value) in swaggerDoc.Paths)
            {
                var lowerPath = ToLowercasePath(key);
                newPaths.Add(lowerPath, value);
            }
            swaggerDoc.Paths = newPaths;
        }

        private static string ToLowercasePath(string path)
        {
            var parts = path.Split('/')
                            .Select(part => part.StartsWith("{") && part.EndsWith("}")
                                ? part
                                : part.ToLowerInvariant());
            return string.Join('/', parts);
        }
    }
}