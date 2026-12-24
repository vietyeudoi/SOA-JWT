# SOA-JWT

## 1. Giới thiệu

**SOA-JWT** là project minh họa xây dựng hệ thống xác thực người dùng bằng **REST API** và **JWT (JSON Web Token)** trên nền tảng ASP.NET Core.

Project thực hiện các chức năng chính:

- Đăng nhập bằng `UserName` và `Password`.
- Kiểm tra tài khoản trong SQL Server.
- Sinh JWT Token sau khi đăng nhập thành công.
- Xác thực JWT Token bằng ASP.NET Core Authentication.
- Bảo vệ API bằng `[Authorize]`.
- Quản lý sản phẩm (CRUD) thông qua RESTful API có xác thực JWT.
- Quản lý đơn hàng (Order Management) là **service độc lập** trên cổng riêng và database riêng, có kiểm tra tồn kho qua Product service.
- Báo cáo (Reporting) là **service độc lập** thống kê doanh thu, chi phí, lợi nhuận, hàng bán được theo sản phẩm và đơn hàng.
- Kết nối quy trình mua hàng hoàn chỉnh (đăng nhập → chọn sản phẩm → tạo đơn → thêm `order_items` → cập nhật tồn kho → cập nhật trạng thái đơn → tạo & xem báo cáo) và kiểm thử bằng Postman collection.
- Kiểm tra API bằng Swagger và Postman.
- Có thể kết nối với Angular Frontend.

---

## 2. Công nghệ sử dụng

### Backend

- C#
- ASP.NET Core Web API
- .NET 9
- Entity Framework Core
- SQL Server
- JWT Bearer Authentication
- Swagger / OpenAPI

### Frontend

- Angular
- TypeScript
- HttpClient
- HTTP Interceptor

### Công cụ

- Visual Studio
- SQL Server / SQL Server Management Studio
- Swagger UI
- Postman
- Git / GitHub

---

## 3. Cấu trúc thư mục

```text
SOA-JWT/
├── Controllers/
│   ├── AuthController.cs          # API kiểm tra xác thực
│   ├── HelloController.cs         # API Hello World (protected)
│   ├── LoginController.cs         # API đăng nhập
│   └── ProductsController.cs      # API quản lý sản phẩm (CRUD)
├── Data/
│   └── AppDbContext.cs            # EF Core DbContext
├── Models/
│   ├── User.cs                    # Model người dùng
│   └── Product.cs                 # Model sản phẩm
├── Services/
│   └── JwtService.cs              # Dịch vụ sinh JWT
├── SOA.OrderService/              # Bài thực hành 4 — Order service độc lập
│   ├── Controllers/
│   │   ├── OrdersController.cs    # API quản lý đơn hàng
│   │   └── OrderItemsController.cs# API chi tiết đơn hàng
│   ├── Data/
│   │   └── OrderDbContext.cs      # DbContext cho database SOA_Orders
│   ├── Models/
│   │   ├── Order.cs               # Model đơn hàng
│   │   └── OrderItem.cs           # Model chi tiết đơn hàng
│   ├── Services/
│   │   └── ProductServiceClient.cs# Gọi Product service kiểm tra tồn kho
│   ├── Properties/
│   │   └── launchSettings.json    # Cổng 5132
│   ├── database_setup.sql         # Script khởi tạo database SOA_Orders
│   ├── SOA.OrderService.http      # Ví dụ request HTTP
│   ├── appsettings.json           # Connection string & JWT
│   └── Program.cs                 # Cấu hình Order service
├── SOA.ReportService/             # Bài thực hành 5 — Reporting service độc lập
│   ├── Controllers/
│   │   └── ReportsController.cs   # API báo cáo sản phẩm & đơn hàng
│   ├── Data/
│   │   └── ReportDbContext.cs     # DbContext cho database SOA_Reports
│   ├── Models/
│   │   ├── OrderReport.cs         # Model báo cáo đơn hàng
│   │   └── ProductReport.cs       # Model báo cáo sản phẩm
│   ├── Services/
│   │   ├── OrderServiceClient.cs  # Gọi Order service lấy dữ liệu đơn
│   │   └── ProductServiceClient.cs# Gọi Product service lấy dữ liệu sản phẩm
│   ├── Properties/
│   │   └── launchSettings.json    # Cổng 5133
│   ├── database_setup.sql         # Script khởi tạo database SOA_Reports
│   ├── SOA.ReportService.http     # Ví dụ request HTTP
│   ├── appsettings.json           # Connection string, JWT & service URLs
│   └── Program.cs                 # Cấu hình Reporting service
├── SOA-Workflow.postman_collection.json # Postman collection kiểm thử quy trình (BTH6)
├── database_setup.sql             # Script khởi tạo database SOA (Auth + Product)
├── SOA.slnx                       # Solution gồm 3 project
├── Program.cs                     # Cấu hình service Auth + Product
└── appsettings.json               # Cấu hình connection string & JWT
```

---

## 4. Database

Project sử dụng **SQL Server** với database:

```text
SOA
```

### Bảng Users

| Trường | Kiểu dữ liệu | Mô tả |
|---|---|---|
| `IdUser` | INT (PK) | Khóa chính |
| `UserName` | VARCHAR(50) | Tên đăng nhập |
| `Password` | VARCHAR(100) | Mật khẩu |
| `Token` | VARCHAR(500) | JWT Token |

