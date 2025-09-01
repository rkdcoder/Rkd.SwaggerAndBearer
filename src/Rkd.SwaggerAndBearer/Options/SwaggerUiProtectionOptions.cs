namespace Rkd.SwaggerAndBearer.Options
{
    public sealed class SwaggerUiProtectionOptions
    {
        public bool Enabled { get; set; } = false;
        public string? UiUsername { get; set; }
        public string? UiPassword { get; set; }
    }
}