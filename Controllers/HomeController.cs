using EmployeeManagementAdvance.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace EmployeeManagementAdvance.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(
        ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        return RedirectToAction(
            "Index",
            "Employee");
    }

    public IActionResult Error()
    {
        var requestId =
            Activity.Current?.Id ??
            HttpContext.TraceIdentifier;

        _logger.LogError(
            "Error page displayed. RequestId: {RequestId}",
            requestId);

        return View(
            new ErrorViewModel
            {
                RequestId = requestId
            });
    }
}