### Bảng Products *(Bài thực hành 3)*

| Trường | Kiểu dữ liệu | Mô tả |
|---|---|---|
| `Id` | INT (PK, IDENTITY) | ID duy nhất của sản phẩm |
| `Name` | NVARCHAR(255) | Tên sản phẩm |
| `Description` | NVARCHAR(MAX) | Mô tả sản phẩm |
| `Price` | DECIMAL(10, 2) | Giá sản phẩm |
| `Quantity` | INT | Số lượng sản phẩm trong kho |
| `CreatedAt` | DATETIME2 | Ngày sản phẩm được tạo |
| `UpdatedAt` | DATETIME2 | Ngày sản phẩm được cập nhật lần cuối |

#### Khởi tạo Database

Chạy file **`database_setup.sql`** trong SQL Server Management Studio — script sẽ tự động:
- Tạo database `SOA` (nếu chưa có)
- Tạo bảng `Users` + dữ liệu mẫu
- Tạo bảng `Products` + dữ liệu mẫu
- Không bị lỗi nếu chạy lại (có `IF NOT EXISTS`)

```sql
-- Chỉ cần chạy lệnh này:
-- File: database_setup.sql
```

> Xem chi tiết trong file [`database_setup.sql`](database_setup.sql).

### Database `SOA_Orders` *(Bài thực hành 4 — Order Management)*

Order service dùng **database riêng** `SOA_Orders` (tách khỏi database `SOA` của Auth + Product service).

#### Bảng `orders`

| Trường | Kiểu dữ liệu | Mô tả |
|---|---|---|
| `id` | INT (PK, IDENTITY) | ID duy nhất của đơn hàng |
| `customer_name` | NVARCHAR(255) | Tên khách hàng |
| `customer_email` | NVARCHAR(255) | Email khách hàng |
| `total_amount` | DECIMAL(18, 2) | Tổng số tiền của đơn hàng |
| `status` | VARCHAR(50) | Trạng thái: `pending`, `completed`, `cancelled` |
| `created_at` | DATETIME2 | Ngày tạo đơn hàng |
| `updated_at` | DATETIME2 | Ngày cập nhật lần cuối |

#### Bảng `order_items`

| Trường | Kiểu dữ liệu | Mô tả |
|---|---|---|
| `id` | INT (PK, IDENTITY) | ID duy nhất của chi tiết đơn hàng |
| `order_id` | INT (FK → `orders.id`) | ID đơn hàng |
| `product_id` | INT | ID sản phẩm (tham chiếu Product service) |
| `product_name` | NVARCHAR(255) | Tên sản phẩm tại thời điểm đặt hàng |
| `quantity` | INT | Số lượng sản phẩm trong đơn hàng |
| `unit_price` | DECIMAL(18, 2) | Giá sản phẩm tại thời điểm đặt hàng |
| `total_price` | DECIMAL(18, 2) | Tổng giá trị (`quantity * unit_price`) |

> **Lưu ý:** Đề bài ghi `DECIMAL(10, 2)` cho các cột tiền tệ; project dùng `DECIMAL(18, 2)` để tránh tràn số vì giá sản phẩm tính bằng VND khá lớn (ví dụ 3 sản phẩm 45.000.000đ đã vượt giới hạn của `DECIMAL(10, 2)`).

Khởi tạo database Order:

```text
Chạy file: SOA.OrderService/database_setup.sql
```

Script tạo database `SOA_Orders`, hai bảng `orders`, `order_items` (khóa ngoại `ON DELETE CASCADE`) và dữ liệu mẫu.

### Database `SOA_Reports` *(Bài thực hành 5 — Reporting)*

Reporting service dùng **database riêng** `SOA_Reports` (tách khỏi `SOA` và `SOA_Orders`).

#### Bảng `orders_reports`

| Trường | Kiểu dữ liệu | Mô tả |
|---|---|---|
| `id` | INT (PK, IDENTITY) | ID báo cáo đơn hàng |
| `order_id` | INT | ID đơn hàng (tham chiếu Order service) |
| `total_revenue` | DECIMAL(18, 2) | Tổng doanh thu của đơn hàng |
| `total_cost` | DECIMAL(18, 2) | Tổng chi phí nhập sản phẩm trong đơn hàng |
| `total_profit` | DECIMAL(18, 2) | Tổng lợi nhuận (`total_revenue - total_cost`) |

#### Bảng `product_reports`

| Trường | Kiểu dữ liệu | Mô tả |
|---|---|---|
| `id` | INT (PK, IDENTITY) | ID báo cáo sản phẩm |
| `order_report_id` | INT (FK → `orders_reports.id`) | ID báo cáo đơn hàng liên kết |
| `product_id` | INT | ID sản phẩm (tham chiếu Product service) |
| `total_sold` | INT | Tổng số lượng sản phẩm đã bán |
| `revenue` | DECIMAL(18, 2) | Doanh thu từ sản phẩm |
| `cost` | DECIMAL(18, 2) | Chi phí nhập sản phẩm |
| `profit` | DECIMAL(18, 2) | Lợi nhuận (`revenue - cost`) |

Khởi tạo database Report:

```text
Chạy file: SOA.ReportService/database_setup.sql
```

