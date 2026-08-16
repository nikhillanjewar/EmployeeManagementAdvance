using EmployeeManagementAdvance.Models;
using EmployeeManagementAdvance.Services;
using Microsoft.EntityFrameworkCore;

namespace EmployeeManagementAdvance.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(
        IServiceProvider serviceProvider)
    {
        var context =
            serviceProvider.GetRequiredService<ApplicationDbContext>();

        var passwordService =
            serviceProvider.GetRequiredService<IPasswordService>();

        await context.Database.MigrateAsync();

        if (!await context.Departments.AnyAsync())
        {
            context.Departments.AddRange(

                new Department
                {
                    Name = "IT"
                },

                new Department
                {
                    Name = "HR"
                },

                new Department
                {
                    Name = "Finance"
                },

                new Department
                {
                    Name = "Sales"
                },

                new Department
                {
                    Name = "Marketing"
                }
            );

            await context.SaveChangesAsync();
        }

        if (!await context.ApplicationUsers
            .AnyAsync(x => x.Email == "admin@employee.com"))
        {
            var admin = new ApplicationUser
            {
                Name = "System Administrator",
                Email = "admin@employee.com",
                Role = "Admin"
            };

            admin.PasswordHash =
                passwordService.HashPassword(
                    admin,
                    "Admin@123");

            context.ApplicationUsers.Add(admin);

            await context.SaveChangesAsync();
        }
    }
}