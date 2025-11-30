/*using ImGuiNET;
using System;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

partial class Program
{
    public string inputMessage = "";
    public string outputMessage = "";
    public string name = "";
    public int input_p_bits = 16;
    public int input_q_bits = 16;
    private BigInteger last_n = 0, last_e = 0, last_d = 0;

    protected override void Render()
    {
        ImGui.Begin("RSA");

        if (ImGui.Button("Закрыть")) Close();
        ImGui.SameLine();

        if (ImGui.Button("Генерировать ключи"))
        {
            var key = Key.GenerateKeys(Math.Max(8, input_p_bits));
            last_n = key.N; last_e = key.E; last_d = key.D;
            outputMessage = $"Ключи сгенерированы. n = {last_n}";
            name = "Ключи:";
        }
        ImGui.SameLine();

        if (ImGui.Button("Зашифровать"))
        {
            if (last_n == 0)
            {
                outputMessage = "Сначала сгенерируйте ключи.";
            }
            else
            {
                try
                {
                    BigInteger cipher = Encryptor.EncryptString(inputMessage, last_e, last_n);
                    outputMessage = cipher.ToString(); // показываем число
                    name = "Зашифрованное (число):";
                }
                catch (Exception ex)
                {
                    outputMessage = "Ошибка: " + ex.Message;
                }
            }
        }
        ImGui.SameLine();

        if (ImGui.Button("Расшифровать"))
        {
            if (last_n == 0)
            {
                outputMessage = "Сначала сгенерируйте ключи.";
            }
            else
            {
                try
                {
                    // ожидаем, что outputMessage содержит число-шифртекст
                    if (!BigInteger.TryParse(outputMessage, out BigInteger cipher))
                    {
                        outputMessage = "Для расшифровки в поле вывода должен быть числовой шифртекст.";
                    }
                    else
                    {
                        string plain = Decryptor.DecryptToString(cipher, last_d, last_n);
                        outputMessage = plain;
                        name = "Расшифрованное сообщение:";
                    }
                }
                catch (Exception ex)
                {
                    outputMessage = "Ошибка: " + ex.Message;
                }
            }
        }

        ImGui.SliderInt("Биты p (min 8)", ref input_p_bits, 8, 256);
        ImGui.SliderInt("Биты q (min 8)", ref input_q_bits, 8, 256);

        ImGui.Text("Введите сообщение:");
        ImGui.InputTextMultiline("##input", ref inputMessage, 8192, new System.Numerics.Vector2(-1, 120),
            ImGuiInputTextFlags.AllowTabInput);

        ImGui.Text($"{name}");

        ImGui.InputTextMultiline("##output", ref outputMessage, 16384, new System.Numerics.Vector2(-1, 120),
            ImGuiInputTextFlags.ReadOnly);

        if (ImGui.Button("Копировать результат"))
        {
            ImGui.SetClipboardText(outputMessage ?? "");
        }

        ImGui.End();
    }
}

public class Key
{
    public BigInteger P, Q, N, Phi, E, D;

    public static Key GenerateKeys(int bitsPerPrime)
    {
        if (bitsPerPrime < 8) bitsPerPrime = 8;
        BigInteger p = GeneratePrime(bitsPerPrime);
        BigInteger q;
        do
        {
            q = GeneratePrime(bitsPerPrime);
        } while (q == p);

        BigInteger n = p * q;
        BigInteger phi = (p - 1) * (q - 1);

        BigInteger e = 65537;
        if (Gcd(e, phi) != 1)
        {
            // подобрать простое e
            e = 3;
            while (Gcd(e, phi) != 1) e += 2;
        }

        BigInteger d = ModInverse(e, phi);

        return new Key { P = p, Q = q, N = n, Phi = phi, E = e, D = d };
    }

    private static BigInteger GeneratePrime(int bits)
    {
        if (bits < 2) throw new ArgumentException("bits >= 2");
        var rng = RandomNumberGenerator.Create();
        int bytes = (bits + 7) / 8;
        while (true)
        {
            byte[] data = new byte[bytes];
            rng.GetBytes(data);
            // установить старший бит
            int highestBitIndex = (bits - 1) % 8;
            data[bytes - 1] |= (byte)(1 << highestBitIndex);
            // сделать нечетным
            data[0] |= 1;

            // добавить нулевой байт, чтобы BigInteger был положительным
            byte[] tmp = data.Concat(new byte[] { 0 }).ToArray();
            BigInteger candidate = new BigInteger(tmp);
            if (candidate < 2) continue;
            if (IsProbablePrime(candidate, 20)) return candidate;
        }
    }

    private static bool IsProbablePrime(BigInteger value, int witnesses = 10)
    {
        if (value < 2) return false;
        if (value % 2 == 0) return value == 2;

        BigInteger d = value - 1;
        int s = 0;
        while (d % 2 == 0)
        {
            d /= 2;
            s++;
        }

        var rng = RandomNumberGenerator.Create();
        int byteLen = value.GetByteCount();
        byte[] buffer = new byte[byteLen + 1];

        for (int i = 0; i < witnesses; i++)
        {
            BigInteger a;
            do
            {
                rng.GetBytes(buffer);
                a = new BigInteger(buffer.Concat(new byte[] { 0 }).ToArray());
            } while (a < 2 || a >= value - 2);

            BigInteger x = BigInteger.ModPow(a, d, value);
            if (x == 1 || x == value - 1) continue;

            bool composite = true;
            for (int r = 1; r < s; r++)
            {
                x = BigInteger.ModPow(x, 2, value);
                if (x == value - 1)
                {
                    composite = false;
                    break;
                }
            }
            if (composite) return false;
        }
        return true;
    }

    private static BigInteger Gcd(BigInteger a, BigInteger b)
    {
        while (b != 0)
        {
            BigInteger t = b;
            b = a % b;
            a = t;
        }
        return a;
    }

    private static BigInteger ModInverse(BigInteger a, BigInteger m)
    {
        BigInteger m0 = m;
        BigInteger x0 = 0, x1 = 1;
        if (m == 1) return 0;
        while (a > 1)
        {
            BigInteger q = a / m;
            BigInteger t = m;
            m = a % m; a = t;
            t = x0;
            x0 = x1 - q * x0;
            x1 = t;
        }
        if (x1 < 0) x1 += m0;
        return x1;
    }
}

public static class Encryptor
{
    public static BigInteger StringToInteger(string message)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(message);
        byte[] withZero = bytes.Concat(new byte[] { 0 }).ToArray();
        return new BigInteger(withZero);
    }

    public static BigInteger EncryptString(string message, BigInteger e, BigInteger n)
    {
        BigInteger m = StringToInteger(message);
        if (m >= n) throw new ArgumentException("Сообщение слишком длинное для данного модуля n.");
        return BigInteger.ModPow(m, e, n);
    }
}

public static class Decryptor
{
    public static string IntegerToString(BigInteger value)
    {
        byte[] bytes = value.ToByteArray();
        // убрать дополнительный нулевой байт в конце, если есть
        if (bytes.Length > 0 && bytes[bytes.Length - 1] == 0)
            bytes = bytes.Take(bytes.Length - 1).ToArray();
        return Encoding.UTF8.GetString(bytes);
    }

    public static string DecryptToString(BigInteger cipher, BigInteger d, BigInteger n)
    {
        BigInteger plain = BigInteger.ModPow(cipher, d, n);
        return IntegerToString(plain);
    }
}*/