Script tạo database `SOA_Reports`, hai bảng `orders_reports`, `product_reports` (khóa ngoại `ON DELETE CASCADE`) và dữ liệu mẫu.

### Tài khoản test

```text
Username: admin
Password: 123456
```

---

## 5. Cấu hình project

Trong `appsettings.json`, cần cấu hình:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=SOA;Trusted_Connection=True;TrustServerCertificate=True;"
  },

  "Jwt": {
    "Key": "YOUR_SECRET_KEY",
    "Issuer": "SOA",
    "Audience": "SOA"
  }
}
```

> Không nên đưa JWT secret hoặc thông tin database thật lên GitHub. Với project thực tế nên sử dụng User Secrets hoặc Environment Variables.

---

## 6. JWT Authentication

JWT được sử dụng để xác thực người dùng sau khi đăng nhập.

Luồng xác thực:

```text
Client
   │
   │ Username + Password
   ▼
Login API
   │
   │ Kiểm tra tài khoản
   ▼
SQL Server
   │
   │ Đúng
   ▼
JwtService
   │
   │ Sinh JWT
   ▼
Client nhận Token
   │
   │ Authorization: Bearer <Token>
   ▼
Authentication Middleware
   │
   │ Kiểm tra Token
   ▼
Protected API
```

---

## 7. Danh sách API

### 7.1 Auth API

| Method | Endpoint | Mô tả | Yêu cầu JWT |
|---|---|---|---|
| `POST` | `/login` | Đăng nhập, nhận JWT token | ❌ |
| `GET` | `/auth` | Kiểm tra xác thực | ✅ |
| `GET` | `/hello` | Hello World | ✅ |

### 7.2 Product API *(Bài thực hành 3)*

| Method | Endpoint | Mô tả | Yêu cầu JWT |
|---|---|---|---|
| `GET` | `/products` | Lấy danh sách tất cả sản phẩm | ✅ |
| `GET` | `/products/{id}` | Lấy thông tin chi tiết 1 sản phẩm | ✅ |
| `POST` | `/products` | Thêm sản phẩm mới | ✅ |
| `PUT` | `/products/{id}` | Cập nhật thông tin sản phẩm | ✅ |
| `DELETE` | `/products/{id}` | Xóa sản phẩm | ✅ |

### 7.3 Order API *(Bài thực hành 4 — Order Management Service)*

Service chạy trên cổng riêng: **`http://localhost:5132`**, database riêng: **`SOA_Orders`**.

| Method | Endpoint | Mô tả | Yêu cầu JWT |
|---|---|---|---|
| `GET` | `/orders` | Lấy danh sách tất cả đơn hàng | ✅ |
| `GET` | `/orders/{id}` | Lấy thông tin chi tiết một đơn hàng | ✅ |
| `POST` | `/orders` | Tạo đơn hàng mới (kiểm tra tồn kho) | ✅ |
| `PUT` | `/orders/{id}` | Cập nhật trạng thái đơn hàng | ✅ |
| `DELETE` | `/orders/{id}` | Xóa một đơn hàng | ✅ |
| `GET` | `/order_items` | Lấy danh sách tất cả mặt hàng trong đơn hàng | ✅ |
| `GET` | `/order_items/{id}` | Lấy thông tin chi tiết một mặt hàng | ✅ |
| `POST` | `/order_items` | Tạo mặt hàng mới trong đơn hàng | ✅ |
| `PUT` | `/order_items/{id}` | Cập nhật mặt hàng | ✅ |
| `DELETE` | `/order_items/{id}` | Xóa một mặt hàng trong đơn hàng | ✅ |

### 7.4 Reporting API *(Bài thực hành 5 — Reporting Service)*

Service chạy trên cổng riêng: **`http://localhost:5133`**, database riêng: **`SOA_Reports`**.

| Method | Endpoint | Mô tả | Yêu cầu JWT |
|---|---|---|---|
| `GET` | `/reports/products` | Lấy danh sách tất cả báo cáo theo sản phẩm | ✅ |
| `GET` | `/reports/products/{id}` | Lấy chi tiết báo cáo của một sản phẩm | ✅ |
| `GET` | `/reports/orders` | Lấy danh sách tất cả báo cáo theo đơn hàng | ✅ |
| `GET` | `/reports/orders/{id}` | Lấy chi tiết báo cáo của một đơn hàng | ✅ |
| `POST` | `/reports/products` | Tạo báo cáo sản phẩm từ dữ liệu Product + Order service | ✅ |
| `POST` | `/reports/orders` | Tạo báo cáo đơn hàng từ dữ liệu Order service | ✅ |
| `DELETE` | `/reports/products/{id}` | Xóa báo cáo sản phẩm | ✅ |
| `DELETE` | `/reports/orders/{id}` | Xóa báo cáo đơn hàng | ✅ |

---

## 8. Hướng dẫn sử dụng API sản phẩm

> **Lưu ý:** Tất cả API sản phẩm đều yêu cầu JWT Bearer Token trong header.

### GET /products — Lấy danh sách sản phẩm

```http
GET /products
Authorization: Bearer <JWT_TOKEN>
```

Kết quả:

