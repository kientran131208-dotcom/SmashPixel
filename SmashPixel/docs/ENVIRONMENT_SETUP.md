# Môi trường phát triển

Cập nhật 05/12/2026, Asia/Ho_Chi_Minh. `environment_report.json` ghi phiên bản thực tế.

## Đã chạy được

- Python 3.11.8, virtualenv `.venv/`, Pillow 12.3.0.
- Blender 4.5.16 LTS tại `.local-tools/Blender.app`.
- Unity Hub 4.0.2 tại `.local-tools/Unity Hub.app`, CLI đi kèm 1.0.1.
- Unity 6.3 LTS `6000.3.30f1` tại `/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app`.
- Unity đã đăng nhập, license hoạt động, compile/import/render và Edit/Play Mode tests đã qua.
- Package versions được đồng bộ từ manifest chính thức của Editor, khóa bằng `Packages/packages-lock.json`.

Bản cài portable trong `.local-tools/UnityEditors/` là bản cũ giữ lại, không dùng làm
Editor mặc định. Sau đó đã cài chuẩn qua Unity Hub và mở bằng LaunchServices.
Đánh giá app-bundle riêng lẻ vẫn trả Unnotarized Developer ID, nhưng macOS cho khởi chạy
bản cài chuẩn và toàn bộ kiểm chứng Unity đã chạy thành công. Không sửa Gatekeeper,
xóa quarantine hay thay đổi bảo vệ hệ thống. Các app/bộ cài/virtualenv không đưa vào Git.

## Lệnh thường dùng

Chạy từ SmashPixel/:

```sh
.venv/bin/python Tools/check_environment.py --output docs/environment_report.json
.venv/bin/python Tools/validate_unity.py --mode phase
.venv/bin/python Tools/validate_unity.py --mode editmode
.venv/bin/python Tools/validate_unity.py --mode playmode
```

Chạy tuần tự, đóng Editor dùng cùng project trước khi chạy batch. Mỗi lần có log riêng
trong `Artifacts/Unity/`; phase validation yêu cầu báo cáo mới và test mode đọc XML thật.

`Tools/setup_unity_project.py` phục vụ khởi tạo workspace mới từ template chính thức;
không chạy lại để ghi đè project đã có. Template cũ có thể chứa package API không hợp
Editor mới; script đồng bộ các package trực tiếp theo phiên bản Editor cung cấp.

Pillow đáp ứng xử lý sprite tự động. Chưa chọn/cài pixel editor GUI cho chỉnh art thủ công.
Blender pipeline đã có mẫu chạy thật; xem `Tools/Blender/README.md`.

Nguồn công cụ và phiên bản: `TOOLCHAIN_SOURCES.json`, `unity_package_alignment.json`.
Kết quả thực tế: `UNITY_VALIDATION.json` và `PROGRESS.md`.
