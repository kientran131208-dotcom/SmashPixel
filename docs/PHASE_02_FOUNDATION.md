# Phase 02 — Nền tảng project

## Phạm vi

Nền tảng dùng hai fixture nguyên gốc để kiểm tra kiến trúc HD-2D. Chưa có Mario,
Link, stage Ultimate, combat, stocks hoặc AI hoàn chỉnh. Bộ điều khiển đi/nhảy
chỉ là bước thử ban đầu cho Phase 07; thông số chưa cân bằng theo Ultimate.

## Cách mở scene

Trong Unity, chọn `SmashPixel > Prototype > Create or Open HD-2D Scene`.
Scene được lưu tại `Assets/Scenes/HD2DPrototype.unity`. Lần đầu builder đọc
`Assets/Config/PrototypeLayout.json` và các sprite đã qua importer, sau đó tạo scene.
Nếu scene đã tồn tại, menu mở scene hiện có; không ghi đè các chỉnh sửa trong scene.
Sáu sheet mẫu và `.meta` trong `Assets/Art/Prototype/` được giữ cùng project để scene
không phụ thuộc vào output bị Git ignore. Importer giữ sprite ID theo asset GUID/tên
frame. Output render Blender đầy đủ vẫn ở `Assets/Art/Generated/`.
Builder dừng nếu các layer dự kiến đã được dùng cho tên khác.

Điều khiển thử nghiệm: P1 dùng A/D và Space; P2 dùng Left/Right và Up. Chuyển focus
ra ngoài Game View sẽ xóa input đang giữ. Rơi dưới Y=-6 thì reset vị trí để thử tiếp;
đây chưa phải luật KO/stock của trận đấu.

## Các phần độc lập

- `Input/`: `FighterCommand` và `FighterInputSource`. Keyboard là adapter đầu tiên;
  AI sau này dùng cùng hợp đồng, không điều khiển trực tiếp sprite hoặc rigidbody.
- `Movement/`: motor Physics2D và `FighterTuning` ScriptableObject. Motor không biết
  tên nhân vật, texture, frame animation hay renderer.
- `Visuals/`: idle player, billboard và SpriteRenderer; thay sprite không đổi capsule.
- `Combat/`: `AttackDefinition` là dữ liệu startup/active/recovery/damage/knockback;
  chưa xử lý trúng đòn hoặc triển khai moveset.
- `Match/`: trạng thái Preview → Playing → Results, có kiểm tra thứ tự và event.
  Scene preview cho phép thử movement; state chưa khóa input hoặc quản lý stocks.
- `Foundation/`: cấu hình layout và kiểm tra schema, kích thước, ID, số nền/spawn.

## Scene và physics

- `StageVisual`: mesh 3D tự tạo, không có Collider 3D.
- `StageCollision`: một nền chính cứng và ba nền phụ có PlatformEffector2D xuyên từ dưới.
- `FighterRoot_*`: Rigidbody2D, CapsuleCollider2D, input và motor trên mặt phẳng XY.
- `FighterVisual`: sprite idle 128 px, 64 PPU, pivot chân `(0.5, 0.125)`.
- `CameraRig`: orthographic camera với góc nghiêng nhỏ; billboard chỉ xoay phần visual.
- Background là blockout đảo/phế tích hình học, chưa có thác nước hoặc map cuối.

Layer 8–12 lần lượt là Ground, Fighter, Hitbox, Hurtbox, StageVisual. Trong các layer
này chỉ Ground↔Fighter và Hitbox↔Hurtbox được bật; fighter không đẩy nhau. Collider
hitbox/hurtbox sẽ được thêm trong phase combat. Những cặp layer không thuộc nhóm này
được giữ nguyên. Gravity và probe nằm trong tuning; hình học stage tách khỏi collision.

## Chạy kiểm chứng

Chạy từ SmashPixel/ bằng Editor chuẩn đã cài trong Unity Hub:

```sh
.venv/bin/python Tools/validate_unity.py --mode phase
.venv/bin/python Tools/validate_unity.py --mode editmode
.venv/bin/python Tools/validate_unity.py --mode playmode
```

Runner mở Editor qua LaunchServices, không đổi thiết lập Gatekeeper. Mỗi lần chạy
có log riêng trong `Artifacts/Unity/`. Thành công cần có báo cáo mới, không chỉ mã
thoát của lệnh mở ứng dụng. Chạy tuần tự để tránh hai Editor khóa cùng project.

Phase validation kiểm tra sáu sheet: slicing, Point filter, mipmaps, compression,
PPU/pivot; kiểm tra scene/camera/physics, shader và xuất ảnh render. Edit Mode kiểm tra
schema layout, chuyển trạng thái và phát idle. Play Mode kiểm tra tiếp đất, nhảy,
không nhảy lại khi đang bay và nền một chiều trong Physics2D thật.

Kết quả chạy thực tế và các phần chưa qua được ghi tại `PROGRESS.md`.
