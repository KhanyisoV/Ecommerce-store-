using Ecom.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace Ecom.Data
{
    public static class DatabaseSeeder
    {
        public static async Task SeedDatabase(ApplicationDbContext context, IConfiguration configuration)
        {
            // Ensure database is created
            await context.Database.MigrateAsync();

            // Check if admin already exists
            if (await context.Users.AnyAsync(u => u.Email == "admin@ecom.com"))
            {
                return; // Admin already exists
            }

            // Create only the default admin user from configuration
            var adminEmail = configuration["DefaultAdmin:Email"] ?? "admin@ecom.com";
            var adminPassword = configuration["DefaultAdmin:Password"] ?? "Admin123!";
            var adminFirstName = configuration["DefaultAdmin:FirstName"] ?? "Admin";
            var adminLastName = configuration["DefaultAdmin:LastName"] ?? "User";

            var adminUser = CreateUser(adminEmail, adminPassword, adminFirstName, adminLastName, "admin");

            await context.Users.AddAsync(adminUser);
            await context.SaveChangesAsync();
        }

        private static User CreateUser(string email, string password, string firstName, string lastName, string role)
        {
            byte[] salt = GenerateSalt();
            byte[] hash = HashPassword(password, salt);

            return new User
            {
                Email = email,
                PasswordHash = hash,
                PasswordSalt = salt,
                FirstName = firstName,
                LastName = lastName,
                Role = role,
                CreatedAt = DateTime.UtcNow
            };
        }

        private static byte[] GenerateSalt()
        {
            byte[] salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }
            return salt;
        }

        private static byte[] HashPassword(string password, byte[] salt)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 10000, HashAlgorithmName.SHA256))
            {
                return pbkdf2.GetBytes(32);
            }
        }
    }
}