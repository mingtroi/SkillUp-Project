# SkillUp - Hệ thống Quản lý Đào tạo & Phát triển Nhân sự

## 📋 Tổng quan dự án

SkillUp là một hệ thống quản lý đào tạo và phát triển nhân sự được xây dựng với .NET 8 và Entity Framework Core, áp dụng kiến trúc Clean Architecture.

## 🏗️ Kiến trúc dự án

Dự án được chia thành 4 layers chính:

- **SkillUp.Api** - Presentation Layer (Web API Controllers)
- **SkillUp.Application** - Application Layer (Business Logic, DTOs, Services)
- **SkillUp.Domain** - Domain Layer (Entities, Business Rules)
- **SkillUp.Infrastructure** - Infrastructure Layer (Data Access, Repositories)

## 🚀 Cách chạy dự án

# SkillUp – Hệ thống Quản lý Đào tạo & Phát triển Nhân sự

Hệ thống đào tạo & phát triển nhân sự, kiến trúc Clean Architecture trên **.NET 8 + EF Core**.

## 🏗 Cấu trúc
- **SkillUp.Api** – Web API (Controllers, Swagger)
- **SkillUp.Application** – Business logic, DTOs, Services
- **SkillUp.Domain** – Entities, Rules
- **SkillUp.Infrastructure** – EF Core DbContext, Repositories, Migrations

## ✅ Yêu cầu
- .NET 8 SDK
- SQL Server (LocalDB/Express/Server)
- (Tùy chọn) VS Code hoặc Visual Studio 2022
- (Khuyến nghị) Cài EF CLI: `dotnet tool install --global dotnet-ef`

## ⚡ Quick Start (Backend only)
```bash
# 1) Restore
dotnet restore

# 2) Cấu hình DEV (tạo file bên dưới tại api/SkillUp.Api/appsettings.Development.json)
#    Xem mẫu ở mục "Cấu hình development"

# 3) Tạo DB (nếu chưa có)
dotnet ef database update --project ./api/SkillUp.Infrastructure --startup-project ./api/SkillUp.Api

# 4) Run API
dotnet run --project ./api/SkillUp.Api

https://docs.google.com/document/d/1ZNzcB4vJH5jl8hZecTEi5nQDXAnlXFbOpWMF6rSyFA8/edit?usp=sharing



###readmoreifuneed
(### Yêu cầu hệ thống
- .NET 8.0 SDK
- SQL Server LocalDB hoặc SQL Server
- Visual Studio 2022 hoặc VS Code

### Bước 1: Cài đặt packages
```bash
dotnet restore
```

### Bước 2: Tạo database và migrations
```bash
cd SkillUp.Api
dotnet ef migrations add InitialCreate --project ../SkillUp.Infrastructure --startup-project .
dotnet ef database update --project ../SkillUp.Infrastructure --startup-project .
```

### Bước 3: Chạy ứng dụng
```bash
cd SkillUp.Api
dotnet run
```

### Bước 4: Truy cập API
- Swagger UI: `https://localhost:7000/swagger`
- API Base URL: `https://localhost:7000/api`

## 📊 Database Schema

Dự án sử dụng Code First approach với các entities chính:

- **Users** - Quản lý người dùng
- **Roles** - Phân quyền (Admin, Manager, Lecturer, Employee)
- **Courses** - Khóa học
- **Lessons** - Bài học
- **LearningPaths** - Lộ trình đào tạo
- **Enrollments** - Đăng ký khóa học
- **Certificates** - Chứng chỉ
- **Quizzes** - Bài kiểm tra
- **Feedbacks** - Phản hồi

## 🔐 Vai trò người dùng

### 1. Admin
- Quản lý toàn bộ hệ thống
- Tạo tài khoản và phân quyền
- Quản lý khóa học và lộ trình đào tạo
- Xem báo cáo tổng hợp

### 2. Manager
- Theo dõi tiến độ đào tạo của nhân viên
- Xem báo cáo theo nhóm
- Gửi thông báo và nhắc nhở

### 3. Lecturer
- Tạo và quản lý khóa học
- Chấm điểm bài tập
- Trả lời câu hỏi của học viên

### 4. Employee
- Học tập và làm bài kiểm tra
- Xem tiến độ học tập
- Nhận chứng chỉ khi hoàn thành

## 🛠️ API Endpoints

### Users
- `GET /api/users` - Lấy danh sách người dùng
- `GET /api/users/{id}` - Lấy thông tin người dùng
- `POST /api/users` - Tạo người dùng mới
- `PUT /api/users/{id}` - Cập nhật người dùng
- `DELETE /api/users/{id}` - Xóa người dùng

### Roles
- `GET /api/roles` - Lấy danh sách vai trò
- `GET /api/roles/{id}` - Lấy thông tin vai trò
- `POST /api/roles` - Tạo vai trò mới
- `PUT /api/roles/{id}` - Cập nhật vai trò
- `DELETE /api/roles/{id}` - Xóa vai trò

## 🔧 Cấu hình

### Connection String
Cập nhật connection string trong `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=SkillUpDb;Trusted_Connection=true;MultipleActiveResultSets=true"
  }
}
```

### Seed Data
Hệ thống sẽ tự động tạo dữ liệu mẫu khi khởi động:
- 4 vai trò cơ bản: Admin, Manager, Lecturer, Employee
- 1 tài khoản admin mặc định: `admin@skillup.com` / `Admin123!`

## 📝 Ghi chú

- Dự án sử dụng BCrypt để hash mật khẩu
- Soft delete được áp dụng cho tất cả entities
- Repository pattern và Unit of Work pattern được sử dụng
- Swagger được cấu hình để test API

## 🚧 Tính năng sắp tới

- Authentication & Authorization với JWT
- File upload cho video và tài liệu
- Real-time notifications
- Chatbot AI hỗ trợ học tập
- Báo cáo và thống kê chi tiết)
