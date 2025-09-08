using Rkd.SwaggerAndBearer.Options;

namespace Rkd.SwaggerAndBearer.Extensions
{
    /// <summary>Fluent API para ajustes rápidos do Swagger.</summary>
    public sealed class SwaggerBuilder
    {
        internal readonly SwaggerRuntimeOptions Runtime = new();

        /// <summary>Habilita/desabilita a ordenação alfabética das tags (controllers) (default: true).</summary>
        public SwaggerBuilder WithAlphabeticalTags(bool enabled = true)
        {
            Runtime.AlphabeticalTags = enabled;
            return this;
        }

        /// <summary>Habilita/desabilita o filtro que deixa as rotas em lowercase (default: true).</summary>
        public SwaggerBuilder WithLowercasePaths(bool enabled = true)
        {
            Runtime.LowercasePaths = enabled;
            return this;
        }

        /// <summary>Inclui/exclui XML comments automaticamente (default: true).</summary>
        public SwaggerBuilder IncludeXmlComments(bool include = true)
        {
            Runtime.IncludeXmlComments = include;
            return this;
        }
    }
}