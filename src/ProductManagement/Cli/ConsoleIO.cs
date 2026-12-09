using System.Globalization;
using System.Text.RegularExpressions;

namespace ProductManagement.Cli;

/// <summary>
/// Đọc/ghi console qua <see cref="TextReader"/>/<see cref="TextWriter"/> để dễ kiểm thử và chạy bằng pipe.
/// Các hàm Read* hỏi lại cho đến khi nhập hợp lệ; validator trả về thông báo lỗi hoặc <c>null</c>.
/// </summary>
public sealed partial class ConsoleIO(TextReader input, TextWriter output, TextWriter error)
{
    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    public static string Money(decimal amount) => amount.ToString("N0", Vietnamese) + " ₫";

    public static string Number(int value) => value.ToString("N0", Vietnamese);

    public void WriteLine(string text = "") => output.WriteLine(text);

    public void Heading(string title)
    {
        output.WriteLine();
        output.WriteLine($"── {title} ".PadRight(60, '─'));
    }

    public void Success(string message) => output.WriteLine($"✔ {message}");

    public void Error(string message) => error.WriteLine($"✘ {message}");

    public string ReadLine(string prompt)
    {
        output.Write(prompt);
        output.Flush();
        string? line = input.ReadLine();
        if (line is null)
        {
            output.WriteLine();
            throw new InputEndedException();
        }

        return line;
    }

    public string ReadText(string label, Func<string, string?> validate, string? current = null)
    {
        ArgumentNullException.ThrowIfNull(validate);

        while (true)
        {
            string raw = ReadLine(Label(label, current)).Trim();
            if (raw.Length == 0 && current is not null)
            {
                return current;
            }

            if (validate(raw) is { } problem)
            {
                Error(problem);
                continue;
            }

            return raw;
        }
    }

    public int ReadInt(string label, Func<int, string?>? validate = null, int? current = null)
    {
        while (true)
        {
            string raw = ReadLine(Label(label, current?.ToString(CultureInfo.InvariantCulture))).Trim();
            if (raw.Length == 0 && current is { } kept)
            {
                return kept;
            }

            if (!int.TryParse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int value))
            {
                Error("Vui lòng nhập một số nguyên.");
                continue;
            }

            if (validate?.Invoke(value) is { } problem)
            {
                Error(problem);
                continue;
            }

            return value;
        }
    }

    public decimal ReadMoney(string label, Func<decimal, string?>? validate = null, decimal? current = null)
    {
        while (true)
        {
            string raw = ReadLine(Label(label, current is { } c ? Money(c) : null)).Trim();
            if (raw.Length == 0 && current is { } kept)
            {
                return kept;
            }

            if (!TryParseMoney(raw, out decimal value))
            {
                Error("Vui lòng nhập số tiền, ví dụ 15990000 hoặc 15.990.000.");
                continue;
            }

            if (validate?.Invoke(value) is { } problem)
            {
                Error(problem);
                continue;
            }

            return value;
        }
    }

    public bool Confirm(string question)
    {
        while (true)
        {
            string answer = ReadLine($"{question} (y/n): ").Trim();
            if (answer.Equals("y", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (answer.Equals("n", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            Error("Vui lòng nhập y hoặc n.");
        }
    }

    /// <summary>
    /// Chấp nhận "15990000", "15990000.5", "15.990.000" hoặc "15,990,000"
    /// (dấu chấm/phẩy chỉ được hiểu là phân cách hàng nghìn khi tách đúng nhóm 3 chữ số).
    /// </summary>
    internal static bool TryParseMoney(string text, out decimal value)
    {
        string compact = text.Replace(" ", string.Empty, StringComparison.Ordinal)
                             .Replace("_", string.Empty, StringComparison.Ordinal);

        if (GroupedThousands().IsMatch(compact))
        {
            compact = compact.Replace(".", string.Empty, StringComparison.Ordinal)
                             .Replace(",", string.Empty, StringComparison.Ordinal);
        }

        return decimal.TryParse(compact, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
    }

    private static string Label(string label, string? current)
        => current is null ? $"{label}: " : $"{label} [Enter để giữ: {current}]: ";

    [GeneratedRegex(@"^\d{1,3}(?:([.,])\d{3})(?:\1\d{3})*$", RegexOptions.CultureInvariant)]
    private static partial Regex GroupedThousands();
}
