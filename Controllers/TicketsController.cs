using chatbot_proje.Services;
using Microsoft.AspNetCore.Mvc;

namespace chatbot_proje.Controllers
{
    public class TicketsController : Controller
    {
        private const string AdminSessionKey = "IsAdmin";
        private readonly ITicketService _ticketService;
        private readonly IAdminAuthService _adminAuthService;

        public TicketsController(ITicketService ticketService, IAdminAuthService adminAuthService)
        {
            _ticketService = ticketService;
            _adminAuthService = adminAuthService;
        }

        [HttpGet("/Tickets")]
        public IActionResult Index()
        {
            if (!IsAdmin())
            {
                return RedirectToAction(nameof(Login));
            }

            return View(TicketDashboardService.Create(_ticketService.List()));
        }

        [HttpGet("/Admin/Login")]
        public IActionResult Login()
        {
            if (IsAdmin())
            {
                return RedirectToAction(nameof(Index));
            }

            return View();
        }

        [HttpPost("/Admin/Login")]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string username, string password)
        {
            if (!_adminAuthService.Validate(username, password))
            {
                ViewData["Error"] = "Kullanici adi veya sifre hatali.";
                return View();
            }

            HttpContext.Session.SetString(AdminSessionKey, "true");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("/Admin/Logout")]
        [ValidateAntiForgeryToken]
        public IActionResult Logout()
        {
            HttpContext.Session.Remove(AdminSessionKey);
            return RedirectToAction(nameof(Login));
        }

        [HttpPost("/Tickets/Status")]
        [ValidateAntiForgeryToken]
        public IActionResult UpdateStatus(string id, string status)
        {
            if (!IsAdmin())
            {
                return RedirectToAction(nameof(Login));
            }

            _ticketService.UpdateStatus(id, status);
            return RedirectToAction(nameof(Index));
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString(AdminSessionKey) == "true";
        }
    }
}
