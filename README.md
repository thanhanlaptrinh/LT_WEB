# Lá & Nụ — Cửa Hàng Hoa Tươi Nghệ Thuật (Fresh Flower Studio)

> **Môn học:** Lập Trình Web / Đồ án chuyên ngành ASP.NET Core MVC  
> **Nhóm thực hiện:** Nhóm 7 (Thành, Vinh, Vọng)  
> **Giảng viên hướng dẫn:** ThS. Trần Văn Hùng  
> **Nền tảng công nghệ:** ASP.NET Core MVC 8.0, Entity Framework Core 8.0, ASP.NET Core Identity, SQLite (WAL mode).

---

## 1. Giới thiệu Dự án

**Lá & Nụ** là ứng dụng web thương mại điện tử chuyên cung cấp hoa tươi nghệ thuật, hỗ trợ đặt hoa theo yêu cầu và giao tận nơi. Dự án được xây dựng theo kiến trúc Model-View-Controller (MVC) chuẩn của Microsoft, chú trọng bảo mật phân quyền đa vai trò, tính toàn vẹn dữ liệu và trải nghiệm người dùng mượt mà.

---

## 2. Công nghệ & Thư viện Sử dụng

- **Framework:** .NET 8.0 (C# 12) — ASP.NET Core Web App (Model-View-Controller).
- **ORM & Database:** Entity Framework Core 8.0 với provider SQLite (`Microsoft.EntityFrameworkCore.Sqlite`).
- **Bảo mật & Phân quyền:** ASP.NET Core Identity (`IdentityDbContext`), cơ chế Cookie Authentication và bảo vệ form tự động với `AutoValidateAntiforgeryToken`.
- **Giao diện Frontend:** Razor Views (.cshtml), ViewComponents, Bootstrap 5 (CSS & Bundle JS nội bộ không phụ thuộc CDN), Vanilla JS và bộ font DejaVu Sans nhúng cục bộ.
- **Xử lý tiền tệ:** `ValueConverter<decimal, long>` lưu trữ số tiền dưới dạng số nguyên (VND × 100) để triệt tiêu hoàn toàn sai số làm tròn số thực.

---

## 3. Danh sách Tài khoản Mẫu & Phân quyền (Từ DbSeeder)

Dữ liệu tài khoản và vai trò được tự động khởi tạo khi ứng dụng khởi chạy lần đầu (`DbSeeder.SeedAsync`):

| Vai trò (Role) | Email đăng nhập | Mật khẩu | Quyền hạn & Chức năng |
|---|---|---|---|
| **Admin / Manager** | `admin@lanu.vn` | `Admin@123` | Toàn quyền: Quản lý danh mục (CRUD), Quản lý sản phẩm & tồn kho, Xử lý đơn hàng, Thống kê doanh thu, Quản lý tài khoản & phân quyền. |
| **Nhân viên** | `nhanvien1@lanu.vn`<br/>`nhanvien2@lanu.vn` | `Staff@123` | Vận hành tiệm: Xem/cập nhật đơn hàng (Pending -> Shipping -> Completed), Quản lý danh mục, kiểm tra và điều chỉnh tồn kho. |
| **Khách hàng** | `khach1@lanu.vn`<br/>`khach2@lanu.vn` | `Customer@123` | Xem giỏ hoa, đặt hàng trực tuyến, theo dõi đơn hàng của tôi (`/Orders/MyOrders`), viết đánh giá sản phẩm. |

---

## 4. Các Tính Năng Đã Hoàn Thiện (Tiêu chí ~8 điểm)

### A. Quản lý danh mục — CRUD Quản trị (`/AdminCategories`)
- Danh sách danh mục hoa kèm thống kê số lượng sản phẩm đang liên kết.
- Thêm mới danh mục: Kiểm tra bắt buộc tên, slug; validation chống trùng tên/slug ở server.
- Chỉnh sửa danh mục: Cập nhật thông tin, thay đổi trạng thái kích hoạt.
- **Bảo vệ toàn vẹn dữ liệu:** Không cho phép xóa cứng danh mục nếu đang có sản phẩm tham chiếu; tự động chuyển sang trạng thái ẨN (`IsActive = false`) để bảo toàn lịch sử đơn hàng.

### B. Khuyến mãi — Nghiệp vụ giảm giá thực tế & Tính giá Server
- Cấu hình phần trăm giảm giá (`DiscountPercent` từ 1% đến 90%) và khoảng thời gian hiệu lực (`DiscountStartUtc`, `DiscountEndUtc`) trực tiếp trên sản phẩm.
- **Tự động hết hạn:** Sử dụng logic truy vấn thời gian thực (`IsDiscountActive`), tự động ngưng áp dụng khi quá hạn mà không cần tác vụ nền (cron job).
- **Tính giá ở Server:** Khi khách đặt hàng (`OrdersController.Checkout`), server tự tính `EffectivePrice`. Khách không thể can thiệp giá từ browser. Giá được chốt cố định vào `ShopOrderItem.UnitPrice`, đảm bảo khi chương trình khuyến mãi kết thúc, các đơn hàng cũ không bị thay đổi giá.
- **Nâng cấp CSDL an toàn:** Bổ sung các cột mới qua `SqliteSchemaUpgrade` mà không xóa hay reset database đã có dữ liệu.

### C. Thống kê doanh thu cơ bản (`/AdminReports`)
- Bộ lọc linh hoạt theo khoảng ngày (Từ ngày — Đến ngày) hoặc chọn nhanh 7 ngày / 30 ngày qua.
- **Định nghĩa doanh thu chuẩn:** Doanh thu thực tế (`TotalRevenue`) **chỉ tính từ các đơn hàng đã hoàn tất (`Completed`)**; loại trừ hoàn toàn các đơn bị hủy (`Cancelled`) hoặc đang chờ xử lý.
- Bảng phân bổ theo từng trạng thái đơn hàng và bảng diễn biến doanh thu theo ngày.
- Bảng Top 5 mẫu hoa bán chạy nhất trong kỳ.

### D. Hai ViewComponent thực tế
1. **`FeaturedProductsViewComponent`:** Truy vấn top mẫu hoa nổi bật từ CSDL và render độc lập tại Trang chủ (`/`).
2. **`CategoryNavViewComponent`:** Hiển thị thanh danh mục hoa động kèm số lượng sản phẩm thực tế từ server tại trang Bộ sưu tập mới (`/Home/New`).

### E. Kiểm thử & Logging
- Ghi nhận nhật ký qua `ILogger<T>` cho mọi thao tác quan trọng (tạo/sửa/ẩn danh mục, cấu hình khuyến mãi, đặt hàng, cập nhật trạng thái đơn).
- Kế hoạch và ma trận kiểm thử chi tiết tại [`TESTPLAN.md`](file:///TESTPLAN.md).
- Lệnh kiểm thử tự động nội bộ: `dotnet run --no-build -- --verify-logic` hoặc endpoint `/test/verify-logic`.

---

## 5. Hướng Dẫn Cài Đặt & Khởi Chạy

### Yêu cầu môi trường:
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) trở lên.
- Không yêu cầu cài đặt SQL Server hay cấu hình kết nối ngoài; CSDL SQLite tự động khởi tạo tại `App_Data/FlowerShop.db`.

### Các bước chạy:
1. Mở cửa sổ dòng lệnh (Terminal / PowerShell) tại thư mục chứa file `LTW09.csproj`.
2. Khôi phục packages và build dự án:
   ```powershell
   dotnet restore
   dotnet build
   ```
3. Chạy ứng dụng web:
   ```powershell
   dotnet run --urls http://localhost:5080
   ```
4. Mở trình duyệt và truy cập: **`http://localhost:5080`**.

---

## 6. Cấu Trúc Thư Mục Chính

```
LT_WEB-main/
├── Controllers/            # Bộ điều khiển MVC (Home, Products, Orders, Admin...)
│   ├── AdminCategoriesController.cs # Quản lý danh mục (CRUD)
│   ├── AdminProductsController.cs   # Quản lý hoa & khuyến mãi
│   ├── AdminOrdersController.cs     # Xử lý đơn hàng & hoàn kho
│   ├── AdminReportsController.cs    # Báo cáo thống kê doanh thu
│   └── OrdersController.cs          # Đặt hàng & tính giá khuyến mãi server
├── Data/                   # DbContext, Seeder dữ liệu mẫu, Nâng cấp SQLite
│   ├── FlowerShopDbContext.cs
│   ├── DbSeeder.cs
│   └── SqliteSchemaUpgrade.cs
├── Models/                 # Thực thể CSDL (Category, Product, ShopOrder...)
├── ViewComponents/         # Các ViewComponent tái sử dụng
│   ├── FeaturedProductsViewComponent.cs
│   └── CategoryNavViewComponent.cs
├── ViewModels/             # Models cho Form và Báo cáo
│   ├── CategoryFormViewModel.cs
│   ├── ProductFormViewModel.cs
│   └── RevenueReportViewModel.cs
├── Views/                  # Giao diện Razor Views
│   ├── AdminCategories/    # Màn hình CRUD danh mục
│   ├── AdminReports/       # Màn hình thống kê doanh thu
│   ├── Shared/Components/  # Giao diện cho các ViewComponent
│   └── ...
├── ARCHITECTURE.md         # Sơ đồ kiến trúc Mermaid & ERD
├── TESTPLAN.md             # Kế hoạch & Kết quả kiểm thử thực tế
├── PERFORMANCE.md          # Phân tích index & Hướng dẫn đo hiệu năng
├── TASKS.md                # Bảng phân công công việc nhóm
├── MEETING_NOTES.md        # Mẫu biên bản họp nhóm
└── PEER_REVIEW.md          # Mẫu đánh giá chéo giữa các thành viên
```
