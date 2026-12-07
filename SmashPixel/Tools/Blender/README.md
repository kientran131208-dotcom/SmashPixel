# Blender — pipeline mẫu đã chạy

Phase 04 có pipeline riêng cho hai model CC0 thật, với rig/slot idle, pivot chân
và kiếm gắn xương. Xem [tài liệu Phase 04](../../docs/PHASE_04_IDLE.md).

Blender 4.5.16 LTS Apple Silicon được cài riêng tại `.local-tools/Blender.app`.
SHA-256 trùng bản công bố từ Blender; chữ ký và Gatekeeper đã kiểm tra thành công.
Không thay đổi `/Applications` hoặc cấu hình Blender hiện có.

`render_placeholder.py` tạo hai nhân vật hình học nguyên gốc: `striker` và `sentinel`.
Chúng chỉ kiểm tra công cụ, không đại diện cho Mario/Link hay chất lượng art đã duyệt.
`sentinel` có thanh vũ khí để kiểm tra khoảng trống trong canvas.

## Chạy từ SmashPixel/

```sh
.venv/bin/python Tools/run_visual_pipeline.py
```

Mặc định render hai biến thể × ba canvas 96/128/192 × bốn frame = 24 PNG.
Khi thư mục output đã chứa frame, dùng đường dẫn mới để tránh trộn clip cũ:

```sh
.venv/bin/python Tools/run_visual_pipeline.py \
  --output Assets/Art/Generated/blender_samples_take2
```

Có thể chọn `--sizes 128`, `--variants striker`, `--frames 8` hoặc
`--blender /đường/dẫn/Blender`. Không render toàn bộ moveset bằng script mẫu này.

## Hợp đồng render

- EEVEE, ShaderToRGB + ColorRamp dạng CONSTANT cho cel shading.
- Camera orthographic, nền trong suốt, PNG RGBA 8-bit.
- 64 pixel/world unit cho cả hai nhân vật và mọi canvas; không fit riêng mỗi pose.
- Pivot chân `(0.5, 0.125)` từ góc dưới trái; chân ở world height 0.
- Blender X/Z chuyển thành Unity X/Y; camera Blender nhìn dọc +Y.
- Body có object-transform idle; không có armature, rig hoặc texture ảnh.
- Mỗi sample có `render_manifest.json`, log Blender, sheet và metadata Unity.
- Runner kiểm tra frame thay đổi, alpha nền, kích thước silhouette và foot anchor.

Kết quả thực tế: silhouette `striker` 42×66 px và `sentinel` 60×76 px ở cả ba
canvas, trước outline. Anti-aliasing có thể mở rộng chân tối đa một pixel.
`comparison.png` căn các mẫu theo cùng đường chân để so sánh tỷ lệ.

## Chưa làm

Script fixture trong trang này kiểm tra đường render hình học. Quy trình cho model
CC0 nhập từ bên ngoài nằm trong tài liệu Phase 04 ở đầu trang.

Tài liệu API chính thức:
[ShaderToRGB](https://docs.blender.org/api/4.5/bpy.types.ShaderNodeShaderToRGB.html),
[RenderSettings](https://docs.blender.org/api/4.5/bpy.types.RenderSettings.html).
