using HardwareHub.Data.Services;
using HardwareHub.Helpers;
using HardwareHub.Models;
using HardwareHub.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HardwareHub.Controllers
{
    public class AccountController : Controller
    {
        private const string GuestCookieName = "cart_token";
        private readonly UserManager<ApplicationUser> _users;
        private readonly SignInManager<ApplicationUser> _signIn;
        private readonly ICartService _cart;

        public AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, ICartService cart)
        {
            _users = users;
            _signIn = signIn;
            _cart = cart;
        }

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(new LoginViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            if (!ModelState.IsValid) return View(model);

            var result = await _signIn.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);
            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, Lang.T("Too many attempts. Try again in a few minutes.", "محاولات كتير. جرّب تاني بعد دقايق."));
                return View(model);
            }
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, Lang.T("Email or password is wrong.", "الإيميل أو كلمة السر غلط."));
                return View(model);
            }

            var user = await _users.FindByEmailAsync(model.Email);
            await MergeGuestCartAsync(user!.Id);

            if (await _users.IsInRoleAsync(user, "Admin") && string.IsNullOrEmpty(returnUrl))
                return RedirectToAction("Index", "Dashboard", new { area = "Admin" });

            return LocalRedirectOrHome(returnUrl);
        }

        [HttpGet]
        public IActionResult Register(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(new RegisterViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            if (!ModelState.IsValid) return View(model);

            var user = new ApplicationUser { UserName = model.Email, Email = model.Email, FullName = model.FullName };
            var result = await _users.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                foreach (var e in result.Errors)
                    ModelState.AddModelError(string.Empty, e.Code == "DuplicateUserName"
                        ? Lang.T("An account with this email already exists. Sign in instead.", "فيه حساب بالإيميل ده. سجّل دخول.")
                        : e.Description);
                return View(model);
            }

            await _users.AddToRoleAsync(user, "Customer");
            await _signIn.SignInAsync(user, isPersistent: false);
            await MergeGuestCartAsync(user.Id);
            return LocalRedirectOrHome(returnUrl);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signIn.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied() => View();

        private async Task MergeGuestCartAsync(string userId)
        {
            var token = Request.Cookies[GuestCookieName];
            if (string.IsNullOrEmpty(token)) return;
            await _cart.MergeGuestCartAsync(token, userId);
            Response.Cookies.Delete(GuestCookieName);
        }

        private IActionResult LocalRedirectOrHome(string? returnUrl) =>
            !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? LocalRedirect(returnUrl)
                : RedirectToAction("Index", "Home");
    }
}
