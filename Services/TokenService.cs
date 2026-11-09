using AutoCare.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace AutoCare.Services;

public class TokenService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IConfiguration _configuration;

    private readonly string _issuer;
    private readonly string _audience;
    private readonly SymmetricSecurityKey _signingKey;

    private readonly int _accessTokenMinutes;
    private readonly int _refreshTokenDays;

    public TokenService(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _configuration = configuration;

        _issuer = configuration["JwtSettings:Issuer"]
            ?? throw new InvalidOperationException("JWT Issuer nerastas.");

        _audience = configuration["JwtSettings:Audience"]
            ?? throw new InvalidOperationException("JWT Audience nerastas.");

        var secret = configuration["JwtSettings:Secret"]
            ?? throw new InvalidOperationException("JWT Secret nerastas.");

        var keyBytes = Convert.FromBase64String(secret);

        if (keyBytes.Length < 32)
        {
            throw new InvalidOperationException(
                "JWT raktas turi būti bent 256 bitų.");
        }

        _signingKey = new SymmetricSecurityKey(keyBytes);

        _accessTokenMinutes =
            configuration.GetValue<int>("JwtSettings:AccessTokenMinutes", 15);

        _refreshTokenDays =
            configuration.GetValue<int>("JwtSettings:RefreshTokenDays", 7);

        if (_accessTokenMinutes <= 0 || _refreshTokenDays <= 0)
        {
            throw new InvalidOperationException(
                "JWT tokenų galiojimo laikas turi būti teigiamas.");
        }
    }

    // Generuoja JWT Access Token.
    public async Task<GeneratedAccessToken> GenerateAccessTokenAsync(
        ApplicationUser user)
    {
        var now = DateTimeOffset.UtcNow;

        var expiresAt = now.AddMinutes(_accessTokenMinutes);

        var roles = await _userManager.GetRolesAsync(user);

        var securityStamp = await _userManager.GetSecurityStampAsync(user);

        if (string.IsNullOrWhiteSpace(securityStamp))
        {
            throw new InvalidOperationException(
                "Naudotojo SecurityStamp nerastas.");
        }

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(JwtRegisteredClaimNames.Email, user.Email ?? ""),
            new(ClaimTypes.Name, user.Email ?? user.UserName ?? ""),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(
                JwtRegisteredClaimNames.Iat,
                now.ToUnixTimeSeconds().ToString(),
                ClaimValueTypes.Integer64
            ),
            new Claim("security_stamp", securityStamp)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var credentials = new SigningCredentials(
            _signingKey,
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            notBefore: now.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials);

        var tokenString = new JwtSecurityTokenHandler()
            .WriteToken(token);

        return new GeneratedAccessToken(
            tokenString,
            expiresAt);
    }

    // Generuoja atsitiktinį Refresh Token.
    public GeneratedRefreshToken GenerateRefreshToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(64);

        var token = Base64UrlEncoder.Encode(randomBytes);

        var tokenHash = HashRefreshToken(token);

        var expiresAt = DateTimeOffset.UtcNow
            .AddDays(_refreshTokenDays);

        return new GeneratedRefreshToken(
            token,
            tokenHash,
            expiresAt);
    }

    // Apskaičiuoja SHA-256 Refresh Token maišą.
    public static string HashRefreshToken(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);

        var hash = SHA256.HashData(bytes);

        return Convert.ToHexString(hash);
    }
}

public record GeneratedAccessToken(
    string Token,
    DateTimeOffset ExpiresAt);

public record GeneratedRefreshToken(
    string Token,
    string TokenHash,
    DateTimeOffset ExpiresAt);