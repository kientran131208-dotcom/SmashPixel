# Hiển thị dữ liệu Utility AI

Bật mặc định trong trận VS Utility AI. Nhấn **N** hoặc nút ở góc trên phải để
ẩn/hiện. Hai người chơi, menu, kết quả và bảng chiêu M không vẽ lớp này.

## Các đường trên sân

- Xanh cyan: đường nối bot–đối thủ, khoảng cách Euclid; các đoạn ngang/dọc cho
  biết chênh vị trí. Đơn vị `u` là world unit Unity, không quy đổi sang mét.
  ΔX/ΔY có dấu nằm trong bảng thông tin.
- Đường tới mép gần nhất, chuyển đỏ khi còn dưới 1u theo chiều ngang.
- Đường vàng đứt: quỹ đạo nếu thả cung với mức gồng hiện tại. Điểm xuất phát,
  vận tốc, kích thước tên và trọng lực dùng chung dữ liệu với tên thật.
- Đường tên đang bay: cyan nếu bot sở hữu, cam/đỏ nếu thuộc đối thủ. Sau phản
  tên, màu đi theo chủ mới ở lần cập nhật tiếp theo.
- Dấu X cuối đường: điểm tiếp xúc dự đoán đầu tiên với sân hoặc fighter,
  kèm tên đối tượng và thời gian ước tính. Bỏ qua collider người bắn và trigger.
- Mũi tên xanh lá: lệnh di chuyển/nhảy gần nhất gửi qua FighterAgentControl.

## Bảng trạng thái

Bảng đọc dữ liệu thực: trạng thái FSM, lý do quyết định gần nhất, trạng thái
đối thủ, khoảng cách, thời gian tới quyết định kế tiếp, phần chờ phản ứng đạn,
ước tính đạn chạm theo thuật toán phòng thủ đang dùng, động tác hiện tại,
hồi né, máu khiên, lượt nhảy/hồi sân còn lại, nhịp special/grab của chính sách AI.

Link có hồi bom/boomerang/tên bom và ngòi bom cầm tay; Mario có hồi chăn/Spin.
Các số là thời gian còn lại từ timestamp gameplay, không phải bộ đếm giả.
Hồi chiêu về 0 chưa đủ để dùng nếu đang bận động tác, khựng, bị bắt hoặc sai
điều kiện trên đất/trên không. Không gán cooldown tự tạo cho các chiêu không có.

Điểm đánh thường/mạnh/special/grab chỉ hiện khi AI thực sự chạy bước chấm điểm.
`-1` nghĩa là ứng viên không đủ điều kiện. Các ưu tiên hồi sân, né đạn, khiên,
combo và chộp/chiêu theo tình huống có thể đi trước/ghi đè bước chọn điểm;
lý do quyết định và tên động tác hiện tại giúp phân biệt các trường hợp này.

## Giới hạn dự đoán

Cập nhật đồ thị/bảng tối đa 10 lần/giây. Mỗi đường lấy mẫu 0,05s, tối đa 2s;
vẽ tối đa 8 tên đang bay và 2 đường xem trước khi gồng. Dừng ở tiếp xúc đầu
tiên hoặc hết lifetime. Đây là ước tính khi các collider giữ vị trí hiện tại,
không dự đoán người chơi sẽ đổi hướng, nhảy, khiên hay phản tên. Thời gian
nguy cơ trong bảng lấy trực tiếp từ AI (cửa sổ xem trước tối đa 0,45s), có tính
chuyển động ngang của bot theo thuật toán hiện hành nên có thể khác nhãn
điểm chạm với mục tiêu đứng yên trên đường vẽ. Lớp quỹ đạo dành cho tên cung;
không ngoại suy chuỗi nảy fireball hoặc bom/boomerang.

BotDebugOverlay được gắn tự động khi AIMatchModes khởi tạo ở runtime, hoạt
động trong Editor và bản build. Chỉ đọc dữ liệu và truy vấn physics; không
phát chiêu, đổi input/transform/ownership, tiêu hao RNG hay chạy mô hình AI
thứ hai để minh họa. Tắt hiển thị ngừng các truy vấn dự báo của lớp này.
