# SmashPixel — Master Plan

Cập nhật: 05/12/2026 (Asia/Ho_Chi_Minh).

## Mục tiêu

Tạo platform fighter pixel art 2D với hai fighter và một sân nguyên gốc.
Fighter, mặt sân, nền xa và hiệu ứng môi trường cùng dùng lưới pixel. Gameplay chạy trên XY.
Mốc đầu tiên là visual prototype, sau đó phát triển movement, combat và AI.

Hướng hình ảnh hiện tại nằm tại `docs/PIXEL_ART_DIRECTION.md`, thay yêu cầu hình ảnh trong V2.
Ảnh tham chiếu nằm trong `References/`.
Không có Master Plan trước đó trong workspace. Các yêu cầu cũ về combat, AI, Git,
kiểm thử chưa thể đối chiếu; thiết kế dưới đây là baseline mới, chưa phải bản khôi phục.

## Kiến trúc

- Unity Universal 3D URP: Editor 6000.3.30f1 Apple Silicon, URP 17.3.0.
  Project đã qua compile/import/render, Edit Mode và Play Mode tests. Phase 01/02 hoàn thành.
- FighterRoot: Rigidbody2D, Collider2D, input, state, hitbox/hurtbox; visuals là child.
- FighterVisual: SpriteRenderer và Animator hoặc bộ phát sprite theo metadata.
- StageVisual: các lớp sprite 2D. StageCollision: Collider2D độc lập với lớp hình ảnh.
- Orthographic camera nhìn vào mặt phẳng XY. UI dùng độ phân giải màn hình.
- Cấu hình ánh sáng/màu sprite để hòa với stage; giữ pixel sắc nét, không pixel hóa UI.
- Combat data tách khỏi art để thay placeholder mà không sửa luật gameplay.

## Asset và phong cách

Bản concept chọn Ember Courier, Tide Warden và sân Cascade. Tham chiếu ảnh
người dùng cho nét viền, khối bóng, độ đọc silhouette và cảnh đảo nổi.

`Vẽ pixel 2D → PNG frames → sheet + metadata → Unity`.

Duy trì mật độ pixel thống nhất và pivot chân. Vẽ môi trường thành các lớp riêng.
Blender đã kiểm chứng pipeline 3D ở Phase 04. Hướng hình ảnh hiện tại dùng PNG vẽ
trực tiếp cho cả fighter và stage.

## Các giai đoạn và điều kiện hoàn thành

### Phase 00 — Environment Setup

Kiểm tra Git, Python 3, virtualenv, Pillow, Blender, Unity Hub/Editor và LibreSprite
hoặc công cụ tương đương. Dùng công cụ miễn phí, ưu tiên tự động hóa. Hoàn thành khi
versions được ghi lại và chạy được smoke test pipeline; tool còn thiếu phải được báo.

### Phase 01 — Codex and Unity Integration

Chốt Editor/URP, tạo Unity project, kiểm tra edit/compile/play bằng workflow có sẵn.
Hoàn thành khi mở được scene thử nghiệm và ghi rõ cách kiểm tra console.

### Phase 02 — Project Foundation

Tách input, movement, combat data, visuals và match state. Thiết lập layers,
collision matrix, folder conventions và cấu hình Physics2D.

### Phase 03 — Asset Acquisition and Validation

Xác thực nguồn, quyền và báo cáo import cho hai fighter mẫu, đạo cụ kiếm và các
mesh sân/nền của prototype nguyên gốc. Đã hoàn thành với 6 mẫu CC0.
Xem `docs/PHASE_03_ASSETS.md`.

### Phase 04 — 3D Model and Animation Processing

Import model vào Blender, kiểm tra scale/material/rig, chọn hoặc tạo idle, cấu hình
orthographic camera, cel shading, pivot, transparent render và batch frames.

### Phase 05 — Automated Pixel Sprite Generation

Xử lý palette, outline, dithering tùy chọn, PNG frames, sheet và metadata.
Thử 96/128/192 với idle của hai nhân vật; kiểm tra scale và vùng vũ khí.

### Phase 06 — HD-2D Rendering and Visual Prototype

