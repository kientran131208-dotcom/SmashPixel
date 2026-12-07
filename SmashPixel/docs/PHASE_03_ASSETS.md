# Phase 03 — Nguồn và kiểm chứng asset

Sáu mẫu CC0 đã qua import Blender 4.5.16. Bản nguồn nằm trong
`Tools/AssetSamples/Phase03/` để dùng cho chuẩn hóa và render ở Phase 04.
SmashPixel tiếp tục phát triển nhân vật và sân đấu nguyên gốc. Các ảnh Ultimate
được giữ làm tham chiếu.

- **Fighter A** dùng robot Kenney để thử clip `idle` điều khiển transform.
  Blender ghi nhận 6 mesh và 4 action. [Kho nguồn Kenney](https://github.com/KenneyNL/Starter-Kit-3D-Platformer/tree/3fa8a04b1c01ab23db43123d4ce814a34c3fc7f0)
- **Fighter B** dùng Knight Male của Quaternius để thử clip `Idle` theo xương.
  Blender ghi nhận armature 32 xương và 17 action. Bề mặt dùng màu material.
  [Nguồn Knight Male](https://quaternius.com/packs/ultimatedanimatedcharacter)
- **Đạo cụ kiếm** là mesh tĩnh với sáu material. Cần chọn socket bàn tay và
  kiểm tra khoảng trống khi chuyển động ở Phase 04.
  [Nguồn kiếm](https://quaternius.com/packs/medievalweapons.html)
- **Sân và nền** có hai mesh platform và một mesh mây từ Kenney. Chúng là
  mẫu thành phần cho sân nguyên gốc. Phần đảo, phế tích và thác nước vẫn thuộc
  mốc dựng môi trường. [Kho nguồn Kenney](https://github.com/KenneyNL/Starter-Kit-3D-Platformer)

Các GLB Kenney tham chiếu `Textures/colormap.png` tương đối với model.
Giữ nguyên thư mục này khi di chuyển asset. Blender đã đọc bảng màu 512×512
cho cả bốn GLB. Phạm vi giấy phép CC0 của mẫu Kenney áp dụng cho asset 3D.

`ASSET_REGISTER.json` ghi nguồn và giấy phép từng mẫu.
`PHASE_03_IMPORT_REPORT.json` lưu SHA-256, kích thước, mesh, material, texture,
armature và frame range đọc trực tiếp từ Blender. Kết quả áp dụng cho Blender.
Tích hợp Unity và render idle mới sẽ được kiểm chứng ở mốc tương ứng.

Chạy lại từ thư mục SmashPixel:

```sh
.local-tools/Blender.app/Contents/MacOS/Blender -b --factory-startup \
  --disable-autoexec --python-exit-code 1 -P Tools/Blender/inspect_models.py -- \
  --output docs/PHASE_03_IMPORT_REPORT.json \
  Tools/AssetSamples/Phase03/Kenney/*.glb Tools/AssetSamples/Phase03/Quaternius/*.fbx
```
