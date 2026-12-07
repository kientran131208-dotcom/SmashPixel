# Bộ chiêu Link SSF2 — prototype tích hợp đầy đủ

Cập nhật 07/12/2026. Giữ model/palette Link SSF2. Đây là thông số prototype của
SmashPixel, chưa sao chép frame data/cân bằng SSF2. Mario giữ bộ điều khiển hiện có.

## Phím

P1 dùng A/D di chuyển, W nhảy hai lần, S hướng xuống. P2 dùng các phím mũi tên.
Phím theo SSF2, xem [CONTROLS.md](CONTROLS.md): attack P/J, special O/K,
grab U/H, shield I/L, taunt 1/2. Smash bằng P+O / J+K hoặc hướng mới nhấn cùng
attack trên đất; giữ attack rồi thả. Shield+hướng dùng né/lăn; lên+special hồi sân.
Special không hướng khi meter đầy dùng Final. M mở/đóng bảng chiêu. Shift trái
modifier P1, Shift phải modifier P2. P2 có phím chữ J/K/L/H để chơi trên Mac.

- Trên đất: đánh thường không hướng là jab 1. Bấm tiếp lần 2 và 3 để nối jab 2
  rồi cú đâm kết thúc; giữ nút không tự chạy cả chuỗi. Có tối đa hai lần bấm
  được chờ trong chuỗi, không lưu lần thứ tư. Hướng lên/xuống/ngang + đánh
  thường là chém lên/thấp/ngang. Đang chạy nhanh thì lao tới chém.
- Trên không: đánh thường không hướng là cú đá hiện tại; lên là đâm kiếm lên,
  xuống là đâm xuống, ngang là chém trước, Shift + đánh thường là đá sau.
  Các đòn trên không tiếp tục chịu trọng lực; không giữ người giữa không trung.
- Đánh mạnh thường là chém mạnh ngang; xuống + đánh mạnh là chém mạnh hai phía;
  Lên + đánh mạnh là chém mạnh lên. Lên + special là hồi sân.
- Giữ special không hướng để gồng cung, thả nút để bắn. Cung có animation riêng
  trên đất/trên không. Startup tap 0,18 giây, thêm 0,90 giây để đầy lực, 6–16%.
  Tên chịu trọng lực, giữ nguyên quỹ đạo từ bản trước.
- Ngang + special: boomerang đi ra rồi quay về người ném. Mỗi hướng hành trình
  trúng mỗi đối thủ tối đa một lần. Chỉ có một boomerang mỗi người cùng lúc.
- Xuống + special: rút bom rồi cầm trên tay, không tự ném. Sau khi rút xong vẫn
  được di chuyển/nhảy. Khi đang cầm, special O/K hoặc đánh thường P/J là ném;
  có thể kèm hướng ngang/lên/xuống để đổi đường ném. Bom có độ rơi/nảy.
- Bom có ngòi 3 giây tính từ lúc xuất hiện trên tay. Ném/rơi không khởi động lại
  ngòi; quá giờ thì nổ ngay tại vị trí hiện tại, kể cả trên tay. Vùng nổ bán kính
  1,25 gây 12% cho cả người cầm/người ném và đối thủ trong vùng, theo luật khiên/
  bất tử chung. Có đếm ngược trên HUD khi cầm và nhấp nháy lúc sắp nổ.
- Bị đánh/bị chộp khi đang cầm làm rơi bom, ngòi vẫn chạy. Reset/KO/menu dọn bom
  an toàn. Mỗi người tối đa một bom đang tồn tại; cooldown rút bom 1,4 giây.
- Shift + special không hướng: tên gắn bom, vẫn có gồng, nổ diện tích khi va chạm.
  Sát thương 10–20%, cooldown 3 giây. Không gây sát thương cho người bắn.
- Lên + special cũng dùng hồi sân xoay kiếm. Có bộ pose đầy đủ trên đất/trên không.
- Chộp trên đất: phóng/thu móc một lần trong 0,48 giây nếu hụt. Khi bắt trúng,
  chuyển thẳng sang thu dây 0,24 giây, kéo đối thủ về dần rồi giữ bằng pose đã
  thu móc; không phát đoạn phóng lần hai. Người bị giữ tạm ngưng trọng lực và
  được khôi phục khi thả/ngắt/reset để không rung do vừa kéo vừa rơi. Khi đang giữ, đánh thường/chộp để
  pummel 1% mỗi phát, tối đa 4 phát. Phát thứ tư tự thả và đánh bật đối thủ ra,
  cũng chỉ gây 1% (tổng chuỗi 4%), không cộng sát thương ném thường. Có thể nhấn
  một hướng để ném trước/sau/lên/xuống trước khi đủ bốn phát. Giữ tối đa 2,5 giây tính
  từ lúc bắt, kể cả khi liên tục pummel. Trúng đòn, KO/reset/menu đều thả đối thủ.