```json
[
  {
    "id": 1,
    "name": "Laptop Dell",
    "description": "Laptop Dell XPS 15",
    "price": 25000000.00,
    "quantity": 10,
    "createdAt": "2026-10-18T08:00:00Z",
    "updatedAt": "2026-10-18T08:00:00Z"
  }
]
```

### GET /products/{id} — Lấy chi tiết sản phẩm

```http
GET /products/1
Authorization: Bearer <JWT_TOKEN>
```

### POST /products — Thêm sản phẩm

```http
POST /products
Authorization: Bearer <JWT_TOKEN>
Content-Type: application/json

{
  "name": "Laptop Dell",
  "description": "Laptop Dell XPS 15",
  "price": 25000000,
  "quantity": 10
}
```

Kết quả: `201 Created`

### PUT /products/{id} — Cập nhật sản phẩm

```http
PUT /products/1
Authorization: Bearer <JWT_TOKEN>
Content-Type: application/json

{
  "name": "Laptop Dell XPS",
  "description": "Laptop Dell XPS 15 Updated",
  "price": 27000000,
  "quantity": 8
}
```

Kết quả: `200 OK`

### DELETE /products/{id} — Xóa sản phẩm

```http
DELETE /products/1
Authorization: Bearer <JWT_TOKEN>
```

Kết quả:

```json
{
  "message": "Đã xóa sản phẩm id = 1 thành công"
}
```

---

## 9. Chạy project

### Bước 1: Clone project

```bash
git clone https://github.com/vietyeudoi/SOA-JWT.git
cd SOA-JWT
```

### Bước 2: Mở project

Mở solution bằng Visual Studio.

### Bước 3: Chuẩn bị Database

Đảm bảo SQL Server đang chạy và database `SOA` đã tồn tại với các bảng:

- `Users`
- `Products`

> Chạy file **`database_setup.sql`** để tạo toàn bộ database và dữ liệu mẫu.

### Bước 4: Kiểm tra cấu hình

Mở `appsettings.json` và kiểm tra `ConnectionStrings` và `Jwt`.

### Bước 5: Chạy project

```text
F5  hoặc  Ctrl + F5
```

---

## 10. Swagger

Sau khi chạy project, mở Swagger:

```text
https://localhost:7081/swagger/index.html
```

> Port có thể khác tùy cấu hình trong project.

### Sử dụng JWT trên Swagger

1. Gọi `POST /login` để lấy token.
2. Copy JWT Token.
3. Nhấn **Authorize 🔒**.
4. Nhập: `Bearer <JWT_TOKEN>`
5. Nhấn **Authorize**.
6. Gọi các API sản phẩm.

---

## 11. HTTP Status Code

| Status | Ý nghĩa |
|---|---|
| `200 OK` | Request thành công |
| `201 Created` | Tạo tài nguyên thành công |
| `400 Bad Request` | Dữ liệu request không hợp lệ |
| `401 Unauthorized` | Chưa xác thực hoặc JWT không hợp lệ |
| `403 Forbidden` | Không có quyền truy cập |
| `404 Not Found` | Không tìm thấy tài nguyên |
| `500 Internal Server Error` | Lỗi phía server |

---

## 12. Kiến trúc tổng quan

```text
                 CLIENT
        ┌─────────────────────┐
        │ Swagger / Postman   │
        │ Angular             │
        └──────────┬──────────┘
                   │
                   ▼
          ┌─────────────────┐
          │ ASP.NET Core API│
          └────────┬────────┘
                   │
        ┌──────────┼──────────┐
        ▼          ▼          ▼
   Controller  Middleware   Service
        │          │          │
        │      JWT Validate    │
        └──────────┼──────────┘
                   │
                   ▼
             Entity Framework
                   │
                   ▼
              SQL Server
             ┌──────────┐
             │  Users   │
             │ Products │
             └──────────┘
```

---

## 13. Bảo mật

Project hiện tại phục vụ mục đích học tập và sử dụng tài khoản test đơn giản.

Trong hệ thống thực tế nên:

- Hash password bằng BCrypt, Argon2 hoặc PBKDF2.
- Không lưu password dạng plaintext.
- Không commit JWT secret lên GitHub.
- Sử dụng HTTPS.
- Sử dụng Secret Manager hoặc Environment Variables.
- Thiết lập thời gian hết hạn cho JWT.
- Sử dụng Role/Claim để phân quyền.

---

## 14. Kết quả đạt được

### Bài thực hành 2 — JWT Authentication

- [x] Xây dựng REST API bằng ASP.NET Core.
- [x] Kết nối SQL Server bằng Entity Framework Core.
- [x] Đăng nhập bằng username/password.
- [x] Sinh JWT Token.
- [x] Xác thực JWT bằng Middleware.
- [x] Bảo vệ API bằng `[Authorize]`.
- [x] Kiểm tra API bằng Swagger và Postman.

### Bài thực hành 3 — Product Management Service

- [x] Xây dựng Model `Product` với đầy đủ các trường.
- [x] Tạo bảng `Products` trong SQL Server.
- [x] `GET /products` — Lấy danh sách sản phẩm.
- [x] `GET /products/{id}` — Lấy chi tiết sản phẩm.
- [x] `POST /products` — Thêm sản phẩm mới.
- [x] `PUT /products/{id}` — Cập nhật sản phẩm.
- [x] `DELETE /products/{id}` — Xóa sản phẩm.
- [x] Tất cả API sản phẩm được bảo vệ bằng JWT.

