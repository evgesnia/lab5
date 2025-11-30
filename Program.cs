using ImGuiNET;
using System.Numerics;
using System.Text;

partial class Program
{
    public string inputMessage = "";
    public string outputMessage = "";
    public string name = "";
    public int input_p = 0;
    public int input_q = 0;
    private int last_n, last_e, last_d;

    private readonly Encryptor encryptor = new Encryptor();
    private readonly Decryptor decryptor = new Decryptor();

    protected override void Render()
    {
        ImGui.Begin("RSA");
        if (ImGui.Button("Закрыть")) Close();
        ImGui.SameLine();

        if (ImGui.Button("Зашифровать"))
        {
            try
            {
                var (n, e, d) = Key.NewKey(input_p, input_q);
                last_n = n; last_e = e; last_d = d;
                outputMessage = encryptor.Execute(inputMessage, new BigInteger(n), new BigInteger(e));
                name = "Зашифрованное сообщение:";
            }
            catch (Exception ex)
            {
                outputMessage = "Ошибка: " + ex.Message;
                name = "";
            }
        }
        ImGui.SameLine();
        if (ImGui.Button("Расшифровать"))
        {
            if (last_n == 0)
            {
                outputMessage = "Нет сохранённого ключа для расшифровки";
                name = "";
            }
            else
            {
                try
                {
                    outputMessage = decryptor.Execute(outputMessage, new BigInteger(last_n), new BigInteger(last_d));
                    name = "Расшифрованное сообщение:";
                }
                catch (Exception ex)
                {
                    outputMessage = "Ошибка: " + ex.Message;
                    name = "";
                }
            }
        }

        ImGui.InputInt("Введите первое простое число-p", ref input_p, 1, 1000);
        ImGui.InputInt("Введите второе простое число-q", ref input_q, 1, 1000);
        ImGui.PushItemWidth(-1);

        ImGui.Text("Введите сообщение");
        ImGui.InputTextMultiline("##input", ref inputMessage, 8192, new System.Numerics.Vector2(-1, 120),
            ImGuiInputTextFlags.AllowTabInput);
        ImGui.PopItemWidth();
        ImGui.Text($"{name}");

        ImGui.PushItemWidth(-1);
        var flags = ImGuiInputTextFlags.ReadOnly;
        ImGui.InputTextMultiline("##output", ref outputMessage, 16384, new System.Numerics.Vector2(-1, 120), flags);
        ImGui.PopItemWidth();

        if (ImGui.Button("Копировать результат"))
        {
            ImGui.SetClipboardText(outputMessage ?? "");
        }
        ImGui.End();
    }
}

public class Key
{
    public static (int n, int e, int d) NewKey(int p, int q)
    {
        if (p <= 1 || q <= 1) throw new ArgumentException("p и q должны быть простыми > 1");
        if (p == q) throw new ArgumentException("p и q не должны быть равны");
        int n = p * q;
        int phi = (p - 1) * (q - 1);
        int e = ChooseE(phi);
        bool ok = ExtendedGcd(e, phi, out int x, out int y, out int gcd);
        if (!ok || gcd != 1) throw new Exception("Не удалось найти обратный элемент для e");
        int d = x % phi;
        if (d < 0) d += phi;
        return (n, e, d);
    }

    static int ChooseE(int phi)
    {
        int[] candidates = new[] { 65537, 17, 3, 5, 7 };
        foreach (var c in candidates)
        {
            if (c < phi && NOD(c, phi) == 1) return c;
        }
        for (int e = 3; e < phi; e += 2)
        {
            if (NOD(e, phi) == 1) return e;
        }
        throw new Exception("Не удалось подобрать e");
    }

    static int NOD(int a, int b)
    {
        a = Math.Abs(a);
        b = Math.Abs(b);
        while (b != 0)
        {
            int t = a % b;
            a = b;
            b = t;
        }
        return a;
    }

    static bool ExtendedGcd(int a, int b, out int x, out int y, out int gcd)
    {
        x = 0; y = 0;
        int old_r = a, r = b;
        int old_s = 1, s = 0;
        int old_t = 0, t = 1;
        while (r != 0)
        {
            int q = old_r / r;
            int temp;

            temp = old_r - q * r;
            old_r = r;
            r = temp;

            temp = old_s - q * s;
            old_s = s;
            s = temp;

            temp = old_t - q * t;
            old_t = t;
            t = temp;
        }
        gcd = old_r;
        x = old_s;
        y = old_t;
        return true;
    }
}

public class Encryptor
{
    readonly char[] characters = new char[] {
        '#','а','б','в','г','д','е','ё','ж','з','и','й','к','л','м','н','о','п','р',
        'с','т','у','ф','х','ц','ч','ш','щ','ь','ы','ъ','э','ю','я',
        ' ',
        '1','2','3','4','5','6','7','8','9','0'
    };
    public string Execute(string messageString, BigInteger n, BigInteger e)
    {
        if (string.IsNullOrEmpty(messageString)) return string.Empty;
        messageString = messageString.ToLowerInvariant();
        var parts = new List<string>();

        for (int i = 0; i < messageString.Length; i++)
        {
            char c = messageString[i];
            int index = Array.IndexOf(characters, c);
            if (index < 0)
            {
                index = 0;
            }
            BigInteger m = new BigInteger(index);
            if (m >= n)
            {
                throw new ArgumentException($"Модуль n слишком мал: индекс символа {index} >= n ({n}). Увеличьте p и q.");
            }

            BigInteger cipher = BigInteger.ModPow(m, e, n);
            parts.Add(cipher.ToString());
        }
        return string.Join(" ", parts);
    }
}

public class Decryptor
{
     readonly char[] characters = new char[] {
        '#','а','б','в','г','д','е','ё','ж','з','и','й','к','л','м','н','о','п','р',
        'с','т','у','ф','х','ц','ч','ш','щ','ь','ы','ъ','э','ю','я',
        ' ',
        '1','2','3','4','5','6','7','8','9','0'
    };
   public string Execute(string cipherString, BigInteger n, BigInteger d)
    {
        if (string.IsNullOrEmpty(cipherString)) return string.Empty;
        var parts = cipherString.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var sb = new StringBuilder();
        foreach (var part in parts)
        {
            if (!BigInteger.TryParse(part, out BigInteger c))
            {
                continue;
            }
            if (c < 0 || c >= n)
            {
                sb.Append('?');
                continue;
            }
            BigInteger m = BigInteger.ModPow(c, d, n);

            if (m < 0 || m > int.MaxValue)
            {
                sb.Append('?');
                continue;
            }

            int index = (int)m;
            if (index >= 0 && index < characters.Length)
                sb.Append(characters[index]);
            else
                sb.Append('?');
        }
        return sb.ToString();
    }
}