# Tiến độ SmashPixel

Cập nhật: 05/12/2026, Asia/Ho_Chi_Minh.

## Hiện tại

Phase 01 và Phase 02 đã hoàn thành điều kiện kiểm chứng trong phạm vi nền tảng.
Unity đã chạy, biên dịch project, import sprite, render scene và chạy Edit/Play Mode tests.
Môi trường cốt lõi Phase 00 sẵn sàng; pixel editor GUI vẫn chưa chọn, Pillow xử lý tự động.
Phase 03 đã hoàn thành kiểm chứng nguồn asset CC0 cho prototype nguyên gốc.
Phase 04 đã hoàn thành render idle của hai mẫu CC0 trong Blender.
Hướng hình ảnh dùng pixel art cho cả fighter và sân. Theo lựa chọn mới nhất,
prototype cục bộ dùng costume Mario và Link từ hai gói Scratch được cung cấp.
Phase 05 đã xuất và kiểm chứng sprite sheet trong Unity. Phase 06–07 đã có
hai scene sân pixel và bộ di chuyển thử nghiệm. Preview mới nhất dùng trực tiếp
ảnh sân từ người dùng, giữ tỷ lệ và đặt một collider phẳng. Hướng dẫn ở
`docs/CASCADE_PLAYTEST.md`. Combat cơ bản và HUD đã chạy; đang thêm luật trận.

## Đã hoàn thành

- [x] Tài liệu V2, kế hoạch 16 phase, AGENTS và ba ảnh tham chiếu giữ nguyên file.
- [x] Python 3.11.8, virtualenv, Pillow 12.3.0, Blender 4.5.16 LTS và Unity Hub 4.0.2.
- [x] Unity Editor 6000.3.30f1 cài chuẩn qua Unity Hub tại `/Applications/Unity/Hub/Editor/`.
- [x] Unity ID đã đăng nhập, giấy phép hoạt động; Editor khởi chạy qua LaunchServices.
- [x] Package template được đồng bộ với Editor: URP 17.3.0, Input System 1.20.1,
  Test Framework 1.6.0 và 2D Sprite 1.0.0; có `Packages/packages-lock.json`.
- [x] Blender tạo hai fixture nguyên gốc ở canvas 96/128/192, cel shading và idle.
- [x] Unity importer tự cắt sprite, Point filter, uncompressed, no mipmaps, 64 PPU,
  pivot chân `(0.5, 0.125)`; đã kiểm chứng sáu sheet thực tế.
- [x] Sáu sheet mẫu và `.meta` trong `Assets/Art/Prototype/`, giữ GUID để scene có thể lưu cùng project.
- [x] Tách Input, Movement, Visuals, Combat data và Match state bằng runtime assembly riêng.
- [x] Layer/collision matrix cho Ground, Fighter, Hitbox, Hurtbox và StageVisual.
- [x] Scene `Assets/Scenes/HD2DPrototype.unity`: hai sprite idle, mesh 3D, Collider2D độc lập,
  một nền chính + ba nền phụ một chiều, camera orthographic, shader sprite URP.
- [x] Có điều khiển đi/nhảy cơ bản để thử nền tảng, chưa phải movement hoàn chỉnh theo Ultimate.

## Kết quả kiểm chứng

- Phase validation trong Unity: PASS; kiểm tra 6 sheet, 2 fighters, 4 stage colliders,
  3 nền một chiều, không có collider 3D và sprite shader không báo lỗi.
- Edit Mode: 3/3 PASS — layout validation, thứ tự match state, idle playback/pivot.
- Play Mode: 2/2 PASS — tiếp đất, nhảy, từ chối nhảy lại khi đang bay; đi xuyên nền từ dưới và đáp xuống.
- Kiểm chứng lại sau khi di chuyển sprite vào thư mục Prototype: PASS, scene giữ liên kết.
- Exporter Python: 5 kiểm thử đã qua từ mốc trước; Blender đã render 24 frame và 12 frame kiểm chứng.
- Báo cáo tóm tắt tại `docs/UNITY_VALIDATION.json`, logs/XML và ảnh render tại `Artifacts/Unity/`.

## Cách thử

Mở scene HD2DPrototype rồi nhấn Play. P1: A/D + Space. P2: Left/Right + Up.
Rơi dưới Y=-6 sẽ reset vị trí để thử tiếp; chưa có stocks, timer, KO hoặc combat.
Xem `docs/PHASE_02_FOUNDATION.md` và `Tools/validate_unity.py` để chạy lại kiểm chứng.

## Phase 03 — Asset Acquisition and Validation

- Blender 4.5.16 import thành công 6 model GLB/FBX từ Kenney và Quaternius.
- Đã xác nhận texture bảng màu 512×512 cho 4 GLB, clip idle theo transform cho robot,
  rig 32 xương và clip Idle cho knight, cùng mesh kiếm riêng.
- Đã lưu mẫu CC0, giấy phép, đường dẫn nguồn, revision và SHA-256. Xem
  `docs/PHASE_03_ASSETS.md` và `docs/PHASE_03_IMPORT_REPORT.json`.
- Scene Unity hiện tại tiếp tục dùng placeholder hình học.

## Phase 04 — 3D Model and Animation Processing

- Chuẩn hóa robot và hiệp sĩ theo chiều cao 0,94 và 1,10 world unit. Kiếm gắn
  xương `Fist.R`. Hai file Blender đã mở lại thành công.
- Render 72 frame idle RGBA ở 96, 128 và 192 px. Cả sáu bộ qua kiểm tra
  chuyển động, tỷ lệ chiếu và lề. Canvas 96 px còn tối thiểu 6 px quanh hiệp sĩ
  và kiếm trong các frame được lấy mẫu.
- Kết quả và GIF nằm tại `Artifacts/Phase04/review/`. Xem
  `docs/PHASE_04_IDLE.md` để tái tạo. Phase 05 sẽ ghép sheet và kiểm chứng Unity.

## Phase 05 — Sprite từ Scratch

- Đã xuất 59 costume Mario và 27 costume Link vào thư mục Generated. Tất cả
  frame qua đối chiếu pixel với nguồn đã căn canvas. Sprite dùng 48 PPU và
  Point filtering. Khi bắt đầu scene, Mario phát 8 frame chào ở 10 FPS đúng một lần,
  rồi giữ `MarioStanding`. Link giữ `LinkStand` vì gói chưa có động tác chào.
  Đã kiểm chứng chuyển pose trong Editor và chạy scene trong Play Mode.
- Scene cục bộ `Assets/Art/Generated/ScratchFighters/ScratchFighterPreview.unity`
  đã mở và chạy trong Play Mode. Console xác nhận 4 sheet có đúng số frame và pivot.
- Mở lại qua `SmashPixel > Prototype > Open Scratch Fighter Preview`.
  Script tái tạo là `Tools/PixelArt/import_scratch_costumes.py`, nhận hai đường dẫn
  `.sprite3` theo thứ tự Mario, Link. Báo cáo tại `Artifacts/Unity/scratch_fighters_validation.json`.
- Catalog giữ các costume đi, nhảy và đánh cho phase gameplay. Quyền phân phối
  các costume Scratch chưa được xác minh.

## Phase 06–07 — Sân pixel và di chuyển

- **Ember Foundry** có một nền chính, bầu trời đỏ cam, phế tích và năng lượng xanh.
  Sân Cascade vẫn có một nền chính và ba nền phụ. Cả hai căn Collider2D theo
  lưới pixel, tách khỏi sprite render.
- Mario và Link dùng frame chạy/đi, nhảy và tư thế đứng từ gói costume. Điều khiển
  có gia tốc, nhảy, rơi xuyên nền phụ ở Cascade và reset ở biên sân. Mario vẫn
  chào một lần ở đầu scene.
- Unity Play Mode đạt 4/4 bài kiểm thử về tiếp đất, nhảy, nền một chiều và reset.
  Scene Ember Foundry đã được dựng và render bằng Unity. Ảnh nằm ở
  `Artifacts/Unity/EmberFoundryPreview.png`.
- `Open Supplied Stage` tạo bản thử dùng ảnh gốc trong project. Unity render thành
  công Mario và Link trên ảnh, lưu `Artifacts/Unity/SuppliedStagePreview.png`.
- `Open Expanded Stage` thêm bản sân rộng 16:9, đủ hai mép và đáy, collider
  rộng 14 đơn vị và biên reset tương ứng. Unity batch compile/import/render PASS,
  báo cáo ở `Artifacts/Unity/expanded_stage_validation.json`, ảnh render ở
  `Artifacts/Unity/ExpandedStagePreview.png`. Giữ nguyên ảnh và scene nguồn.
  Bản mở rộng do imagegen dựng lại vẫn thay đổi chi tiết trung tâm, chưa đạt
  yêu cầu bảo toàn pixel ảnh gốc; đây là bản để duyệt. Chưa xác nhận chạy Play
  trực tiếp scene mới vì cửa sổ Editor không còn truy cập được qua công cụ UI.

## Giới hạn và việc còn lại

- Ba ảnh Ultimate tiếp tục làm tham chiếu. Prototype dùng nguồn CC0 và thiết kế nguyên gốc.
- Preview hiện dùng costume Mario/Link từ Scratch và sân mở rộng từ ảnh cung cấp; visual cuối chưa chốt.
- Combat đã có vùng đánh, damage %, knockback, hitstun và HUD. Bộ chiêu mở rộng, hitstop, projectile và AI chưa có.
- Camera/lighting, pixel art chất lượng, platform movement đầy đủ và cân bằng sẽ làm ở các phase tương ứng.
- Chưa kiểm thử build phát hành, hiệu năng hoặc các nền tảng đích.
- Chưa có Master Plan cũ để đối chiếu phần yêu cầu được ghi là giữ nguyên.
- Chưa có visual approval; không sản xuất animation hàng loạt.

Ghi chú môi trường: đánh giá trực tiếp app bundle vẫn trả `Unnotarized Developer ID`,
nhưng Editor cài chuẩn đã được macOS khởi chạy bình thường và chạy xong các kiểm chứng.
Không thay đổi Gatekeeper, quarantine hoặc chính sách bảo vệ của macOS.

## Phase 08 — Combat cơ bản

- Thêm FighterCombat, đòn đánh F cho Mario và K cho Link, dùng 6 costume đánh
  có sẵn mỗi nhân vật và pose trúng đòn từ catalog. Startup 0,16s, active 0,16s,
  tổng đòn 0,6s. Damage 7/9, knockback tăng theo %, hitstun khóa điều khiển.
- Mỗi đòn chỉ trúng mỗi mục tiêu một lần; không tự đánh bản thân. HUD hiện %.
  Reset ngoài biên xóa damage và trạng thái combat. Chưa có hitstop, stocks, AI.
- Scene ExpandedStagePreview đã lưu hai component combat. Unity batch dựng
  scene thành công. Play Mode 6/6 PASS (2 combat + 4 movement), xem
  Artifacts/Unity/CombatTests.xml. Editor đã hiện HUD Mario, nhưng việc nạp lại
  scene GUI gặp timeout; chưa xác nhận bản Play mới có đầy đủ cả hai HUD.

## HUD từ Health Counter — kiểm chứng Play

- Đọc 16 costume trong Health Counter.sprite3, giữ PNG và giải mã PNG nhúng
  của costume SVG 0; không chạy Scratch blocks. Lưu nguồn trong asset register.
- HUD có hai cụm chân dung Mario/Link, tên trên dải đỏ/xanh và chữ số phần trăm
  từ costume. Hiển thị chính xác số nguyên 0–999%, không làm tròn theo chục.
- Tắt NPOT rescale/mipmap và compression để cắt UV đúng kích thước ảnh gốc.
- Play Mode 7/7 PASS, gồm tải scene thật, xác nhận 2 fighter + 1 HUD + đủ 16
  texture và 2 chân dung, cập nhật 9%/7%, reset. Chạy lại bài HUD sau sửa import: PASS.
- Đã xác nhận GUI Unity: cả hai HUD hiện 0%; điều khiển Mario đánh trúng Link,
  Link tăng lên 7% và bị đẩy lùi. Để nguyên Play cho Project Owner thử tiếp.

## Tuning animation Link

- Tăng tốc animation Link 1,5×: đi 12 → 18 FPS; chu kỳ chém 0,6 → 0,4s.
  Startup/active đồng bộ theo thời gian clip mới; Mario giữ tốc độ hiện tại.
- Play Mode 7/7 PASS, Artifacts/Unity/LinkSpeedTests.xml. Đã khởi động lại
  Play trong Editor với hai HUD hiển thị, để mở cho người dùng thử.

## Tổng hợp phần còn lại sau mốc luật trận

1. **Bộ chiêu Mario/Link:** hiện mới có một đòn đánh cơ bản mỗi người. Cần strong,
   aerial, special, projectile và đòn hồi sân; ghép đúng costume cho từng động tác.
2. **Hoàn thiện combat:** hitstop, hiệu ứng trúng đòn, dữ liệu đòn đánh có thể tune,
   quy tắc ưu tiên/đòn đồng thời, block/né nếu được chốt; cân bằng tầm đánh và lực đẩy.
3. **AI:** đối thủ máy cơ bản dùng chung input (tiếp cận, đánh, tránh rơi, hồi sân),
   rồi mới đánh giá thuật toán nâng cao bằng kịch bản lặp được. Chưa có AI chạy trận.
4. **Visual và cảm giác chơi:** duyệt sân/animation cuối; sân mở rộng vẫn diễn giải
   lại chi tiết giữa ảnh gốc. Hoàn thiện hiệu ứng KO/respawn, camera, màu HUD theo
   mức %, âm thanh và nhạc có nguồn dùng phù hợp.
5. **Luồng game:** menu bắt đầu, chọn nhân vật/sân, pause, hướng dẫn phím, tùy chọn
   điều khiển. Đã có stocks/timer/kết quả/chơi lại, qua kiểm thử Play Mode tự động.
6. **Bản chạy độc lập:** chọn nền tảng, build mở bằng một lần bấm; kiểm thử ngoài
   Editor, hiệu năng, nhiều trận liên tiếp và đóng gói nguồn/quyền dùng asset.

Ưu tiên đề xuất: bộ chiêu cơ bản (strong/aerial) → AI đơn giản → âm thanh/hiệu ứng
→ menu và build để thử độc lập. Các phase chưa làm không được tính hoàn thành
chỉ vì đã có prototype combat.

## Luật trận prototype — 3 mạng / 3 phút

- Thêm RoundController dùng MatchState Playing/Results. Mỗi người 3 mạng,
  đồng hồ 180 giây; KO về spawn và 0%, bảo vệ 1,25s, đánh sẽ hủy bảo vệ.
- Hết mạng kết thúc; KO cuối đồng thời hòa. Hết giờ so mạng trước, rồi damage
  thấp hơn; bằng nhau hòa. Dừng physics và khóa đánh khi kết thúc, giữ % kết quả.
- PLAY AGAIN / R reset mạng, timer, vị trí, damage, bảo vệ và physics.
- Scene ExpandedStagePreview đã serialize RoundController, HUD hiện mạng và
  đồng hồ. Unity compile/dựng scene PASS; Play Mode 10/10 PASS ở
  Artifacts/Unity/MatchTests.xml (KO, bảo vệ, restart, timeout, KO đồng thời
  và regression movement/combat/HUD).
