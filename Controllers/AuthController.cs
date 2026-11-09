using AutoCare.Data;
using AutoCare.DTOs;
using AutoCare.Models;
using AutoCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace AutoCare.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AutoCareDbContext _context;
    private readonly TokenService _tokenService;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        AutoCareDbContext context,
        TokenService tokenService)
    {
        _userManager = userManager;
        _context = context;
        _tokenService = tokenService;
    }

    // POST: api/auth/register
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(
        [FromBody] RegisterRequestDto request)
    {
        var email = request.Email.Trim();

        var existingUser = await _userManager.FindByEmailAsync(email);

        if (existingUser != null)
        {
            return Conflict(new
            {
                message = "Naudotojas su tokiu el. paštu jau egzistuoja."
            });
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = false
        };

        var createResult = await _userManager.CreateAsync(
            user,
            request.Password);

        if (!createResult.Succeeded)
        {
            return BadRequest(new
            {
                errors = createResult.Errors.Select(error => error.Description)
            });
        }

        // Visi naujai užregistruoti naudotojai gauna User vaidmenį.
        var roleResult = await _userManager.AddToRoleAsync(user, "User");

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            return StatusCode(500, new
            {
                message = "Nepavyko priskirti naudotojo vaidmens."
            });
        }

        var response = await CreateTokenResponseAsync(user);

        return StatusCode(201, response);
    }

    // POST: api/auth/login
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequestDto request)
    {
        var user = await _userManager.FindByEmailAsync(
            request.Email.Trim());

        if (user == null)
        {
            return Unauthorized(new
            {
                message = "Neteisingas el. paštas arba slaptažodis."
            });
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            return Unauthorized(new
            {
                message = "Paskyra laikinai užblokuota. Bandykite vėliau."
            });
        }

        var passwordValid = await _userManager.CheckPasswordAsync(
            user,
            request.Password);

        if (!passwordValid)
        {
            await _userManager.AccessFailedAsync(user);

            return Unauthorized(new
            {
                message = "Neteisingas el. paštas arba slaptažodis."
            });
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        var response = await CreateTokenResponseAsync(user);

        return Ok(response);
    }

    // POST: api/auth/refresh
    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> Refresh(
        [FromBody] RefreshTokenRequestDto request)
    {
        var tokenHash = TokenService.HashRefreshToken(
            request.RefreshToken);

        var storedToken = await _context.RefreshTokens
            .Include(token => token.User)
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash);

        if (storedToken == null)
        {
            return Unauthorized(new
            {
                message = "Neteisingas Refresh Token."
            });
        }

        var now = DateTimeOffset.UtcNow;

        // Panaudotas Refresh Token gali reikšti pakartotinį
        // bandymą panaudoti jau pakeistą tokeną.
        if (storedToken.RevokedAt != null)
        {
            // Jeigu tokenas buvo pakeistas kitu tokenu,
            // galimas jo pakartotinis panaudojimas.
            if (!string.IsNullOrWhiteSpace(
                storedToken.ReplacedByTokenHash))
            {
                await RevokeAllUserTokensAsync(storedToken.UserId);
            }

            return Unauthorized(new
            {
                message = "Refresh Token jau panaudotas. Reikia prisijungti iš naujo."
            });
        }

        if (storedToken.ExpiresAt <= now)
        {
            storedToken.RevokedAt = now;

            await _context.SaveChangesAsync();

            return Unauthorized(new
            {
                message = "Refresh Token galiojimas pasibaigė. Prisijunkite iš naujo."
            });
        }

        var newRefreshToken = _tokenService.GenerateRefreshToken();

        // Seną tokeną atšaukiame ir pažymime, kuo jis pakeistas.
        storedToken.RevokedAt = now;
        storedToken.ReplacedByTokenHash = newRefreshToken.TokenHash;

        // Sukuriame naują Refresh Token.
        _context.RefreshTokens.Add(new RefreshToken
        {
            UserId = storedToken.UserId,
            TokenHash = newRefreshToken.TokenHash,
            CreatedAt = now,
            ExpiresAt = newRefreshToken.ExpiresAt
        });

        var accessToken = await _tokenService.GenerateAccessTokenAsync(
            storedToken.User);

        await _context.SaveChangesAsync();

        return Ok(new AuthTokenResponseDto
        {
            AccessToken = accessToken.Token,
            AccessTokenExpiresAt = accessToken.ExpiresAt,
            RefreshToken = newRefreshToken.Token,
            RefreshTokenExpiresAt = newRefreshToken.ExpiresAt
        });
    }

    // POST: api/auth/logout
    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(
        [FromBody] RefreshTokenRequestDto request)
    {
        var tokenHash = TokenService.HashRefreshToken(
            request.RefreshToken);

        var storedToken = await _context.RefreshTokens
            .SingleOrDefaultAsync(t => t.TokenHash == tokenHash);

        // Neatskleidžiame, ar tokenas egzistuoja.
        if (storedToken == null || storedToken.RevokedAt != null)
        {
            return NoContent();
        }

        // Atšaukiame visas šio naudotojo sesijas.
        await RevokeAllUserTokensAsync(storedToken.UserId);

        return NoContent();
    }

    // GET: api/auth/me
    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Me()
    {
        var userId =
            User.FindFirstValue(ClaimTypes.NameIdentifier) ??
            User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            return Unauthorized();
        }

        var roles = await _userManager.GetRolesAsync(user);

        return Ok(new
        {
            id = user.Id,
            email = user.Email,
            roles
        });
    }

    // Sukuria Access Token ir Refresh Token,
    // o Refresh Token maišą išsaugo duomenų bazėje.
    private async Task<AuthTokenResponseDto> CreateTokenResponseAsync(
        ApplicationUser user)
    {
        var accessToken = await _tokenService.GenerateAccessTokenAsync(user);

        var refreshToken = _tokenService.GenerateRefreshToken();

        var now = DateTimeOffset.UtcNow;

        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = refreshToken.TokenHash,
            CreatedAt = now,
            ExpiresAt = refreshToken.ExpiresAt
        };

        _context.RefreshTokens.Add(refreshTokenEntity);

        await _context.SaveChangesAsync();

        return new AuthTokenResponseDto
        {
            AccessToken = accessToken.Token,
            AccessTokenExpiresAt = accessToken.ExpiresAt,
            RefreshToken = refreshToken.Token,
            RefreshTokenExpiresAt = refreshToken.ExpiresAt
        };
    }

    private async Task RevokeAllUserTokensAsync(string userId)
    {
        // Viena transakcija užtikrina, kad abu pakeitimai
        // būtų išsaugoti kartu.
        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var user = await _userManager.FindByIdAsync(userId);

        if (user == null)
        {
            throw new InvalidOperationException(
                "Naudotojas nerastas.");
        }

        // Pakeičiame SecurityStamp.
        var result = await _userManager.UpdateSecurityStampAsync(user);

        if (!result.Succeeded)
        {
            await transaction.RollbackAsync();

            var errors = string.Join(
                "; ",
                result.Errors.Select(e => e.Description));

            throw new InvalidOperationException(
                $"Nepavyko pakeisti SecurityStamp: {errors}");
        }

        var now = DateTimeOffset.UtcNow;

        // Surandame visus šio naudotojo Refresh Token.
        var tokens = await _context.RefreshTokens
            .Where(t => t.UserId == userId)
            .ToListAsync();

        foreach (var token in tokens)
        {
            if (token.RevokedAt == null)
            {
                token.RevokedAt = now;
            }

            // Pašaliname ankstesnių tokenų pakeitimo grandinės
            // nuorodas, nes šios sesijos jau panaikintos.
            token.ReplacedByTokenHash = null;
        }

        await _context.SaveChangesAsync();

        await transaction.CommitAsync();
    }
}