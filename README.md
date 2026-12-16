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
  