- GUI đã nạp lại scene mới; thao tác bật Play gặp timeout. Chưa xác nhận ảnh
  đồng hồ/mạng trong cửa sổ Editor, phân biệt với kiểm chứng Play Mode tự động.

## Death Effect / Game Over

- Nhập nguyên PNG KO đỏ và hai ảnh kết quả P1/P2 do người dùng cung cấp.
  Nguồn và SHA-256 ở ASSET_REGISTER.json. PNG nguồn không bị sửa.
- KO xuất hiện vệt nổ mở rộng/tan trong 0,65s gần biên camera tại hướng rơi.
  Shader KoCutout bỏ viền chụp và nền caro sáng; không ảnh hưởng sprite fighter.
- KO cuối hiện GAME OVER 0,7s rồi bảng kết quả dùng đúng ảnh P1/P2, costume
  pixel người thắng lớn và người thứ hai trong ô xếp hạng. Hòa có màn riêng.
- Restart dọn mọi hiệu ứng còn lại; HUD damage/mạng ẩn trong kết quả.
- Unity build scene và shader validation PASS; Play Mode 10/10 PASS ở
  Artifacts/Unity/MatchEffectsFinalTests.xml, gồm asset presentation sẵn sàng,
  tạo/dọn KO burst, winner P1/P2/draw và chờ chạy lượt render màn kết quả.
- Scene mới đã nạp và mở Play trong Editor. Chưa chụp xác nhận trực tiếp màn
  kết quả trong GUI; kiểm chứng kết quả hiện dựa trên Play Mode tự động.
  Chưa có audio KO/Game Over hoặc animation ăn mừng riêng.

## Sửa đường trừ mạng khi hot reload

- Callback KO trước đây chỉ được gắn ở Start, có thể mất khi Unity reload script
  trong lúc Play. Chuyển sang bind ở OnEnable (gỡ trước khi gắn để tránh trùng),
  unbind ở OnDisable, vẫn bind khi Start khởi tạo references.
- Lưu stocks, pending KO, Remaining, Winner và MatchPhase qua serialization;
  stocks/pending không còn readonly khiến hot reload bỏ trạng thái.
- Thêm regression mô phỏng mất managed event delegates, lưu/khôi phục round,
  bật lại controller nhiều lần: stocks 3→2→1→0, không nhân đôi callback, kết quả đúng.
- Play Mode 11/11 PASS: Artifacts/Unity/StockReloadTests.xml. GUI đã nhận cập nhật
  và đã gửi R để khởi động ván sạch; chụp xác nhận trừ mạng trực tiếp bị timeout,
  không tính là bằng chứng GUI đã xác nhận.

## Asset animation bộ chiêu

- Unity đã tạo 10 clip trong Assets/Art/Generated/MoveAnimations. Mỗi nhân vật
  có Strong, Aerial, Special, Projectile và Recovery.
- Clip nhân vật phối lại costume pixel đã cung cấp. Projectile là hiệu ứng
  pixel mới, mỗi bộ có 4 frame lặp. Unity batch kiểm tra các sprite keyframe.
- Asset sẵn sàng xem trong Animation. Chiêu, phím, hitbox, đường bay và lực
  hồi sân chưa được nối vào trận. Có thể tái tạo từ menu SmashPixel → Sprites
  → Build Move Animations.

## Link aerial spin

- Chỉnh Aerial thành nhịp nhảy, đảo hướng kiếm liên tục với vệt chém ngang, rồi hạ xuống.
- AerialSpin.prefab chứa SpriteRenderer, Animator và SwordTrail. Render 10 frame trong Unity và xuất lại Artifacts/MovePreviews/Link/Aerial.gif.
- Đây là clip visual từ costume hiện có, chưa gắn vào phím đánh trên không trong trận.

## Vệt chém xoáy Link V2

- Thay vòng sáng kín bằng cung kiếm có đầu trắng, đuôi cyan thuôn dần, quét quanh người với chu kỳ 0,16 giây và đổi lớp trước/sau.
- CircularSwordTrail tự chạy trong AerialSpinV2.prefab. Unity render 30 frame, GIF Artifacts/MovePreviews/Link/AerialSpinV2.gif.
- Đây là asset visual, chưa nối đòn aerial vào gameplay. Lần imagegen bị từ chối đầu ra, bản cuối được dựng và render bằng Unity.

## Chỉnh Link xoay kiếm ngang

- Hạ vệt chém về tầm eo, làm phẳng quỹ đạo vòng xoay, đổi toàn bộ gradient vệt chém sang trắng và giảm độ dày.
- Thay các pose chém dọc bằng pose nhảy với kiếm ngang. Unity render 30 frame thành AerialSpinHorizontal.gif, prefab AerialSpinHorizontal.prefab.

## Link aerial theo reference Spin Attack

- Tách Body và SwordTrail thành hai nhánh trong AerialReferenceSpin.prefab. Body dùng nguyên sprite nguồn, đổi hướng và thu hẹp nhẹ theo từng nhịp để mô phỏng 2 vòng xoay trong pha trên không, đồng bộ cung chém trắng ngang.
- Clip Aerial có binding SpriteRenderer ở Body, chuyển động nhảy nằm ở visual root. Render 30 frame thành AerialReferenceSpin.gif.
- Chưa nối hitbox, phím và cơ chế aerial vào trận.

## Aerial vẽ pose mới rút kiếm / xoay / thu kiếm

- Imagegen dựng 16 pose mới từ mẫu nhân vật, có tay rút kiếm, các góc thân trước/sau, tiếp đất và tra kiếm.
- Unity nhập 16 sprite, tạo DrawSpinSheathe.anim/prefab và render để ghép GIF Artifacts/MovePreviews/Link/DrawSpinSheathe.gif.
- Bộ pose mới có chênh lệch tỷ lệ/chi tiết nhân vật so với costume pixel gốc, là bản để duyệt. Chưa nối vào gameplay. Prompt lưu cạnh sprite sheet.

## Link aerial dùng pixel costume gốc

- Đọc 27 costume trong Link.sprite3. Dựng lại DrawSpinSheathe tại tỷ lệ của fighter trong game (48 pixel/đơn vị). Bàn tay rút kiếm ở vai, Link bật lên xoay kiếm ngang, hạ xuống và tra kiếm. Góc sau ghép từ mũ, tóc, khiên và các phần costume nguồn.
- Unity lấy mẫu clip và render đủ 27 khung trong 2,40 giây. Đối chiếu ảnh nguồn cho thấy khung đầu/cuối trùng từng pixel với LinkStand, lưỡi kiếm ở khung xoay ngang khớp LinkAttack6 và toàn bộ màu hiện trên sheet có trong gói gốc. Mọi khung đều còn lề trong suốt.
- GIF duyệt tại Artifacts/MovePreviews/Link/DrawSpinSheathe.gif. Tạo lại bằng SmashPixel → Sprites → Rebuild Link Costume Aerial và chọn Link.sprite3. Phạm vi là asset animation, chưa gắn vào phím đánh trên không.

## Nối aerial Link vào trận

- ExpandedStagePreview đã gắn 27 sprite và thời lượng của bộ costume aerial vừa duyệt. Link bấm K trên không để rút kiếm, xoay ngang, tiếp đất rồi tra kiếm về stance. K khi đứng đất tiếp tục dùng chém thường.
- Pha xoay đánh cả hai phía, tạm chọn 11% sát thương, mỗi đối thủ một lần cho mỗi đòn. Nếu còn trên không, pha xoay lặp tới lúc tiếp đất; bị đánh, KO hoặc khởi động lại ván sẽ hủy động tác.
- Unity Play Mode 12/12 PASS tại Artifacts/Unity/LinkAerialGameplayTests.xml, gồm regression mới cho windup không gây sát thương, đánh phía sau, không gây nhiều lần và hủy khi bị đánh. Chưa xác nhận trực tiếp bằng thao tác trên cửa sổ Game.

## Tăng tốc aerial Link

- Co thời gian pose aerial từ 2,40 xuống 0,60 giây, cùng thời lượng đòn thường Mario. Pha kiếm xoay và hitbox bắt đầu sau khoảng 0,19 giây thay vì 0,77 giây. Nhịp thu kiếm sau tiếp đất cũng tăng cùng hệ số 4.
- Nếu còn trên không, phần xoay tiếp tục lặp cho tới lúc chạm sân. Kết quả kiểm thử combat lưu tại Artifacts/Unity/LinkAerialSpeedTests.xml.

## Đồng bộ tốc độ đánh hai fighter

- Dùng hệ số đánh chung 1,5 cho Mario và Link. Đòn thường cả hai kéo dài 0,40 giây, hitbox mở sau khoảng 0,107 giây và đóng ở 0,213 giây. Aerial Link cũng co về nhịp 0,40 giây, phần xoay mở sau khoảng 0,128 giây.
- Tách hệ số đánh khỏi hệ số hoạt ảnh chạy để chỉnh tốc độ combat riêng. Combat Play Mode 3/3 PASS tại Artifacts/Unity/EqualAttackSpeedTests.xml.

## Mario aerial và strong hai nhân vật

- Mario dùng costume đá ngược trên không với F, hitbox phía sau, 10% sát thương. Strong trên đất dùng G (Mario, headbutt 14%) và L (Link, chém mạnh 16%), lực đẩy hệ số 1,35. Các mức sát thương là thông số tạm để chơi thử.
- Ba bộ sprite lấy từ các clip MoveAnimations đã có, được gắn trong ExpandedStagePreview. Nhịp chung 0,40 giây, mỗi mục tiêu trúng một lần mỗi đòn. Mario aerial kết thúc theo nhịp đánh; Link aerial giữ cách kết thúc sau tiếp đất đã có.
- Play Mode 14/14 PASS tại Artifacts/Unity/AerialStrongTests.xml, gồm regression đá ngược Mario và strong cả hai nhân vật. GUI Unity timeout khi thử nạp phiên chơi hiện tại, chưa xác nhận trực tiếp việc khởi động lại sân trên GUI.

## Chỉnh nhịp strong và hướng đá Mario

- Strong của Mario và Link kéo dài 0,55 giây, đòn thường/aerial vẫn nhịp 0,40 giây. Hitbox strong mở khoảng 0,147–0,293 giây cùng nhịp sprite.
- Pose BackKick của Mario được lật để đá theo hướng nhìn, hitbox và lực đẩy chuyển ra trước. Khôi phục hướng renderer khi hết đòn, bị đánh hoặc reset để lần đánh kế tiếp giữ đúng hướng.
- Combat Play Mode 5/5 PASS tại Artifacts/Unity/StrongTimingAerialDirectionTests.xml, gồm kiểm tra strong chưa hết ở giây 0,43 và Mario aerial trúng mục tiêu phía trước. GUI game đang chạy, chưa chụp được riêng khung đá mới.

## Giảm thêm tốc độ strong

- Đòn mạnh Mario và Link tăng thời lượng từ 0,55 lên 0,70 giây. Animation và cửa sổ hitbox cùng giãn thời gian.
- Kiểm thử strong cả hai nhân vật PASS tại Artifacts/Unity/StrongSlowerTests.xml.

## Sửa lại hướng hiển thị Mario aerial theo pose nguồn

- Xem trực tiếp frame trong Mario/Aerial.gif: pose gốc đá sang phải, lần sửa trước lật ngược sprite đã khiến chân đá ngược hướng nhìn.
- Bỏ lật riêng cho aerial. Sprite, hitbox và lực đẩy giờ cùng theo direction của fighter. Bổ sung kiểm tra renderer.flipX và va chạm khi đá cả phải lẫn trái.
- Combat Play Mode 5/5 PASS tại Artifacts/Unity/MarioAerialFacingTests.xml, kiểm tra hướng sprite và hitbox cho cả hai hướng.

## Special và projectile trong trận

- Gắn clip Special/Projectile đã có cho hai nhân vật trong ExpandedStagePreview. H cho Mario bắn cầu lửa, J cho Link bắn luồng kiếm; dùng được trên đất hoặc trên không. Mỗi lần nhấn tạo một viên sau windup, thời lượng động tác 0,40 giây.
- Thông số thử: Mario 6%, tốc độ 7 đơn vị/giây; Link 8%, tốc độ 9. Đạn tồn tại tối đa 1,5 giây, quét hitbox cả quãng di chuyển mỗi tick, biến mất khi trúng fighter/vật cản. Reset, hồi sinh và kết thúc trận xóa đạn của chủ.
- Unity Play Mode 15/15 PASS tại Artifacts/Unity/SpecialProjectileTests.xml. Kiểm thử mới xác nhận windup, trúng tầm xa hai hướng, một lần mỗi đạn và xóa khi reset.
- Đã nạp lại sân trên GUI, thử H thấy Link tăng 0→6%, thử J thấy Mario tăng 0→8%. Game đang chạy với phím H/J hiện trên HUD.

## Hồi sân Mario và Link

- Gắn bộ sprite Recovery đã có cho cả hai trong ExpandedStagePreview. W cho Mario, I cho Link, dùng được khi đứng hoặc đang rơi. Bật lên với vận tốc dọc 11,5 và tiến nhẹ theo hướng nhìn 2,5 đơn vị/giây; animation 0,40 giây.
- Mỗi nhân vật dùng một lần cho tới khi đáp xuống sân, hoặc hồi sinh/reset. Bị đánh không tự hồi lượt. Đòn có hitbox trước mặt cùng nhịp active, sát thương thử 8% Mario / 10% Link.
- Kiểm thử vật lý mới chạy trên collider sân thật, xác nhận đảo vận tốc đang rơi, chặn dùng liên tiếp, hồi lượt khi chạm đất và hướng bật của Link.
- Đã nạp lại sân và game đang chạy với W/I trên HUD. Có gửi W và quan sát Mario đổi vị trí sau động tác; chưa chụp riêng khung giữa cú bật.
- Bộ Play Mode cuối 16/16 PASS tại Artifacts/Unity/RecoveryTests.xml. Mốc kiểm tra trước hit của Link aerial được chuyển về giữa windup sau thay đổi tốc độ trước đó, tránh kiểm tra ngay sát thời điểm bắt đầu active.

## Khiên, né/lăn và vỡ khiên

- V/O giữ khiên Mario/Link; B/P né tại chỗ, kết hợp trái/phải để lăn trên đất. Dùng costume Block trong gói gốc. Lăn xoay visual child, collider fighter giữ thẳng.
- Thông số thử: khiên 100 điểm, giữ hao 12/giây, trúng đòn hao 3×sát thương+5, thả 0,6 giây rồi hồi 18/giây. Cạn khiên choáng 1,5 giây. Đỡ không cộng phần trăm damage. Đòn trúng sau khi vỡ vẫn gây damage và giữ trạng thái vỡ.
- Né/lăn 0,40 giây, tránh sát thương 0,22 giây đầu, chờ tới giây 0,70 mới dùng tiếp. Di chuyển lăn 6 đơn vị/giây. Không dùng trong hitstun, đòn đánh, vỡ khiên, trên không hoặc lúc chào.
- Vòng khiên đỏ/xanh có bán kính theo sức bền, thanh sức bền và phím phòng thủ trên HUD. Reset/hồi sinh trả đầy khiên và hủy các trạng thái. Kết thúc ván tắt phòng thủ.
- Unity Play Mode 19/19 PASS tại Artifacts/Unity/DefenseTests.xml, gồm 3 regression phòng thủ. Đã nạp sân qua GUI và thấy HUD mới, đã gửi giữ V để thử. Chưa chụp riêng trạng thái vòng khiên/vỡ khiên giữa động tác trên GUI.

