# SmashPixel

SmashPixel là game đối kháng sàn đấu 2D viết bằng Unity. Bản 0.1.1 có Mario và
Link, chế độ hai người chơi tại máy và chế độ đấu với Utility AI.

## Chơi bằng bản đóng gói

Dùng bản ZIP do nhóm dự án cung cấp. Không cần cài Unity để chơi.

- **macOS (Apple Silicon hoặc Intel)** — Giải nén `SmashPixel.app.zip` rồi mở
  `SmashPixel.app`.
- **Windows 64-bit** — Giải nén toàn bộ `SmashPixel-Windows.zip` rồi mở
  `SmashPixel.exe`. Giữ các file và thư mục đi kèm trong cùng thư mục với EXE.

Trong bản giao diện mới, bấm **PLAY!**, **Enter** hoặc **Space** để mở màn chọn.
Chọn nhân vật cho hai slot và chọn **2 Players** hoặc
**Solo Battle** (Utility AI). Nhấn **Enter** để vào trận và **Esc** để quay lại màn hình chọn.
Xem [hướng dẫn điều khiển](docs/CONTROLS.md).

## Mở source trong Unity

1. Clone repo.

   ```sh
   git clone https://github.com/kientran131208-dotcom/SmashPixel.git
   ```

2. Lấy gói nội bộ `SmashPixel-Unity-Assets-ArcadeUI.zip` từ nhóm dự án. Giải nén
   ngay vào thư mục repo vừa clone để `Assets/Art/Generated/` chứa sprite,
   animation, scene nguồn và các file `.meta` đi kèm. Gói cũng đặt ảnh cho màn mở đầu, màn chọn và HUD trong `Assets/Resources/`. Giữ các file `.meta`
   để Unity nối lại tham chiếu trong scene. Gói này được lưu tại
   `Builds/Source/` trên máy phát triển và nằm ngoài Git.
3. Cài Unity Editor **6000.3.30f1** qua Unity Hub. Chọn **Add project from disk**
   và trỏ đến thư mục chứa `Assets/`, `Packages/` và `ProjectSettings/`.
   Chờ Unity import asset và tải packages.
4. Mở `Assets/Scenes/MainMenu.unity` rồi bấm **Play**. Bạn cũng có thể chọn
   **SmashPixel > Play Main Menu** để Unity dựng lại màn hình chính từ scene nguồn
   trong gói asset trước khi chạy. Dùng **Tab** để đổi chế độ và **T** để đổi giữa
   3 phút và vô tận.

Repo công khai chứa mã nguồn và cấu hình Unity. Gói asset nội bộ cần thiết để
chạy đầy đủ menu và trận đấu với sprite hiện tại. Xem nguồn gốc và trạng thái
phân phối tại [danh mục asset](docs/ASSET_REGISTER.json).

## Kiểm thử và build

- Trong Unity mở **Window > General > Test Runner**, chọn **PlayMode**.
  `BattleMenuTests` kiểm tra chế độ chơi và đổi slot.
  `UpThrowPreventsImmediateRegrabButAllowsNormalHitsForBothFighters` kiểm tra
  chống vòng lặp bắt sau ném.
- Xem [hướng dẫn build Windows](docs/WINDOWS_BUILD.md) và
  [ghi chú tiến độ và cân bằng](PROGRESS.md).
- Công cụ tạo sprite nằm trong [Tools/SpritePipeline](Tools/SpritePipeline/README.md).
- Xem [cài đặt môi trường phát triển](docs/ENVIRONMENT_SETUP.md) và
  [quy ước render Blender](Tools/Blender/README.md) khi làm việc với pipeline
  nguyên mẫu.
