DurofixToolKit.Api
  ├─ HTTP API endpoints
  ├─ SignalR Hub
  ├─ Xử lý lỗi / xác thực request
  └─ Khởi tạo DI và vòng đời ứng dụng

DurofixToolKit.Application
  ├─ Use case: Connect, Disconnect, SelectProgram, DisableJob
  ├─ Truy vấn session và kết quả
  └─ Interface cho dịch vụ giao tiếp

DurofixToolKit.Domain
  ├─ ToolEndpoint, ToolSessionState, TighteningResult
  ├─ ProgramKind và các quy tắc nghiệp vụ
  └─ Trạng thái / kết quả Disable Job

DurofixToolKit.Infrastructure
  ├─ ToolSessionManager / ToolSession
  ├─ TCP và Open Protocol encoder/decoder
  ├─ Keepalive, timeout, reconnect
  └─ Lưu cấu hình và ghi log

DurofixToolKit.Contracts
  └─ Request/response DTO dùng chung giữa API và WPF

DurofixToolKit (WPF)
  ├─ Views / ViewModels
  └─ API client: HTTP + SignalR; không quản lý TCP session


  //////////////////////////////

DurofixToolKit.Domain
├─ Entities
│  └─ TighteningResult.cs
├─ ValueObjects
│  └─ ToolEndpoint.cs
└─ Enums
   ├─ ToolSessionState.cs
   ├─ ProgramKind.cs
   └─ ProgramSelectionState.cs

   ////////////////////////////////

   | Endpoint | Mục đích |
|---|---|
| `GET /api/sessions` | Liệt kê tất cả session đang mở |
| `POST /api/sessions/connect` | Kết nối tới controller/tool |
| `POST /api/sessions/disconnect` | Ngắt/xóa session |
| `POST /api/sessions/stop` | Dừng session |
| `POST /api/sessions/select-program` | Chọn Job hoặc Parameter Set |
| `POST /api/sessions/disable-job` | Bỏ chọn job trên controller |
| `POST /api/sessions/tool-enabled` | Bật/tắt tool trên controller |
| `POST /api/sessions/subscription` | Bật/tắt nhận kết quả (connect đã tự subscribe) |
| `GET /api/results` | Lấy danh sách kết quả đã lưu |
| `DELETE /api/results` | Xóa toàn bộ kết quả |
| `GET /api/settings` | Xem cấu hình |
| `PUT /api/settings` | Sửa cấu hình runtime |
  



  ////////////////////
  dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./publish

  dotnet publish .\DurofixToolKit\DurofixToolKit.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\publish\BE
  dotnet publish .\DurofixToolKit.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\publish\BE

  dotnet publish .\DurofixToolKit-FE\DurofixToolKit-FE.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\publish\FE