## Sửa visual lăn chui xuống sàn

- Nguyên nhân là xoay visual quanh pivot chân. Tính bounds pixel có alpha của costume Block ngay khi dựng scene, lưu cạnh FighterDefense; runtime xoay quanh tâm bounds và bù độ cao theo đáy collider để mọi góc bounds nằm trên mặt sàn.
- Khôi phục vị trí/góc visual khi kết thúc hoặc hủy. Nếu đang lăn mà mất tiếp xúc đất, ngắt lăn và chuyển về rơi.
- Play Mode 20/20 PASS tại Artifacts/Unity/RollFloorTests.xml, có regression lấy bounds của sprite qua từng khung trong cú lăn, xác nhận đáy không xuyên sàn và transform trở về gốc.
- Đã nạp lại sân qua GUI và xác nhận trận mới đang chạy. Không chụp được khung lăn trực tiếp vì công cụ phím không hỗ trợ giữ đồng thời D+B.

## Ba mode AI — mốc Utility AI

- Project Owner chọn ba hướng riêng. Đã dựng FighterAgentControl/FighterDecision làm đầu vào cho policy, dùng lại FighterMotor/FighterCombat/FighterDefense, có chuyển quyền giữa bàn phím và AI.
- UtilityFighterAI kết hợp FSM và điểm hành động theo khoảng cách, độ cao, đối thủ tấn công/choáng/damage, vị trí mép sân và lượt hồi sân. Phản ứng 0,18–0,23 giây; special nghỉ 1,1 giây giữa lần bắn. Dùng cùng giới hạn chiêu như người chơi.
- AIMatchModes hiển thị 2 Players và Utility AI có thể chọn, đổi mode khởi động lại ván. RL/Hybrid hiển thị chưa train và khóa nút. Chưa cài ML-Agents, chưa huấn luyện model, chưa ghi demonstration. Lộ trình observation/action, PPO/self-play và BC lưu tại docs/AI_MODES.md.
- GUI đã nạp sân và bật Utility AI, quan sát Link tự đánh khiến Mario tăng 0→34%. Bài kiểm thử AI riêng đã xác nhận gây damage, hồi sân khi đặt ngoài mép và chuyển lại bàn phím.
- Bộ Play Mode cuối 21/21 PASS tại Artifacts/Unity/UtilityAITests.xml, gồm Utility AI và toàn bộ regression combat/movement/round trước đó.

## RL — ML-Agents, PPO và Self-Play thử nghiệm

- Đã mở Unity đúng dự án, cài Unity ML-Agents 4.0.0 cùng Inference Engine 2.2.1. Python 3.10.12 riêng trong .venv-rl, PyTorch 2.5.1, grpcio 1.53.2. Python ML-Agents khóa theo commit a2777719560e4676be99e2ea128c5eb1fbeb3dbb của release_23, version khai báo 1.2.0.dev0. Kết nối thực tế xác nhận protocol 1.5.0 với Unity package 4.0.0.
- SmashPixelAgent có 32 observation, nhánh action [3,8], mask theo luật chiêu. RLTrainingArena ghi reward damage thực, stock, kết quả ván và bonus hồi sân ngoài sân có giới hạn theo stock. Hai Agent dùng chung behavior SmashPixel, team 0/1, vị trí xuất phát đổi bên ngẫu nhiên.
- Dựng RLTraining.unity và launcher train_editor.py. Lượt rl-smoke-002 hoàn tất PPO/self-play mục tiêu 20.000 bước, xuất checkpoint ở bước 20.116. Model ONNX tại Assets/AI/Models/SmashPixelRL.onnx, config/lock/setup trong Tools/Training. Bản standalone đầu được dừng khi biên dịch shader kéo dài; lượt thành công dùng headless Unity Editor.
- AIMatchModes đã mở RL · THỬ NGHIỆM khi có model, inference cục bộ bằng Burst. Hybrid vẫn chưa train. Đã tắt tìm trainer trong sân gameplay; scene training không chứa component chọn mode này.
- Play Mode 23/23 PASS tại Artifacts/Unity/RLTests.xml. Có kiểm tra policy nhận quyết định, chuyển về bàn phím và 5 trận ngắn RL vs Utility. Các fixture combat được tách khỏi phím người dùng và chặn frame time quá lớn khi JIT khởi động.
- Lượt đánh giá cuối 5 trận 30 giây: RL thắng 0, thua 5. Lượt trước thắng 1/thua 4; inference stochastic và thời gian frame khiến lượt ngắn biến thiên. Đây là checkpoint xác nhận pipeline, chưa đạt chất lượng đối thủ hoàn thiện. Artifacts/Training/rl-smoke-evaluation.json và rl-smoke-002-summary.json lưu số liệu.
- GUI đã mở sân chính, thấy nút RL thử nghiệm và đã gửi chọn RL. Sau đó CUA timeout, chưa xác nhận khung chơi cuối trên GUI. Kiểm thử tự động đã xác nhận inference hoạt động.

## Sửa RL đứng im khi chọn mode

- Thay DecisionRequester của SDK bằng FighterDecisionRequester, nối lại AgentPreStep trong OnEnable, gỡ trong OnDisable và kiểm tra trạng thái enabled trước khi phát lệnh. AIMatchModes chuyển đổi tương thích scene cũ và khôi phục mode sau reload. Tắt tìm trainer trong OnEnable của gameplay.
- Kiểm thử vòng đời RL và đổi Utility/bàn phím PASS tại Artifacts/Unity/RLControlTests.xml. Project Owner xác nhận đã chạy được.

## Utility AI né projectile nhanh

- Tạm dừng Hybrid theo yêu cầu. Project Owner xác nhận đang thử Utility AI.
- Tách phát hiện đạn ra khỏi nhịp quyết định tấn công 0,18–0,23 giây. Nhận biết đạn sau 0,04 giây, dự đoán hướng, độ cao và thời điểm va chạm; canh bất tử để lăn xuyên qua đạn, chọn né tại chỗ khi lăn sẽ vượt mép sân. Khi hồi né thì dùng khiên.
- Dùng CanDodge chung với FighterDefense để tôn trọng cooldown, hitstun, vỡ khiên và grounded. Kiếm/đòn đang thực hiện vẫn theo luật khóa thao tác. Tốc độ/giới hạn lăn giữ cùng hằng số trong FighterDefense.
- 5/5 kiểm thử mục tiêu PASS tại Artifacts/Unity/ProjectileDefenseTests.xml. Bản cuối 2/2 Utility PASS tại ProjectileDefenseReloadTests.xml, gồm clear cache collider rồi bật lại brain, lăn tránh đạn dù timer tấn công còn xa, né sát mép, bỏ qua đạn đi xa và bay cao.
- Đã đưa Unity lên để nạp script. Chưa ghi lại riêng một khung né đạn trong phiên GUI.

## Double jump và hồi sân đánh mạnh — 06/12/2026

- Mỗi fighter có một lần nhảy thêm trên không, kể cả khi bước khỏi mép sân. Không nhảy lần thứ ba, giữ phím không tự tiêu hao lượt, chạm đất/hồi sinh khôi phục lượt.
- Mario nhảy bằng W, hồi sân chuyển sang E. Link giữ ↑ để nhảy và I để hồi sân cho hai người dùng chung bàn phím. HUD và hướng dẫn đã cập nhật.
- Hồi sân bật lên bằng animation đánh mạnh, thời lượng 0,70 giây, damage 14% Mario / 16% Link và knockback bằng strong. Vùng đánh đặt phía trên fighter. Link được hủy aerial sang hồi sân sau vòng xoay đầu tiên.
- Utility ưu tiên nhảy trên không khi rơi ngoài sân rồi mới dùng hồi sân. RL cập nhật mask nhảy/hồi sân, giữ nguyên 32 observation và model hiện có, chưa huấn luyện lại.
- Nới blast zone phía trên từ 6 lên 9 để chuỗi double jump + hồi sân không tự trừ mạng. Camera cố định hiện tại có thể không thấy fighter ở đỉnh chuỗi bật cao nhất.
- Unity Play Mode 29/29 PASS, lưu tại Artifacts/Unity/DoubleJumpTests.xml. Bao gồm giới hạn/hồi lượt nhảy, phím nhảy AI theo cạnh nhấn, recovery gây sát thương trên cao, Link hủy spin sang recovery và chuỗi nhảy không vượt biên KO trên.

## Hồi sân bằng nhảy + đánh mạnh, Mario kéo đối thủ — 06/12/2026

- Thay phím E/I bằng tổ hợp W+G cho Mario, ↑+L cho Link. Hai phím được giữ cùng nhau và có cạnh nhấn mới để kích hoạt, giữ nguyên không tự lặp. Ưu tiên tổ hợp trước lệnh strong và không tiêu hao lượt nhảy trên không trong cùng khung.
- Cho phép ghép hồi sân trong 0,1 giây đầu startup của strong nếu bấm strong trước nhảy. Sau khoảng này phải chờ hết đòn. Giữ giới hạn hồi sân một lần cho tới khi đáp đất.
- Mario bắt mục tiêu từ đầu cú bật, gây 14% một lần, kéo đối thủ lên cùng bằng vận tốc vật lý và thả văng khi tới đỉnh hoặc hết chiêu. Khiên/bất tử chặn cú kéo; Mario bị đánh, target bị đánh khác, reset, KO hoặc kết thúc ván đều ngắt liên kết. Link giữ nguyên đòn hồi sân 16% trước đó.
- HUD và docs/CASCADE_PLAYTEST.md cập nhật tổ hợp. Không thay art, animation, thời lượng 0,70 giây hoặc model nhân vật. AI vẫn đi qua entry point hồi sân chung.
- Bộ Unity Play Mode cuối 33/33 PASS tại Artifacts/Unity/RecoveryComboTests.xml. Kiểm thử mới xác nhận kéo/lên cùng, nhả mục tiêu, ngắt khi bị đánh, không kéo mục tiêu bất tử, Link giữ knockback và khoảng ghép phím trong startup.
- Một lượt trước có kiểm thử Utility đọc vận tốc sau khi qua đỉnh do frame dài; đã giới hạn maximumDeltaTime của fixture như fixture combat, để cửa sổ kiểm tra vận tốc ổn định. Chạy lại riêng Utility đạt 2/2 PASS tại Artifacts/Unity/RecoveryComboUtilityTests.xml.
- CUA chỉ lấy được menu Unity, ảnh màn chơi không khả dụng. Chưa xác nhận HUD mới trực tiếp trên GUI.

## Menu vào game, chọn nhân vật và mode — 06/12/2026

- Tạm gỡ RL và Hybrid khỏi giao diện/chế độ chơi. RLAvailable trả false và Select từ chối RL, giữ nguồn, model và công cụ training để làm sau. Hai bài RL riêng được Ignore có lý do. Không thêm độ khó.
- Tạo Assets/Scenes/MainMenu.unity, đặt làm scene đầu của build. Màn mở đầu phong cách nền sáng/chữ đen/dải đỏ; màn chọn có hai mode 2 Players / VS Utility AI, roster Mario/Link, hai panel đỏ/xanh và READY TO FIGHT. Tham chiếu bố cục hai ảnh mới, dùng thương hiệu SmashPixel và chân dung hiện có.
- Mỗi bên được chọn Mario hoặc Link, kể cả đấu cùng nhân vật. Tách CharacterIndex khỏi PlayerIndex để bộ chiêu, sát thương, tốc độ Link, projectile, hồi sân kéo của Mario, locomotion và phòng thủ theo nhân vật; phím, màu đội, stocks và AI theo vị trí P1/P2. HUD và kết quả thắng/thua đọc nhân vật thực tế.
- Menu giữ trận ở Preview, tắt mô phỏng fighter và khóa thao tác. Enter/READY bắt đầu đủ 3 mạng, 3 phút; Esc/MENU quay về chọn lại. Chuột chọn từng bên; A/D chọn P1, ←/→ chọn P2, Tab đổi mode. Template art/data được giữ inactive để chọn lại không làm mất bộ gốc.
- Menu Unity SmashPixel > Play Main Menu hoặc đường dẫn cũ Prototype > Play Expanded Stage đều mở menu. Scene ExpandedStagePreview giữ làm sân kiểm thử trực tiếp.
- Batch dựng scene thành công tại /tmp/menu-build.log. Toàn bộ Play Mode 34 PASS, 0 FAIL, 2 RL IGNORE tại Artifacts/Unity/BattleMenuTests.xml. Bài mới xác nhận menu dừng timer, khóa RL, đổi chéo nhân vật, hồi sân Mario ở P2, mirror match và đổi Utility sang bàn phím qua menu.
- CUA timeout khi kết nối cửa sổ Unity. Chưa xác nhận trực tiếp bố cục hiển thị hoặc nạp menu vào phiên GUI hiện tại.

## Menu theo giao diện ảnh gốc — 06/12/2026

- Dùng nguyên PNG màn mở đầu mới do Project Owner cung cấp làm nền title; phủ vùng tương tác trong suốt cho nhấn chuột, giữ phím bất kỳ để đi tiếp.
- Đổi màn chọn sang nền roster tối, thanh header vàng lấy vùng từ ảnh chọn nhân vật, hai ô Mario/Link có nhãn P1/CPU và hai panel người chơi ở dưới. Dùng model pixel gốc cho phần preview toàn thân trong panel, chân dung cho ô roster.
- Nhấn panel P1/P2 rồi nhấn ô roster để chọn; các nút mũi tên trong panel và phím A/D, ←/→ vẫn chọn độc lập. Nhấn thanh mode vàng hoặc Tab đổi Solo Battle (Utility) / Smash (2 Players). Không thêm ô nhân vật ngoài Mario và Link.
- Import nguyên ảnh tại Assets/Art/Generated/MenuReferences, ghi nguồn trong ASSET_REGISTER.json. Builder lưu ảnh vào scene MainMenu.
- Compile/dựng scene thành công, 3/3 Play Mode menu PASS tại Artifacts/Unity/MenuReferenceTests.xml, xác nhận chọn nhân vật/mode, quay lại và luật trận giữ hoạt động.
- Đã thử dừng/nạp lại qua GUI nhưng CUA timeout sau thao tác menu Unity. Chưa xác nhận được ảnh hiển thị của bản giao diện mới trong phiên GUI.

## Sửa Link thiếu preview và xác nhận GUI — 06/12/2026

- Đã quan sát trực tiếp menu: chân dung Link trong roster có đủ, nhưng model pixel trong thẻ CPU trống. Nguyên nhân dùng crop của catalog 192×192 cho sprite standing từ ready sheet 128×128.
- Đọc alpha của PNG gốc để xác định bounds thật: Link ready (48,16,27,48), catalog (80,24,27,48). Đổi riêng crop preview Link sang vùng ready đúng; không thay art hoặc model.
- 3/3 kiểm thử menu PASS tại Artifacts/Unity/LinkMenuPreviewTests.xml.
- Mở lại dự án qua Unity Hub sau khi Unity đã đóng, chạy Play Main Menu và quan sát title đúng ảnh gốc. Nhấn vào màn mở đầu, xác nhận cả portrait Link phía trên và model Link đầy đủ kiếm/khiên/chân trong thẻ CPU phía dưới đã hiện. Để game ở màn chọn nhân vật cho Project Owner thử.

