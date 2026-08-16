using EmployeeManagementAdvance.Models;

namespace EmployeeManagementAdvance.Services;

public interface IPasswordService
{
    string HashPassword(ApplicationUser user, string password);
    bool VerifyPassword(ApplicationUser user, string password);
}