- Chộp trên không: đánh bằng móc xích. Khi gần mép sân, thấp hơn mặt sân và trong
  tầm khoảng 3,2 đơn vị, thay bằng tether kéo tới mép rồi leo lên. Ngay sau leo,
  đánh thường là đánh từ mép, né là lăn từ mép.
- Né trên đất dùng native roll/spot dodge; né trên không được một lần mỗi lần
  ở trên không. Khi đang hitstun và chạm đất, né là tech; đánh thường là get-up attack.
- Khiêu khích có ba animation: không hướng, lên, xuống; bị đánh sẽ ngắt.
- Final có thanh 0–100. Gây sát thương và nhận sát thương tăng thanh. Đầy thanh mới
  dùng được; bắt mục tiêu phía trước, thực hiện chuỗi đánh rồi hất văng. Mất toàn
  thanh khi dùng, kể cả đánh hụt. Reset/KO làm mất thanh. Final không đóng băng
  thời gian toàn trận; có thể bị ngắt và luôn giải phóng mục tiêu.

## Sát thương và nhịp thử nghiệm

Jab là ba đoạn sprite riêng: frame gốc 0–8, 9–17 và 18–25. Sát thương lần lượt
3%, 3%, 4%; tổng 10% chỉ khi cả ba đòn trúng. Thời lượng 0,34/0,34/0,45 giây,
hai đòn đầu mở nối từ 0,23 giây. Nếu ngừng bấm, từng đòn tự kết thúc. Sau khi
đòn 1/2 kết thúc còn 0,25 giây để bấm nối; bấm chậm hơn quay lại jab 1. Nối
nhanh có thể hủy phần thu kiếm của đòn trước. Đổi sang chiêu khác, quay hướng,
bị đánh, rời mặt đất, KO/reset đều làm mất chuỗi.

Hai đòn đầu dùng lực đẩy ngang cố định thấp, không cộng độ bật theo phần trăm
và không hất lên khi mục tiêu đang đứng đất. Hitstun 0,34 giây đủ để nối đúng
nhịp. Đòn 3 mới tăng lực hất theo phần trăm. Không kéo/teleport/bắt giữ đối thủ
để ép combo. Khiên/né vẫn chặn được, đánh hụt vẫn hụt và kết thúc chuỗi có hồi
động tác. Tech/get-up chỉ mở sau hitstun có pha bay rồi tiếp đất; không cho bấm
đánh để tự thoát hitstun của jab đang đứng đất.

Lực hất và hitstun là dữ liệu riêng trong HitReaction; các nhịp đầu của đòn
nhiều hit dùng lực giữ nhịp nhẹ, nhịp cuối mới dùng lực phóng. Tilt nhẹ giữ mục
tiêu gần hơn để nối đòn theo tình huống; up tilt dùng lực nâng riêng. Đây là
thông số lấy cảm giác combo của platform fighter, không khẳng định trùng frame
data/công thức vật lý SSF2.

Tilt lên/ngang 9%, tilt thấp 7%, dash 9%.
Smash ngang/thấp hai nhịp 8%, smash lên ba nhịp 5%, tổng nhịp 0,70 giây.
Aerial trước hai nhịp 5%, sau hai nhịp 4%, lên 11%, xuống 13%, neutral kick 11%.
Z-air 5%, boomerang đi 6%/về 4%, bom 12% trong bán kính 1,25.
Pummel 1% mỗi phát, tối đa 4 phát rồi tự đánh bật ra (tổng 4%). Ném hướng chủ động trước đó: lên 9%, các hướng khác 8%. Final bốn nhịp 4% và chốt 20%.
Ngoài chuỗi jab riêng, các đòn thường/aerial còn lại kéo dài 0,40 giây. Grab hụt 0,48 giây, thu khi trúng 0,24 giây, throw 0,45 giây,
air dodge/tech 0,35 giây, tether 0,85 giây, taunt 1,20 giây, Final 1,80 giây.
Mục tiêu bị đánh bật khỏi hitbox có thể tránh các nhịp tiếp theo.

## Animation phụ

