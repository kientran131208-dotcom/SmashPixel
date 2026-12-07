# Ba chế độ AI của SmashPixel

## Mốc 1 — Utility AI

Mario do người chơi điều khiển, Link do bot điều khiển khi chọn Utility AI. Nút 2 Players trả Link về bàn phím. Đổi mode khởi động lại ván.

FighterAgentControl nhận FighterDecision gồm hướng di chuyển, yêu cầu nhảy, hướng nhìn, giữ khiên và một hành động. Motor tiêu thụ di chuyển/nhảy qua FighterInputSource. Các chiêu đi qua FighterCombat và FighterDefense, cùng giới hạn với người chơi.

UtilityFighterAI dùng FSM Waiting, Approach, Attack, Defend, Recover. Quyết định cách nhau 0,18–0,23 giây. Điểm đánh thường dựa trên khoảng cách và chênh lệch độ cao. Điểm đòn mạnh tăng khi đối thủ bị choáng hoặc damage cao. Special có điểm ở tầm xa và khoảng nghỉ riêng 1,1 giây để bot có thời gian tiếp cận giữa các lần bắn. Bot giữ khoảng an toàn với mép collider sân và dùng Recovery khi rơi ngoài sân. Đạn bay tới được kiểm tra mỗi frame với thời gian nhận biết 0,04 giây, độc lập nhịp chọn đòn. Bot canh cửa sổ bất tử để lăn qua đạn, né tại chỗ nếu sát mép, dùng khiên khi đang hồi né. Đạn cùng phe, bay xa dần hoặc lệch độ cao được bỏ qua. Đây là bộ luật và thông số khởi đầu để chơi thử.

## Mốc 2 — Reinforcement Learning

Đã nối Unity ML-Agents 4.0.0 và policy ONNX vào bộ điều khiển chung. Môi trường Python 3.10.12 riêng được khóa trong Tools/Training/requirements-lock.txt. Có scene RLTraining và script PPO/self-play chạy bằng Unity Editor.

32 observation gồm vị trí và vận tốc hai fighter tương đối với sân, grounded, busy, invulnerable, damage, stocks, shield health, lượt recovery và projectile đang gần. Có thêm player index và projectile gần nhất. Dữ liệu chỉ gồm trạng thái game có thật.

Action gồm di chuyển trái/đứng/phải, nhảy, đánh thường, strong, special, recovery, khiên và né. Hành động bị khóa theo grounded, busy, vỡ khiên và lượt recovery thông qua các hàm combat hiện có.

Reward thử nghiệm theo damage thực nhận, stock và kết quả trận, cùng bonus hồi sân nhỏ có giới hạn theo stock. Theo dõi riêng số lần tự rơi, khả năng hồi sân và tỷ lệ thắng để phát hiện reward sai. Đã chạy PPO/self-play 20.000 bước mục tiêu, xuất checkpoint ở bước 20.116 và model Assets/AI/Models/SmashPixelRL.onnx. Checkpoint thử đường truyền huấn luyện đã đạt kiểm thử inference. Lượt đánh giá cuối gồm 5 trận, mỗi trận 30 giây, RL thua 5 trước Utility AI. Policy inference có lấy mẫu ngẫu nhiên nên kết quả giữa các lượt thử có thể khác nhau. Cần huấn luyện và đánh giá dài hơn để nâng chất lượng chơi.

## Mốc 3 — Hybrid

Tạm dừng theo yêu cầu Project Owner để tập trung vào phản xạ phòng thủ của bot.

Thêm bộ ghi demonstration từ thao tác người chơi theo cùng observation/action của môi trường RL. Ghi episode trọn ván, cấu hình input và phiên bản game. Kiểm tra dữ liệu trước khi huấn luyện.

Dùng Behavioral Cloning từ demonstration trong quá trình huấn luyện PPO, tiếp tục self-play và xuất policy riêng. Phân biệt dataset, seed và checkpoint của RL thuần với Hybrid để so sánh có thể tái lập.

## Trạng thái giao diện

2 Players và Utility AI có thể chọn. RL mở khi policy thử nghiệm đã gắn, có nhãn RL · THỬ NGHIỆM. Hybrid tiếp tục chờ demonstration và huấn luyện. Cách tái tạo môi trường, train và đưa model vào game ghi tại Tools/Training/README.md.

## Nguồn kỹ thuật cho mốc huấn luyện

ML-Agents hỗ trợ cấu hình PPO, behavioral cloning và self-play. Chi tiết cấu hình và phiên bản được kiểm tra lại khi cài môi trường huấn luyện.

[Training ML-Agents](https://unity-technologies.github.io/ml-agents/Training-ML-Agents/), [Training Configuration File](https://unity-technologies.github.io/ml-agents/Training-Configuration-File/).

## Grab / pummel / throw của Utility — 07/12/2026

Grab là ứng viên có điểm riêng, không chỉ là nhánh khi đối thủ giữ khiên.
Chỉ thử khi bot/đối thủ ở trên đất, lệch cao <0,65u, trong tầm 1,1u Mario hoặc
1,65u Link, đối thủ không bị bắt/bất tử/khóa trận và bot được phép hành động.
Giữ khiên được ưu tiên 4,5 điểm, khựng 3,5; trung lập 1,9+noise, so với các
ứng viên đánh hiện hành. Thời gian chờ thử grab 1,4s là nhịp của chính sách AI,
không thêm cooldown vào kỹ năng của người chơi. Khi đang giữ còn kéo dài nhịp
thử lại ít nhất 0,8s để không thả xong lập tức tái chộp.

Sau bắt, bot chốt một kế hoạch pummel cho lần giữ đó. Ở giữa sân với % thấp,
chọn 2 hoặc tối đa 4 lần 1%; gần mép/đối thủ >=60% thường 1 lần; >=100% ném
ngay. Chờ từng animation pummel xong mới bắt đầu lần kế. Nếu còn dưới 0,8s
trước hết hạn giữ thì ưu tiên ném. Bốn pummel dùng finisher hiện có, không cộng
thêm sát thương của một đòn ném thường.

Ném chọn theo tọa độ thế giới: gần mép (<2u) ném ra cạnh gần nhất, dù cần
forward hay back throw; giữa sân >=70% ném lên, thấp hơn ném xuống để nối đòn.
Bot Debug ghi điểm grab, nhịp thử lại, tiến độ pummel và lý do chọn hướng ném.
Các API damage/capture/interrupt và giới hạn bốn pummel của người chơi giữ nguyên.
