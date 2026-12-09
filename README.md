# Product Management System · EF Core + SQL Server

[![CI](https://github.com/shawnjericson/product-management-system/actions/workflows/ci.yml/badge.svg)](https://github.com/shawnjericson/product-management-system/actions/workflows/ci.yml)

Ứng dụng console quản lý **danh mục**, **nhà cung cấp** và **sản phẩm**, viết bằng C# .NET 8, Entity Framework Core 8 và SQL Server.
Đây là bài **LAB E04: Product Management System với Entity Framework Core**, môn Developing Microsoft Azure Solutions.

| MSSV | Họ tên |
| --- | --- |
| Student1642507 | Đặng Lê Tuấn Anh |

## Chạy nhanh

Yêu cầu: .NET SDK 8.0.414 trở lên (đã ghim trong `global.json`) và SQL Server local (instance mặc định, đăng nhập Windows).

```powershell
dotnet run --project src/ProductManagement -- demo
```

```powershell
dotnet run --project src/ProductManagement
```

```powershell
dotnet test
```

| Lệnh | Việc làm |
| --- | --- |
| *(không tham số)* hoặc `menu` | Menu tương tác: thêm/xem danh mục, nhà cung cấp; CRUD sản phẩm; 5 truy vấn LINQ |
| `demo` | Chạy tự động toàn bộ Bài 1–3 và phần ràng buộc, in kết quả từng bước |
| `seed` | Chỉ thêm dữ liệu mẫu (chạy lại nhiều lần không bị nhân đôi) |
| `help` | In hướng dẫn |

Lần chạy đầu tiên, chương trình gọi `EnsureCreated()` để tạo database `ProductManagement_Student1642507` cùng ba bảng. Các lần sau chỉ kết nối.

Trên Visual Studio: mở `ProductManagement.sln`, chọn launch profile `menu` hoặc `demo` rồi nhấn F5.

Exit code: `0` thành công · `1` thao tác thất bại · `2` sai cú pháp lệnh · `3` không làm việc được với database · `130` bị hủy (Ctrl+C).

## Cấu hình

Connection string nằm trong [`src/ProductManagement/appsettings.json`](src/ProductManagement/appsettings.json), tên `ProductDb`:

```
Server=localhost;Database=ProductManagement_Student1642507;Trusted_Connection=True;TrustServerCertificate=True;
```

Máy dùng instance khác thì ghi đè bằng biến môi trường, không cần sửa code:

```powershell
$env:ConnectionStrings__ProductDb = "Server=.\SQLEXPRESS;Database=ProductManagement_Student1642507;Trusted_Connection=True;TrustServerCertificate=True;"
```

Xem câu SQL mà EF Core gửi xuống SQL Server (log ghi ra stderr, không lẫn với kết quả):

```powershell
${env:Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command} = "Information"
```

## Đối chiếu yêu cầu đề bài

### Bài 1 · Thiết lập EF Core

| Yêu cầu | Thực hiện |
| --- | --- |
| Kết nối SQL Server | `UseSqlServer` + connection string `ProductDb` trong [`ServiceRegistration`](src/ProductManagement/ServiceRegistration.cs) |
| Tạo model | [`Category`](src/ProductManagement/Models/Category.cs), [`Supplier`](src/ProductManagement/Models/Supplier.cs), [`Product`](src/ProductManagement/Models/Product.cs) đúng các thuộc tính đề cho; `Price` kiểu `decimal` |
| Tạo DbContext | [`AppDbContext`](src/ProductManagement/Data/AppDbContext.cs) với `DbSet` `Categories`, `Suppliers`, `Products` |
| Cấu hình quan hệ | Category 1–n Product, Supplier 1–n Product: FK `CategoryId`, `SupplierId` và navigation hai chiều, cấu hình trong [`ProductConfiguration`](src/ProductManagement/Data/Configurations/ProductConfiguration.cs) |
| `EnsureCreated()` | `db.Database.EnsureCreatedAsync()` trong [`CliApplication`](src/ProductManagement/Cli/CliApplication.cs), chạy trước mọi chức năng |

### Bài 2 · CRUD

| Yêu cầu | Menu | Service |
| --- | --- | --- |
| Thêm danh mục | 1 | [`CategoryService.CreateAsync`](src/ProductManagement/Services/CategoryService.cs) |
| Hiển thị danh mục | 2 | `CategoryService.GetAllAsync` |
| Thêm nhà cung cấp | 3 | [`SupplierService.CreateAsync`](src/ProductManagement/Services/SupplierService.cs) |
| Hiển thị nhà cung cấp | 4 | `SupplierService.GetAllAsync` |
| Thêm sản phẩm | 5 | [`ProductService.CreateAsync`](src/ProductManagement/Services/ProductService.cs) |
| Xem danh sách sản phẩm | 6, 7 | `ProductService.GetAllAsync`, `FindAsync` (kèm danh mục và nhà cung cấp) |
| Sửa sản phẩm | 8 | `ProductService.UpdateAsync`: nhấn Enter để giữ giá trị cũ |
| Xóa sản phẩm | 9 | `ProductService.DeleteAsync`: hỏi xác nhận trước khi xóa |

Sau mỗi lần sửa hoặc xóa, chương trình đọc lại từ database để xác nhận kết quả.

### Bài 3 · Truy vấn LINQ

Toàn bộ nằm trong [`ProductQueries`](src/ProductManagement/Services/ProductQueries.cs). Mọi truy vấn được EF Core dịch sang SQL và chạy trên SQL Server; không tải cả bảng về rồi lọc trong bộ nhớ.

| Yêu cầu | Menu | LINQ |
| --- | --- | --- |
| Tìm sản phẩm theo tên | 10 | `Where(p => EF.Functions.Like(p.Name, "%từ khóa%"))`, không phân biệt hoa thường; ký tự `%`, `_`, `[` trong từ khóa được escape |
| Lọc theo khoảng giá | 11 | `Where(p => p.Price >= min && p.Price <= max).OrderBy(p => p.Price)` |
| Sản phẩm kèm tên danh mục và nhà cung cấp | 12 | Query syntax: `from p in Products join c in Categories ... join s in Suppliers ... select new ProductView(...)` |
| Thống kê theo danh mục | 13 | `Categories.Select(c => new { c.Products.Count, Sum(Quantity), Sum(Price * Quantity) })` |
| Tổng giá trị hàng tồn kho | 14 | `Products.SumAsync(p => p.Price * p.Quantity)` |

SQL thực tế EF Core sinh ra cho truy vấn thống kê và tổng giá trị tồn kho:

```sql
SELECT [c].[Id], [c].[Name],
       (SELECT COUNT(*) FROM [Products] AS [p] WHERE [c].[Id] = [p].[CategoryId]),
       (SELECT COALESCE(SUM([p0].[Quantity]), 0) FROM [Products] AS [p0] WHERE [c].[Id] = [p0].[CategoryId]),
       (SELECT COALESCE(SUM([p1].[Price] * CAST([p1].[Quantity] AS decimal(18,2))), 0.0)
        FROM [Products] AS [p1] WHERE [c].[Id] = [p1].[CategoryId])
FROM [Categories] AS [c]
ORDER BY [c].[Id];

SELECT COALESCE(SUM([p].[Price] * CAST([p].[Quantity] AS decimal(18,2))), 0.0)
FROM [Products] AS [p];
```

### Ràng buộc

Mỗi ràng buộc được kiểm tra ở hai lớp: service báo lỗi rõ ràng bằng tiếng Việt trước khi ghi, và database tự chặn nếu có đường ghi khác bỏ qua service.

| Ràng buộc | Service ([`Rules`](src/ProductManagement/Services/Rules.cs), [`ProductService`](src/ProductManagement/Services/ProductService.cs)) | Database |
| --- | --- | --- |
| Price > 0 | "Giá sản phẩm phải lớn hơn 0." | `CK_Products_Price_Positive`: `CHECK ([Price] > 0)` |
| Quantity ≥ 0 | "Số lượng không được âm." | `CK_Products_Quantity_NonNegative`: `CHECK ([Quantity] >= 0)` |
| Danh mục phải tồn tại | "Danh mục Id = X không tồn tại." | `FK_Products_Categories_CategoryId` |
| Nhà cung cấp phải tồn tại | "Nhà cung cấp Id = X không tồn tại." | `FK_Products_Suppliers_SupplierId` |

Trong menu, nhập sai thì chương trình báo lỗi và hỏi lại ngay ô đó, không phải nhập lại từ đầu.

## Cấu trúc

```
├─ src/ProductManagement
│  ├─ Models/            Category, Supplier, Product (POCO, không phụ thuộc EF)
│  ├─ Data/              AppDbContext, SampleData
│  │  └─ Configurations/ Ánh xạ bảng bằng Fluent API (IEntityTypeConfiguration)
│  ├─ Services/          Nghiệp vụ, kiểm tra dữ liệu (Rules) và truy vấn LINQ (ProductQueries)
│  ├─ Cli/               Menu tương tác, chế độ demo, nhập/xuất console, vẽ bảng
│  ├─ ServiceRegistration.cs   Đăng ký DI và cấu hình EF Core
│  └─ Program.cs               Generic Host: config, logging, DI
├─ tests/ProductManagement.Tests  xUnit + SQLite in-memory
└─ .github/workflows/ci.yml        Build và test mỗi lần push
```

## Quyết định thiết kế

- **DbContext ngắn hạn qua `IDbContextFactory`.** Mỗi thao tác mở một context mới, đọc bằng `AsNoTracking()`. Nhờ vậy lần đọc lại sau khi sửa hoặc xóa thật sự truy vấn database, không trả về entity cũ trong change tracker.
- **Truy vấn trả về projection.** `ProductView` và `CategoryStatistic` chỉ lấy đúng cột cần hiển thị, không dùng `Include` để tải cả entity.
- **`Price` lưu `decimal(18,2)`.** Kiểu tiền tệ không dùng `float`/`double` để tránh sai số làm tròn. Phép nhân `Price × Quantity` và phép cộng đều chạy trên SQL Server.
- **Không xóa dây chuyền.** Hai FK cấu hình `Restrict` (SQL Server: `ON DELETE NO ACTION`), nên không thể xóa danh mục hoặc nhà cung cấp đang có sản phẩm.
- **Dữ liệu sạch ngay trong schema.** Tên danh mục và tên nhà cung cấp là duy nhất (unique index); mọi cột chuỗi có độ dài tối đa; số điện thoại lưu `varchar(20)`.
- **Sẵn sàng cho Azure SQL.** `EnableRetryOnFailure` tự thử lại khi gặp lỗi kết nối tạm thời; connection string đổi được qua biến môi trường.
- **Kết quả ra stdout, log và lỗi ra stderr**, kèm exit code. Lỗi nghiệp vụ trong menu chỉ báo lỗi rồi quay lại menu, không làm dừng chương trình.
- **Gõ được tiếng Việt có dấu** trong cửa sổ console Windows (đọc bằng UTF-16 khi nhập trực tiếp, UTF-8 khi nhập qua pipe).
- **`EnsureCreated` theo yêu cầu đề bài.** Hàm này chỉ tạo schema khi database chưa có bảng, không cập nhật schema cũ. Hệ thống production nên chuyển sang EF Core Migrations.

## Schema trên SQL Server

| Bảng | Cột | Kiểu | Ràng buộc |
| --- | --- | --- | --- |
| Categories | Id | int IDENTITY | `PK_Categories` |
| Categories | Name | nvarchar(100) NOT NULL | `IX_Categories_Name` (unique) |
| Suppliers | Id | int IDENTITY | `PK_Suppliers` |
| Suppliers | Name | nvarchar(150) NOT NULL | `IX_Suppliers_Name` (unique) |
| Suppliers | Phone | varchar(20) NOT NULL | |
| Products | Id | int IDENTITY | `PK_Products` |
| Products | Name | nvarchar(200) NOT NULL | |
| Products | Price | decimal(18,2) NOT NULL | `CK_Products_Price_Positive` |
| Products | Quantity | int NOT NULL | `CK_Products_Quantity_NonNegative` |
| Products | CategoryId | int NOT NULL | `FK_Products_Categories_CategoryId` → `Categories.Id`, ON DELETE NO ACTION |
| Products | SupplierId | int NOT NULL | `FK_Products_Suppliers_SupplierId` → `Suppliers.Id`, ON DELETE NO ACTION |

```mermaid
erDiagram
    Categories ||--o{ Products : "1 - n"
    Suppliers  ||--o{ Products : "1 - n"
    Categories {
        int Id PK
        nvarchar Name
    }
    Suppliers {
        int Id PK
        nvarchar Name
        varchar Phone
    }
    Products {
        int Id PK
        nvarchar Name
        decimal Price
        int Quantity
        int CategoryId FK
        int SupplierId FK
    }
```

Kiểm tra trực tiếp trong SSMS:

```sql
USE ProductManagement_Student1642507;

SELECT TABLE_NAME, COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, NUMERIC_PRECISION, NUMERIC_SCALE, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME IN ('Categories', 'Suppliers', 'Products')
ORDER BY TABLE_NAME, ORDINAL_POSITION;

SELECT name, definition FROM sys.check_constraints;
SELECT name, delete_referential_action_desc FROM sys.foreign_keys;
```

## Kết quả chạy

Menu tương tác:

```
Đã kết nối database 'ProductManagement_Student1642507'.

============ QUẢN LÝ SẢN PHẨM ============
 Danh mục
    1. Thêm danh mục
    2. Hiển thị danh mục
 Nhà cung cấp
    3. Thêm nhà cung cấp
    4. Hiển thị nhà cung cấp
 Sản phẩm
    5. Thêm sản phẩm
    6. Xem danh sách sản phẩm
    7. Xem chi tiết sản phẩm
    8. Sửa sản phẩm
    9. Xóa sản phẩm
 Truy vấn LINQ
   10. Tìm sản phẩm theo tên
   11. Lọc sản phẩm theo khoảng giá
   12. Sản phẩm kèm tên danh mục và nhà cung cấp
   13. Thống kê sản phẩm theo danh mục
   14. Tổng giá trị hàng tồn kho
 Khác
   15. Thêm dữ liệu mẫu
    0. Thoát
==========================================
Chọn chức năng:
```

`demo` trên database mới:

```
Đã tạo database 'ProductManagement_Student1642507' với các bảng Categories, Suppliers, Products.

── Bài 2 · Thêm dữ liệu mẫu ────────────────────────────────
Đã thêm 3 danh mục, 3 nhà cung cấp, 8 sản phẩm.

── Bài 2 · Hiển thị danh mục ───────────────────────────────
+----+--------------+
| Id | Tên danh mục |
+----+--------------+
|  1 | Laptop       |
|  2 | Điện thoại   |
|  3 | Phụ kiện     |
+----+--------------+
(3 dòng)

── Bài 2 · Hiển thị nhà cung cấp ───────────────────────────
+----+-----------------------+--------------+
| Id | Tên nhà cung cấp      | Điện thoại   |
+----+-----------------------+--------------+
|  1 | Sao Việt Distribution | 0901 000 001 |
|  2 | Hòa Bình Tech         | 0902 000 002 |
|  3 | Nam Á Supply          | 0903 000 003 |
+----+-----------------------+--------------+
(3 dòng)

── Bài 2 · Thêm, xem, sửa, xóa sản phẩm ────────────────────
✔ THÊM  · Id = 9
  Id           : 9
  Tên          : Sản phẩm demo CRUD
  Giá          : 10.000.000 ₫
  Số lượng     : 3
  Danh mục     : Laptop (Id = 1)
  Nhà cung cấp : Sao Việt Distribution (Id = 1)
  Thành tiền   : 30.000.000 ₫
✔ SỬA  · giá 10.000.000 → 9.500.000, số lượng 3 → 7, đổi nhà cung cấp. Đọc lại:
  Id           : 9
  Tên          : Sản phẩm demo CRUD
  Giá          : 9.500.000 ₫
  Số lượng     : 7
  Danh mục     : Laptop (Id = 1)
  Nhà cung cấp : Hòa Bình Tech (Id = 2)
  Thành tiền   : 66.500.000 ₫
✔ XÓA  · Id = 9 không còn trong database.

── Bài 2 · Danh sách sản phẩm ──────────────────────────────
+----+--------------------------+--------------+----------+
| Id | Tên sản phẩm             |          Giá | Số lượng |
+----+--------------------------+--------------+----------+
|  1 | Laptop Dell Inspiron 15  | 15.990.000 ₫ |       12 |
|  2 | Laptop ASUS Vivobook 14  | 13.490.000 ₫ |        8 |
|  3 | MacBook Air M3           | 27.990.000 ₫ |        5 |
|  4 | iPhone 16                | 22.990.000 ₫ |       10 |
|  5 | Samsung Galaxy A55       |  9.490.000 ₫ |       15 |
|  6 | Chuột Logitech M331      |    390.000 ₫ |       40 |
|  7 | Bàn phím cơ Akko 3068    |  1.290.000 ₫ |        0 |
|  8 | Tai nghe Sony WH-1000XM5 |  7.490.000 ₫ |        6 |
+----+--------------------------+--------------+----------+
(8 dòng)

── Bài 3 · Tìm sản phẩm theo tên: "laptop" ─────────────────
+----+-------------------------+--------------+----------+----------+-----------------------+
| Id | Tên sản phẩm            |          Giá | Số lượng | Danh mục | Nhà cung cấp          |
+----+-------------------------+--------------+----------+----------+-----------------------+
|  2 | Laptop ASUS Vivobook 14 | 13.490.000 ₫ |        8 | Laptop   | Hòa Bình Tech         |
|  1 | Laptop Dell Inspiron 15 | 15.990.000 ₫ |       12 | Laptop   | Sao Việt Distribution |
+----+-------------------------+--------------+----------+----------+-----------------------+
(2 dòng)

── Bài 3 · Lọc theo khoảng giá: 5.000.000 ₫ – 15.000.000 ₫ ─
+----+--------------------------+--------------+----------+------------+-----------------------+
| Id | Tên sản phẩm             |          Giá | Số lượng | Danh mục   | Nhà cung cấp          |
+----+--------------------------+--------------+----------+------------+-----------------------+
|  8 | Tai nghe Sony WH-1000XM5 |  7.490.000 ₫ |        6 | Phụ kiện   | Sao Việt Distribution |
|  5 | Samsung Galaxy A55       |  9.490.000 ₫ |       15 | Điện thoại | Hòa Bình Tech         |
|  2 | Laptop ASUS Vivobook 14  | 13.490.000 ₫ |        8 | Laptop     | Hòa Bình Tech         |
+----+--------------------------+--------------+----------+------------+-----------------------+
(3 dòng)

── Bài 3 · Sản phẩm kèm tên danh mục và nhà cung cấp ───────
+----+--------------------------+--------------+----------+------------+-----------------------+
| Id | Tên sản phẩm             |          Giá | Số lượng | Danh mục   | Nhà cung cấp          |
+----+--------------------------+--------------+----------+------------+-----------------------+
|  1 | Laptop Dell Inspiron 15  | 15.990.000 ₫ |       12 | Laptop     | Sao Việt Distribution |
|  2 | Laptop ASUS Vivobook 14  | 13.490.000 ₫ |        8 | Laptop     | Hòa Bình Tech         |
|  3 | MacBook Air M3           | 27.990.000 ₫ |        5 | Laptop     | Sao Việt Distribution |
|  4 | iPhone 16                | 22.990.000 ₫ |       10 | Điện thoại | Nam Á Supply          |
|  5 | Samsung Galaxy A55       |  9.490.000 ₫ |       15 | Điện thoại | Hòa Bình Tech         |
|  6 | Chuột Logitech M331      |    390.000 ₫ |       40 | Phụ kiện   | Nam Á Supply          |
|  7 | Bàn phím cơ Akko 3068    |  1.290.000 ₫ |        0 | Phụ kiện   | Hòa Bình Tech         |
|  8 | Tai nghe Sony WH-1000XM5 |  7.490.000 ₫ |        6 | Phụ kiện   | Sao Việt Distribution |
+----+--------------------------+--------------+----------+------------+-----------------------+
(8 dòng)

── Bài 3 · Thống kê sản phẩm theo danh mục ─────────────────
+------------+-------------+---------------+-----------------+
| Danh mục   | Số mặt hàng | Tổng số lượng | Giá trị tồn kho |
+------------+-------------+---------------+-----------------+
| Laptop     |           3 |            25 |   439.750.000 ₫ |
| Điện thoại |           2 |            25 |   372.250.000 ₫ |
| Phụ kiện   |           3 |            46 |    60.540.000 ₫ |
+------------+-------------+---------------+-----------------+
(3 dòng)

── Bài 3 · Tổng giá trị hàng tồn kho ───────────────────────
Σ (Giá × Số lượng) = 872.540.000 ₫

── Ràng buộc · Dữ liệu sai phải bị từ chối ─────────────────
  Giá = 0                  → bị từ chối: Giá sản phẩm phải lớn hơn 0.
  Số lượng = -1            → bị từ chối: Số lượng không được âm.
  Danh mục Id = 9999       → bị từ chối: Danh mục Id = 9999 không tồn tại.
  Nhà cung cấp Id = 9999   → bị từ chối: Nhà cung cấp Id = 9999 không tồn tại.

✔ Demo hoàn tất.
```

Kiểm tra lại tổng giá trị tồn kho bằng tay:

| Danh mục | Tính | Giá trị |
| --- | --- | --- |
| Laptop | 15.990.000×12 + 13.490.000×8 + 27.990.000×5 | 439.750.000 |
| Điện thoại | 22.990.000×10 + 9.490.000×15 | 372.250.000 |
| Phụ kiện | 390.000×40 + 1.290.000×0 + 7.490.000×6 | 60.540.000 |
| **Tổng** | | **872.540.000** |

## Kiểm thử

73 test xUnit. Phần lớn chạy trên SQLite in-memory: mỗi test một database sạch, không cần SQL Server.

| Nhóm | Nội dung |
| --- | --- |
| `CategorySupplierServiceTests` | Thêm và hiển thị danh mục, nhà cung cấp; chặn tên rỗng, tên trùng, số điện thoại sai |
| `ProductServiceTests` | CRUD sản phẩm đủ quan hệ; chặn giá ≤ 0, số lượng âm, danh mục hoặc nhà cung cấp không tồn tại; cho phép số lượng 0 |
| `ProductQueriesTests` | Năm truy vấn Bài 3 trên dữ liệu mẫu: tìm không phân biệt hoa thường, `%` và `_` được hiểu đúng nghĩa đen, lọc giá gồm cả hai biên, thống kê có cả danh mục chưa có sản phẩm, tổng tồn kho đúng 872.540.000; seed chạy lại không nhân đôi |
| `SchemaTests` | Script SQL Server sinh ra có `decimal(18,2)`, PK, hai FK không cascade, unique index, hai check constraint; database tự chặn giá 0 khi bỏ qua service |
| `RulesTests` | Kiểm tra số điện thoại; đọc giá tiền dạng `15990000`, `15.990.000`, `15,990,000` |
| `CliTests` | Chạy menu với đầu vào giả lập: nhập sai bị hỏi lại, lỗi nghiệp vụ không làm dừng chương trình, hết đầu vào thì thoát êm; chế độ `demo` chạy trọn vẹn |

SQLite không có kiểu `decimal`, nên riêng trong test, cột `Price` được lưu dạng `REAL` (xem [`TestDatabase`](tests/ProductManagement.Tests/TestDatabase.cs)). Chương trình thật trên SQL Server vẫn dùng `decimal(18,2)`, đã chạy và kiểm tra trên SQL Server 2025.

GitHub Actions build và chạy toàn bộ test ở mỗi lần push lên `main`.
