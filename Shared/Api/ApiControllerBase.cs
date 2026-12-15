using Microsoft.AspNetCore.Mvc;

namespace Api.Shared.Api;

/// <summary>
/// Base controller enforcing API controller conventions and JSON responses.
/// </summary>
[ApiController]
[Produces("application/json")]
public abstract class ApiControllerBase : ControllerBase {}