### Bài thực hành 4 — Order Management Service (SOA)

- [x] Tạo project service độc lập `SOA.OrderService` chạy trên cổng riêng `5132`.
- [x] Tạo database riêng `SOA_Orders` với bảng `orders` và `order_items`.
- [x] `GET /orders` — Lấy danh sách đơn hàng (kèm chi tiết).
- [x] `GET /orders/{id}` — Lấy chi tiết một đơn hàng.
- [x] `POST /orders` — Tạo đơn hàng mới, kiểm tra tồn kho qua Product service.
- [x] `PUT /orders/{id}` — Cập nhật trạng thái đơn hàng (`pending`, `completed`, `cancelled`).
- [x] `DELETE /orders/{id}` — Xóa đơn hàng (xóa cascade `order_items`).
- [x] `GET /order_items`, `GET /order_items/{id}` — Xem danh sách / chi tiết mặt hàng.
- [x] `POST /order_items`, `PUT /order_items/{id}`, `DELETE /order_items/{id}` — CRUD mặt hàng, tự tính lại tổng tiền đơn hàng.
- [x] Xác thực bằng JWT do service ở Bài thực hành 2 phát hành.
- [x] Kiểm tra API bằng Swagger, file `.http` và Postman.

### Bài thực hành 5 — Reporting Service (SOA)

- [x] Tạo project service độc lập `SOA.ReportService` chạy trên cổng riêng `5133`.
- [x] Tạo database riêng `SOA_Reports` với bảng `orders_reports` và `product_reports`.
- [x] `GET /reports/products`, `GET /reports/products/{id}` — Xem báo cáo sản phẩm.
- [x] `GET /reports/orders`, `GET /reports/orders/{id}` — Xem báo cáo đơn hàng.
- [x] `POST /reports/orders` — Tạo báo cáo đơn hàng từ dữ liệu Order service, tính doanh thu/chi phí/lợi nhuận.
- [x] `POST /reports/products` — Tạo báo cáo sản phẩm từ dữ liệu Product service + Order service.
- [x] `DELETE /reports/products/{id}`, `DELETE /reports/orders/{id}` — Xóa báo cáo (cascade báo cáo sản phẩm).
- [x] Xác thực bằng JWT do service ở Bài thực hành 2 phát hành.
- [x] Kiểm tra API bằng Swagger, file `.http` và Postman.

### Bài thực hành 6 — Kết nối quy trình và kiểm thử các dịch vụ

- [x] Tạo Postman collection `SOA-Workflow.postman_collection.json` kiểm thử toàn bộ quy trình mua hàng qua 13 request có assertions.
- [x] Đăng nhập lấy JWT từ service Auth+Product (`5131`), gọi `GET /products`, `GET /products/{id}`.
- [x] `POST /orders` cho phép tạo đơn trước với `items: []`, sau đó thêm sản phẩm bằng `POST /order_items`.
- [x] `PUT /products/{id}` hỗ trợ cập nhật một phần (ví dụ chỉ gửi `{"quantity": ...}`) và validate số lượng âm.
- [x] `PUT /orders/{id}` cập nhật trạng thái đơn hàng (`completed`) và giữ đúng tổng tiền.
- [x] `POST /reports/orders`, `POST /reports/products` hỗ trợ alias `cost` (theo mô tả BTH6) bên cạnh `costPrice`, giữ tương thích BTH5.
- [x] `GET /reports/orders`, `GET /reports/orders/{id}`, `GET /reports/products`, `GET /reports/products/{id}` xem báo cáo vừa tạo.
- [x] Kiểm thử thực tế thành công với 3 service chạy độc lập (cổng `5131`, `5132`, `5133`).

---

## 15. Bài thực hành 4 — Order Management Service (SOA)

### Kiến trúc

```text
                    ┌──────────────────────────────┐
                    │   SOA (Auth + Product)       │
                    │   http://localhost:5131      │
                    │   Database: SOA              │
                    │   - POST /login              │
                    │   - GET  /products/{id}      │
                    └──────────┬───────────────────┘
                               │ JWT token + kiểm tra tồn kho
                               │ (gọi HTTP kèm Bearer token)
                    ┌──────────▼───────────────────┐
                    │   SOA.OrderService           │
                    │   http://localhost:5132      │
                    │   Database: SOA_Orders       │
                    │   - /orders                  │
                    │   - /order_items             │
                    └──────────────────────────────┘
```

- Order service hoạt động **độc lập** trên cổng `5132` và database `SOA_Orders`.
- Token JWT vẫn do `POST /login` của service ở Bài thực hành 2 cấp; Order service xác thực token bằng cùng `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience`.
- Khi tạo/cập nhật sản phẩm trong đơn hàng, Order service gọi `GET /products/{id}` của Product service (forward header `Authorization`) để kiểm tra sản phẩm tồn tại và đủ số lượng tồn kho.
- Nếu sản phẩm không tồn tại hoặc không đủ tồn kho → `400 Bad Request`; nếu không kết nối được Product service → `503 Service Unavailable`.

### Cấu hình

`SOA.OrderService/appsettings.json`:

