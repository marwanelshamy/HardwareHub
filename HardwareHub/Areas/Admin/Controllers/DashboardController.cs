using HardwareHub.Data.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HardwareHub.Areas.Admin.Controllers
{
    [Area("Admin"), Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly IAdminService _admin;
        public DashboardController(IAdminService admin) => _admin = admin;

        public async Task<IActionResult> Index() => View(await _admin.GetDashboardAsync());
    }
}
