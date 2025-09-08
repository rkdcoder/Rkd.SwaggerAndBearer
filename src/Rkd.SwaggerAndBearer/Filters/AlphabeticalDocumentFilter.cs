using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Rkd.SwaggerAndBearer.Filters
{
    public class AlphabeticalDocumentFilter : IDocumentFilter
    {
        public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
        {
            // Ordering tags (controllers) alphabetically
            swaggerDoc.Tags = swaggerDoc.Tags?
                .OrderBy(t => t.Name)
                .ToList();
        }
    }
}