```json
{
  "Urls": "http://localhost:5132",
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=SOA_Orders;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "Jwt": {
    "Key": "SOA_JWT_SECRET_KEY_12345678901234567890",
    "Issuer": "SOA",
    "Audience": "SOA"
  },
  "ProductService": {
    "BaseUrl": "http://localhost:5131"
  }
}
```

### Chạy hai service

1. Chạy script database cho cả hai service:

```text
database_setup.sql
SOA.OrderService/database_setup.sql
```

2. Chạy service Auth + Product (cổng `5131`):

```bash
dotnet run --project SOA.csproj --launch-profile http
```

3. Chạy Order service (cổng `5132`):

```bash
dotnet run --project SOA.OrderService/SOA.OrderService.csproj --launch-profile http
```

4. Swagger:

```text
http://localhost:5131/swagger/index.html   # Auth + Product service
http://localhost:5132/swagger/index.html   # Order service
```

### Ví dụ sử dụng

**Bước 1 — Lấy JWT token từ service xác thực (Bài thực hành 2):**

```http
POST http://localhost:5131/login
Content-Type: application/json

{
  "userName": "admin",
  "password": "123456"
}
```

**Bước 2 — Tạo đơn hàng mới (kiểm tra tồn kho):**

```http
POST http://localhost:5132/orders
Authorization: Bearer <JWT_TOKEN>
Content-Type: application/json

{
  "customerName": "Nguyễn Văn C",
  "customerEmail": "nguyenvanc@example.com",
  "items": [
    { "productId": 1, "quantity": 1 },
    { "productId": 5, "quantity": 2 }
  ]
}
```

Kết quả `201 Created`:

```json
{
  "id": 4,
  "customerName": "Nguyễn Văn C",
  "customerEmail": "nguyenvanc@example.com",
  "totalAmount": 38000000.00,
  "status": "pending",
  "createdAt": "2026-12-24T08:30:35Z",
  "updatedAt": "2026-12-24T08:30:35Z",
  "orderItems": [
    {
      "id": 5,
      "orderId": 4,
      "productId": 1,
      "productName": "Laptop Dell XPS 15",
      "quantity": 1,
      "unitPrice": 25000000.00,
      "totalPrice": 25000000.00
    },
    {
      "id": 6,
      "orderId": 4,
      "productId": 5,
      "productName": "Tai nghe Sony WH-1000",
      "quantity": 2,
      "unitPrice": 6500000.00,
      "totalPrice": 13000000.00
    }
  ]
}
```

> `productName`, `unitPrice` được lấy từ Product service tại thời điểm đặt hàng; `totalAmount` được tính tự động từ các `order_items`.

**Bước 3 — Cập nhật trạng thái đơn hàng:**

```http
PUT http://localhost:5132/orders/4
Authorization: Bearer <JWT_TOKEN>
Content-Type: application/json

{
  "status": "completed"
}
```

Trạng thái hợp lệ: `pending`, `completed`, `cancelled`.

**Bước 4 — CRUD mặt hàng trong đơn hàng:**

```http
GET    http://localhost:5132/order_items
GET    http://localhost:5132/order_items/{id}
POST   http://localhost:5132/order_items
PUT    http://localhost:5132/order_items/{id}
DELETE http://localhost:5132/order_items/{id}
Authorization: Bearer <JWT_TOKEN>
```

Ví dụ thêm mặt hàng:

```http
POST http://localhost:5132/order_items
Authorization: Bearer <JWT_TOKEN>
Content-Type: application/json

{
  "orderId": 2,
  "productId": 3,
  "quantity": 1
}
```

Khi thêm/cập nhật/xóa `order_items`, `total_amount` và `updated_at` của đơn hàng được tự động cập nhật.

> Có thể dùng file [`SOA.OrderService/SOA.OrderService.http`](SOA.OrderService/SOA.OrderService.http) để gửi toàn bộ request mẫu.

---

## 16. Bài thực hành 5 — Reporting Service (SOA)

### Kiến trúc

```text
                 ┌─────────────────────────────┐
                 │  SOA (Auth + Product)       │
                 │  http://localhost:5131      │
                 │  Database: SOA              │
                 └──────────┬──────────┬───────┘
                            │          │
             JWT + sản phẩm │          │ JWT + tồn kho/đơn
                            │          │
                 ┌──────────▼──────┐   │
                 │ SOA.OrderService│   │
                 │ localhost:5132  │   │
                 │ DB: SOA_Orders  │   │
                 └──────────┬──────┘   │
                            │          │
               dữ liệu đơn  │          │ dữ liệu sản phẩm
                            ▼          ▼
                 ┌─────────────────────────────┐
                 │  SOA.ReportService          │
                 │  http://localhost:5133      │
                 │  Database: SOA_Reports      │
                 │  - /reports/orders          │
                 │  - /reports/products        │
                 └─────────────────────────────┘
```

- Reporting service chạy **độc lập** trên cổng `5133` và database `SOA_Reports`.
- Xác thực bằng JWT do service ở Bài thực hành 2 phát hành (dùng chung `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience`).
- Khi tạo báo cáo, Reporting service gọi:
  - `GET /orders/{id}` của Order service (`localhost:5132`) để lấy dữ liệu đơn hàng.
  - `GET /products/{id}` của Product service (`localhost:5131`) để kiểm tra sản phẩm.
  - Header `Authorization: Bearer <JWT>` được forward sang các service con.

