using Microsoft.AspNetCore.Mvc;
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

    public AuthController(ILdapService ldap, JwtService jwt)
    {
        _ldap = ldap;
        _jwt = jwt;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
            return BadRequest("Username and password are required");

        var user = await _ldap.AuthenticateAsync(dto.Username, dto.Password);
        if (user == null)
            return Unauthorized("Invalid credentials");

        var token = _jwt.GenerateToken(user);
        var expiry = _jwt.GetExpiry();

        return Ok(new LoginResponseDto
        {
            Token = token,
            Uid = user.Uid,
            DisplayName = user.DisplayName,
            Email = user.Email,
            ExpiresAt = expiry.expiresAt
        });
    }
}