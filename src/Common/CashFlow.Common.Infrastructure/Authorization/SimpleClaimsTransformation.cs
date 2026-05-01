using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;

namespace CashFlow.Common.Infrastructure.Authorization;

internal sealed class SimpleClaimsTransformation : IClaimsTransformation
{
    // JWT already carries `sub` and `permission` claims directly — no DB lookup needed.
    public Task<ClaimsPrincipal> TransformAsync(ClaimsPrincipal principal) =>
        Task.FromResult(principal);
}
