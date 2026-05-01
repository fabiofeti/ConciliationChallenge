using System.Security.Claims;
using System.Text.Encodings.Web;
using CashFlow.Common.Infrastructure.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CashFlow.IntegrationTests.Abstractions;

public sealed class TestAuthHandlerOptions : AuthenticationSchemeOptions;

public sealed class TestAuthHandler(
    IOptionsMonitor<TestAuthHandlerOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<TestAuthHandlerOptions>(options, logger, encoder)
{
    public const string SchemeName = "TestAuth";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        Claim[] claims =
        [
            new Claim(CustomClaims.Sub, Guid.NewGuid().ToString()),
            new Claim(CustomClaims.Permission, "transactions:record"),
            new Claim(CustomClaims.Permission, "transactions:read"),
            new Claim(CustomClaims.Permission, "consolidation:read"),
        ];

        ClaimsIdentity identity = new(claims, SchemeName);
        ClaimsPrincipal principal = new(identity);
        AuthenticationTicket ticket = new(principal, SchemeName);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
