using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace HardwareHub.Controllers
{
    public class CultureController : Controller
    {
        // GET /Culture/Set?lang=ar&returnUrl=/Products
        public IActionResult Set(string lang, string? returnUrl)
        {
            var ui = lang == "ar" ? "ar" : "en";
            // Formatting culture stays "en"; only the UI language changes
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture("en", ui)),
                new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, SameSite = SameSiteMode.Lax });

            if (string.IsNullOrEmpty(returnUrl) || !Url.IsLocalUrl(returnUrl))
                returnUrl = "/";
            return LocalRedirect(returnUrl);
        }
    }
}
