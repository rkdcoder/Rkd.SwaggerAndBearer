namespace Rkd.SwaggerAndBearer.Options
{
    /// <summary>
    /// Opções ajustáveis via Fluent API .
    /// </summary>
    public sealed class SwaggerRuntimeOptions
    {
        public bool AlphabeticalTags { get; set; } = true;
        public bool LowercasePaths { get; set; } = true;
        public bool IncludeXmlComments { get; set; } = true;
    }
}