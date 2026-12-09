namespace ProductManagement.Data;

/// <summary>Dữ liệu mẫu cho cửa hàng (tên nhà cung cấp và số điện thoại là dữ liệu giả lập).</summary>
public static class SampleData
{
    public const string Laptop = "Laptop";
    public const string Phone = "Điện thoại";
    public const string Accessory = "Phụ kiện";

    public const string SaoViet = "Sao Việt Distribution";
    public const string HoaBinh = "Hòa Bình Tech";
    public const string NamA = "Nam Á Supply";

    public static IReadOnlyList<string> Categories { get; } = [Laptop, Phone, Accessory];

    public static IReadOnlyList<SampleSupplier> Suppliers { get; } =
    [
        new(SaoViet, "0901 000 001"),
        new(HoaBinh, "0902 000 002"),
        new(NamA, "0903 000 003"),
    ];

    public static IReadOnlyList<SampleProduct> Products { get; } =
    [
        new("Laptop Dell Inspiron 15", 15_990_000m, 12, Laptop, SaoViet),
        new("Laptop ASUS Vivobook 14", 13_490_000m, 8, Laptop, HoaBinh),
        new("MacBook Air M3", 27_990_000m, 5, Laptop, SaoViet),
        new("iPhone 16", 22_990_000m, 10, Phone, NamA),
        new("Samsung Galaxy A55", 9_490_000m, 15, Phone, HoaBinh),
        new("Chuột Logitech M331", 390_000m, 40, Accessory, NamA),
        new("Bàn phím cơ Akko 3068", 1_290_000m, 0, Accessory, HoaBinh),
        new("Tai nghe Sony WH-1000XM5", 7_490_000m, 6, Accessory, SaoViet),
    ];
}

public sealed record SampleSupplier(string Name, string Phone);

public sealed record SampleProduct(string Name, decimal Price, int Quantity, string CategoryName, string SupplierName);