## Làm rõ ảnh menu — 06/12/2026

- Công cụ imagegen từ chối yêu cầu nâng nét ảnh. Không dùng CLI/API thay thế. Chuyển sang lấy logo PNG 3840×1500 từ bản SVG trên Wikimedia, lưu UltimateLogoHD.png cùng nguồn trong ASSET_REGISTER.json. Giữ các ảnh tham chiếu gốc.
- Title vẽ logo HD trên nền phẳng và vẽ trực tiếp thanh đỏ, PRESS ANY BUTTON, version bằng UI. Phần strip copyright phía dưới vẫn là ảnh gốc.
- Header màn chọn bỏ dải screenshot độ phân giải thấp, thay bằng thanh màu và chữ/icon vẽ trực tiếp. Giữ hai ô Mario/Link và preview pixel đã sửa của Link. Import logo tối đa 4096, uncompressed, không mipmap.
- Batch compile/dựng MainMenu thành công tại /tmp/menu-sharp-build.log. Đã dừng trận, nạp Play Main Menu và xác nhận trực tiếp trên GUI logo mới có viền rõ, không còn nhiễu phóng lớn của screenshot trước đó. Lần chuyển tiếp sang màn chọn sau đó CUA timeout, chưa chụp riêng header mới.

## Căn trọn ảnh title và giữ giao diện pick cũ — 06/12/2026

- Đổi scale menu sang đồng đều theo cạnh giới hạn, canh giữa và chừa dải đen khi Game view khác tỷ lệ 16:9. Dùng ScaleToFit cho ảnh title thay vì kéo giãn, giữ đủ version, logo, prompt và copyright. Thay source title bằng PNG mới nhất người dùng gửi, giữ logo HD.
- Khôi phục dải header có ảnh/biểu tượng của màn pick trước lần làm nét; giữ hai ô Mario/Link, panel, nút, model và bản sửa crop Link. Không thay bộ chọn nhân vật/mode.
- 3/3 kiểm thử menu PASS tại Artifacts/Unity/MenuFitTests.xml.
- Đã xác nhận trực tiếp GUI: màn pick có header cũ, hai fighter đầy đủ, tỷ lệ không méo. Dùng Esc về title, xác nhận logo, version, thanh đỏ và các dòng thông tin dưới đều nằm trong khung. Để game ở title cho Project Owner xem.

## Link xoay kiếm kết thúc trên không — 06/12/2026

- Đòn đánh thường khi Link ở trên không phát toàn bộ 27 frame một lần, gồm rút kiếm, xoay và thu kiếm, hoàn tất trong 0,40 giây. Bỏ vòng lặp xoay và điều kiện chạm đất để bắt đầu thu kiếm; hết clip trả quyền thao tác và locomotion nhảy/rơi. Vật lý rơi giữ tự nhiên.
- Hitbox chỉ mở trong đoạn spinStart→spinEnd, đóng khi thu kiếm. Giữ sát thương 11%, mỗi đối thủ một lần, hướng đánh hai phía và hủy khi bị đánh. Khả năng chuyển sang hồi sân sau đoạn xoay vẫn hoạt động.
- Toàn bộ Play Mode 36 PASS, 0 FAIL, 2 RL IGNORE tại Artifacts/Unity/LinkFiniteAerialTests.xml. Hai regression mới xác nhận có pose thu kiếm và kết thúc khi chưa chạm đất, cùng việc không trúng đối thủ mới trong đoạn thu kiếm. Bài quan sát pose được đổi sang lấy mẫu theo frame để tránh phụ thuộc thứ tự LateUpdate; chạy lại riêng PASS 1/1 tại Artifacts/Unity/LinkAerialSheathingTests.xml.
- Cập nhật hướng dẫn phím/đòn trong docs/CASCADE_PLAYTEST.md. Chưa quay clip thực tế từ GUI cho thay đổi này.

## Link khựng giữa không trung trong aerial — 06/12/2026

- Làm rõ theo yêu cầu mới: Link phải đứng yên trên không suốt động tác, rồi rơi khi hết motion. Thêm trạng thái giữ trong FighterMotor, tạm tắt trọng lực và đưa vận tốc về zero, không dùng Time.timeScale hoặc tắt mô phỏng vật lý chung.
- Chỉ bật giữ cho Link aerial, tính theo CharacterIndex nên hoạt động khi Link ở P1 hoặc P2. Hết clip 0,40 giây khôi phục trọng lực và tiếp tục rơi từ trạng thái đứng yên. Đoạn rút/xoay/thu kiếm và hitbox hữu hạn giữ từ mốc trước.
- Bị đánh, reset, KO/kết thúc trận, disable hoặc chuyển sang hồi sân đều giải phóng giữ. Giải phóng trước khi áp knockback/vận tốc hồi sân để không làm mất lực bật.
- Play Mode 38 PASS, 0 FAIL, 2 RL IGNORE tại Artifacts/Unity/LinkAirHoldTests.xml. Hai bài mới chạy với trọng lực thật xác nhận vị trí giữ ổn định khi bắt đầu trong lúc rơi, tự rơi sau hết motion và khôi phục lực/vật lý khi bị đánh, reset hoặc hồi sân.

## Aerial Link đá ngang theo video — 06/12/2026

- Xem video Project Owner cung cấp tại /Users/macbook/Movies/2026-12-06 20-26-36.mov. Tách frame chính xác mỗi 0,05 giây quanh đoạn 6,4–9,1 giây; pose mẫu chính 6,7–7,1 giây. Link xoay hông đưa lưng/khiên ra ngoài, duỗi chân trước đá ngang và co chân sau, sau đó thu về.
- Thêm Rig.Kick/BakeKick vào LinkCostumeAerial, dùng các phần pixel costume Link gốc gồm đầu/mũ, lưng, khiên, tay, đùi/cẳng chân/giày. Tạo 27 frame riêng tại Assets/Art/Generated/LinkAerialKick, clip AerialKick.anim và preview GIF/contact sheet tại Artifacts/MovePreviews/Link. Bộ xoay kiếm cũ giữ làm nguồn lịch sử.
- Gắn aerial mới vào ExpandedStagePreview và MainMenu. Giữ 0,40 giây và khựng trên không; hết động tác tiếp tục rơi, bị đánh/reset/hồi sân ngắt giữ. Chuyển hitbox sang phía trước giống cú đá Mario, theo hướng nhìn cả trái/phải, không trúng phía sau. Giữ sát thương Link 11%.
- Đã kiểm tra contact sheet mới theo các pose video. Kiểm thử toàn bộ Play Mode 39 PASS, 0 FAIL, 2 RL IGNORE tại Artifacts/Unity/LinkVideoKickTests.xml. Có kiểm tra hướng đá hai bên, bỏ mục tiêu phía sau, thu chân hết hitbox, giữ/rời trạng thái trên không và scene thực sự phát frame Kick_ thay vì bộ xoay kiếm cũ. Chưa quay riêng motion trên cửa sổ GUI.

## Model Link gốc SSF2 theo video — hoàn tất bản dựng 07/12/2026

- Project Owner cho phép đổi model Link theo video và sẽ làm lại bộ skill. Đã lấy resource Link của đúng game trong video (SSF2 1.4.0.1), đọc sprite lossless và bảng màu mặc định từ game, không dùng bản ghép chi của model cũ. Nguồn ghi tại ASSET_REGISTER.json.
- Lưu 1.067 frame gốc đã giải bảng màu tại References/SSF2LinkOriginalFrames.zip để dùng cho các skill tiếp theo. Tools/SpritePipeline/pack_ssf2_link.py dựng atlas từ các PNG nguồn đã chọn trong References/SSF2Link. Atlas runtime 84 frame, Point filtering, 53 pixel/unit, tại Assets/Art/Generated/LinkSSF2.
- SSF2LinkModel.Apply đồng bộ model đứng/chạy/nhảy, các pose combat/phòng thủ và aerial. Aerial dùng các pose NAir gốc khớp video, giữ 0,40 giây, giữ trên không và hitbox phía trước. Cơ chế/sát thương các chiêu giữ từ bản trước, chưa thiết kế lại toàn bộ skill.
- Cập nhật crop preview của model mới trong menu và màn kết quả. ExpandedStagePreview/MainMenu đã dựng và lưu model mới.
- Bộ Play Mode 39 PASS, 0 FAIL, 2 RL IGNORE tại Artifacts/Unity/SSF2LinkModelTests.xml. Có xác nhận scene phát Idle_ và Kick_ của atlas mới, cùng toàn bộ regression movement, combat, Utility và menu.
- Xác nhận GUI Unity 07/12/2026: model SSF2 xuất hiện đúng ở preview chọn nhân vật và trong sân; đã thử nhảy/aerial bằng W rồi F. Console không có lỗi. Để sẵn menu với P1 Link và CPU Mario (Utility AI), Enter để bắt đầu test.

## Link bắn cung thay projectile — 07/12/2026

- Dùng 22 frame link_nspecial và hai frame link_arrow gốc SSF2 cùng model hiện tại. Lưu PNG nguồn tại References/SSF2Link, atlas mở rộng lên 103 frame; Mario giữ nguyên cầu lửa.
- ConfigureSpecial nhận pose rút/kéo/bắn/thu cung và mũi tên mới. Nhả tên khi sang pose 13/22 (khoảng 0,236 giây trong động tác 0,40 giây), tên bay ngang ở cao độ 0,65, quay đúng hai hướng; giữ tốc độ 9 và sát thương 8%. Pivot tên nằm trên đường bay thay vì pivot chân.
- Dựng lại ExpandedStagePreview và MainMenu, lưu nguồn/quyền trong ASSET_REGISTER.json. GIF xem trước tại Artifacts/MovePreviews/Link/SSF2Bow.gif.
- Regression Play Mode: 39 PASS, 2 RL IGNORE; bài mới xác nhận sprite cung/tên ban đầu lỗi do so vị trí đạn đã bắn với vị trí nhân vật đang rơi. Sửa fixture giữ nhân vật kinematic để kiểm tra đường bay, chạy lại bài đó PASS cả hai hướng. Bằng chứng: Artifacts/Unity/LinkBowRegressionTests.xml và LinkBowSceneTests.xml.
- GUI: đã dừng Play, chép scene/atlas mới và chọn Reload. Unity sau đó không phản hồi điều khiển (hai lần timeout), nên chưa xác nhận thao tác bắn trên cửa sổ GUI; scene và asset đã được xác nhận bằng Play Mode test. Không đóng cưỡng bức Editor.

## Link gồng cung và tên bay xiên có độ rơi — 07/12/2026

- Người chơi giữ H/J để gồng và thả để bắn. Tap có startup 0,18 giây; lực tăng trong 0,90 giây sau startup, giới hạn tối đa và tiếp tục giữ tới khi nhả. Animation đi qua rút cung/kéo dây, giữ pose căng cung, rồi phát pose nhả/thu cung 0,18 giây; không loop cả động tác khi đang gồng.
- Tên bay theo parabol: lực 0..1 nội suy ngang 4..12, lên 1,2..3,8, sát thương 6..16%, gia tốc rơi 12, lifetime 2,5 giây. Sprite xoay theo vận tốc và mirror trái/phải. BoxCast quét toàn bước để bắt va chạm sàn/đối thủ. Mario giữ projectile cũ.
- Dùng API TryBeginBowCharge/ReleaseBow cho giữ/thả, TrySpecialAttack(holdSeconds) cho lệnh tap hoặc AI hữu hạn. Bị đánh/reset/disable/mất focus huỷ gồng; Utility gồng theo khoảng cách, dự đoán vị trí projectile gồm gia tốc rơi.
- Play Mode 42 PASS, 0 FAIL, 2 RL IGNORE tại Artifacts/Unity/LinkChargedBowTests.xml. Kiểm tra tap startup/sát thương 6%, gồng một phần và đầy 16%, chờ nhả ở lực tối đa, giữ Busy, huỷ khi bị đánh/reset, cả hai hướng, quỹ đạo dự đoán và sprite chúi theo độ rơi; regression Mario/combat/menu/Utility đều qua.
- GUI Unity: yêu cầu dừng bản Play cũ để nạp script mới nhưng điều khiển Editor tiếp tục timeout; chưa xác nhận lại GUI. Toàn bộ script đã ghi vào project chính và được kiểm thử trong bản sao Unity. Không đóng cưỡng bức Editor.

## Link nhảy đá có trọng lực — 07/12/2026

- Theo yêu cầu mới, bỏ bật SetAirSuspended khi bắt đầu và trong mỗi FixedUpdate của aerial Link. Giữ vận tốc dọc hiện tại và trọng lực suốt đòn: đang lên tiếp tục lên, qua đỉnh nhảy rồi rơi, đang xuống tiếp tục xuống. Giữ motion 0,40 giây, hitbox phía trước và sát thương 11%.
- Cập nhật kiểm tra trọng lực/pose trong scene và movement: bắt đầu khi đang rơi, đang bay lên rồi qua đỉnh, bị đánh/reset và nối hồi sân. Full regression có 42 PASS, 2 RL IGNORE; một bài movement chạm sàn scene đã load trước khi kết thúc thời gian đo nên đã nâng điểm bắt đầu để kiểm tra toàn bộ pha rơi.
- Chạy lại toàn bộ nhóm movement sau chỉnh fixture: 11 PASS, 0 FAIL tại Artifacts/Unity/LinkFallingMovementTests.xml. Kết quả regression trước chỉnh fixture tại LinkFallingAerialRegressionTests.xml. Thay đổi runtime đã lưu trong project chính; không thao tác lại GUI Unity ở bước này.

## Tích hợp các nhóm skill Link còn lại — 07/12/2026

