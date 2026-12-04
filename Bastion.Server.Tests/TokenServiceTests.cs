using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Bastion.Server.Tests;

public class TokenServiceTests : IClassFixture<BastionTestFactory>
{
    private readonly BastionTestFactory _factory;

    public TokenServiceTests(BastionTestFactory factory) => _factory = factory;

    [Fact]
    public void IssueToken_RoundTrips_UserIdAsSubject()
    {
        var tokenService = _factory.Services.GetRequiredService<Services.ITokenService>();
        var userId = Guid.NewGuid();

        var token = tokenService.IssueToken(userId);

        var handler = new JwtSecurityTokenHandler { InboundClaimTypeMap = new Dictionary<string, string>() };
        var parameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                System.Text.Encoding.UTF8.GetBytes("test-secret-that-is-definitely-32-chars-long!")),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = false
        };

        var principal = handler.ValidateToken(token, parameters, out _);
        var claim = principal.FindFirst(JwtRegisteredClaimNames.Sub);
        Assert.NotNull(claim);
        Assert.Equal(userId.ToString(), claim.Value);
    }

    [Fact]
    public void IssuedToken_ContainsFutureExpiry()
    {
        var tokenService = _factory.Services.GetRequiredService<Services.ITokenService>();
        var token = tokenService.IssueToken(Guid.NewGuid());

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        Assert.True(jwt.ValidTo > DateTime.UtcNow.AddDays(29));
        Assert.True(jwt.ValidTo <= DateTime.UtcNow.AddDays(31));
    }
}
