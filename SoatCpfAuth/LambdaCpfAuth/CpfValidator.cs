using System.Text.RegularExpressions;

namespace LambdaCpfAuth
{
    public static class CpfValidator
    {
        public static string Normalize(string cpf) =>
            Regex.Replace(cpf ?? string.Empty, "[^0-9]", "");

        public static bool IsValid(string cpf)
        {
            cpf = Normalize(cpf);
            if (cpf.Length != 11) return false;
            if (new string(cpf[0], 11) == cpf) return false;

            int[] mult1 = { 10, 9, 8, 7, 6, 5, 4, 3, 2 };
            int[] mult2 = { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2 };

            string temp = cpf[..9];
            int sum = 0;
            for (int i = 0; i < 9; i++) sum += (temp[i]-'0') * mult1[i];
            int resto = sum % 11;
            int dig1 = resto < 2 ? 0 : 11 - resto;

            temp += dig1;
            sum = 0;
            for (int i = 0; i < 10; i++) sum += (temp[i]-'0') * mult2[i];
            resto = sum % 11;
            int dig2 = resto < 2 ? 0 : 11 - resto;

            return cpf.EndsWith($"{dig1}{dig2}");
        }
    }
}