- Project Owner yêu cầu làm toàn bộ các nhóm đã liệt kê. Thêm LinkSkillLibrary/LinkSkillController/LinkWeapon và công cụ pack_link_moves.py. Tạo 63 bộ, 887 frame: pose gốc SSF2 giữ pixel/palette, boomerang bay và vụ nổ là pixel art phụ của dự án. Giữ pivot chân theo pose đầu để vũ khí vươn dài không kéo model lệch ngang; kiểm tra biên sheet để không cắt sprite.
- Gameplay: jab, tilt lên/xuống/ngang, dash attack; smash ngang/lên/xuống; fair/bair/uair/dair và neutral kick cũ; boomerang đi/về, bom nảy/nổ, tên gắn bom gồng lực; hook grab/z-air, pummel, bốn hướng ném; tether kéo mép/leo/đánh/lăn từ mép; air dodge một lần mỗi lần trên không, tech/get-up attack; taunt ba hướng và Final có meter/capture/multi-hit/finisher. Cung rơi/gồng và cú đá chịu trọng lực giữ từ bản trước.
- Chống kẹt: action gate chung, mỗi nhịp hit tối đa một lần/mục tiêu, giải phóng capture khi bị đánh/reset/KO/menu/disable; giới hạn giữ 2,5 giây tính cả pummel; bom/boomerang/projectile dọn khi reset. Final/tether khôi phục trọng lực khi kết thúc/ngắt.
- Sửa hồi sân Link phát recoveryFrames thay vì strongFrames, gắn đủ spin/spinair. Chào sân replay khi bắt đầu/restart; native walk/back jump/double jump/crouch/hit/roll/spot/air dodge/tech/land/taunt và win/lose trong kết quả. Crouch đổi pose, chưa thu nhỏ hurtbox.
- Input thêm E/U grab, Q/Y taunt, T/I Final và tổ hợp hướng/Shift trên các nút cũ. F1 có bảng chiêu, meter Final ở góc trên để tránh HUD cũ. Shift dùng chung bàn phím khi chơi hai người. Hướng dẫn đầy đủ tại docs/LINK_MOVESET.md.
- Utility biết ném bom/boomerang, chọn chiêu theo hướng, grab khi gặp khiên, ném sau grab và dùng Final khi sẵn sàng. Giữ RL/Hybrid tạm dừng. Menu sao chép thư viện đúng khi đổi Link sang P1/P2/mirror.
- Đã dựng/sao chép thư viện và scene ExpandedStagePreview/MainMenu vào project chính. GUI Unity đã mở trận Link P1/Mario P2, hiển thị model, bảng F1 và meter mới; console không có lỗi ở lần xác nhận. Để sẵn menu chọn nhân vật với Link P1/Mario P2, Local (Enter để bắt đầu, Tab đổi Utility). Không quay riêng từng chiêu trong GUI; gameplay từng nhóm được kiểm bằng Play Mode.
- Play Mode cuối: 51 PASS, 0 FAIL, 2 RL IGNORE; kết quả Artifacts/Unity/LinkFullMovesetTests.xml. Bao gồm 8 bài tích hợp mới cho bộ chiêu và regression movement/combat/cung gồng/Utility/menu/round. Kiểm tra native bow air đã chờ physics cập nhật Grounded trước khi assert. Preview tổng quan tại Artifacts/MovePreviews/Link/FullMoveset.png.
- Thông số là bản prototype chơi thử, còn cần cân bằng qua trận thực tế; không tuyên bố khớp frame data SSF2. Không commit/push.

## Đổi phím bảng chiêu trên Mac — 07/12/2026

- Đổi mở/đóng bảng chiêu từ F1 sang M để tránh phím chỉnh độ sáng trên Mac. Cập nhật nhãn HUD, tiêu đề bảng và hướng dẫn LINK_MOVESET/CASCADE_PLAYTEST. Đã kiểm tra M không trùng phím gameplay hiện tại; không đổi cơ chế skill.

## Link jab ba lần bấm và lực nối combo — 07/12/2026

- Theo yêu cầu mới: không tự phát cả ba jab trong một lần đánh. Tách thành jab1 (frame gốc 0–8), jab2 (9–17), jab3 (18–25), dùng chung pixel và pivot của sheet gốc. Thư viện runtime có 66 clip, sheet nguồn vẫn 63 bộ/887 frame. Bấm F/K từng lần để ra từng đòn, giữ nút không tự nối.
- JabStage lưu riêng timing, hitbox window, sát thương và HitReaction. Thời lượng 0,24/0,24/0,32 giây; hai đòn đầu mở nối ở 0,16 giây, cho chờ tối đa hai lần bấm tiếp trong chuỗi. Không lưu lần thứ tư. Sau khi đòn 1/2 kết thúc có 0,18 giây để nối; quá nhịp/quay hướng/đổi chiêu/bị đánh/rời đất/reset thì về jab1.
- Hai đòn đầu 3% mỗi đòn, lực ngang cố định nhỏ và không hất lên khi đang đứng đất, hitstun 0,25 giây để nối thực bằng vật lý. Đòn cuối 4%, lực hất mới tăng theo phần trăm; cả chuỗi 10%. Không bắt giữ, teleport hay kéo mục tiêu về hitbox để ép trúng.
- Thêm HitReaction tách vận tốc nền, tăng theo phần trăm và hitstun. Đòn nhiều hit dùng lực nhẹ ở nhịp nối, nhịp cuối mới phóng; tilt nhẹ và đòn nâng có profile riêng. API mặc định cho Mario/projectile cũ giữ phản lực trước đó. Chỉ cho tech/get-up khi hitstun có pha bay rồi tiếp đất, tránh tự xoá hitstun jab trên đất. Utility nối bằng các lệnh đánh riêng qua cùng cơ chế.
- Đã dựng/copy LinkSkills.asset và ExpandedStagePreview/MainMenu vào project chính. Cập nhật bảng M và docs/LINK_MOVESET.md. GIF tách đòn tại Artifacts/MovePreviews/Link/Jab1.gif, Jab2.gif, Jab3.gif.
- Full Play Mode: 55 PASS, 2 RL IGNORE; một assert cũ cấm mọi lệnh jab khi đang đánh được cập nhật vì nay lần bấm đó phải được nhận để chờ jab kế tiếp. Chạy lại bài ground moves sau chỉnh assert: PASS. Tất cả 5 bài mới về jab đã PASS trong full run, gồm 1/2/3 lần bấm, chặn lần thứ tư, sprite tách đúng, vật lý thật ở cả hai hướng và 150%, ngắt/timeout/đổi chiêu, khiên và chống thoát stun bằng get-up. Bằng chứng LinkJabRegressionTests.xml và LinkJabGroundMovesTests.xml trong Artifacts/Unity.
- GUI Unity xác nhận: giữ F 0,7 giây chỉ gây 3%; ba lần bấm F tiếp nối gây thêm 10%, HUD Mario từ 3% lên 13% và đòn cuối đẩy ra. Console không có lỗi trong lần thử. Đã nhấn Esc sau khi thử; menu giữ Link P1/Mario P2 Local.
- Thông số hướng tới cảm giác combo của platform fighter, chưa tuyên bố trùng công thức/frame data SSF2. Không đổi model/kiếm gốc, không commit/push.

## Giảm nhẹ tốc độ jab Link — 07/12/2026

- Kéo thời lượng jab1/2 từ 0,24 lên 0,28 giây, jab3 từ 0,32 lên 0,37; nhịp nối từ 0,16 lên 0,19 giây (chậm khoảng 15%). Nới continuation 0,18 lên 0,21 và hitstun đòn nối 0,25 lên 0,28 để vẫn nối được. Giữ sát thương/lực hất. Đồng bộ asset runtime, default, tài liệu và GIF preview.
- Cả 5 kiểm thử jab PASS, gồm vật lý thật, phần trăm cao, hai hướng, ngắt/timeout, giữ nút và khiên. Kết quả LinkSlowerJabTests.xml.

## Giảm thêm nhẹ tốc độ jab Link — 07/12/2026

- Jab1/2 0,28→0,31 giây, jab3 0,37→0,41; nhịp nối 0,19→0,21 giây (chậm thêm khoảng 10%). Continuation 0,23 giây, hitstun hai đòn nối 0,31 giây. Đồng bộ default/asset/tài liệu/GIF, giữ sát thương và phản lực.
- 5 kiểm thử jab PASS, 0 FAIL tại Artifacts/Unity/LinkSlowerJabV2Tests.xml.

## Giảm thêm tốc độ jab Link lần 3 — 07/12/2026

- Jab1/2 0,31→0,34 giây, jab3 0,41→0,45; nhịp nối 0,21→0,23 giây (chậm thêm khoảng 10%). Continuation 0,25 giây và hitstun hai đòn nối 0,34 giây. Đồng bộ asset/default/tài liệu/GIF, giữ sát thương/phản lực.
- Cả 5 bài jab PASS, 0 FAIL tại Artifacts/Unity/LinkSlowerJabV3Tests.xml.

## Sửa móc Link lặp hai lần và giật khi kéo — 07/12/2026

- Xác định clip grab gốc 26 frame chứa đoạn phóng/thu 0–19 và nhánh khác 20–25. Trước đây phát cả hai nhánh, rồi giữ ở frame 15 còn dây xích. Tách alias grabcast (0–19), grabpull (9–19), grabhold (25), zaircast (0–18); không sửa pixel/pivot nguồn. Thư viện runtime 70 clip, sheet nguồn vẫn 63 bộ/887 frame.
- Móc hụt chỉ phóng/thu một lần trong 0,48 giây. Bắt trúng chuyển thẳng sang thu 0,24 giây, không dùng lại elapsed của đoạn phóng. Sau thu và sau pummel giữ pose đã thu móc, không hiện dây thêm lần nữa. Hook trên không bỏ nhánh pose cuối không thuộc phóng/thu móc; hit window khớp đoạn dây vươn.
- Kéo mục tiêu bằng nội suy SmoothStep từ Rigidbody2D.position ban đầu về điểm giữ, thay cho snap tức thời. Khi bị giữ tạm ngưng trọng lực; chỉ MovePosition điều khiển lực kéo, bỏ gán velocity zero ngay sau MovePosition. Khi thả/ngắt/reset khôi phục trọng lực và xoá vận tốc kéo trước khi áp lực ném/hit.
- Thêm kiểm thử số lần vươn móc/không phát nhánh phụ, mô hình động lực học thật kéo từng bước, pose giữ sau pummel và trả trọng lực. Các bài hook/capture/throw/Final/tether/jab đều qua trong regression (57 PASS, 2 RL IGNORE). Một test Utility cũ lấy mẫu sau jump apex/decision ngẫu nhiên nên được tách kiểm tra tại lúc lệnh hồi sân bắt đầu; chạy lại PASS, không đổi runtime AI. Kết quả LinkHookRegressionTests.xml và LinkHookUtilityRecoveryTests.xml tại Artifacts/Unity.
- Đã dựng/copy thư viện và scene chính, cập nhật docs/LINK_MOVESET.md và registry. Preview HookCast.gif/HookCatch.gif trong Artifacts/MovePreviews/Link. Chưa quay riêng lần thử GUI cho thay đổi này. Không commit/push.

## Pummel sau móc: 1% mỗi phát, tối đa 4 — 07/12/2026

- Mỗi lần đánh khi đang giữ chỉ gây 1%. Ba phát đầu giữ mục tiêu, lần bấm thứ tư phát animation đòn kết thúc rồi gây 1% và tự thả/đánh bật theo hướng nhìn. Tổng chuỗi 4%, không chạy thêm sát thương 8% của ném thường. Không nhận phát thứ năm trong lần giữ này.
- Bộ đếm reset khi bắt mục tiêu mới hoặc bị ngắt/reset. Giữ ném hướng chủ động trước khi đủ bốn phát. Cập nhật bảng M và LINK_MOVESET.md.
- 11 kiểm thử bộ chiêu PASS, 0 FAIL tại Artifacts/Unity/LinkPummelLimitTests.xml; có kiểm tra 1% từng phát, tự thả ở phát 4, lực bật cả hai hướng, không cộng đòn ném thường, không nhận thêm pummel, móc lại reset đếm và ngắt đòn trả trọng lực.

## Bom cầm tay, ném bằng lần bấm tiếp và nổ cả hai bên — 07/12/2026

- Xuống + special rút bom, cầm trên tay thay vì tự ném. Sau startup 0,30 giây được di chuyển/nhảy. Khi đang cầm, H/J hoặc F/K ném bom; hướng lên/xuống/ngang thay đường ném. Nút special được ưu tiên ném bom đang cầm trước cung/recovery. Mỗi người tối đa một bom đang tồn tại.
- Ngòi 3 giây bắt đầu khi bom xuất hiện; ném hoặc rơi không reset ngòi. Hết giờ nổ tại vị trí hiện tại kể cả trên tay, bán kính 1,25, sát thương 12% cho cả chủ bom và đối thủ trong vùng, tôn trọng khiên/bất tử hiện có. Không cộng meter do tự đánh chính mình (nhận sát thương vẫn theo luật meter chung). Bom nhấp nháy lúc gần nổ, HUD có thời gian còn lại khi cầm.
- Bị đánh/bị chộp làm rơi bom với ngòi còn lại. Reset/KO/menu/disable dọn bom an toàn. Bom được retire trước khi áp self-damage để tránh drop/nổ lặp. Tên gắn bom giữ luật trước đây, khác bom cầm tay.
- Thêm pose itempick/idleitem/itemf/itemfa gốc, animation rút/cầm/ném trên đất/trên không. Weapon LateUpdate theo sau sprite để bám tay. Library 67 sheet nguồn/905 frame, 76 clip runtime. Utility cũng rút rồi ném qua cùng API. Đã dựng/copy asset và scene chính từ bản validation.
- Lượt kiểm thử trước bị người dùng ngắt nên không có XML; đã chạy lại. Full regression có 61 PASS, 2 RL IGNORE; một bài cũ bấm ném đúng mốc startup 0,30 giây được sửa chờ rút xong rồi chạy lại PASS. Các bài mới nổ trên tay, chủ bom/đối thủ trong/ngoài vùng, hai hướng ném, không reset ngòi, đi lại khi cầm, rơi khi bị đánh và cleanup đều PASS. Bằng chứng LinkHeldBombRegressionTests.xml và LinkHeldBombRangeTests.xml trong Artifacts/Unity.
- Cập nhật LINK_MOVESET.md và ASSET_REGISTER.json. Chưa quay riêng GUI ở bước này; kiểm chứng gameplay bằng Unity Play Mode. Không commit/push.

## Giữ/thả để gồng đánh mạnh — 07/12/2026

- Mario/Link dùng G/L giữ để gồng trên đất, thả mới phát đòn. Tối đa sau 1 giây: x1,5 sát thương/lực bật, không tự ra đòn khi tiếp tục giữ. Tap vẫn có lực cơ bản; giữ nguyên timing motion sau khi thả. Link khóa hướng smash từ lúc bắt đầu, chỉ finisher tăng lực bật để giữ các nhịp nối.
- Dùng pose chuẩn bị từ sprite hiện có và thanh gồng vàng trên HUD. Hủy khi bị hit/capture/rời sàn/mất focus/reset/KO/menu. Nhảy+strong vẫn ưu tiên hồi sân. API AI rời rạc tiếp tục là tap cơ bản.
- Regression combat/Utility: 21 PASS; bài gồng mới ban đầu cần sửa fixture xóa vận tốc sau hit trước khi đổi người thử. Chạy lại bài mới PASS, kiểm cả Mario/Link: giữ quá max không gây damage, thả trúng 21%/24%, chặn spam và action khác khi gồng, bị hit/reset xóa gồng. Bằng chứng StrongChargeRegressionTests.xml và StrongChargeTests.xml.
- Đã dừng/chạy lại MainMenu trong Unity, Console 0 lỗi ở lần quan sát; chưa quay riêng thao tác giữ/thả trong GUI. Không đổi sprite nguồn, không commit/push.

## Thay model Mario bằng sprite gốc SSF2 — 07/12/2026

