using Microsoft.AspNetCore.Mvc;
using TaxCalculator.Api.Infrastructure;

namespace TaxCalculator.Api.Controllers;

/// <summary>
/// Every endpoint requires a signed-in user (the fallback authorization policy) unless marked [AllowAnonymous].
/// </summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>Always taken from the access token, never from the request body or route.</summary>
    protected int UserId => User.GetUserId();
}
