# Bản ứng dụng macOS

- File chạy: `Builds/macOS/SmashPixel.app`. Mở bằng cách nhấp đúp trong Finder.
- Bản build mở `Assets/Scenes/MainMenu.unity`, dùng code và asset đã lưu trên đĩa.
- Menu Unity để tạo lại: **SmashPixel → Build → macOS App**.
- Build mặc định là Release, Mono, Universal (Apple Silicon và Intel), cửa sổ 1280×720.
- Có thể đặt biến môi trường `SMASHPIXEL_BUILD_PATH` để đổi đường dẫn file `.app`.
- Entry point cho batch build: `SmashPixel.Editor.MacPlayerBuilder.Build`.
- Khi Unity đang mở dự án, chạy batch trong bản sao riêng để tránh khóa dự án.
- Bản cục bộ không có chứng nhận Developer ID/notarization để phân phối công khai.

Thoát ứng dụng bằng **Command + Q**. Bản `.zip` giữ nguyên cấu trúc bundle để sao chép.
