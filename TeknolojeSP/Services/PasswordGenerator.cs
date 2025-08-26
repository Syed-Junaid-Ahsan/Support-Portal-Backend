using System;
using System.Text;

namespace TeknolojeSP.Services
{
    public interface IPasswordGenerator
    {
        string GeneratePassword(int length = 10);
    }
    public class PasswordGenerator : IPasswordGenerator
    {
        public string GeneratePassword(int length = 10)
        {
            const string validChars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890!@#$%^&*";
            var password = new StringBuilder();
            var random = new Random();

            for (int i = 0; i < length; i++)
            {
                int index = random.Next(validChars.Length);
                password.Append(validChars[index]);
            }

            return password.ToString();
        }
    }
}
