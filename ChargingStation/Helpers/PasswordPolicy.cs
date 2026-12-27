using System.Security.Cryptography;

namespace ChargingStation.Helpers
{
    // Password rules: at least 8 characters with a letter, a digit and a symbol
    public static class PasswordPolicy
    {
        public const int MinLength = 8;
        // BCrypt only reads the first 72 bytes, and huge passwords waste server time
        public const int MaxLength = 72;
        public const string Message = "كلمة المرور لازم تكون من 8 لـ 72 حرف، وفيها حرف ورقم ورمز (مثل @ أو #)";

        // Returns the error message, or null if the password is valid
        public static string? Validate(string? password)
        {
            if (string.IsNullOrEmpty(password)
                || password.Length < MinLength
                || password.Length > MaxLength
                || !password.Any(char.IsLetter)
                || !password.Any(char.IsDigit)
                || password.All(char.IsLetterOrDigit))
                return Message;
            return null;
        }

        // Secure random temporary password that meets the rules (for accounts created by someone else)
        public static string GenerateTemporary(int length = 10)
        {
            const string letters = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz";
            const string digits = "23456789";
            const string symbols = "@#$%&*!";
            const string all = letters + digits + symbols;

            var chars = new char[length];
            chars[0] = letters[RandomNumberGenerator.GetInt32(letters.Length)];
            chars[1] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
            chars[2] = symbols[RandomNumberGenerator.GetInt32(symbols.Length)];
            for (int i = 3; i < length; i++)
                chars[i] = all[RandomNumberGenerator.GetInt32(all.Length)];

            RandomNumberGenerator.Shuffle(chars.AsSpan());
            return new string(chars);
        }
    }
}