### Nghiệp vụ tính toán

**Tạo báo cáo đơn hàng — `POST /reports/orders`**

```json
{
  "orderId": 1,
  "itemCosts": [
    { "productId": 1, "costPrice": 20000000 },
    { "productId": 5, "costPrice": 5000000 }
  ]
}
```

- `total_revenue` = tổng `order_items.total_price` của đơn hàng (nếu đơn không có item thì dùng `total_amount`).
- Nếu truyền `itemCosts`: `cost = costPrice * quantity` cho từng sản phẩm.
- Nếu không truyền giá vốn cho sản phẩm nào: áp dụng `Reporting:DefaultCostRatio` (mặc định `0.7`) trên doanh thu sản phẩm đó.
- `total_profit = total_revenue - total_cost`.

**Tạo báo cáo sản phẩm — `POST /reports/products`**

```json
{
  "orderReportId": 1,
  "productId": 5,
  "costPrice": 5000000
}
```

- `orderReportId` phải tồn tại trong `orders_reports`; `productId` phải tồn tại ở Product service.
- `total_sold` = tổng `quantity`, `revenue` = tổng `total_price` của sản phẩm trong đơn hàng liên kết.
- Nếu truyền `costPrice`: `cost = costPrice * total_sold`.
- Nếu không truyền `costPrice`: chi phí được phân bổ theo tỷ trọng doanh thu từ báo cáo đơn hàng:
  `cost = orderReport.total_cost * (revenue / orderReport.total_revenue)`.
- `profit = revenue - cost`.

**Xóa báo cáo**

- `DELETE /reports/orders/{id}` xóa cascade các `product_reports` liên quan (`ON DELETE CASCADE`).
- `DELETE /reports/products/{id}` xóa một báo cáo sản phẩm.

### Cấu hình

`SOA.ReportService/appsettings.json`:

```json
{
  "Urls": "http://localhost:5133",
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=SOA_Reports;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "Jwt": {
    "Key": "SOA_JWT_SECRET_KEY_12345678901234567890",
    "Issuer": "SOA",
    "Audience": "SOA"
  },
  "Services": {
    "OrderServiceBaseUrl": "http://localhost:5132",
    "ProductServiceBaseUrl": "http://localhost:5131"
  },
  "Reporting": {
    "DefaultCostRatio": 0.7
  }
}
```

### Chạy ba service

```bash
dotnet run --project SOA.csproj --launch-profile http
dotnet run --project SOA.OrderService/SOA.OrderService.csproj --launch-profile http
dotnet run --project SOA.ReportService/SOA.ReportService.csproj --launch-profile http
```

Swagger của Reporting service:

```text
http://localhost:5133/swagger/index.html
```

### Ví dụ sử dụng

**Bước 1 — Lấy JWT token:**

```http
POST http://localhost:5131/login
Content-Type: application/json

{
  "userName": "admin",
  "password": "123456"
}
```

**Bước 2 — Tạo báo cáo đơn hàng:**

```http
POST http://localhost:5133/reports/orders
Authorization: Bearer <JWT_TOKEN>
Content-Type: application/json

{
  "orderId": 1,
  "itemCosts": [
    { "productId": 1, "costPrice": 20000000 },
    { "productId": 5, "costPrice": 5000000 }
  ]
}
```

Kết quả `201 Created`:

```json
{
  "id": 3,
  "orderId": 1,
  "totalRevenue": 38000000.00,
  "totalCost": 30000000.00,
  "totalProfit": 8000000.00
}
```

**Bước 3 — Tạo báo cáo sản phẩm từ báo cáo đơn hàng vừa tạo:**

```http
POST http://localhost:5133/reports/products
Authorization: Bearer <JWT_TOKEN>
Content-Type: application/json

{
  "orderReportId": 3,
  "productId": 1
}
```

Kết quả `201 Created`:

```json
{
  "id": 4,
  "orderReportId": 3,
  "productId": 1,
  "totalSold": 1,
  "revenue": 25000000.00,
  "cost": 19736842.11,
  "profit": 5263157.89
}
```

**Bước 4 — Xem / xóa báo cáo:**

```http
GET    http://localhost:5133/reports/orders
GET    http://localhost:5133/reports/orders/{id}
GET    http://localhost:5133/reports/products
GET    http://localhost:5133/reports/products/{id}
DELETE http://localhost:5133/reports/products/{id}
DELETE http://localhost:5133/reports/orders/{id}
Authorization: Bearer <JWT_TOKEN>
```

> Có thể dùng file [`SOA.ReportService/SOA.ReportService.http`](SOA.ReportService/SOA.ReportService.http) để gửi toàn bộ request mẫu.

---

## 17. Bài thực hành 6 — Kết nối quy trình và kiểm thử các dịch vụ

### Luồng quy trình mua hàng

