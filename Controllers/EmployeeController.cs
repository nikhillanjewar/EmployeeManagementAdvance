using EmployeeManagementAdvance.Data;
using EmployeeManagementAdvance.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagementAdvance.Controllers;

[Authorize]
public class EmployeeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<EmployeeController> _logger;

    public EmployeeController(
        ApplicationDbContext context,
        IWebHostEnvironment environment,
        ILogger<EmployeeController> logger)
    {
        _context = context;
        _environment = environment;
        _logger = logger;
    }

    // ============================================================
    // EMPLOYEE LIST
    // ============================================================

    public async Task<IActionResult> Index()
    {
        var departments = await _context.Departments
            .OrderBy(x => x.Name)
            .ToListAsync();

        ViewBag.Departments = departments;

        return View();
    }

    // ============================================================
    // CREATE GET
    // ============================================================

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewBag.Departments = await _context.Departments
            .OrderBy(x => x.Name)
            .ToListAsync();

        return View();
    }

    // ============================================================
    // CREATE POST
    // ============================================================

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        Employee employee,
        IFormFile? profilePhoto)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Departments = await _context.Departments
                .OrderBy(x => x.Name)
                .ToListAsync();

            return View(employee);
        }

        var departmentExists =
            await _context.Departments
                .AnyAsync(x => x.Id == employee.DepartmentId);

        if (!departmentExists)
        {
            ModelState.AddModelError(
                "DepartmentId",
                "Please select a valid department.");

            ViewBag.Departments =
                await _context.Departments
                    .OrderBy(x => x.Name)
                    .ToListAsync();

            return View(employee);
        }

        // --------------------------------------------------------
        // PHOTO UPLOAD
        // --------------------------------------------------------

        if (profilePhoto != null &&
            profilePhoto.Length > 0)
        {
            var extension =
                Path.GetExtension(
                    profilePhoto.FileName)
                .ToLowerInvariant();

            var allowedExtensions =
                new[] { ".jpg", ".jpeg", ".png", ".webp" };

            if (!allowedExtensions.Contains(extension))
            {
                ModelState.AddModelError(
                    "ProfilePhoto",
                    "Only JPG, JPEG, PNG and WEBP files are allowed.");

                ViewBag.Departments =
                    await _context.Departments
                        .OrderBy(x => x.Name)
                        .ToListAsync();

                return View(employee);
            }

            if (profilePhoto.Length > 2 * 1024 * 1024)
            {
                ModelState.AddModelError(
                    "ProfilePhoto",
                    "Profile photo must be 2 MB or smaller.");

                ViewBag.Departments =
                    await _context.Departments
                        .OrderBy(x => x.Name)
                        .ToListAsync();

                return View(employee);
            }

            var uploadFolder = Path.Combine(
                _environment.WebRootPath,
                "uploads",
                "employees");

            if (!Directory.Exists(uploadFolder))
            {
                Directory.CreateDirectory(uploadFolder);
            }

            var fileName =
                $"{Guid.NewGuid():N}{extension}";

            var filePath =
                Path.Combine(
                    uploadFolder,
                    fileName);

            using var stream =
                new FileStream(
                    filePath,
                    FileMode.Create);

            await profilePhoto.CopyToAsync(stream);

            employee.ProfilePhoto =
                fileName;
        }

        _context.Employees.Add(employee);

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Employee {EmployeeId} created by {User}",
            employee.Id,
            User.Identity?.Name);

        TempData["Success"] =
            "Employee created successfully.";

        return RedirectToAction(nameof(Index));
    }

    // ============================================================
    // AJAX SEARCH + PAGINATION
    // ============================================================

    [HttpGet]
    public async Task<IActionResult> Search(
        string? search,
        int page = 1,
        int pageSize = 5)
    {
        if (page < 1)
        {
            page = 1;
        }

        if (pageSize < 1 || pageSize > 50)
        {
            pageSize = 5;
        }

        var query = _context.Employees
            .Include(x => x.Department)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            query = query.Where(x =>
                x.FullName.Contains(search) ||
                x.Email.Contains(search) ||
                x.Phone.Contains(search) ||
                x.Department!.Name.Contains(search));
        }

        var totalRecords =
            await query.CountAsync();

        var employees =
            await query
                .OrderBy(x => x.FullName)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new
                {
                    x.Id,
                    x.FullName,
                    x.Email,
                    x.Phone,
                    x.Salary,
                    Department =
                        x.Department!.Name,
                    x.ProfilePhoto
                })
                .ToListAsync();

        var totalPages =
            (int)Math.Ceiling(
                totalRecords /
                (double)pageSize);

        return Json(new
        {
            success = true,
            data = employees,
            page,
            pageSize,
            totalRecords,
            totalPages
        });
    }

    // ============================================================
    // AJAX DELETE
    // ============================================================

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var employee =
            await _context.Employees
                .FirstOrDefaultAsync(x => x.Id == id);

        if (employee == null)
        {
            return Json(new
            {
                success = false,
                message = "Employee not found."
            });
        }

        // Delete profile photo
        if (!string.IsNullOrEmpty(
                employee.ProfilePhoto))
        {
            var photoPath =
                Path.Combine(
                    _environment.WebRootPath,
                    "uploads",
                    "employees",
                    employee.ProfilePhoto);

            if (System.IO.File.Exists(photoPath))
            {
                System.IO.File.Delete(photoPath);
            }
        }

        _context.Employees.Remove(employee);

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Employee {EmployeeId} deleted by {User}",
            id,
            User.Identity?.Name);

        return Json(new
        {
            success = true,
            message = "Employee deleted successfully."
        });
    }
}