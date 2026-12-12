using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Veteriner_Klinik.Controllers;

public class GirisModel
{
    [Required(ErrorMessage = "E-posta zorunludur."), EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur."), DataType(DataType.Password)]
    public string Sifre { get; set; } = string.Empty;

    public bool BeniHatirla { get; set; }
}

public class KayitModel
{
    [Required(ErrorMessage = "E-posta zorunludur."), EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur."), MinLength(3, ErrorMessage = "Şifre en az 3 karakter olmalıdır."), DataType(DataType.Password)]
    public string Sifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur."), Compare(nameof(Sifre), ErrorMessage = "Şifreler uyuşmuyor."), DataType(DataType.Password)]
    public string SifreTekrar { get; set; } = string.Empty;
}

public class HesapController : Controller
{
    private readonly SignInManager<IdentityUser> _signInManager;
    private readonly UserManager<IdentityUser> _userManager;

    public HesapController(SignInManager<IdentityUser> signInManager, UserManager<IdentityUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    public IActionResult Giris(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid) return View(model);

        var sonuc = await _signInManager.PasswordSignInAsync(model.Email, model.Sifre, model.BeniHatirla, false);
        if (sonuc.Succeeded)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user != null)
            {
                if (await _userManager.IsInRoleAsync(user, "Admin")) return RedirectToAction("Index", "Admin");
                if (await _userManager.IsInRoleAsync(user, "Veteriner")) return RedirectToAction("Index", "Veteriner");
            }
            return RedirectToAction("Index", "Uye");
        }

        ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
        return View(model);
    }

    public IActionResult Kayit() => View();

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var kullanici = new IdentityUser { UserName = model.Email, Email = model.Email, EmailConfirmed = true };
        var sonuc = await _userManager.CreateAsync(kullanici, model.Sifre);
        if (sonuc.Succeeded)
        {
            await _userManager.AddToRoleAsync(kullanici, "Uye");
            await _signInManager.SignInAsync(kullanici, isPersistent: false);
            TempData["Basari"] = "Kaydınız tamamlandı. Hoş geldiniz!";
            return RedirectToAction("Index", "Uye");
        }

        foreach (var err in sonuc.Errors)
            ModelState.AddModelError(string.Empty, err.Description);

        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult ErisimReddedildi() => View();
}