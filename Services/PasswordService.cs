using EmployeeManagementAdvance.Models;
using Microsoft.AspNetCore.Identity;

namespace EmployeeManagementAdvance.Services;

public class PasswordService : IPasswordService
{
    private readonly PasswordHasher<ApplicationUser> _hasher = new();

    public string HashPassword(ApplicationUser user, string password)
        => _hasher.HashPassword(user, password);

    public bool VerifyPassword(ApplicationUser user, string password)
        => _hasher.VerifyHashedPassword(user, user.PasswordHash, password)
           == PasswordVerificationResult.Success;
}
