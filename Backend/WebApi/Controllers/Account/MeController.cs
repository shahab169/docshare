using DocShare.Application.Common;
using DocShare.Application.DTO;
using Microsoft.AspNetCore.Mvc;

namespace DocShare.WebApi.Controllers;

[Route("api/me")]
public class MeController : BaseController
{
    private readonly ICurrentUser _currentUser;

    public MeController(ICurrentUser currentUser)
    {
        _currentUser = currentUser;
    }

    [HttpGet]
    public UserDto Get() => new() { Id = _currentUser.UserId!.Value, FullName = _currentUser.FullName, Email = _currentUser.Email };
}