Đặt hai idle sprite trên sân Cascade với một nền chính, ba nền phụ, lớp nền xa
và camera orthographic. Duyệt concept và mẫu idle trước khi mở rộng animation.

### Phase 07 — Stage and Movement System

Movement XY, chạy/nhảy, tiếp đất, nền xuyên một chiều và biên stage. Chốt các thông số
movement bằng thử nghiệm; chưa cam kết khớp frame data Ultimate.

### Phase 08 — Combat System

Hitbox/hurtbox, damage %, knockback, hitstun, hitstop và quyền ưu tiên state.
Kiểm tra nhiều hit, reset state và tương tác với nền.

### Phase 09 — Fighter Character System

Tích hợp dần normal/strong/aerial rồi các special trong `docs/GAME_DESIGN.md`.
Mỗi kỹ năng có dữ liệu, projectile/lifetime nếu có và quy tắc interrupt rõ ràng.

### Phase 10 — Match System

Spawn, stocks, timer, KO, respawn, kết quả và restart. Kiểm thử tình huống KO đồng thời.

### Phase 11 — Basic Enemy AI

AI cơ bản dùng chung input interface với người chơi: tiếp cận, đánh, nhảy và hồi sân.
Chưa mặc định sử dụng machine learning.

### Phase 12 — Advanced AI and Algorithms

Chọn thuật toán sau baseline có đo lường; so sánh decision quality, recovery và chi phí.
Ghi seed/scenario để lặp lại thử nghiệm. Yêu cầu AI cũ chưa được cung cấp.

### Phase 13 — UI, Audio and Game Feel

HUD, menu, audio có quyền dùng, feedback hit và camera phù hợp mà vẫn đọc được hành động.

### Phase 14 — Testing, Balancing and Optimization

Kiểm thử gameplay, các trận AI có seed, profiler trên máy đích, sprite memory,
draw calls, physics và độ ổn định. Chốt ngân sách hiệu năng khi có target platform.

### Phase 15 — Final Build and Documentation

Build tái tạo được trên nền tảng đã chốt, hướng dẫn chạy, danh mục giấy phép,
known issues và báo cáo kiểm thử. Chưa cam kết nền tảng phát hành.

## Visual milestone đầu tiên

- Ember Courier và Tide Warden đều có idle animation theo concept đã duyệt.
- Tỷ lệ giữa hai nhân vật hợp lý; không clipping kiếm/vũ khí, pivot không trượt.
- Cascade có một nền chính, ba nền phụ và phông nền pixel với thác nước, đảo nổi và phế tích.
- Camera orthographic và Point filtering cho toàn bộ sprite.
- Có thể đổi 96/128/192 và preset ánh sáng để so sánh.
- Có biên bản Project Owner đánh giá và quyết định trước khi sản xuất hàng loạt.

## Điều chưa chốt

Target platform, input layout, match defaults và frame timings cần
được quyết định khi vào phase tương ứng. Chưa có model/rig/animation hợp lệ;
placeholder cho phép tiếp tục xây công cụ nhưng không thay thế bước duyệt art.

## Trạng thái prototype hiện hành

Prototype hiện dùng costume Mario/Link từ các file Scratch do người dùng gửi,
HUD Health Counter và sân ExpandedStagePreview. Đã có movement, một đòn đánh
cho mỗi nhân vật, damage/knockback/hitstun, 3 stocks, timer 3 phút và kết quả/
restart. Đây là mốc cơ bản của Phase 08/10; Phase 09 bộ chiêu mở rộng và
Phase 11 AI chưa làm. Danh sách còn lại và bằng chứng kiểm thử ở PROGRESS.md.

## Ba mode AI theo lựa chọn của Project Owner

1. Utility AI dùng FSM và chấm điểm, có thể chơi thử và đổi về hai người.
2. Reinforcement Learning dùng PPO và self-play sau khi thiết lập môi trường ML-Agents.
3. Hybrid dùng demonstration người chơi, Behavioral Cloning và PPO/self-play.

Chung điều khiển và luật combat cho cả ba mode. Lộ trình và trạng thái thực tế lưu tại docs/AI_MODES.md.