- Project Owner yêu cầu lấy Mario Super Smash Flash tương tự Link. Tải resource DAT357.ssf cùng SSF2 1.4.0.1, giải bitmap lossless và palette mặc định costume_data.mario[3]. Lưu 855 PNG/86 nhóm, palette, SHA-256 và archive nguồn. Toàn bộ 855 crop sau pack đối chiếu byte pixel PASS, không vẽ lại model hoặc kéo giãn pixel.
- Tạo thư viện MarioSprites bằng cấu trúc clip sẵn có, pipeline tái tạo và menu Build SSF2 Mario Model. Gắn đứng yên/chào một lần/chạy/nhảy/rơi/hurt, đấm đầu 9 frame, strong, aerial, casting cầu lửa, recovery, guard/roll/spot/dizzy và kết quả. Crop menu/result theo model mới, copy đúng khi chọn Mario P1/P2/mirror. Giữ projectile cầu lửa và gameplay hiện hành, kể cả gồng và hồi sân kéo đối thủ. Các sprite skill khác đã lưu trong bank, chưa triển khai toàn bộ cơ chế Mario SSF2 hoặc combo jab mới.
- Lăn dùng frame native, không quay thêm cả model. Căn đáy từng frame để không chui xuống sân. Chặn dodge khi đang gồng (cùng action gate).
- Build/import/library/ExpandedStagePreview/MainMenu PASS; sao chép scene/asset/meta sang project chính. Full Unity Play Mode: 64 PASS, 0 FAIL, 2 RL IGNORE tại Artifacts/Unity/SSF2MarioTests.xml. Có kiểm model native/86 nhóm/855 frame, giữ-thả strong, casting/aerial/roll, căn sàn và đổi Mario giữa slot/mirror; regression Link/combat/movement/Utility/menu/bom đều qua. Pipeline có 2 test bitmap tổng hợp PASS (ARGB và indexed/row padding).
- GUI Unity đang không trả screenshot và cuối cùng getApp timeout; chưa xác nhận trực quan bản Play mới trong cửa sổ. Không force quit. GIF tại Artifacts/MovePreviews/Mario, hướng dẫn docs/MARIO_SSF2.md, registry cập nhật. Không commit/push.

## Mario: gắn các nhóm sprite và bộ chiêu theo tài liệu SSF2 — 07/12/2026

- Đối chiếu DOJO Mario chính thức, wiki moveset và changelog SSF2. DOJO gọi down special Star Spin; dùng tên này, tránh nhầm với F.L.U.D.D. ở Smash Ultimate. Giữ gameplay prototype và các quyết định trước (đứng yên, double jump, gồng strong, recovery kéo đối thủ), không tuyên bố sao chép chính xác frame data SSF2.
- Thêm MarioSkillController dùng chung action gate, hitstun, damage/launch, capture và round lifecycle. Jab ba lần bấm (3/2/5%), directional tilt/dash/smash và năm aerial; forward air có lực hướng xuống, drill nhiều hit và landing hit, toàn bộ aerial chịu trọng lực. Strong giữ/thả vẫn được nhân lực; không sửa model/pixel.
- Fireball rơi/nảy tối đa ba lần, lifetime1,8 giây, 5%; Cape8% đảo hướng điều khiển0,65 giây, phản arrow/fireball/boomerang/bom (không phản bom cầm/vụ nổ), đổi chủ và giữ fuse. Star Spin sáu nhịp tổng10%, boost giới hạn mỗi lần trên không, Luma native. Mario Finale meter100 tạo hai luồng lửa, repeated hit2%/nhịp mang đối thủ ngang sân.
- Grab/dash grab, pummel1% tối đa4, forward/back/up/down throw9/12/8/9, timeout2,5 giây và cleanup trả trọng lực. Native air dodge/landing tech/getup, tự bám/leo/lăn/đánh/thả mép, taunt ba hướng, pipe entry, start/skid/edge stance, results. Utility nối jab, grab khiên, ném và chọn aerial/tilt/smash/Final.
- Runtime library90 clip =86 nhóm/855 frame native cộng4 alias jab/landing, không thêm pixel model. Bảng M dùng chung Mario/Link, Tab chọn người xem; bộ duyệt asset có Previous/Next/PgUp/PgDn cho toàn bộ bank. docs/MARIO_SPRITE_BINDINGS.json gán vai trò86/86 nhóm. Các pose item/status ngủ/đóng băng chỉ có API adapter được kiểm thử và gallery; sân hiện chưa spawn item hoặc có nguồn gây các status này. Không tự phát các pose đó trong trận.
- Tìm/sửa lỗi pummel/throw rơi xuống nhánh melee khiến cộng thêm8%; giữ grab tách khỏi hitbox thường. Cape phản arrow có thể gây8%+7,2% của arrow phản, đây là hai hit hợp lệ; reset nay dọn cả bom/boomerang đổi chủ sang Mario. Sửa drill landing và dùng ds cho air dodge.
- Full regression:69 PASS,2 FAIL,2 RL IGNORE. Hai fail là assert HUD bị sửa nhầm dù bài gọi ReceiveHit(7) trực tiếp, và cleanup bom đổi chủ. Sau sửa: nhóm16 bài Mario/HUD/Utility/gồng PASS hoàn toàn, gồm Fireball nảy/hai hướng, ba jab, ground/air families, Cape phản/giữ fuse/cleanup, grab/throw/interrupt, Star Spin/Final, item/status adapters, ledge, Mario P1/P2/mirror. Artifacts/Unity/MarioFullMovesetRegressionTests.xml và MarioFullMovesetFinalTests.xml. Hai test bitmap tổng hợp tiếp tục PASS.
- Rebuild scene tìm thấy GUID MarioSkillController cũ từ checkout kiểm thử. Builder sửa riêng liên kết class này trước khi mở scene và bỏ qua component null khi mark dirty. Build library/ExpandedStagePreview/MainMenu và render MarioFullMovesetStage.png PASS; đã sao chép library/scene/meta sang project chính và đối chiếu GUID đúng.
- GUI Unity trả timeout khi chụp/điều khiển, chưa xác nhận lại Play trực tiếp; không force quit. Tài liệu docs/MARIO_SSF2.md và ASSET_REGISTER cập nhật. Không commit/push.
- Sau rebuild/sửa GUID, nhóm LinkSkills và kiểm tra Mario trong MainMenu: 16 PASS, 0 FAIL tại Artifacts/Unity/MarioFullMovesetSceneTests.xml. Xác nhận không còn missing script trên Mario, đổi slot/mirror giữ bộ chiêu; regression jab/hook/pummel/bom/gồng/Full Link đều qua.

## Nạp Mario mới vào Main Menu — xác nhận GUI 07/12/2026

- Dừng Play cũ, Refresh asset rồi chạy trực tiếp Build SSF2 Mario Model trong GUI. Console hiện SMASHPIXEL_SSF2_MARIO_READY và SMASHPIXEL_MENU_READY.
- Play Main Menu, vào selection: preview P1 đã là Mario SSF2 mới, P2 Link Utility AI; để sẵn READY TO FIGHT, Enter bắt đầu. Console lần quan sát không có warning/error.

## Ngồi giữ nút và đứng yên cho cả Mario/Link — 07/12/2026

- Tách CrouchHeld khỏi DropPressed trong FighterCommand; Keyboard giữ trạng thái S/down tới lúc nhả/mất focus. Motor.Crouching là nguồn chung cho pose và movement: trên đất khóa vx=0 ngay, không nhận bước trái/phải, không timeout; nhả hoặc nhảy thoát, trên không không khóa ngang. Khi bị hit/capture/đang ra chiêu không dùng crouch để xóa knockback. Rơi xuyên nền phụ vẫn dùng lần bấm xuống riêng.
- Mario/Link cùng giữ pose ngồi cuối clip, không phát xong rồi đứng dậy và không chỉ đổi hình khi chân vẫn chạy. Adapter test giữ trạng thái held giữa physics ticks.
- Play Mode12/12 PASS: bài mới thử cả hai model với hướng trái/phải, giữ1,2 giây mỗi lượt, vx/x giữ nguyên và sprite đúng, nhả di chuyển lại/nhảy thoát;11 bài movement hồi quy đều qua. Artifacts/Unity/HeldCrouchTests.xml. Nạp script vào Unity bằng dừng Play; dọn hai biến help-panel không còn dùng để Console hết cảnh báo compiler.

## Nới vùng hồi sân ngang/dọc và camera theo fighter — 07/12/2026

- Blast bounds ExpandedStagePreview/MainMenu từ x±8,5/y−4,2..9 thành x±15/y−8..13 (30×21 world unit). Giữ ảnh/collider mặt sân rộng14 và spawn; ngoài hai mép mỗi bên8 unit là vùng trống để hồi sân. Motor dùng bounds đã cấu hình, chỉ fallback y−6 ở scene không có bounds; sửa việc đáy−6 cũ ghi đè biên thấp hơn.
- RecoveryArenaCamera theo hai fighter đang đấu, giữ sân trong khung và tự zoom/pan ngang/dọc. Size tối thiểu6 thay4,2 cũ, tối đa14 để theo cả hai khi chênh cao lớn. Menu/round lock quay về khung mặc định. Builder Expand Recovery Arena áp stage/MainMenu; các lần dựng menu/expanded stage giữ cấu hình này.
-17/17 Play Mode PASS tại Artifacts/Unity/RecoveryArenaTests.xml: vị trí ngoài mép/y−6,5 còn nguyên3 mạng, camera nhìn thấy bốn vị trí xa/cao/thấp, vượt đáy−8 trừ1 mạng; Mario và Link dùng jump/recovery trở lại sàn từ x±9/y−1,5 ở cả hai phía.11 bài movement và4 bài round hồi quy đều qua.
- Dừng lượt validation đầu khi phát hiện GUID camera mới khác giữa checkout và project; sửa riêng reference class camera trước lượt kiểm chứng thành công. Đã chép scene chính và đối chiếu script GUID. GUI screenshot gặp timeout ở lần đầu, tiếp tục nạp bản chơi sau kiểm thử. Không commit/push.
- Sau khi lưu scene mới, getApp một lần trả window; screenshot, phím thoát Play và hai lần kết nối lại tiếp tục timeout. Scene/MainMenu trên ổ đĩa đã cập nhật, chưa xác nhận Play GUI nạp biên mới. Không đóng cưỡng bức Unity.

## Xác nhận GUI sân hồi phục rộng — 07/12/2026

- Unity phản hồi lại: dừng bản Play cũ, chạy SmashPixel > Play Main Menu để rebuild/nạp MainMenu mới. Vào trận Mario P1/Link P2 Local.
- Screenshot GUI xác nhận camera đã dùng khung rộng hơn, ảnh sân ở giữa với khoảng trống rõ ở hai bên, phía trên và phía dưới. Hai fighter/3 stocks/HUD hoạt động, Console0 lỗi/cảnh báo. Để sẵn trận mới cho người dùng thử; khả năng hồi về hai phía đã kiểm bằng17 bài Play Mode ở mốc trước.

## Generate cảnh nối rộng, bỏ viền đen và kéo camera gần — 07/12/2026

- Người dùng làm rõ: muốn generate ảnh cảnh mở rộng, không muốn ảnh nhỏ giữa khoảng đen; đồng thời zoom gần. Tạo StormBackdrop opaque và StageIsland alpha bằng công cụ image_gen tích hợp, tham chiếu ảnh ExpandedStage. Giữ ảnh nguồn cũ; PNG mới1672×941 nằm trong RecoveryScenery, prompt/mode lưu generation.json. Không chỉnh pixel qua Python.
- Dùng hai lớp: island phía trước với cùng đăng ký sàn/PPU112/collider14; sky phía sau luôn phủ viewport với4% overscan và đi theo camera. Thấy cảnh liên tục khi camera mở/pan, không còn biên chữ nhật ảnh/viền nền trống. Cutout là ảnh tạo mới theo nguồn, không tuyên bố byte pixel đồng nhất ảnh cũ.
- Camera thường4,2 thay6 (~43% gần hơn); baseline giữ toàn mặt sân với lề0,15, vẫn zoom ra theo fighter khi cần hồi sân, giữ blast bounds x±15/y−8..13.
- Build/import/render PASS;7/7 Play Mode PASS tại Artifacts/Unity/RecoverySceneryTests.xml. Bài mới kiểm sky phủ bốn góc viewport ở camera gần và vị trí ngoài sân/cao/thấp; camera4,2 tại vị trí bình thường, asset transparent island đúng; regression hồi sân cả hai phía và round/KO đều qua.
- Đã nạp MainMenu trực tiếp trong GUI, mở trận MarioP1/LinkP2 Local. Screenshot xác nhận cảnh mây kín toàn khung, sân và nhân vật lớn hơn, không còn viền đen; Console0 lỗi/cảnh báo. Để sẵn trận mới cho người dùng thử. ASSET_REGISTER và CASCADE_PLAYTEST cập nhật. Không commit/push.

## Sửa Mario trèo mép và Link móc xích hồi sân — 07/12/2026

- Người dùng xác nhận xích lỗi ở móc mép sân. Mario/Link trước đây di chuyển chéo từ dưới sàn vào trong collider cạnh sàn; bài cũ dùng Rigidbody kinematic nên không bắt được tình huống vật lý thật. FighterMotor tính khoảng hở từ kích thước/offset capsule và dùng đường hai pha: nâng ngoài cạnh tới khi chân qua mặt sàn, rồi đi vào trong. Vị trí chân tính từ collider local, không từ bounds của transform đang nội suy.
- Mario dùng cùng đường cho climb/roll/ledge attack; thêm 0,5 giây không bám lại sau thả/ngắt để tránh vòng lặp tự bắt mép. Link tether có timeline phóng/kéo/treo/trèo đồng bộ; bỏ phát lại hangclimb sau khi đã vào sân.
- Giữ pixel/model nguồn: runtime đăng ký riêng vùng nhân vật của 11 frame tether; dựng xích/đầu móc riêng, neo mép cố định và điểm tay theo từng pose. Hủy/reset/KO ẩn hiệu ứng, phục hồi trọng lực; sprite/material runtime được dọn khi controller bị hủy. Không sửa ảnh PNG nguồn.
- PixelSpriteImporter chuẩn hóa pivot chân từng frame của 4 clip Mario lh/lc/lr/ledgeatk và 4 clip Link hang/hangclimb/hangroll/hangattack; tránh cộng dịch chuyển sẵn trong sprite lên đường vật lý. Đã reimport, chép 8 metadata, giữ GUID texture gốc.
- 32/32 Play Mode PASS: MarioSkillsTests, LinkSkillsTests, RecoveryArenaTests và RoundIntegrationTests; XML tại Artifacts/Unity/LedgeRecoveryRegressionTests.xml. Hai bài mới dùng Rigidbody Dynamic, cả hai phía, ba lựa chọn Mario, Link từ hai độ sâu, điểm neo xích, hủy giữa chừng và chống bám lại. Cho phép độ xuyên tiếp xúc vật lý bình thường tối đa 0,015 unit, không bỏ kiểm tra kẹt cạnh.
- Sau tinh chỉnh điểm tay từng frame, chạy lại 2/2 bài động lực mép sân PASS; Artifacts/Unity/LedgeRecoveryFinalTests.xml. GUI đã dừng Play cũ, nạp lại Play Main Menu và mở trận Local mới; thử Mario đi ra mép rồi đứng lại trên sàn. Lần thao tác Link bằng bàn phím đã rơi mất mạng, không dùng làm bằng chứng móc thành công; hồi sân Link được kiểm bằng bài Dynamic ở hai phía. Để sẵn màn chọn Mario P1/Link P2 Local, Enter bắt đầu; Console 0 lỗi/cảnh báo ở lần quan sát cuối. Không commit/push.