Chào sân phát khi bắt đầu/restart; đứng mặc định không nhún ảnh. Có walk, jump
ngược, double jump, crouch, rơi/tiếp đất nhẹ/nặng, hit/flying/tumble, roll/spot,
air dodge, tech, bám/leo mép, idle-wait, khiêu khích và win/lose trên bảng kết quả.
Giữ Shift khi di chuyển để đi bộ; Shift + di chuyển/nhảy cho phép giữ hướng nhìn
để nhảy lùi. Giữ S/down trên đất để ngồi và đứng yên. Khi ngồi, capsule/hurtbox
cao 55% tư thế đứng (không thấp hơn chiều rộng capsule), giữ nguyên bề ngang và
vị trí chân. Tên bay cao có thể lướt qua đầu; tên/đòn thấp vẫn trúng. Nhả nút,
nhảy, rơi khỏi nền, ra chiêu, khiên/né, bị đánh/bắt, reset/KO hoặc disable đều
phục hồi kích thước đứng.

## Nguồn và tái tạo

`References/SSF2LinkOriginalFrames.zip` là nguồn Link SSF2 1.4.0.1 đã giải bảng màu.
`Tools/SpritePipeline/pack_link_moves.py` tạo 67 sheet/clip, 905 frame gồm character
và đạo cụ. Boomerang bay và hiệu ứng nổ là pixel art phụ do pipeline dự án vẽ;
không sửa pixel model Link. Nguồn/quyền lưu trong `ASSET_REGISTER.json`.

`SmashPixel > Sprites > Build Full Link Moveset` dựng thư viện và gắn vào
ExpandedStagePreview/MainMenu. `LinkSkillLibrary` giữ sprite/crop, ba JabStage (timing/sát thương/phản lực),
và các HitReaction cho hit nối/đòn nhẹ/đòn nâng/smash. Ba clip jab1/2/3 dùng chung
26 frame gốc, thư viện runtime có 76 clip. `LinkSkillController`
quản lý action, capture, hitbox và lifecycle, `LinkWeapon` quản lý bom/boomerang.
Chọn Link ở P1/P2 hoặc mirror match đều sao chép cùng thư viện, không đổi phím slot.

Utility AI biết chọn thêm boomerang, bom, đòn theo hướng, grab khi gặp khiên,
ném sau grab và Final khi đầy thanh. RL/Hybrid vẫn tạm dừng.

Các nhánh móc dùng chung sprite gốc: grabcast 0–19, grabpull 9–19, grabhold 25; zaircast 0–18. Bốn clip này loại phần nhánh thay thế không dùng khỏi một lần ra đòn.

Bom cầm tay dùng pose itempick/idleitem/itemf/itemfa gốc SSF2, gồm rút/cầm/ném riêng trên đất và trên không. Utility AI cũng thực hiện hai bước rút rồi ném.

## Gồng đánh mạnh — 07/12/2026

Cả Mario/Link: giữ G (P1) hoặc L (P2) để gồng trên đất, thả mới tung đòn.
Lực tăng tuyến tính trong 1 giây, tối đa 1,5 lần sát thương và lực bật; giữ quá mức vẫn chờ thả.
Tap tung đòn ở lực cơ bản, giữ nguyên thời lượng motion sau khi thả. Thanh vàng hiện mức gồng.
Link giữ hướng smash đã chọn lúc bắt đầu; các nhịp nối giữ lực nhỏ, nhịp cuối mới tăng lực bật.
Bị đánh/chộp, rời sàn, mất focus, KO/reset/menu hủy gồng. Nhảy + strong vẫn là hồi sân.
Lệnh AI rời rạc TryStrongAttack là tap ở lực cơ bản.

Ngồi: giữ S (P1) hoặc xuống (P2) trên sàn để ngồi yên không giới hạn thời gian. Khi ngồi không đi ngang, thả xuống hoặc nhảy để thoát; ở trên không vẫn di chuyển bình thường.

## Sửa móc mép sân — 07/12/2026

Tether giữ thời lượng 0,85 giây: phóng móc, kéo tới vị trí treo ngoài cạnh, rồi
đưa chân cao qua mép trước khi tiến vào sân. Không kéo chéo qua collider cạnh
sàn và không phát lại hangclimb sau khi kết thúc. Cắt vùng hiển thị nhân vật từ
texture tether gốc bằng Sprite.Create tại runtime, không thay pixel/model;
xích và đầu móc hiển thị riêng, đầu dây cố định tại mép sân, điểm tay đăng ký
theo từng frame. Hủy chiêu/reset/KO ẩn dây và khôi phục trọng lực. Importer
chuẩn hóa pivot chân riêng từng frame của hang/hangclimb/hangroll/hangattack,
tránh cộng chuyển động dịch vị trí sẵn trong sprite vào đường trèo vật lý.
