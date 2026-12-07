# Game Design

## Trải nghiệm và hình ảnh

SmashPixel dùng pixel art 2D cho fighter, sân và phông cảnh. Concept gồm Ember Courier,
Tide Warden và sân Cascade. Ảnh tham chiếu định hướng silhouette, tương phản và
không khí đảo nổi, thác nước, phế tích. Xem `PIXEL_ART_DIRECTION.md`.

## Movement và combat

Physics2D trên XY, visual độc lập với collision. Hướng thiết kế MVP là damage %,
knockback, hitstun, stock và KO ngoài blast zones. Tuning ban đầu là dữ liệu thử nghiệm,
không phải frame data Ultimate chính xác. Chi tiết yêu cầu từ Master Plan cũ chưa có.

## Moveset theo mốc

Ember Courier, hướng bộ chiêu thử nghiệm:

- Mốc A: Normal Attack, Strong Attack, Aerial Attack.
- Mốc B: đạn than hồng và đòn bật lên từ tư thế thấp.
- Mốc C: phản đòn bằng găng và cú lao ngắn.

Tide Warden, hướng bộ chiêu thử nghiệm:

- Mốc A: Sword Attack, Strong Sword Attack, Aerial Attack.
- Mốc B: sóng kiếm và cú chém hồi sân.
- Mốc C: thế thủ và đòn phản kích.

Mỗi đòn định nghĩa startup/active/recovery, damage, knockback, hitstun và điều kiện
kích hoạt bằng dữ liệu. Special/projectile có ownership, lifetime và quy tắc despawn.
Thứ tự trên là đề xuất triển khai; tất cả kỹ năng chưa được thực hiện.

## AI

AI cơ bản đi qua cùng input adapter như người chơi. Bắt đầu bằng state machine
cho tiếp cận, attack, evade và recovery; đánh giá bằng scenario có seed trước khi
chọn thuật toán nâng cao. Không đưa học tăng cường vào MVP khi chưa có nhu cầu cụ thể.

## Scene prototype

Tách `FighterRoot`, `FighterVisual`, `StageVisual`, `StageCollision`, `CameraRig` và
`ScreenSpaceUI`. Dùng một nền chính và ba nền phụ. Stage collision được khai báo độc lập với hình ảnh sân. Thay đổi sprite không được đổi hitbox gameplay.

## Duyệt visual

Duyệt pose tĩnh của hai fighter tại canvas 96×96 trước khi vẽ idle. Giữ cùng mật độ pixel và pivot chân.
Đánh giá silhouette, màu, outline, shading, scale và hòa ánh sáng. Placeholder
hình học chỉ dùng kiểm tra pipeline, không được ghi nhận là đã hoàn thành visual milestone.
