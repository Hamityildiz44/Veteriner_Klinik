using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Veteriner_Klinik.Security;

public class McpBasicAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly UserManager<IdentityUser> _userManager;

    public McpBasicAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        UserManager<IdentityUser> userManager)
        : base(options, logger, encoder)
    {
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var authHeader))
            return AuthenticateResult.NoResult();

        if (!AuthenticationHeaderValue.TryParse(authHeader, out var headerValue) ||
            !"Basic".Equals(headerValue.Scheme, StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(headerValue.Parameter))
        {
            return AuthenticateResult.NoResult();
        }

        string email, sifre;
        try
        {
            var bytes = Convert.FromBase64String(headerValue.Parameter);
            var parcalar = Encoding.UTF8.GetString(bytes).Split(':', 2);
            if (parcalar.Length != 2) return AuthenticateResult.Fail("Geçersiz Basic kimlik bilgisi.");
            email = parcalar[0];
            sifre = parcalar[1];
        }
        catch
        {
            return AuthenticateResult.Fail("Basic header çözümlenemedi.");
        }

        var kullanici = await _userManager.FindByEmailAsync(email);
        if (kullanici == null || !await _userManager.CheckPasswordAsync(kullanici, sifre))
            return AuthenticateResult.Fail("E-posta veya şifre hatalı.");

        var roller = await _userManager.GetRolesAsync(kullanici);
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id),
            new(ClaimTypes.Name, kullanici.Email ?? email),
            new(ClaimTypes.Email, kullanici.Email ?? email)
        };
        claims.AddRange(roller.Select(r => new Claim(ClaimTypes.Role, r)));

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        return AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name));
    }
}