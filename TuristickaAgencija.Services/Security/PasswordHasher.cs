using System.Security.Cryptography;

namespace TuristickaAgencija.Services.Security
{
    public static class PasswordHasher
    {
        private const int BrojIteracija = 210_000;
        private const int DuzinaHasha = 32;

        public static string GenerateSalt() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));

        public static string GenerateHash(string salt, string password)
        {
            var hash = Rfc2898DeriveBytes.Pbkdf2(
                password, Convert.FromBase64String(salt), BrojIteracija, HashAlgorithmName.SHA512, DuzinaHasha);
            return Convert.ToBase64String(hash);
        }

        public static bool Verify(string password, string salt, string hash)
        {
            if (string.IsNullOrEmpty(password) || string.IsNullOrEmpty(salt) || string.IsNullOrEmpty(hash))
            {
                return false;
            }

            return CryptographicOperations.FixedTimeEquals(
                Convert.FromBase64String(GenerateHash(salt, password)), Convert.FromBase64String(hash));
        }
    }
}
