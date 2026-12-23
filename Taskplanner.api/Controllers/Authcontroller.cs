// Replaces: Taskplanner.api/Controllers/Authcontroller.cs
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Taskplanner.API.Audit;
using Taskplanner.Core.DTOs;
using Taskplanner.Core.Interfaces;
using Taskplanner.Infrastructure.Services;
namespace Taskplanner.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ILdapService _ldap;
    private readonly JwtService _jwt;
    private readonly AuditWriter _audit;

    public AuthController(ILdapService ldap, JwtService jwt, AuditWriter audit)
    {
        _ldap = ldap;
        _jwt = jwt;
        _audit = audit;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
            return BadRequest("Username and password are required");

        var user = await _ldap.AuthenticateAsync(dto.Username, dto.Password);
        if (user == null)
        {
            await _audit.WriteAsync(HttpContext, "LoginFailed", dto.Username, null, 401);
            return Unauthorized("Invalid credentials");
        }

        var token = _jwt.GenerateToken(user);
        var expiry = _jwt.GetExpiry();
        await _audit.WriteAsync(HttpContext, "Login", user.Uid, user.DisplayName, 200);

        return Ok(new LoginResponseDto
        {
            Token = token,
            Uid = user.Uid,
            DisplayName = user.DisplayName,
            Email = user.Email,
            ExpiresAt = expiry.expiresAt
        });
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        var (uid, name) = AuditUser.From(User);
        await _audit.WriteAsync(HttpContext, "Logout", uid, name, 200);
        return Ok();
    }

}