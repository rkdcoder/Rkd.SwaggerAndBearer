using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Rkd.SwaggerAndBearer.Options;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace Rkd.SwaggerAndBearer.Jwt
{
    /// <summary>Fluent API estático para VALIDAR JWT (assinatura, issuer, audience, lifetime, etc.).</summary>
    public sealed class JwtTokenValidator
    {
        private readonly JwtOptions _opts = new();
        private string _token = string.Empty;
        private bool _validateLifetime = true;
        private TimeSpan _clockSkew = TimeSpan.FromMinutes(1);

        private JwtTokenValidator() { }

        public static JwtTokenValidator FromConfiguration(IConfiguration configuration)
        {
            var v = new JwtTokenValidator();
            configuration.GetSection("Jwt").Bind(v._opts);
            if (string.IsNullOrWhiteSpace(v._opts.Secret))
                throw new InvalidOperationException("Jwt:Secret não configurado.");
            return v;
        }

        public JwtTokenValidator ForToken(string token)
        {
            _token = token ?? string.Empty;
            return this;
        }

        /// <summary>
        /// Se true (default), valida expiração (sempre) e, se IgnoreNbf==false, também valida NotBefore.
        /// Se false, não valida tempos (exp/nbf).
        /// </summary>
        public JwtTokenValidator ValidateLifetime(bool validate = true)
        {
            _validateLifetime = validate;
            return this;
        }

        public JwtTokenValidator WithClockSkew(TimeSpan skew)
        {
            _clockSkew = skew;
            return this;
        }

        public ClaimsPrincipal Validate(out SecurityToken validatedToken)
        {
            if (string.IsNullOrWhiteSpace(_token))
                throw new InvalidOperationException("Token não informado.");

            var handler = new JwtSecurityTokenHandler();
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opts.Secret));

            var parms = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,

                ValidateIssuer = !string.IsNullOrWhiteSpace(_opts.Authority),
                ValidIssuer = _opts.Authority,

                ValidateAudience = !string.IsNullOrWhiteSpace(_opts.Audience),
                ValidAudience = _opts.Audience,

                ValidateLifetime = _validateLifetime,   // precisa estar true para chamar o LifetimeValidator
                ClockSkew = _clockSkew,

                // ➜ Validador customizado: sempre valida exp; valida nbf somente se IgnoreNbf == false
                LifetimeValidator = (nbf, exp, token, parameters) =>
                {
                    var now = DateTime.UtcNow;

                    // exp obrigatório quando fornecido
                    if (exp.HasValue)
                    {
                        // expira se agora > exp + skew
                        if (now > exp.Value.Add(_clockSkew))
                            return false;
                    }

                    // valida nbf apenas se NÃO estiver ignorando
                    if (!_opts.IgnoreNbf && nbf.HasValue)
                    {
                        // inválido se agora < nbf - skew
                        if (now < nbf.Value.Subtract(_clockSkew))
                            return false;
                    }

                    // sem exp/nbf ou dentro das janelas => ok
                    return true;
                }
            };

            return handler.ValidateToken(_token, parms, out validatedToken);
        }
    }
}