| Bước | Thao tác | API |
|---|---|---|
| 1 | Đăng nhập lấy JWT | `POST http://localhost:5131/login` |
| 2 | Xem danh sách sản phẩm, chọn sản phẩm | `GET http://localhost:5131/products`, `GET http://localhost:5131/products/{id}` |
| 3 | Tạo đơn hàng mới (`items: []`) | `POST http://localhost:5132/orders` |
| 4 | Thêm sản phẩm vào đơn | `POST http://localhost:5132/order_items` |
| 5 | Cập nhật lại số lượng tồn kho | `PUT http://localhost:5131/products/{id}` |
| 6 | Cập nhật trạng thái đơn (`completed`) | `PUT http://localhost:5132/orders/{id}` |
| 7 | Tạo báo cáo đơn hàng | `POST http://localhost:5133/reports/orders` |
| 8 | Tạo báo cáo sản phẩm | `POST http://localhost:5133/reports/products` |
| 9 | Xem báo cáo đơn hàng / sản phẩm | `GET http://localhost:5133/reports/orders`, `/reports/orders/{id}`, `/reports/products`, `/reports/products/{id}` |

### Nâng cấp API phục vụ quy trình

- **`POST /orders`**: `items` có thể rỗng — tạo đơn hàng trước (`total_amount = 0`, `status = pending`), sau đó thêm từng sản phẩm bằng `POST /order_items`.
- **`PUT /products/{id}`**: hỗ trợ cập nhật một phần — chỉ cập nhật các trường được gửi lên (ví dụ `{ "quantity": 28 }`), giữ nguyên các trường khác; trả `400` nếu `price`/`quantity` âm hoặc `name` rỗng.
- **`POST /reports/orders`**: `itemCosts` chấp nhận `{ "productId", "costPrice" }` hoặc alias `{ "product_id", "cost" }` (theo mô tả BTH6).
- **`POST /reports/products`**: chấp nhận `costPrice` hoặc alias `cost`. Không truyền giá vốn thì phân bổ chi phí theo tỷ trọng doanh thu của báo cáo đơn hàng.

### Kiểm thử bằng Postman

1. Chạy đủ 3 service (`5131`, `5132`, `5133`) và đã chạy các script `database_setup.sql`.
2. Import file [`SOA-Workflow.postman_collection.json`](SOA-Workflow.postman_collection.json) vào Postman.
3. Chạy collection (Collection Runner) theo thứ tự 01 → 13; các biến `token`, `orderId`, `orderItemId`, `orderReportId`, `productReportId` được tự động capture.
4. Biến mặc định có thể chỉnh trong tab **Variables** của collection:

| Biến | Mặc định | Ý nghĩa |
|---|---|---|
| `authHost` | `localhost` | Host của service Auth+Product |
| `authPort` | `5131` | Cổng Auth+Product |
| `orderPort` | `5132` | Cổng Order service |
| `reportPort` | `5133` | Cổng Report service |
| `userName` / `password` | `admin` / `123456` | Tài khoản test |
| `productId` | `5` | Sản phẩm chọn mua (Tai nghe Sony, tồn kho 30) |
| `orderQuantity` | `1` | Số lượng đặt mua |

- Giá vốn 1 đơn vị được tính tự động: `costPrice = round(productPrice * 0.8)`.
- Tồn kho mới được tính tự động: `newQuantity = productQuantity - orderQuantity`.
- Collection gồm 13 request kèm assertions: status code, `token` không rỗng, đúng sản phẩm, `totalPrice = unitPrice * quantity`, tồn kho giảm đúng, trạng thái `completed`, doanh thu/chi phí/lợi nhuận khớp công thức, báo cáo vừa tạo có trong danh sách và tra cứu chi tiết được.

### Kết quả kiểm thử

- Build `dotnet build SOA.slnx` thành công (0 warning, 0 error).
- Login OK, `GET /products` trả 5 sản phẩm.
- Sản phẩm id `5` (Tai nghe Sony WH-1000): `price = 6,500,000`, `quantity = 30`, `costPrice = 5,200,000`; đặt `2` sản phẩm.
- `POST /orders` với `items: []` → tạo đơn `id = 5`, `totalAmount = 0`, `status = pending`.
- `POST /order_items` → `totalPrice = 13,000,000`; đơn hàng cập nhật `totalAmount = 13,000,000`.
- `PUT /products/5` với `{ "quantity": 28 }` → giữ nguyên tên sản phẩm, `quantity = 28`; `quantity = -1` trả `400`.
- `PUT /orders/5` với `{ "status": "completed" }` → `status = completed`, `totalAmount = 13,000,000`.
- `POST /reports/orders` (`itemCosts: [{ productId: 5, cost: 5200000 }]`) → `totalRevenue = 13,000,000`, `totalCost = 10,400,000`, `totalProfit = 2,600,000`.
- `POST /reports/products` (`cost: 5200000`) → `totalSold = 2`, `revenue = 13,000,000`, `cost = 10,400,000`, `profit = 2,600,000`.
- Các `GET` báo cáo trả đúng báo cáo vừa tạo (orderReports = 3, productReports = 4).

---

## 18. GitHub

Repository:

```text
https://github.com/vietyeudoi/SOA-JWT.git
```

Nhánh Bài thực hành 4:

```text
feature/bth4-order-management
```

Nhánh Bài thực hành 5:

```text
feature/bth5-reporting-service
```

Nhánh Bài thực hành 6:

```text
feature/bth6-workflow-testing
```

---

## 19. Tác giả

**Project:** SOA-JWT

**Mục đích:** Bài tập môn SOA và REST API.

**Repository:**  
https://github.com/vietyeudoi/SOA-JWT
