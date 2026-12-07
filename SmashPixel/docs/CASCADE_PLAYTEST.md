# Sân pixel — Điều khiển và bố cục

## Menu vào game hiện tại

Mở `SmashPixel > Play Main Menu` trong Unity. Scene đầu của bản build là
`Assets/Scenes/MainMenu.unity`. Màn mở đầu dẫn tới chọn nhân vật và mode.
Chọn Mario/Link cho mỗi bên, có thể đấu cùng nhân vật. Hai mode hiện tại là
2 Players và VS Utility AI; RL/Hybrid tạm gỡ khỏi bản chơi.

Dùng chuột nhấn thẻ P1/P2 phía dưới rồi chọn ô Mario/Link trong roster. Mũi tên trong thẻ cũng đổi nhân vật. A/D chọn P1, ←/→ chọn P2. Nhấn thanh mode vàng hoặc Tab đổi mode (Solo Battle = Utility AI, Smash = 2 Players), Enter bắt đầu.
Esc trong trận quay lại menu chọn, Esc ở menu chọn quay về màn mở đầu.
P1 luôn dùng A/D, W, F/G/H, V/B; P2 luôn dùng ←/→, ↑, K/L/J, O/P,
kể cả khi đổi nhân vật. Hồi sân là W+G cho P1, ↑+L cho P2.


Trong Unity chọn `SmashPixel > Prototype > Open Ember Foundry` cho sân lò nung
một nền, hoặc `Open Cascade Pixel Stage` cho sân có ba nền phụ, rồi nhấn Play.
Scene dùng các costume Mario và Link từ hai gói Scratch đã nhập ở Phase 05.

`SmashPixel > Prototype > Open Supplied Stage` mở bản thử dùng trực tiếp ảnh sân
người dùng gửi. Importer chỉ hiển thị vùng 557×416 bên trong viền chọn. Tỷ lệ ảnh
được giữ nguyên, nên có dải nền hai bên ở khung 16:9. Dấu ngắm xanh ở giữa là
một phần của PNG nguồn. Scene có một collider phẳng độc lập.
Ảnh kiểm chứng ở `Artifacts/Unity/SuppliedStagePreview.png`. Bản PNG nguồn và
scene thử nằm trong Generated, với quyền phân phối chưa xác minh.

`SmashPixel > Prototype > Open Expanded Stage` mở bản mở rộng 16:9, đủ hai
mép sân và phần đáy, có mặt đứng rộng 14 world units. Mario và Link dùng lại
costume, động tác chào và movement hiện tại. Biên reset được nới theo sân.
Ảnh gốc và `Open Supplied Stage` vẫn giữ riêng để đối chiếu. Công cụ imagegen
đã diễn giải lại chi tiết ở trung tâm; bản mở rộng chưa đáp ứng bảo toàn từng
pixel của ảnh gốc và đang chờ duyệt. Prompt ở `EXPANDED_STAGE_PROMPT.txt`.
Ảnh render ở `Artifacts/Unity/ExpandedStagePreview.png`.

- **P1** dùng A/D để chạy, W để nhảy, S để rơi qua nền phụ.
- **P2** dùng ←/→ để chạy, ↑ để nhảy, ↓ để rơi qua nền phụ.
- Mỗi fighter nhảy từ đất và nhảy thêm một lần trên không. Rơi khỏi mép sân vẫn còn một lần nhảy trên không. Chạm đất hoặc hồi sinh sẽ hồi lượt nhảy.
- Hồi sân bằng W + G (P1) hoặc ↑ + L (P2), nhấn nhảy cùng đánh mạnh hoặc giữ nhảy rồi nhấn đánh mạnh. Nếu nhấn đánh mạnh trước, bấm nhảy trong 0,1 giây đầu để ghép thành hồi sân. E/I không còn kích hoạt hồi sân. Cú bật kéo dài 0,70 giây, dùng một lần cho tới khi chạm đất, gây 14% / 16% sát thương. Mario kéo đối thủ trúng đòn lên cùng rồi thả văng ra ở đỉnh cú bật; Link giữ đòn hồi sân trước đây. Khiên và bất tử né/hồi sinh vẫn chặn được cú kéo.
- Mario chào một lần khi vào scene. Hai fighter giữ pose đứng khi dừng.
  Khi di chuyển, preview dùng costume chạy/đi và hai pose nhảy từ gói nguồn.
- Rời biên sân sẽ về điểm xuất phát. Stocks, KO và xử lý đòn đánh thuộc mốc sau.

