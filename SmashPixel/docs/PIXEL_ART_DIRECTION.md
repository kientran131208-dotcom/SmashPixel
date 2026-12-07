# Hướng hình ảnh SmashPixel — Pixel art 2D

Fighter, sân và phông cảnh đều được vẽ trực tiếp trên lưới pixel. Ảnh đính kèm
định hướng nét viền đậm, các mảng sáng tối, độ rõ của dáng nhân vật và không khí
đảo nổi, thác nước, phế tích.

- **Ember Courier** có dáng thấp, trọng tâm dồn về trước, áo cam và khăn sáng
  để đọc rõ tư thế đánh gần.
- **Tide Warden** có dáng cao hơn, áo choàng chàm, tóc bạc và kiếm xanh ngọc với
  đường viền sáng. Tư thế giữ vũ khí tách khỏi thân để dễ đọc tầm kiếm.
- **Cascade** dùng đảo đá, tinh thể, thác xa và nắng vàng. Một nền chính, hai nền
  phụ thấp và nền cao lệch phải tạo bố cục trận đấu.

Hai sprite đứng tĩnh dùng canvas 96×96 RGBA và chung đường chân ở Y=94 tính từ
mép trên. Sân dùng lưới 480×270, gồm hai lớp riêng cho cảnh xa và địa hình.
`concept_preview.png` phóng 3× bằng nearest-neighbor. Dáng nhân vật trong
ảnh ghép dùng tỷ lệ duyệt art. Kích thước world và collider sẽ được chốt khi
lắp scene.

Bản này để duyệt dáng, màu và bố cục. Art hiện có là pose tĩnh và chưa được
gắn vào scene Unity. Sau khi duyệt concept, vẽ idle, chốt pivot nhập thực tế,
đặt sprite stage qua SpriteRenderer và kiểm tra collider độc lập bằng Physics2D.

Các PNG và preview nằm trong `Assets/Art/PixelConcept/`. Vẽ lại từ nguồn bằng
`.venv/bin/python Tools/PixelArt/draw_concept.py`.
