using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Rkd.SwaggerAndBearer.Options;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Rkd.SwaggerAndBearer.Jwt
{
    /// <summary>Fluent API estático para GERAR JWT (claims dinâmicas ilimitadas).</summary>
    public sealed class JwtTokenGenerator
    {
        private readonly JwtOptions _opts = new();
        private readonly Dictionary<string, string> _claims = new();
        private DateTime? _nowUtc;
        private int? _minutesOverride;

        private JwtTokenGenerator() { }

        public static JwtTokenGenerator FromConfiguration(IConfiguration configuration)
        {
            var gen = new JwtTokenGenerator();
            configuration.GetSection("Jwt").Bind(gen._opts);
            if (string.IsNullOrWhiteSpace(gen._opts.Secret))
                throw new InvalidOperationException("Jwt:Secret não configurado.");
            return gen;
        }

        public JwtTokenGenerator At(DateTime utcNow)
        {
            _nowUtc = utcNow.ToUniversalTime();
            return this;
        }

        public JwtTokenGenerator WithExpiryMinutes(int minutes)
        {
            _minutesOverride = minutes;
            return this;
        }

        public JwtTokenGenerator WithClaim(string type, string value)
        {
            if (!string.IsNullOrWhiteSpace(type) && value is not null)
                _claims[type] = value;
            return this;
        }

        public JwtTokenGenerator WithClaims(IDictionary<string, string> claims)
        {
            foreach (var kv in claims)
                WithClaim(kv.Key, kv.Value);
            return this;
        }

        public string Generate()
        {
            var now = _nowUtc ?? DateTime.UtcNow;

            var list = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(JwtRegisteredClaimNames.Iat, Epoch(now).ToString(), ClaimValueTypes.Integer64)
        };

            foreach (var kv in _claims)
                list.Add(new Claim(kv.Key, kv.Value));

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opts.Secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var expires = now.AddMinutes(_minutesOverride ?? _opts.MinutesToExpireJwt);

            var token = new JwtSecurityToken(
                issuer: _opts.Authority,
                audience: _opts.Audience,
                claims: list,
                notBefore: _opts.IgnoreNbf ? null : now, // se true, não cria nbf
                expires: expires,
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static long Epoch(DateTime utc) => (long)Math.Floor((utc - DateTime.UnixEpoch).TotalSeconds);
    }
}