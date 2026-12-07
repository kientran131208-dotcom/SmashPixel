# Điều khiển kiểu SSF2 — 07/12/2026

## P1

- WASD: trái/phải, W nhảy/double jump, S ngồi/drop-through.
- P: đánh thường; bấm ba lần để nối jab. Trên không dùng aerial.
- O: special. Link giữ O gồng cung, thả O bắn; ngang+O boomerang,
  xuống+O rút bom, khi cầm O hoặc P ném. Mario O fireball, ngang+O Cape,
  xuống+O Star Spin. W+O dùng hồi sân của nhân vật.
- P+O: vào gồng smash trên đất; giữ P, nhả P để đánh.
- Bấm hướng và P cùng nhịp trên đất: smash theo hướng. Giữ hướng trước rồi
  bấm P là tilt/dash attack. W+P cùng nhịp là up smash, không tiêu hao nhảy.
- I: giữ khiên; I+trái/phải lăn, I+S né tại chỗ; bấm I trên không air dodge,
  đúng cửa sổ tiếp đất thì tech. Giữ I rồi bấm P cũng có thể grab out of shield.
- U: grab/hook. Khi đang giữ, P hoặc U pummel 1% (tối đa 4), hướng mới nhấn
  chọn ném. Link trên không dùng U để hook hoặc tether khi đủ gần mép.
- 1: taunt, có thể kèm hướng.
- O không hướng khi Final meter đầy: Final. Special theo hướng vẫn dùng được
  để hồi sân/ra chiêu. Shift+O của Link vẫn là tên bom.
- Shift trái: đi bộ/giữ hướng và các biến thể back-air/tên bom. Shift là
  modifier riêng của P1; Shift phải dành cho P2.

## P2 trên Mac không có numpad

- Phím mũi tên: di chuyển, nhảy và xuống.
- J: attack; K: special; L: shield; H: grab; 2: taunt.
- J+K hoặc hướng+J cùng nhịp: gồng smash, nhả J để đánh.
- L+hướng: lăn/né; lên+K hồi sân; K không hướng khi đầy meter là Final.
- Shift phải là modifier P2.
- Nếu có numpad, có thể dùng Num3 attack, Num2 special, Num1 shield, Num4
  taunt. Grab vẫn dùng H. Các phím này không đè P1 U/I/O/P.

## Phím giao diện của SmashPixel

- Enter bắt đầu trận từ màn chọn, Esc về chọn nhân vật, R chơi lại khi kết quả.
- Tab đổi Local/Utility ở màn chọn. T đổi 3 phút/vô tận tại màn chọn.
- M mở danh sách chiêu, Tab đổi người xem trong bảng; PgUp/PgDn duyệt sprite Mario.
- N ẩn/hiện Bot Debug trong trận Utility.

Đây là bố cục SSF2 cho các hành động chiến đấu, với P2 bổ sung phím chữ để dùng
được trên Mac. Menu, meter Final, hồi sân kéo đối thủ của Mario và luật chiêu
của SmashPixel vẫn dùng hệ thống hiện hành. Không thêm chức năng pause/remap
phím tùy ý trong mốc này. AI tiếp tục gọi API hành động, không giả lập bàn phím.

Nhịp motion cập nhật: đòn thường/aerial mặc định 0,44s, smash 0,78s cho cả hai
nhân vật. Các đòn có timing riêng, chuỗi jab, grab, né và hồi sân giữ thông số
riêng. Up-air Link dùng 15 frame đầu của uair; bốn frame cuối là biến thể chọc
ngang đổi hướng nên không ghép vào động tác chọc lên.
