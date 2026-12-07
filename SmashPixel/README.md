## Bản chơi hiện tại

Trong Unity chọn **SmashPixel > Play Main Menu**. Chọn Mario/Link cho P1 và P2,
chọn **2 Players** hoặc **VS Utility AI**, rồi nhấn **Enter** để vào trận.
**Esc** quay lại chọn nhân vật. RL/Hybrid tạm dừng.
Hướng dẫn phím trong [docs/CASCADE_PLAYTEST.md](docs/CASCADE_PLAYTEST.md).

# SmashPixel

Prototype platform fighter HD-2D: nhân vật pixel art 2D trên Battlefield 3D,
tham chiếu Super Smash Bros. Ultimate (2018).

## Bắt đầu

Chạy từ thư mục `SmashPixel/`:

```sh
python3 -m venv .venv
.venv/bin/python -m pip install -r Tools/SpritePipeline/requirements.txt
.venv/bin/python Tools/check_environment.py
.venv/bin/python Tools/SpritePipeline/make_placeholder.py
.venv/bin/python Tools/SpritePipeline/build_sheet.py \
  --input Assets/Art/Placeholders/idle \
  --output Assets/Art/Generated/placeholder_idle \
  --size 128 --fps 8
```

Placeholder chỉ là hình học để kiểm tra công cụ; chưa phải Mario/Link hay mẫu art
đạt chất lượng. Thử `--size 96`, `128`, `192` với các thư mục output khác nhau.
Pipeline không thay đổi kích thước frame đầu vào để tránh sai tỷ lệ nhân vật.

## Render từ Blender

Blender 4.5.16 LTS đã được cài tại `.local-tools/Blender.app` trên máy hiện tại.
Để tái tạo mẫu 3D → pixel sprite ở cả ba canvas, chọn thư mục output mới:

```sh
.venv/bin/python Tools/run_visual_pipeline.py \
  --output Assets/Art/Generated/blender_samples_take2
```

Kết quả gồm frames RGBA, sprite sheets, metadata, render manifests và ảnh so sánh.
Các fixture là hình học tự tạo; chưa phải mẫu Mario/Link để duyệt sản xuất.
Xem `Tools/Blender/README.md` để biết quy ước camera, scale và pivot.

## Unity

Unity Hub nằm tại `.local-tools/Unity Hub.app`; Unity CLI đi kèm ở
`.local-tools/Unity Hub.app/Contents/Resources/unity`.
Editor đang dùng là Unity 6.3 LTS `6000.3.30f1` Apple Silicon, cài chuẩn tại
`/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app`.
`Tools/setup_unity_project.py` đọc dữ liệu template Universal 3D có sẵn trong Editor,
kiểm tra conflict trước khi copy vào workspace, chọn URP 17.3.0 từ package đi kèm
Editor và thêm `com.unity.2d.sprite` 1.0.0. Script không chạy Unity Editor.
Không tạo repo/cloud project hay commit tự động.

```sh
.venv/bin/python Tools/setup_unity_project.py
```

Unity đã đăng nhập và có giấy phép hoạt động. Compile, sprite import, render scene,
3 Edit Mode tests và 2 Play Mode tests đã qua. Không thay đổi bảo vệ macOS.
Scene `Assets/Scenes/HD2DPrototype.unity` dùng sprite mẫu có `.meta` được giữ trong
`Assets/Art/Prototype/`, không phụ thuộc vào output render bị Git ignore.

Mở scene rồi nhấn Play: P1 A/D + W, P2 Left/Right + Up. Đây là blockout kỹ thuật,
chưa có combat hay art Mario/Link. Có thể mở bằng menu
`SmashPixel > Prototype > Create or Open HD-2D Scene`.

```sh
.venv/bin/python Tools/validate_unity.py --mode phase
.venv/bin/python Tools/validate_unity.py --mode editmode
.venv/bin/python Tools/validate_unity.py --mode playmode
```

Đọc [MASTER_PLAN.md](MASTER_PLAN.md), [PROGRESS.md](PROGRESS.md) và
[docs/ENVIRONMENT_SETUP.md](docs/ENVIRONMENT_SETUP.md).
Đã có `Packages/`, `ProjectSettings/` và scene mẫu từ Universal 3D URP template.
Đã kiểm chứng trong Editor và Play Mode; xem `PROGRESS.md` và `docs/PHASE_02_FOUNDATION.md`.

## Cấu trúc

```text
SmashPixel/
├── AGENTS.md
├── MASTER_PLAN.md
├── PROGRESS.md
├── References/
├── Tools/
│   ├── Blender/
│   └── SpritePipeline/
├── docs/
└── Assets/
```

Ảnh trong `References/` do Project Owner cung cấp, dùng làm tham chiếu thị giác.
Không coi việc cung cấp ảnh là bằng chứng về quyền phân phối model, texture,
animation hay các tài nguyên Nintendo.
