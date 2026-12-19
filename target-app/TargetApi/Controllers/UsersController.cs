using Microsoft.AspNetCore.Mvc;
using TargetApi.Services;

namespace TargetApi.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("profile")]
    public IActionResult GetProfile([FromQuery] string? name = null)
    {
        var profile = _userService.GetProfile(name);
        return Ok(profile);
    }
}
