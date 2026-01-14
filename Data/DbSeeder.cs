using Microsoft.AspNetCore.Identity;
using ProMessaging.Models;

namespace ProMessaging.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAsync(
            IServiceProvider services,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            // Roller 
            string[] roles = { "Admin", "Member" };
            foreach (var r in roles)
            {
                if (!await roleManager.RoleExistsAsync(r))
                    await roleManager.CreateAsync(new IdentityRole(r));
            }

            // Örnek kullanıcılar
            await EnsureUser(userManager, "admin@admin.com", "Admin123!", "Admin", "Admin");
            await EnsureUser(userManager, "cancan@cancan.com", "Can123!", "Can Can", "Member");
            await EnsureUser(userManager, "ata@ata.com", "Ata123!", "Ata Ata", "Member");
        }

        private static async Task EnsureUser(
            UserManager<ApplicationUser> userManager,
            string email,
            string password,
            string fullName,
            string role)
        {
            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName,
                    EmailConfirmed = true
                };

                var create = await userManager.CreateAsync(user, password);
                if (!create.Succeeded)
                {
                    var msg = string.Join(" | ", create.Errors.Select(e => e.Description));
                    throw new Exception($"Seed user create failed ({email}): {msg}");
                }
            }

            if (!await userManager.IsInRoleAsync(user, role))
                await userManager.AddToRoleAsync(user, role);
        }
    }
}