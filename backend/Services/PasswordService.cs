
using Microsoft.AspNetCore.Identity;

namespace FreelancingPlatformAPI.Services
{
    public class PasswordService
    {
        private readonly PasswordHasher<object> _hasher = new();

        public string HashPassword(string password)
        {
            return _hasher.HashPassword(new object(), password);
        }

        public bool VerifyPassword(string hashedPassword, string password)
        {
            var result = _hasher.VerifyHashedPassword(
                new object(),
                hashedPassword,
                password
            );

            return result != PasswordVerificationResult.Failed;
        }
    }
}
