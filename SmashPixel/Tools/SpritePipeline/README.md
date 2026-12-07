# Sprite pipeline — khung đầu tiên

## Đã thực hiện

- Đọc PNG RGBA theo thứ tự tên file, canvas 96/128/192.
- Giữ nguyên scale, alpha và vị trí trong canvas; không tự crop/resize từng frame.
- Dùng palette chung cho toàn clip, outline tùy chỉnh, optional dithering.
- Ghép sheet, xuất thời lượng frame, pivot, PPU, rect theo cả tọa độ PNG và Unity.
- Tạo preview bằng nearest-neighbor; sinh fixture hình học 4 frame để chạy thử.

## Chạy

Từ thư mục `SmashPixel/`, xem lệnh trong `README.md`. Đặt tên frame có zero-padding
như `idle_0000.png`. Input phải chừa ít nhất `--outline` pixel trong suốt ở mọi cạnh.
`--pivot 0.5 0.125` dùng tọa độ chuẩn hóa tính từ góc dưới trái. Render chân tại
đường pivot từ Blender; không suy ra pivot riêng từ bounding box của mỗi frame.
PPU mặc định 64 và không đổi theo canvas. Màu outline được thêm ngoài palette.
Quantization/outline là bước xử lý cơ sở, chưa bảo đảm đạt chất lượng ảnh tham chiếu.

```sh
.venv/bin/python -m unittest discover -s Tools/SpritePipeline -p 'test_*.py' -v
```

## Chưa thực hiện

Blender import/rig/animation trên model thật, idle Mario/Link và visual prototype
trong Unity. Blender cel shading/batch render đã có cho fixture nguyên gốc trong
`Tools/Blender/`. Importer Unity đã qua kiểm chứng slicing, filter, PPU và pivot trong Editor 6.3.
Không đánh dấu milestone art hoàn thành vì sheet placeholder xuất thành công.

## Hợp đồng Unity dự kiến

`animation.json` schema 1 chứa `rect_unity_bottom_left` (pixel),
`pivot_normalized_bottom_left` và `pixels_per_unit`. `Assets/Editor/PixelSpriteImporter.cs`
dùng Sprite Editor Data Provider API (`com.unity.2d.sprite` 1.0.0). Chỉ xử lý
`Assets/Art/Generated/**/sheet.png` hoặc `Assets/Art/Prototype/**/sheet.png` có metadata cùng thư mục:
Sprite Mode Multiple, Point filter, mipmaps off, compression off, không downscale
texture atlas, stable sprite IDs theo asset GUID và tên frame.

Khi metadata thay đổi, importer yêu cầu import lại PNG; có menu
`SmashPixel > Sprites > Reimport Prototype and Generated Sheets` để chạy lại thủ công.
Importer từ chối metadata sai schema, rect/pivot không hợp lệ hoặc sheet bị đổi kích thước.
Chưa tạo AnimationClip hay Animator tự động; runtime phải đọc đúng thứ tự mảng `frames`.
Unity compile/import đã chạy thành công; xem log và kết quả trong `PROGRESS.md`.

API: [Unity Sprite Editor Data Provider](https://docs.unity3d.com/Packages/com.unity.2d.sprite@1.0/manual/DataProvider.html).

Giữ metadata và sheet đi cùng nhau. `preview.png` chỉ để xem, không import như sheet.
