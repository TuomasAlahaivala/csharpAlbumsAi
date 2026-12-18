using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlbumsWebApp.Tests;

[ApiController]
[AllowAnonymous]
[Route("test/exception")]
public sealed class ExceptionTestController : ControllerBase
{
    [HttpGet]
    public IActionResult Throw() => throw new InvalidOperationException("Sensitive exception details.");
}
