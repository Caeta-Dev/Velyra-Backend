using System;

namespace Velyra.Shared.Validation;

public static class CpfValidator
{
    public static bool IsValid(string cpf)
    {
        if (string.IsNullOrWhiteSpace(cpf))
            return false;

        // Limpar caracteres não numéricos
        var cleanCpf = new string(cpf.Where(char.IsDigit).ToArray());

        if (cleanCpf.Length != 11)
            return false;

        // Eliminar CPFs conhecidos inválidos com todos os dígitos iguais
        if (new string(cleanCpf[0], 11) == cleanCpf)
            return false;

        // Calcular dígito verificador 1
        var tempCpf = cleanCpf.Substring(0, 9);
        var sum = 0;
        var multipliers1 = new int[9] { 10, 9, 8, 7, 6, 5, 4, 3, 2 };

        for (int i = 0; i < 9; i++)
            sum += int.Parse(tempCpf[i].ToString()) * multipliers1[i];

        var remainder = sum % 11;
        var digit1 = remainder < 2 ? 0 : 11 - remainder;

        tempCpf += digit1;

        // Calcular dígito verificador 2
        sum = 0;
        var multipliers2 = new int[10] { 11, 10, 9, 8, 7, 6, 5, 4, 3, 2 };

        for (int i = 0; i < 10; i++)
            sum += int.Parse(tempCpf[i].ToString()) * multipliers2[i];

        remainder = sum % 11;
        var digit2 = remainder < 2 ? 0 : 11 - remainder;

        return cleanCpf.EndsWith(digit1.ToString() + digit2.ToString());
    }
}
