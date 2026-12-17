using System.Security.Claims;
using HardwareHub.Data.Services;
using Microsoft.AspNetCore.Mvc;

namespace HardwareHub.ViewComponents
{
    public class CartBadgeViewComponent : ViewComponent
    {
        private readonly ICartService _cart;
        public CartBadgeViewComponent(ICartService cart) => _cart = cart;

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var userId = UserClaimsPrincipal.Identity?.IsAuthenticated == true
                ? UserClaimsPrincipal.FindFirstValue(ClaimTypes.NameIdentifier) : null;
            var token = Request.Cookies["cart_token"];
            var cart = await _cart.GetCartAsync(userId, token);
            var count = cart?.Items.Sum(i => i.Quantity) ?? 0;
            var total = cart?.Items.Sum(i => i.Quantity * (i.Product?.Price ?? 0)) ?? 0;
            return View((count, total));
        }
    }
}