## Chăn Mario phản mũi tên Link — 07/12/2026

- Cape đã có logic phản projectile nhưng FighterProjectile chạy trước MarioSkillController trong FixedUpdate, nên tên nhanh/sát người có thể trúng hurtbox và ngắt chăn trước khi phản. Thêm TryReflectProjectile kiểm tra đoạn bay ở phía trước chăn trước bước BoxCast gây sát thương; nới cửa sổ phản tên từ nhịp cũ 0,12–0,29 sang 0,08–0,38 giây. Giữ thời lượng chiêu 0,48 giây và nhịp đánh 8% cũ.
- Tên phản đổi chủ sang Mario, đổi hướng ngang theo hướng nhìn, giữ vận tốc dọc/trọng lực/charge và sát thương x1,2 hiện có; tên sau khi hết cửa sổ vẫn đánh trúng Mario. Không thay sprite.
- 3/3 Play Mode PASS ở Artifacts/Unity/CapeArrowReflectionTests.xml: bài mới gồm tên tap/full-charge hai phía ở sát hurtbox, Mario không mất máu, Link nhận 7,2%/19,2%, hồi chiêu vẫn bị tên đánh; hai bài cũ phản tên/bom/đảo hướng và fireball nảy/dọn projectile đều qua.
- Lần nạp GUI đầu screenshot timeout; kết nối lại được AX nhưng phím dừng Play bị Computer Use từ chối do frontmostApplicationChanged. Chưa dùng thao tác đó làm bằng chứng nạp lại GUI. Không commit/push.

- Kết nối GUI lại thành công: Raise cửa sổ, dừng Play cũ, chạy SmashPixel > Play Main Menu. Screenshot xác nhận bản mới chạy và để sẵn chọn Mario P1/Link Utility AI, Enter bắt đầu; Console 0 lỗi/cảnh báo.

## Hurtbox khi ngồi cho Mario và Link — 07/12/2026

- FighterMotor lưu size/offset đứng của CapsuleCollider2D, khi Crouching trên đất giảm chiều cao còn 55% (tối thiểu bằng chiều rộng capsule), giữ bề ngang và đáy chân. Capsule hiện vừa là collider vật lý vừa là hurtbox của các truy vấn combat; không thêm collider thứ hai gây double hit. Chỉ cập nhật size/offset khi đổi tư thế, tránh tái tạo contacts mỗi physics tick.
- Nhả xuống, nhảy hoặc rơi khỏi support trả kích thước đứng. ControlLocked, suspension/capture và StopActions/reset trả ngay kích thước đứng; OnDisable/respawn cũng dọn tư thế. Ngồi không được dùng để giảm hurtbox trong hitstun/ra đòn/khiên/né. Pose và khóa đi ngang tiếp tục dùng trạng thái Crouching chung.
- Kiểm tra mới dùng Rigidbody Dynamic trên scene thật: cả Mario/Link, tên từ hai hướng; tên cao đi qua đầu khi ngồi, cùng đường bay gây 16% khi đứng, tên thấp gây 6% khi ngồi. Chân/bề ngang/grounded giữ đúng; kiểm phục hồi tức thì khi nhảy, attack, capture, reset, respawn, disable.
- Lượt đầu 13/14 PASS: 11 movement và hai bài giữ ngồi/lifecycle qua; bài tên thấp ban đầu đặt quá thấp khiến hộp tên chạm sàn ngay lúc spawn. Sửa tình huống test từ y+0,14 thành y+0,30, không sửa gameplay để né kiểm tra. XML chẩn đoán tại Artifacts/Unity/CrouchHurtboxInitialTests.xml.
- Lượt cuối 12/12 PASS tại Artifacts/Unity/CrouchHurtboxFinalTests.xml: tên cao/thấp cả hai nhân vật/hai phía, hai bài dynamic ledge, hai bài Cape phản tên/bom, bốn bài round và ba bài menu. Không đổi code chức năng giữa hai lượt; 25 bài riêng biệt đã qua trong hai lượt.
- Docs MARIO_SSF2/LINK_MOVESET cập nhật. Đã dừng Play cũ và chạy lại Play Main Menu trong GUI; screenshot xác nhận title đang Play, Console 0 lỗi/cảnh báo. Không thay sprite/ảnh nguồn, không commit/push.

## Bot Debug: khoảng cách, quỹ đạo tên và cooldown — 07/12/2026

- Thêm BotDebugOverlay, AIMatchModes tự gắn component lúc Awake để chạy ở Editor và build mà không cần sửa tay scene. Mặc định bật ở VS Utility AI, N/nút góc phải ẩn/hiện; không vẽ ở Local, menu/kết quả hoặc khi mở bảng chiêu M. Tắt lớp này dừng truy vấn dự báo của nó.
- Vẽ đường bot–đối thủ, khoảng cách world unit, các đoạn chiếu ngang/dọc, đường tới mép gần nhất (đỏ khi <1u), mũi tên lệnh di chuyển/nhảy. Đường vàng đứt là preview tên khi gồng; cyan là tên bot, cam/đỏ là tên đối thủ. Dấu X và nhãn là tiếp xúc đầu tiên dự kiến với sân/fighter + thời gian.
- FighterProjectile dùng chung ArrowLaunchVelocity/ArrowGravity giữa tên thật và preview. Predictor lấy mẫu 0,05s và BoxCast theo kích thước/vận tốc tên, bỏ owner/trigger, dừng ở tiếp xúc đầu/lifetime; tối đa 2s. Chỉ đọc, không gây hit/phản tên/đổi ownership. UI refresh 10Hz, tối đa 8 tên đang bay + 2 preview. Ước tính giả định collider giữ vị trí, không tiên đoán input/né/phản hoặc chuỗi nảy projectile khác.
- UtilityFighterAI ghi lý do ở chính nhánh quyết định hiện hành, giữ đúng điểm utility đã bốc random/chấm, threat ETA/điểm dự báo từ chính thuật toán né đạn và thời gian tới lần quyết định/phản ứng kế tiếp. FighterAgentControl lưu LastDecision. Các getter cooldown đọc timestamp thật: né/khiên, khựng, bom/boomerang/tên bom/ngòi bom, Cape/Spin, lượt nhảy/hồi sân và thời lượng native move; không thêm cooldown giả hoặc đổi chiến thuật AI.
- 10/10 Play Mode PASS tại Artifacts/Unity/BotDebugOverlayTests.xml: ba bài mới kiểm mode/menu/toggle và Mario bot, overlay không tiêu hao RNG/đổi input/transform/damage, cooldown thực giảm và preview khi gồng; quỹ đạo tap/full từ hai phía khớp thời gian/điểm chạm sân thực. Hai Utility regression né đạn/hồi sân, ba menu regression, Cape phản tên và crouch tránh tên cũng qua.
- Đã dừng Play cũ và gọi SmashPixel > Play Main Menu thành công qua GUI. Sau đó screenshot/getApp nhiều lần timeout; inventory vẫn thấy Unity chạy, một lần lấy lại được AX nhưng chưa chụp được bảng trong trận và chưa xác nhận phím N trực tiếp. Không tuyên bố đã duyệt bố cục GUI. Không force quit, không commit/push. Hướng dẫn/giới hạn ở docs/BOT_DEBUG.md.

## Utility AI sử dụng grab / pummel / throw của Mario và Link — 07/12/2026

- Nguyên nhân: grab cũ chỉ được chọn khi đối thủ giữ khiên; đang giữ thì ném ngay, không có nhánh pummel. Mario % cao còn luôn chọn vector trái, không theo mép/facing. Thêm ứng viên FighterAction.Grab vào input chung và điểm grab vào utility; ưu tiên shield/stun nhưng trung lập cũng có thể chọn. Kiểm điều kiện trên đất/tầm/cao/bất tử/bị bắt và nhịp thử lại AI 1,4s. Không sửa cooldown kỹ năng người chơi.
- Quản lý giữ chung cho hai nhân vật: chốt kế hoạch 0/1/2/4 pummel theo %/mép; mỗi phát vẫn 1%, chờ hết animation; gần timeout ưu tiên ném. Chọn ném ra mép gần nhất theo thế giới, hoặc ném lên ở % cao giữa sân / ném xuống ở % thấp. Dùng đúng finisher bốn pummel, không cộng thêm throw damage. Lúc giữ xóa lệnh di chuyển cũ và ngăn tái chộp tức thì. Guard public Decide khi bot bị stun/capture/khóa trận.
- Native controllers chỉ thêm getter PummelHits/HoldRemaining; không sửa damage/animation/throw timing. BotDebugOverlay hiển thị thêm điểm grab và nhịp grab AI, lý do pummel/hướng ném từ chính sách thật. Docs AI_MODES/BOT_DEBUG cập nhật.
- 8/8 Play Mode PASS, Artifacts/Unity/BotGrabPolicyTests.xml: ba bài mới chạy cả hai nhân vật bằng Physics Dynamic, neutral grab cả hai hướng, shield, range/invulnerable/retry, pummel chờ nhịp rồi ném ra cả hai mép đúng trước/sau, 100% ném lên, kế hoạch bốn hit chỉ 4% và luôn giải phóng capture/trọng lực. Năm Utility/overlay/quỹ đạo/né đạn/hồi sân regression cũng qua.
- GUI đã phản hồi lại: dừng Play cũ, Play Main Menu, vào trận Mario P1/Link Utility. Xác nhận trực tiếp bảng BOT DEBUG và đường khoảng cách/mép; N ẩn rồi hiện lại thành công, Console 0 lỗi/cảnh báo. Có thử giữ khiên, nhưng không chụp riêng đúng khung pummel nên bằng chứng chi tiết grab dùng Play Mode tests. Để sẵn màn chọn Mario P1/Link Utility, Enter bắt đầu; bản code mới đã nạp. Không force quit/commit/push.

## Đồng bộ màu các chữ số và ký hiệu % — 07/12/2026

- Nguyên nhân: CombatHud cắt từng chữ số từ Health Counter costume 10/20/…; mỗi texture đã có fill vàng/cam/đỏ riêng. Dấu % lấy costume_0 trắng nên các phần trong cùng giá trị bị khác màu.
- Thêm shader Resources/CounterMask, tạo 10 mask trung tính trên GPU, giữ nguyên alpha/nét chữ/viền tối, không sửa PNG nguồn. Cache mỗi texture một lần; restore render target và sRGB state sau blit; hủy cache theo vòng đời HUD và khi Configure lại. Shader được nạp qua Resources để có trong build.
- Vẽ toàn bộ chuỗi số và % bằng chung DamageTint từ tổng damage, không theo chữ số: 0 trắng → 30 vàng → 70 cam → 120 đỏ; hai nhân vật/slot cùng % có cùng màu. Reset GUI.color trắng sau phần trăm để không nhuộm phần HUD sau đó. Cập nhật CASCADE_PLAYTEST.
- 5/5 Play Mode PASS tại Artifacts/Unity/HudPercentColorTests.xml: bài mới đọc GPU mask của đủ 10 texture, xác nhận RGB trung tính, có fill trắng/viền tối/alpha, cache tái sử dụng, không đổi render target, palette/alpha đúng và giải phóng GPU khi hủy HUD; bốn round regression qua.
- GUI lấy được AX nhưng Raise timeout; kết nối lại theo path cũng timeout. Chưa xác nhận nạp Play mới hoặc màu trực tiếp trên cửa sổ Unity. Không force quit/commit/push.

## Chọn thời gian vô tận — 07/12/2026

- Thêm lựa chọn TIME: 3 MIN / ∞ trên màn chọn, nút ở góc trên phải hàng CHOOSE YOUR FIGHTER; phím T chỉ dùng đổi thời gian ở Selection. Footer phản ánh 3 MINUTES / NO TIME LIMIT. Áp dụng Local và Utility, giữ khi về chọn và khi chơi lại; không đổi giữa trận từ menu API.
- RoundController lưu bool infiniteTime riêng, giữ Remaining hữu hạn để không đưa infinity/NaN vào các consumer. Advance vẫn xử lý KO/stock/hòa hết mạng đồng thời trước khi bỏ phần đếm giờ; TimerText hiện ∞ thay cho mm:ss. Restart giữ luật đã chọn; menu đặt luật trước Restart. Mặc định vẫn 3 phút, 3 mạng.
- 9/9 Play Mode PASS tại Artifacts/Unity/InfiniteTimeTests.xml: kiểm tiến 1 ngày không timeout, hết mạng vẫn thắng và KO cuối đồng thời vẫn hòa, Restart giữ ∞, đổi lại hữu hạn timeout bình thường; chọn vô tận ở cả Local/Utility và giữ qua menu; mọi round/menu regression hiện có qua.
- GUI getApp lấy được AX nhưng Raise timeout, kết nối lại cũng timeout. Chưa xác nhận nút TIME/đồng hồ ∞ trực tiếp hoặc nạp lại Play đang mở. Không force quit/commit/push. CASCADE_PLAYTEST đã có hướng dẫn.

## Đổi điều khiển SSF2 và giảm nhẹ motion — 07/12/2026

- Đang làm đổi phím thì người dùng yêu cầu giảm motion/sửa chọc lên; tiếp tục giữ cả hai phạm vi. FighterKeybinds gom phím chung: P1 WASD/P/O/I/U/1, P2 arrows/J/K/L/H/2 và numpad3/2/1/4. Modifier tách Shift trái/phải. Strong bằng attack+special hoặc hướng mới nhấn cùng attack, nhả attack để đánh; hồi sân lên+special, shield+hướng né, shield+attack grab, special trung lập khi đầy meter dùng Final. Cập nhật HUD/menu/bảng M và docs/CONTROLS.md.
- Bốn bài nhập phím thực qua, gồm Mario/Link ở cả hai slot. Fixture phải xử lý input tổng hợp trong player buffer thay vì Editor buffer khi batch không có focus, khôi phục settings sau test. Full regression trước chỉnh motion: 93 PASS, 1 FAIL, 2 RL bỏ qua; lỗi còn lại là kiểm tra velocity projectile legacy gần bằng 0 ở CombatIntegrationTests.SpecialsFireOnceAtRangeInBothDirectionsAndClearOnReset. Chưa sửa/khẳng định full suite xanh.
- Bổ sung ưu tiên ném bom cầm tay trước shortcut recovery/Final, thêm kiểm tra phím cho trường hợp này.
- Motion: default native normals/aerial .40→.44s, smash .70→.78s cho Mario/Link. Không đổi toàn bộ tốc độ game, giữ jab và các action có duration override. Uair gốc Link có 19 frame; 4 frame cuối là nhánh chọc ngang ngược hướng. Runtime chọc lên chỉ phát 15 frame đầu, giữ nguyên ảnh nguồn/model. Đang chạy kiểm chứng cuối cho controls và aerial.
- Kiểm chứng cuối 7/7 PASS tại Artifacts/Unity/MotionAndSSFControlsTests.xml: 5 bài phím SSF2 (cả hai nhân vật/slot, bom ưu tiên đúng), Mario aerial và hook Link không lặp cast. Chưa xác nhận reload Play GUI trong mốc này; full regression còn lỗi projectile được ghi phía trên. Không commit/push.

## Rút gọn hướng dẫn thường trực — 07/12/2026

