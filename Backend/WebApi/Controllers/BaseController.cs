using Microsoft.AspNetCore.Mvc;

namespace DocShare.WebApi.Controllers;

/// <summary>Actions return their data; ApiResponseResultFilter wraps it in the API's response shape.</summary>
[ApiController]
[Produces("application/json")]
public abstract class BaseController : ControllerBase
{
}
