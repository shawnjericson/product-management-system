using System.Text.RegularExpressions;

namespace ProductManagement.Services;

/// <summary>
/// Quy tắc kiểm tra dữ liệu dùng chung cho service (ném lỗi) và màn hình nhập liệu (báo lỗi và hỏi lại).
/// Mỗi hàm trả về thông báo lỗi, hoặc <c>null</c> nếu hợp lệ.
/// </summary>
public static partial class Rules
{
    public static string? CheckName(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Tên không được để trống.";
        }

        return value.Trim().Length > maxLength ? $"Tên dài tối đa {maxLength} ký tự." : null;
    }

    public static string? CheckPhone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Số điện thoại không được để trống.";
        }

        return PhonePattern().IsMatch(value.Trim())
            ? null
            : "Số điện thoại chỉ gồm chữ số (có thể có dấu + ở đầu, khoảng trắng, dấu chấm hoặc gạch), từ 8 đến 15 chữ số.";
    }

    public static string? CheckPrice(decimal price) => price > 0 ? null : "Giá sản phẩm phải lớn hơn 0.";

    public static string? CheckQuantity(int quantity) => quantity >= 0 ? null : "Số lượng không được âm.";

    /// <summary>Ném <see cref="ArgumentException"/> nếu có lỗi.</summary>
    public static void Ensure(string? error, string paramName)
    {
        if (error is not null)
        {
            throw new ArgumentException(error, paramName);
        }
    }

    // +84 901 000 001, 0901.000.001, 028-3800-0000 ... : 8–15 chữ số
    [GeneratedRegex(@"^\+?(?:[ .\-]?\d){8,15}$", RegexOptions.CultureInvariant)]
    private static partial Regex PhonePattern();
}
