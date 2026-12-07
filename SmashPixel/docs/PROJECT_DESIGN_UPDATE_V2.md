# SMASHPIXEL — PROJECT DESIGN UPDATE V2

Cập nhật MASTER_PLAN.md, AGENTS.md, GAME_DESIGN.md và các tài liệu liên quan theo những yêu cầu dưới đây. Các yêu cầu này được ưu tiên hơn thiết kế trước đó nếu có mâu thuẫn.

## 1. Source Game

Thay đổi phiên bản tham chiếu từ Super Smash Bros. 64 sang Super Smash Bros. Ultimate (2018).

- Mario: Model từ Super Smash Bros. Ultimate, trang phục mặc định.
- Link: Model từ Super Smash Bros. Ultimate, ưu tiên trang phục Hero of the Wild màu xanh lá.
- Stage: Battlefield từ Super Smash Bros. Ultimate.
- Moveset: Dựa trên Super Smash Bros. Ultimate.

Không sử dụng model Nintendo 64 làm tài nguyên chính.

## 2. Art Direction

Phong cách đồ họa mong muốn là HD-2D Platform Fighter.

- Nhân vật sử dụng 2D Pixel Art Sprite.
- Nguồn tạo sprite là model 3D và animation từ Super Smash Bros. Ultimate khi có quyền sử dụng phù hợp.
- Nhân vật có đường viền rõ ràng, pixel sắc nét, màu sắc chi tiết và đổ bóng theo phong cách pixel art.
- Map Battlefield giữ cấu trúc và phối cảnh 3D.
- Background giữ phong cảnh thác nước, đảo nổi, bầu trời và phế tích.
- Gameplay hoạt động trên mặt phẳng XY.

Không đơn thuần pixel hóa toàn bộ màn hình để thay thế cho sprite art nhân vật.

Sử dụng các ảnh tham chiếu do Project Owner cung cấp làm tiêu chuẩn về phong cách.

## 3. Environment Setup Update

Ngoài những công cụ trong Phase 00, kiểm tra và cài đặt khi cần:

- Blender.
- Python 3.
- Python virtual environment.
- Pillow.
- LibreSprite hoặc công cụ pixel art tương đương.
- Công cụ xử lý texture và sprite sheet phù hợp.

Ưu tiên công cụ miễn phí và có thể tự động hóa. Không mua plugin hoặc phần mềm khi chưa được Project Owner phê duyệt.

## 4. Asset Research

Tìm kiếm và kiểm tra:

- Mario Ultimate 3D Model.
- Link Ultimate 3D Model, Hero of the Wild Costume.
- Battlefield Ultimate Stage Model.
- Character Textures.
- Character Rig and Skeleton.
- Animation Clips.
- Character Weapons.
- Stage Textures and Background.

Kiểm tra định dạng, khả năng import, nguồn gốc và quyền sử dụng của từng tài nguyên.

Không giả định rằng model có sẵn rig hoặc animation.

Nếu thiếu quyền sử dụng hoặc không tìm thấy tài nguyên đầy đủ, ghi nhận blocker và dùng placeholder hoặc tài nguyên được cấp phép để tiếp tục phát triển.

## 5. Automated Sprite Generation Pipeline

Xây dựng hệ thống chuyển đổi model 3D sang 2D Pixel Art Sprite Sheet.

Pipeline:

3D Model → Blender → Animation → Orthographic Rendering → Pixel Art Processing → PNG Frames → Sprite Sheet → Unity.

Codex chịu trách nhiệm viết các script tự động hóa bằng Python và Blender Python API.

Các tính năng:

- Import model.
- Kiểm tra texture và rig.
- Import hoặc tạo animation.
- Orthographic Camera.
- Fixed character scale.
- Fixed sprite pivot.
- Transparent background.
- Cel shading.
- Palette quantization.
- Pixel outlines.
- Optional dithering.
- Nearest-neighbor filtering.
- Batch rendering.
- Sprite sheet generation.
- Animation metadata export.
- Automated Unity sprite import.

Thử nghiệm các độ phân giải sprite canvas:

- 96x96.
- 128x128.
- 192x192.

Đây là các giá trị thử nghiệm. Giữ tỷ lệ pixel đồng nhất giữa hai nhân vật và chừa đủ không gian cho kiếm, vũ khí và các đòn đánh.

Không tự động áp dụng cho toàn bộ animation trước khi Project Owner phê duyệt chất lượng sprite mẫu.

Tạo visual prototype với idle animation của Mario và Link trước.

## 6. Unity Rendering Architecture

Sử dụng Unity Universal 3D URP.

- Fighter physics root hoạt động bằng Physics2D.
- Fighter visuals sử dụng SpriteRenderer.
- Fighter animation sử dụng Animator hoặc hệ thống sprite animation tùy chỉnh.
- Battlefield visuals sử dụng 3D meshes.
- Collider của map được xây dựng độc lập bằng Collider2D.
- Camera sử dụng Orthographic Projection.
- Sprite sử dụng Point Filtering.
- UI được render ở độ phân giải màn hình.
- Có hệ thống điều chỉnh ánh sáng và màu sắc để nhân vật hòa hợp với map.

Không buộc logic gameplay phụ thuộc vào model hoặc sprite cụ thể.

## 7. Updated Character Movesets

Mario:

- Normal Attack.
- Strong Attack.
- Aerial Attack.
- Fireball.
- Cape.
- Super Jump Punch.
- F.L.U.D.D.

Link:

- Sword Attack.
- Strong Sword Attack.
- Aerial Attack.
- Bow and Arrow.
- Boomerang.
- Spin Attack.
- Remote Bomb.

Triển khai các kỹ năng theo từng mốc. Không bắt buộc tái tạo toàn bộ frame data chính xác của Ultimate trong MVP.

## 8. Updated Project Phases

Phase 00: Environment Setup.

Phase 01: Codex and Unity Integration.

Phase 02: Project Foundation.

Phase 03: Asset Acquisition and Validation.

Phase 04: 3D Model and Animation Processing.

Phase 05: Automated Pixel Sprite Generation.

Phase 06: HD-2D Rendering and Visual Prototype.

Phase 07: Stage and Movement System.

Phase 08: Combat System.

Phase 09: Mario and Link Character System.

Phase 10: Match System.

Phase 11: Basic Enemy AI.

Phase 12: Advanced AI and Algorithms.

Phase 13: UI, Audio and Game Feel.

Phase 14: Testing, Balancing and Optimization.

Phase 15: Final Build and Documentation.

## 9. First Visual Milestone

Sản phẩm đồ họa đầu tiên cần đạt:

- Mario và Link có idle animation.
- Nhân vật có chất lượng pixel art tương đồng với ảnh tham chiếu.
- Hai nhân vật có tỷ lệ kích thước hợp lý.
- Battlefield xuất hiện với đầy đủ nền chính và ba nền phụ.
- Camera có góc nhìn phù hợp với platform fighting.
- Có thể thử nghiệm các độ phân giải sprite và phong cách ánh sáng khác nhau.

Yêu cầu Project Owner đánh giá visual prototype trước khi sản xuất hàng loạt animation.

Các yêu cầu về Combat System, AI, kiểm thử, quản lý Git, tài liệu và quy trình làm việc trong Master Plan trước đó vẫn được giữ nguyên.