Cascade có hai lớp sprite, một nền chính và ba nền phụ xuyên một chiều.
Art và collider cùng đọc `Assets/Art/PixelConcept/cascade_layout.json`.
Sân và fighter dùng 48 pixel/world unit. Camera orthographic cho bố cục chuẩn
16:9. Nền phụ đỡ fighter khi đi xuống và chỉ bỏ va chạm với fighter thực hiện
lệnh rơi. Ảnh render Unity được lưu tại `Artifacts/Unity/CascadePixelPreview.png`.

Ember Foundry có hai lớp sprite và một nền chính đặc, dùng lưới trong
`Assets/Art/PixelConcept/ember_foundry_layout.json`. Tái tạo art bằng
`.venv/bin/python Tools/PixelArt/draw_ember_foundry.py`.
Mở ảnh render tại `Artifacts/Unity/EmberFoundryPreview.png`.

Combat trong ExpandedStagePreview: Mario bấm F, Link bấm K. Tiến gần và quay
 mặt về đối phương trước khi đánh. HUD hiển thị damage %, đòn trúng tăng % và
 đẩy đối thủ, lực đẩy tăng theo %. Rơi ngoài biên reset damage về 0. Chưa có
 stocks hoặc màn kết quả. Bộ costume đánh hiện tại là mẫu cơ bản để tuning.

HUD mới dùng Health Counter.sprite3 và hai chân dung đính kèm. Mario ở cụm
đỏ bên trái, Link ở cụm xanh bên phải. Đã thử thực tế trong Editor: Mario F
đánh trúng Link, HUD Link tăng từ 0% lên 7%. Play đang được để mở để thử tiếp.

## Luật trận thử nghiệm

ExpandedStagePreview dùng 3 mạng mỗi người, thời gian 3 phút. Rời blast zone
trừ 1 mạng, về điểm xuất phát, reset về 0%, được bảo vệ 1,25 giây. Chủ động
đánh sẽ kết thúc bảo vệ. Hết mạng sẽ dừng trận. Nếu hai người hết mạng cùng
khung hình thì hòa. Hết giờ ưu tiên số mạng, sau đó người có damage thấp hơn;
nếu vẫn bằng thì hòa. Màn kết quả có nút PLAY AGAIN, hoặc nhấn R để chơi lại.

## Death Effect và Game Over

KO tạo vệt nổ đỏ theo ảnh đính kèm, mở rộng và tan trong 0,65 giây. Hiệu ứng
được đặt tại mép khung hình gần vị trí rơi; shader bỏ nền ô caro và viền ảnh
chụp, PNG nguồn giữ nguyên. KO cuối hiện GAME OVER trong 0,7 giây, rồi chuyển
sang ảnh kết quả P1/P2 tương ứng. Nhân vật thắng và người về nhì dùng costume
pixel sẵn có. Hòa có màn riêng, không gán nhầm P1/P2. PLAY AGAIN / R xóa hiệu
ứng còn lại và bắt đầu lại trận 3 mạng. Chưa thêm âm thanh KO/kết quả.

## Link — aerial đá ngang

Khi ở trên không, nhấn đánh thường (F nếu Link ở P1, K nếu ở P2). Link xoay
hông đưa khiên ra ngoài, co chân sau và duỗi chân trước đá ngang theo video
tham chiếu. Động tác kéo dài 0,40 giây; vận tốc lên/xuống và trọng lực tiếp tục hoạt động trong suốt cú đá. Link có thể đi qua đỉnh nhảy và rơi xuống khi motion vẫn đang phát.
Đòn chỉ trúng phía trước hướng nhìn, mỗi đối thủ một lần, sát thương 11%.
Bị đánh/reset ngắt đòn; sau phần đánh trúng có thể chuyển sang hồi sân như trước.
Model và pose gốc SSF2 ở Assets/Art/Generated/LinkSSF2, preview tại
Artifacts/MovePreviews/Link/SSF2Aerial.gif. Đứng/chạy/nhảy và pose các đòn hiện tại
được đồng bộ sang model này; luật/sát thương của các skill giữ như trước.
Nguồn 1.067 frame gốc cho các skill tiếp theo ở References/SSF2LinkOriginalFrames.zip.

Link dùng cung tên gồng lực cho special/projectile; xem hướng dẫn giữ/thả H/J bên dưới.

### Cung tên gồng lực của Link (07/12/2026)

