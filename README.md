# Rkd.SwaggerAndBearer – Swagger + JWT (Generate & Validate) for ASP.NET Core (.NET 8+)

<p align="center">
  <img src="https://raw.githubusercontent.com/rkdcoder/Rkd.SwaggerAndBearer/main/src/Rkd.SwaggerAndBearer/Media/icon.png" width="128" alt="Rkd.SwaggerAndBearer logo" />
</p>

[![NuGet](https://img.shields.io/nuget/v/Rkd.SwaggerAndBearer.svg)](https://www.nuget.org/packages/Rkd.SwaggerAndBearer)
[![Build & Publish](https://github.com/rkdcoder/Rkd.SwaggerAndBearer/actions/workflows/main.yml/badge.svg)](https://github.com/rkdcoder/Rkd.SwaggerAndBearer/actions/workflows/main.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

**Rkd.SwaggerAndBearer** is a plug-and-play toolkit for Web APIs on **.NET 8+** that bundles:

* **Swagger/OpenAPI** with API versioning (URL segment) and per-version docs
* **Swagger UI protection** via **Basic Auth** (config-driven)
* **Always-on Bearer (JWT) support** in Swagger
* **Fluent API** to **generate** and **validate** JWTs (issuer, audience, expiry, infinite custom claims)
* **Optional** ability to **ignore `nbf` claim** when generating/validating tokens, avoiding clock skew issues across servers
* Minimal, production-ready setup: 1 line for JWT auth, 2 lines for Swagger+Versioning

---

## Quickstart

### 1) Install

```bash
dotnet add package Rkd.SwaggerAndBearer
```

---

### 2) Configure appsettings.json

```json
{
  "Jwt": {
    "Authority": "https://myauthority.com",
    "Audience": "https://myaudience.com",
    "MinutesToExpireJwt": 15,
    "Secret": "MySuperAndStrongSecretToProtectJwt",
    "IgnoreNbf": true
  },
  "Swagger": {
    "Title": "My Swagger Title",
    "Description": "My Swagger Description.",
    "ContactEmail": "qa@example.com",
    "BearerTokenDescription": "Paste your raw JWT token here. Do not include the 'Bearer' prefix, as it will be automatically added.",
    "SwaggerUiProtection": {
      "Enabled": true,
      "UiUsername": "mySwaggerUiUser",
      "UiPassword": "mySwaggerUiPassword"
    }
  }
}
```

> ⚙️ **IgnoreNbf**: when `true`, the generator will not include `nbf` in tokens and the validator will skip checking it. This prevents invalidation of tokens in environments where servers may have small clock drifts.

---

### 3) Register in Program.cs

```csharp
using Rkd.SwaggerAndBearer;

var builder = WebApplication.CreateBuilder(args);

// 1 line: JWT Auth from config
builder.Services.AddRkdJwtAuthFromConfig(builder.Configuration);

// Swagger + API Versioning
builder.Services
    .AddRkdApiVersioning()
    .AddRkdSwagger(builder.Configuration);

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.UseRkdSwagger();

app.MapControllers();
app.Run();
```

---

## Generate JWT (Fluent API)

```csharp
var cfg = builder.Configuration;

var token = JwtTokenGenerator.FromConfiguration(cfg)
    .WithClaim("sub", "123")
    .WithClaim("name", "Rodrigo")
    .WithClaims(new Dictionary<string,string>{{"role","admin"},{"custom","x"}})
    .WithExpiryMinutes(30)
    .Generate();
```

> If `IgnoreNbf` is true in configuration, the generated token will not include `nbf`.

---

## Validate JWT (Fluent API)

```csharp
var cfg = builder.Configuration;

var principal = JwtTokenValidator.FromConfiguration(cfg)
    .ForToken(token)
    .ValidateLifetime(true)
    .Validate(out var validatedToken);
```

Validates **signature**, **issuer**, **audience**, **lifetime**, **clock skew**. If `IgnoreNbf` is enabled, the validator will not enforce `nbf` checks.

---

## AuthController Example

```csharp
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/auth")]
public class AuthController : ControllerBase
{
    [HttpPost("token")]
    [AllowAnonymous]
    public IActionResult IssueToken([FromBody] Dictionary<string,string> claims)
    {
        var cfg = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var token = JwtTokenGenerator.FromConfiguration(cfg)
            .WithClaims(claims)
            .Generate();

        return Ok(new { access_token = token, token_type = "Bearer" });
    }

    [HttpPost("validate")]
    [AllowAnonymous]
    public IActionResult Validate([FromBody] string token)
    {
        var cfg = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        try
        {
            var principal = JwtTokenValidator.FromConfiguration(cfg)
                .ForToken(token)
                .ValidateLifetime(true)
                .Validate(out _);
            return Ok(new { valid = true, claims = principal.Claims.Select(c => new { c.Type, c.Value }) });
        }
        catch (Exception ex)
        {
            return Ok(new { valid = false, error = ex.Message });
        }
    }
}
```

---

## Features

* **Swagger**: versioned docs, lowercase routes, XML comments support
* **Swagger UI Protection**: optional Basic Auth guard, enabled via `Swagger:SwaggerUiProtection`
* **JWT Auth**: always enabled, configured from appsettings
* **JWT Generator (Fluent API)**: build tokens with infinite claims
* **JWT Validator (Fluent API)**: validates signature, issuer, audience, expiry
* **IgnoreNbf support**: avoid issues with clock skew across servers
* **Minimal integration**: ready-to-use with 3 lines in `Program.cs`

---

## License

**MIT**

---

## Links

* Repository: [https://github.com/rkdcoder/Rkd.SwaggerAndBearer](https://github.com/rkdcoder/Rkd.SwaggerAndBearer)
* NuGet: [https://www.nuget.org/packages/Rkd.SwaggerAndBearer](https://www.nuget.org/packages/Rkd.SwaggerAndBearer)
