# Phase 04 — Chuẩn hóa model và render idle

Hai mẫu CC0 trong Phase 03 đã có scene Blender riêng. Robot phát action `idle`
qua sáu slot transform. Hiệp sĩ phát action `Idle` trên armature và mang kiếm
theo xương `Fist.R`. Vị trí kiếm được đặt tại giữa xương bàn tay trong pose đầu,
rồi giữ cố định tương đối với xương trong suốt clip.

Chiều cao ở pose đầu là 0,94 world unit cho robot và 1,10 cho hiệp sĩ. Mỗi model
được căn một lần với mặt đất Z=0. Camera orthographic dùng chung 64 PPU và
pivot `(0.5, 0.125)` từ góc dưới trái, với các canvas 96, 128 và 192 px. Cel
shading giữ bảng màu hoặc màu material gốc, với mức sáng cao hơn cho hiệp sĩ
để giáp dễ đọc ở kích thước nhỏ.

Mỗi clip dùng 12 mẫu cách đều trên timeline, bỏ qua frame cuối trùng điểm nối.
Hai vòng idle dài khoảng 0,67 giây và 4,17 giây theo timeline Blender đã nhập.
Manifest chứa frame nguồn, thời lượng, bounds hình học và vị trí kiếm.

Từ thư mục SmashPixel, dùng một thư mục output mới:

```sh
.local-tools/Blender.app/Contents/MacOS/Blender -b --factory-startup \
  --disable-autoexec --python-exit-code 1 -P Tools/Blender/render_cc0_idle.py -- \
  --output Artifacts/Phase04/new_sample
.venv/bin/python Tools/Blender/check_idle_renders.py Artifacts/Phase04/new_sample
```

Lần chạy bàn giao nằm ở `Artifacts/Phase04/review/`, gồm hai file `.blend`,
72 PNG RGBA, manifest, ảnh và GIF so sánh. Kiểm tra bao gồm lề toàn bộ
frame mẫu, chuyển động nhìn thấy và kích thước chiếu đồng nhất giữa các canvas.
Phase 05 sẽ xử lý palette/outline, sinh sheet và xác nhận thời lượng cùng pivot
trong Unity. Căn chỉnh kiếm cho các đòn đánh nằm ngoài phạm vi idle.
