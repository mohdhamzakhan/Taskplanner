using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taskplanner.Core.DTOs;
using Taskplanner.Core.Interfaces;

namespace Taskplanner.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly ILdapService _ldap;

    public UsersController(ILdapService ldap) => _ldap = ldap;

    // GET /api/users — all users for assignee picker
    [HttpGet]
    public async Task<ActionResult<List<LdapUserDto>>> GetUsers([FromQuery] string? search = null)
    {
        var users = string.IsNullOrEmpty(search)
            ? await _ldap.GetAllUsersAsync()
            : await _ldap.SearchUsersAsync(search);

        return Ok(users.Select(u => new LdapUserDto
        {
            Uid = u.Uid,
            DisplayName = u.DisplayName,
            Email = u.Email,
            Department = u.Department,
            Title = u.Title
        }));
    }

    // GET /api/users/{uid}
    [HttpGet("{uid}")]
    public async Task<ActionResult<LdapUserDto>> GetUser(string uid)
    {
        var user = await _ldap.GetUserByUidAsync(uid);
        if (user == null) return NotFound();

        return Ok(new LdapUserDto
        {
            Uid = user.Uid,
            DisplayName = user.DisplayName,
            Email = user.Email,
            Department = user.Department,
            Title = user.Title
        });
    }
}