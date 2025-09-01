namespace Rkd.SwaggerAndBearer.Options
{
    public sealed class JwtOptions
    {
        public string? Authority { get; set; }
        public string? Audience { get; set; }
        public int MinutesToExpireJwt { get; set; }
        public string Secret { get; set; } = null!;
        public bool IgnoreNbf { get; set; } = false;
    }
}