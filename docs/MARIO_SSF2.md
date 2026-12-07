# Bộ chiêu Mario SSF2 — 07/12/2026

## Nguồn cơ chế và phạm vi

Đối chiếu [Mario DOJO chính thức](https://www.mcleodgaming.com/games/ssf2/characters/mario),
[wiki moveset](https://mcleodgaming.fandom.com/wiki/Mario_(Super_Smash_Flash_2)) và
[changelog chính thức](https://www.supersmashflash.com/play/ssf2/changelog/). DOJO gọi down special là Star Spin;
wiki cũ gọi Mario Tornado. Dùng Star Spin trong bản này, theo art BD/Luma của gói 1.4.0.1.
Các mô tả cơ chế là tham chiếu; timing/physics/knockback được chỉnh cho prototype Unity, chưa khẳng định khớp frame data SSF2.
Giữ các yêu cầu đã chốt: đứng yên sau chào, double jump, giữ/thả strong, hồi sân nhảy+strong kéo đối thủ.

## Điều khiển P1 / P2

Bố cục đầy đủ ở [CONTROLS.md](CONTROLS.md). P1 WASD/P/O/I/U, P2 mũi tên/J/K/L/H.

- Attack P/J: bấm ba nhịp đấm–đấm–đá, 3%+2%+5%; giữ không tự nối.
  Timing 0,34/0,34/0,45 giây, nới nối 0,25 giây.
- Hướng giữ trước + attack: tilt; đang chạy nhanh: dash slide. Hướng mới nhấn
  cùng attack trên đất là smash; P+O / J+K cũng gồng smash. Giữ attack, nhả để
  đánh; lên/xuống chọn up/down smash. Lực tối đa sau 1s x1,5; motion 0,7s.
- Trên không: không hướng neutral kick, ngang forward punch hướng xuống,
  modifier back kick, lên flip kick, xuống drill nhiều hit/landing hit.
- Special O/K: fireball 5%, có độ rơi và nảy tối đa ba lần, lifetime 1,8s.
  Ngang+special Cape phản projectile x1,2 và đảo điều khiển 0,65s; xuống+special
  Star Spin. Lên+special hồi sân Super Jump Punch kéo đối thủ theo luật dự án.
- Giữ I/L: khiên; khiên+ngang/xuống lăn/spot, khiên trên không air dodge,
  khiên đúng lúc tiếp đất tech. U/H hoặc khiên+attack là grab; khi giữ, attack/
  grab pummel 1% tối đa bốn lần; hướng mới nhấn chọn ném sớm.
- Giữ S/down trên đất để ngồi: không đi ngang, hurtbox 55%, giữ chân trên sàn;
  tên cao lướt qua, đòn thấp vẫn trúng. Nhả/nhảy/ra chiêu/bị đánh/reset trả hurtbox.
- Mép sân: lên/ngang trèo, attack ledge kick, shield ledge roll, xuống thả.
- 1/2 (+ hướng): taunt; special không hướng khi meter100 là Mario Finale.
- M xem chiêu, Tab đổi người xem, PgUp/PgDn duyệt các nhóm sprite.

## Gắn sprite

855 PNG native/86 nhóm, 53PPU, Point filter, pivot chân. Thêm 4 alias jab1/2/3 và landdrill, library runtime90 clip; không thêm pixel model mới.
Đã gắn combat, di chuyển, trạng thái trúng đòn, guard/dodge/tech/getup, mép sân, entry+pipe, taunt, results và Final.
`MARIO_SPRITE_BINDINGS.json` liệt kê vai trò của từng nhóm nguồn.
Các sprite item và trạng thái như ngủ/đóng băng có adapter được kiểm thử (`TryItemAnimation`, `TryStatusAnimation`)
và có thể duyệt trong bảng M. Sân hiện chưa có hệ thống spawn item/ngủ/đóng băng; không tự phát các pose đó trong trận thường.
Một vài clip cũ/nhánh phụ giữ trong bộ xem asset và adapter, tránh trộn hai nhánh animation vào một đòn.

## Tái tạo

Nguồn/palette/SHA-256 tại References/SSF2Mario/source.json và palette.json; archive References/SSF2MarioOriginalFrames.zip.
Dùng .venv/bin/python Tools/SpritePipeline/extract_ssf2_mario.py <DAT357.ssf> References/SSF2Mario/palette.json,
sau đó .venv/bin/python Tools/SpritePipeline/pack_ssf2_mario.py.
Unity: SmashPixel > Sprites > Build SSF2 Mario Model dựng library, ExpandedStagePreview và MainMenu.
GIF tại Artifacts/MovePreviews/Mario.

Ngồi: giữ S (P1) hoặc xuống (P2) trên sàn để ngồi yên không giới hạn thời gian. Khi ngồi không đi ngang, thả xuống hoặc nhảy để thoát; ở trên không vẫn di chuyển bình thường.