- Giữ H (P1) hoặc J (P2) để kéo cung, thả nút để bắn. Chọn Link ở slot nào thì dùng phím của slot đó.
- Bấm nhanh vẫn mất tối thiểu 0,18 giây để kéo cung: tên yếu 6%, vận tốc ngang 4, vận tốc lên 1,2.
- Sau phần kéo ban đầu, gồng thêm 0,9 giây đạt tối đa 16%, vận tốc ngang 12 và vận tốc lên 3,8. Giữ lâu hơn vẫn ở mức tối đa, không tự bắn cho tới khi thả nút.
- Tên chịu gia tốc rơi 12, bay xiên lên rồi chúi xuống, dừng khi chạm sàn/đối thủ, tự huỷ sau 2,5 giây. Hồi động tác sau khi bắn 0,18 giây.
- Bị đánh, KO/reset, vào menu hoặc mất focus huỷ gồng. Utility AI chọn thời gian gồng theo khoảng cách và dự đoán độ rơi khi né.

Bộ chiêu Link mở rộng: xem [LINK_MOVESET.md](LINK_MOVESET.md). Trong trận nhấn M để xem phím và thanh Final.

## Khoảng trống hồi sân rộng hơn — 07/12/2026

ExpandedStagePreview/MainMenu dùng blast bounds x=-15..15, y=-8..13.
Hai mép mặt sân ở x=-7/+7, có thêm 8 world unit ngoài mỗi mép để nhảy đôi/hồi sân.
Không còn reset cố định khi đi xuống y=-6 nếu vẫn nằm trong biên stage đã cấu hình.
Camera orthographic tự theo hai fighter, size tối thiểu4,2 và tối đa14 khi bay xa/cao/thấp.
Giữ ảnh sân, tỷ lệ sprite, collider mặt sân và vị trí spawn; vùng ngoài sân là khoảng không để hồi về.
Mở rộng lại bằng SmashPixel > Prototype > Expand Recovery Arena.

## Cảnh nối rộng thay viền đen — 07/12/2026

Theo yêu cầu sửa lại, dùng nền AI-generated StormBackdrop phủ kín viewport và StageIsland có alpha trên lớp trước.
Giữ file ExpandedStage gốc để có thể quay lại. Hình cắt mới giữ kích thước1672×941/cùng đăng ký sàn, collider14 vẫn là nguồn luật gameplay.
Backdrop luôn phủ toàn bộ camera (+4% overscan) ở mọi vị trí/zoom; không tạo vùng UI viền đen khi rời sân.
Camera thường4,2 (gần hơn khoảng43% so với6), chỉ lùi ra khi hai fighter bay xa/cao/thấp.
Prompt và phương thức tạo tại Assets/Art/Generated/RecoveryScenery/generation.json.

## Màu số phần trăm — 07/12/2026

Các chữ số từ Health Counter vốn được cắt từ ảnh 10/20/… có màu fill khác
nhau, trong khi ký hiệu % lấy từ ảnh 0 trắng. CombatHud tạo mask trắng trung
tính cho từng texture bằng shader CounterMask, giữ alpha và viền tối, cache
GPU và giải phóng khi HUD bị hủy. Không sửa PNG nguồn hoặc thay nét chữ.

Cả chuỗi số và ký hiệu % dùng chung một DamageTint theo tổng damage:
0 trắng → 30 vàng → 70 cam → 120 đỏ, giữ đỏ cho mức cao hơn. Cùng phần trăm
cho cùng màu ở cả hai slot/nhân vật; không còn màu riêng theo từng chữ số.
Màu được trả về trắng ngay sau vẽ phần trăm để không nhuộm HUD kế tiếp.

## Thời gian vô tận — 07/12/2026

Tại màn chọn nhân vật, bấm TIME ở phía trên phải hoặc phím T để đổi giữa
3 phút và vô tận. Khi vô tận, đồng hồ trong trận hiện ∞ và không đếm ngược;
vẫn dùng 3 mạng và kết thúc khi một bên hết mạng. Áp dụng cho Local lẫn Utility
AI. Chơi lại giữ lựa chọn thời gian, quay lại menu có thể chọn lại 3 phút.
Phím T chỉ đổi luật trong màn chọn; trong trận vẫn là phím Final hiện có.

## Bố cục phím SSF2 — 07/12/2026

Điều khiển hiện hành đã chuyển sang WASD/P/O/I/U cho P1 và mũi tên/J/K/L/H
cho P2; xem CONTROLS.md. Smash qua hướng+attack cùng nhịp hoặc attack+special,
nhả attack để đánh; recovery qua lên+special, né qua khiên+hướng; taunt1/2,
Final qua special không hướng khi meter đầy. Các phím ở phần nhật ký mốc cũ
trước mục này là lịch sử. HUD/menu/bảng M đã đồng bộ bố cục mới.
