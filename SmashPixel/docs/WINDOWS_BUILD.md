# Bản ứng dụng Windows

- Build Release 64-bit (x86_64), Mono, mở màn hình `MainMenu`.
- Thư mục xuất: `Builds/Windows/SmashPixel/`.
- Chạy `SmashPixel.exe` trong thư mục đã giải nén. Giữ nguyên `SmashPixel_Data`,
  `UnityPlayer.dll`, `MonoBleedingEdge` và các file đi kèm.
- Gửi bản nén `Builds/Windows/SmashPixel-Windows.zip` để chuyển sang Windows.
- Trong Unity có Windows Build Support (Mono), chọn **SmashPixel → Build → Windows App**.
- Batch entry point: `SmashPixel.Editor.WindowsPlayerBuilder.Build`; dùng
  `-buildTarget Win64` và tùy chọn biến `SMASHPIXEL_WINDOWS_BUILD_PATH` để đổi file xuất.
- Mặc định cửa sổ 1280×720; dùng **Alt + F4** để thoát.

Build trên macOS có thể kiểm tra kết quả build và cấu trúc gói. Kiểm tra gameplay
trên Windows cần chạy trực tiếp bản `.exe` trên máy Windows.