- Bỏ hai dòng nhắc nhảy/hồi sân/khiên/lăn trên mỗi HUD, bỏ dãy phím lặp trong thanh tên. Mỗi bên còn một dòng attack/special/M xem chiêu. Giữ tên, %, stocks, thanh khiên, meter Final và cảnh báo shield break/charging theo tình huống.
- Màn chọn bỏ hướng dẫn click dài và footer lặp toàn bộ phím; còn phím chọn nhân vật, mode, TIME, Enter bắt đầu, luật trận và M xem chiêu. Bảng M vẫn giữ hướng dẫn chi tiết. Bot Debug N giữ nguyên vì là dữ liệu quan sát được yêu cầu riêng.
- Kiểm tra source không còn các dòng hướng dẫn HUD cũ. Thay đổi chỉ chuỗi/bố cục GUI, không đổi input/combat; chưa xác nhận reload GUI trực tiếp. Không commit/push.

## Bỏ hết dòng nhắc phím trên HUD — 07/12/2026

- Theo yêu cầu, xóa luôn dòng P/J đánh, O/K special, M chiêu khỏi CombatHud. Giữ thông tin trận và cảnh báo theo tình huống; bảng M vẫn mở được. Kiểm tra source đã bỏ dòng này. Chưa xác nhận reload Play GUI.

## Đóng gói ứng dụng — 07/12/2026

- macOS: tạo `Builds/macOS/SmashPixel.app`, Release Mono Universal (arm64 + x86_64), 396.811.435 byte theo BuildReport. Kiểm tra Mach-O hai kiến trúc và codesign --verify --deep --strict thành công. CUA đã mở thấy màn hình chính; kiểm tra vào trận bị ngắt bởi yêu cầu mới nên chưa xác nhận.
- Thêm entry point `MacPlayerBuilder.Build` và hướng dẫn `docs/MACOS_BUILD.md`. Không có Developer ID/notarization.
- Windows: build Release Mono x86_64 thành công bằng Unity 6000.3.30f1; BuildReport 382.861.944 byte. Module tải từ Unity, xác minh MD5 theo release API và chữ ký Installer của Unity Technologies SF. Thêm entry point `WindowsPlayerBuilder.Build`, hướng dẫn `docs/WINDOWS_BUILD.md`.
- Gói `Builds/Windows/SmashPixel-Windows.zip`: 61.278.341 byte, 192 file, kiểm tra CRC toàn ZIP PASS; loại thư mục BurstDebugInformation_DoNotShip khỏi gói. Kiểm tra EXE và UnityPlayer.dll đều PE x86_64, đủ scene, runtime assembly và Mono DLL. Log tại `Artifacts/Unity/WindowsBuild.log`; SHA256 bên cạnh ZIP. Chưa chạy gameplay trên Windows vì máy hiện tại là macOS.

## Sao lưu source lên GitHub — 08/12/2026

- Tạo repository private `kientran131208-dotcom/SmashPixel`, đẩy source lên nhánh `codex/github-backup` và cấu hình origin/upstream.
- Bản source ban đầu gồm 1.371 file, đã quét mẫu token/private key và file vượt 50 MB: không phát hiện. Loại build, Unity cache, môi trường Python, công cụ cục bộ và đường dẫn asset nguồn/generated theo .gitignore hiện có.
- Đây là bản sao source theo quy tắc ignore hiện tại; asset generated và nguồn sprite cục bộ không có trong repo, nên clone mới cần khôi phục/tạo lại asset đó để tái hiện đầy đủ game. Bản macOS/Windows vẫn lưu cục bộ trong Builds.
- Đã kiểm tra repository là private và push thành công; không đổi gameplay.

## Cấu trúc repository và quyền truy cập — 08/12/2026

- Theo yêu cầu Project Owner, đưa toàn bộ file được theo dõi từ SmashPixel/ lên gốc repository GitHub; Assets, Packages, ProjectSettings, docs và README nằm trực tiếp ở gốc.
- Thực hiện trong checkout riêng để không di chuyển dự án Unity đang mở trên máy. Không đổi nội dung source/gameplay.
- Repository được chuyển public theo yêu cầu. Các đường dẫn build trên máy vẫn nằm trong dự án cục bộ cũ.

## Mario Star Spin — 11/12/2026

- Cho phép điều khiển ngang trên đất/trên không trong Star Spin, duy trì vận tốc ngang khi bắt đầu. Trong lúc xoay chỉ nhận hướng ngang, tránh ngồi/nhảy ngắt động tác. Khóa khi bị đánh/bắt/kết thúc trận vẫn được áp dụng.
- Hit cuối đã dùng cùng HitReaction với neutral-air kick (base 3/1.8, growth .02/.015, stun .24). Sửa hướng hất của Star Spin theo phía mục tiêu để đối thủ đứng sau cũng bị văng ra ngoài, thay vì bị hất về cùng hướng nhìn Mario. Các hit nối giữ lực nhẹ.
- Unity PlayMode MarioSkillsTests 10/10 PASS. Kết quả tại Artifacts/Unity/MarioStarSpinTests.xml. Chưa kiểm tra trực tiếp điều khiển ngang bằng GUI và chưa build lại các app phát hành.

## Star Spin bắt và ném — 11/12/2026

- Xoay trúng chuyển sang capture thật, đối thủ xoay quanh Mario với hiệu ứng Luma. Khi chưa bắt vẫn được điều khiển ngang; khi bắt khóa hướng di chuyển và dừng vận tốc ngang Mario.
- Giữ đối thủ đến cuối motion .85s rồi thả và đánh bật theo hướng Mario. Sát thương cú ném 16%, vận tốc cơ bản (6, 3.2), tăng theo % (.04, .025), hitstun .34s. Cancel/reset/bị đánh giải phóng capture qua lifecycle hiện có.
- Cập nhật regression StarSpin kiểm tra capture ở giữa động tác, chưa gây sát thương, cuối đòn gây 16%, thả mục tiêu và hất ngang. MarioSkillsTests 10/10 PASS, Artifacts/Unity/MarioStarSpinGrabTests.xml. App phát hành chưa build lại.

## Star Spin giữ cố định — 11/12/2026

- Theo yêu cầu, mục tiêu được giữ cố định phía trước Mario ở offset .65 thay vì chạy vòng tròn. Giữ tư thế captured, ném ở cuối motion. Kiểm tra diff chỉ thay đường đặt vị trí mục tiêu, giữ nguyên damage/lifecycle.

## Motion choáng khi bị Star Spin giữ — 11/12/2026

- Link phát lặp clip dizzy gốc khi bị Mario Star Spin capture. Các grab khác dùng caught. Thả/ném/ngắt sẽ trở về phản ứng trúng đòn theo state hiện tại. Có fallback caught khi thiếu dizzy. Kiểm tra diff, chưa kiểm chứng GUI.

## Cân bằng Mario và Link — 11/12/2026

- Smash ngang hai bên gây 15% ở lực cơ bản và 22,5% khi gồng đầy. Mario đánh một nhịp, Link chia thành hai hit 6% và 9%. Hai phía của down smash đều dùng lực hất độc lập. Sát thương up special là 14% cho cả hai; Mario vẫn kéo đối thủ đi lên, Link giữ cú hất trực tiếp.
- Mario chạy trên đất nhanh hơn 8%, thu đòn tilt/dash sau 0,40 giây (Link 0,44 giây). Up air Mario 7 → 9%, cầu lửa 5 → 6%. Star Spin giữ ném 16% và motion choáng khi giữ Link. Cửa sổ bắt là 0,12–0,59 giây, tốc độ chạy lúc chưa bắt bằng 80% tốc độ cơ sở và thời gian giữa hai lần bắt đầu chiêu là 1,65 giây.
- Link giữ tầm kiếm và mức sát thương cung. Thời gian thu động tác sau bắn cung 0,18 → 0,24 giây; mốc tái sử dụng boomerang 0,80 → 1,05 giây và rút bom 1,40 → 1,75 giây, vẫn có giới hạn một bom đang tồn tại. Ném ngang/lên sau grab giảm lực hất ở sát thương thấp và tăng dần theo phần trăm.
- Unity PlayMode 29/29 đạt trong MarioSkillsTests, LinkSkillsTests và ca hồi sân phù hợp. Log XML tại Artifacts/Unity/MarioLinkBalanceTests.xml. Chưa đo tỷ lệ thắng bằng đấu đối kháng thực tế và chưa build lại các bản phát hành.

## Cân bằng bằng bot tự đấu — 11/12/2026

- Thêm benchmark PlayMode `SmashPixel.Tests.BotSelfPlayTests.UtilityMirrorSeries`. Khi đặt biến `SMASHPIXEL_SELF_PLAY_CSV` thành đường dẫn file kết quả, benchmark chạy scene MainMenu với hai Utility AI, luật ba mạng/180 giây, ba cự ly mở trận (2,5 / 4,5 / 6,5), và đổi slot theo từng cặp cùng seed. `SMASHPIXEL_SELF_PLAY_PAIRS` và `SMASHPIXEL_SELF_PLAY_SEED` điều chỉnh số cặp và seed đầu.
- Bot Mario phản tên bằng Cape khi kịp và đôi lúc dùng Star Spin thay cho grab. Sửa lỗi tham chiếu captor bị xóa ngay giữa lúc thả mục tiêu bị projectile đánh trúng. Capsule nhận đòn giờ đi theo nhân vật khi đổi slot, kể cả sau khi nhả ngồi.
- Hoàn tất 640 trận ở bảy loạt, gồm bản tham chiếu, tăng lực kết liễu của Link, sửa capsule, thử giảm tăng lực Star Spin, thử seed mới trước khi chỉnh độ chịu đòn, và hai mức chịu đòn của Link. Loại các phương án cho kết quả lệch hơn.
- Giữ mức giảm 11% vận tốc bị hất ngang khi Link bản native nhận đòn, giữ nguyên vận tốc dọc. Trên 64 trận ghép seed, từ Mario 48–16 Link thành 32–32. Ở 32 trận seed riêng, Mario 13–19 Link. Tổng 96 trận của cấu hình cuối là Mario 45–51 Link, chênh quân số cuối trận trung bình −0,094 mạng theo góc nhìn Mario.
- 7/7 bài PlayMode đạt ở cấu hình cuối, gồm benchmark, grab của bot, né đạn, Star Spin và gồng smash. Dữ liệu từng trận và XML tại Artifacts/Unity/SelfPlay/. Kết quả đo Utility AI trên sân hiện tại và chưa thay cho đấu Local giữa người chơi.

## Chặn vòng lặp bắt sau ném — 11/12/2026

- Áp dụng 1,1 giây chống bị bắt lại cho Mario và Link sau khi bị ném hoặc được thả. Kiểm tra ở TryCapture để áp dụng cho cả bắt thường, móc xích và Star Spin. Đòn gây sát thương vẫn có thể trúng. Reset khi bắt đầu trận hoặc hồi sinh.
- Utility AI bỏ qua grab trong khoảng bảo vệ. Bài PlayMode bao phủ chuỗi ném lên, thử bắt lại ngay, đánh nối hợp lệ, bắt lại khi hết bảo vệ và reset trạng thái trên cả hai nhân vật. Bài này đạt sau khi chỉnh mốc đợi tính từ thời điểm thực sự bị ném. Năm bài kiểm tra grab và bot liên quan cũng đã đạt trong lượt trước.

## Build 0.1.1 — 11/12/2026

- Build macOS Universal (arm64 và Intel) và Windows x86-64 từ mã cân bằng mới có chống chain grab. Đã thay gói trong Builds/macOS và Builds/Windows.
- macOS xác nhận version 0.1.1, chữ ký bundle hợp lệ, mở app vào được trận. Windows xác nhận đúng PE x86-64 cùng dữ liệu game, Mono và DLL. Cả hai ZIP vượt qua kiểm tra toàn vẹn. Chưa chạy EXE trực tiếp trên Windows.
- Source đã push vào codex/github-backup trên GitHub tại commit 9c1f6d2f3d58aff02faed2b6da303cbf78e66b25. Log build nằm trong Artifacts/Unity.

## Khôi phục project từ GitHub — 17/12/2026

- README hướng dẫn mở bản app và mở repo từ Unity Hub, kèm liên kết tới bộ phím hiện hành.
- Gói nội bộ `Builds/Source/SmashPixel-Unity-Assets-0.1.1.zip` cung cấp asset đã tạo và các file `.meta` để khôi phục tham chiếu Unity. Gói ZIP nằm ngoài repo công khai.
- Đã cài gói lên bản clone sạch. Unity 6000.3.30f1 import thành công và chạy đạt 5/5 bài PlayMode được chọn, gồm bốn bài menu và một bài chống bắt lại sau ném.

## Màn mở đầu arcade — 17/12/2026

- Dùng mockup Super SmashPixel 1 ở trang mở đầu. Shader làm ánh lửa chuyển nhẹ trong số 1 và làm sáng chữ PLAY! trong 0,26 giây khi xác nhận.
- Bấm PLAY!, Enter hoặc Space để xác nhận. Sau nhịp sáng, game mở màn chọn nhân vật và chế độ chơi.
- Unity PlayMode đạt 5/5 bài `BattleMenuTests`, bao gồm kiểm tra màn chọn chỉ xuất hiện sau nhịp sáng. Kết quả tại `Artifacts/Unity/ArcadeTitleTests.xml`.

## Độ nét và chuyển động lửa trên màn mở đầu — 17/12/2026

- Import ảnh 1672 × 941 theo kích thước gốc, không nén và không tạo mipmap. Dùng đích render tuyến tính có độ chính xác cao và hiệu chỉnh truyền màu cho IMGUI.
- Thay nhịp thay đổi độ sáng bằng luồng lửa cuộn bốc từ chân số 1; giới hạn hiệu ứng trong phần màu nóng của chữ số để giữ đường viền.
- Kiểm tra hình ảnh bản thử macOS và chạy đạt 5/5 bài `BattleMenuTests`. Bản thử tại `Builds/TitleMotionFinal/SmashPixel.app`.

## Chuyển động logo màn mở đầu — 17/12/2026

- Logo và số 1 nhấp nhô theo chiều dọc với chu kỳ gần 3 giây. Lửa bám theo số 1, còn chữ PLAY! và vùng tương tác nằm ngoài vùng chuyển động.
- Unity PlayMode đạt 5/5 bài `BattleMenuTests`. Bản macOS để thử tại `Builds/TitleBobPreview/SmashPixel.app`.

## Menu chọn nhân vật và HUD arcade — 17/12/2026

- Màn chọn dùng chân dung nền trắng, hai thẻ sprite có nhãn P1 / P2 / CPU và điều khiển chế độ, thời gian bằng chuột hoặc bàn phím.
- HUD trong trận gom chân dung, tên, số mạng, phần trăm sát thương và thanh khiên vào thẻ gọn ở đáy màn hình. Số phần trăm vẫn đổi màu theo sát thương.
- Nhóm kiểm tra HUD, menu và stock đạt 18/18 PlayMode. Loạt cân bằng sau khi thêm chống bắt liên hoàn chạy 64 trận Utility đổi slot, Mario thắng 33 và Link thắng 31.
- Gói nội bộ `Builds/Source/SmashPixel-Unity-Assets-ArcadeUI.zip` bổ sung ảnh giao diện cùng metadata cho bản clone từ GitHub.
