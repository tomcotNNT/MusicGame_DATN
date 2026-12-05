# Nhật ký tự động – BeatRun

Ghi lại các thay đổi và quyết định Claude tự đưa ra khi chạy tự động (trưởng nhóm vắng mặt).
Quy tắc: không `git push`, không reset/xoá lịch sử, không tự commit; không chạm `.qldatn/tracker.json`
và `Assets/Editor/QLDATNSceneTracker.cs`; giữ CRLF của `.unity` / `.prefab`; sau mỗi bước kiểm tra biên dịch.

## ★ BÀN GIAO (01/12/2026) – đọc phần này trước

### Trạng thái
- `dotnet build` (Assembly-CSharp + Editor): **0 lỗi**, 32 cảnh báo có sẵn từ code cũ.
- `git status`: không xung đột, **không có gì staged, chưa commit, chưa push**. Tracker `.qldatn/` không bị đụng.
- `.unity` / `.prefab` / `ProjectSettings.asset` đã sửa đều giữ CRLF (Man2.unity + TeleportPuff.prefab do Unity lưu
  trước đó ở dạng LF → đã đưa về CRLF; repo có `core.autocrlf=true` nên không sinh diff thừa).

### Đã làm (chi tiết ở các mục bên dưới)
1. **Màn 4:** chart mới `Man4_auto.mid` (2.2 nốt/s, khớp nhạc 86%), MidiReader → Drums, tiếng đánh `sound_man4.wav` đã cắt khoảng lặng.
2. **Màn 3:** tạo lại chart, bỏ 16 cặp nốt cùng làn sát nhau (dễ Miss oan), khớp 85%.
3. **Kinh tế:** gói nạp giảm mạnh + nhãn DEMO; giá mở màn 0/1 400/2 500/3 500; popup **Hết lượt** mới với nút hồi đầy 20 kim cương.
4. **Phát hành:** package `com.datn.beatrun`; báo cáo asset thừa ~420 MB; bản nháp Credits.
5. **Công cụ:** `Tools/chart/audio_to_chart.py` tạo chart không cần mở Unity.

### Việc trưởng nhóm cần làm tay trong Unity
1. **Focus Unity** → chờ import (file .cs mới, .wav mới, .mid mới). Console phải không có lỗi đỏ.
   Nếu Unity hỏi *"scene changed on disk – Reload?"* → bấm **Reload** (Man2, Man4, SelectSong).
2. **Icon app:** chuẩn bị PNG 1024×1024 (không trong suốt cho icon legacy) → *Project Settings › Player › Android ›
   Icon* gán Adaptive (foreground + background 432×432) và Legacy.
3. **Keystore thật** (cần cho bản nộp/cài lâu dài): *Player › Publishing Settings › Keystore Manager › Create New*
   → lưu `beatrun.keystore` **NGOÀI repo** (hoặc thêm vào `.gitignore`), ghi mật khẩu vào nơi an toàn của nhóm,
   tick *Custom Keystore*. Mất keystore = không cập nhật được bản đã cài.
4. **Tăng `Bundle Version Code`** mỗi lần phát hành APK mới (đang = 1).
5. **Nhạc Màn 4 riêng:** hiện Màn 4 dùng chung `Man3.wav`. Khi có bài mới (2:00–2:30, 120–140 BPM): *Tools › Audio To Chart*
   (hoặc `python Tools/chart/audio_to_chart.py <file> --name Man4 --density 2.2 --min-gap 0.3 --min-gap-lane 0.35 --latency -75`)
   → gán `Level4.asset` (song + `Man4_auto.mid`).
6. **Kiểm tra bằng mắt:** nhãn DEMO trên bảng Nạp (không đè tiêu đề), popup Hết lượt, chữ combo Màn 2 trên cổng đá.
7. **Màn 2:** cân nhắc bỏ `Monume Game` khỏi `Level2.extraSongs` (khớp 51%) và tìm bài dài hơn Game Streaming (1:12).
8. **Credits:** điền các mục [CẦN ĐIỀN] trong `Docs/Credits.md`; xoá 2 bài nhạc có bản quyền (Suga Suga, Pháo – 2 Phút Hơn).
9. (Tuỳ chọn) Màn hình kết thúc sau Màn 4; Tutorial (đang tắt trong Build Settings).
10. Xem diff trong GitHub Desktop rồi commit. Gợi ý message:
    `Man4 chart moi + Man3 chart sua spam; can bang kinh te (goi nap DEMO, gia mo man, hoi luot bang kim cuong); package com.datn.beatrun; docs credits/asset thua`

### Checklist test trên điện thoại (10–15 phút)
*Trước khi test: gỡ bản cũ (package name đã đổi nên sẽ cài thành app mới, dữ liệu bắt đầu từ 0).*
- [ ] (1') Mở app: Loading → MainMenu, nhạc nền phát, không giật; tên app "BeatRun".
- [ ] (1') Bảng Nạp: thấy chữ DEMO; gói vàng +300/+800/+1 500/+3 000, kim cương +20/+50/+100/+200; số tiền trên thanh trên cùng tăng đúng.
- [ ] (1') Chọn màn: giá mở Màn 2/3/4 = 1 400/2 500/3 500; Màn chưa đủ sao/tiền thì không mở được.
- [ ] (2') Màn 1: READY/GO có tiếng, nốt khớp nhạc, tiếng đánh vừa phải, thắng ≥1 sao → **lượt được hoàn lại**, có tiền thưởng.
- [ ] (2') Màn 2: dơi/vật phẩm bay vào từ mép, boss dịch chuyển có khói, phân thân đứng trong màn hình; đọc được số combo.
- [ ] (2') Màn 3: chart mới – không có cặp nốt cùng làn quá sát; tiếng đánh không trễ.
- [ ] (2') Màn 4: nốt dày hơn Màn 3 (~2.2 nốt/s), nốt khớp phách trống, tiếng đánh mới (không trễ); thắng → nút Next ẩn, về menu bình thường.
- [ ] (1') Hết lượt: chơi thua liên tục tới 0 lượt (hoặc dùng Admin ở bản Development) → bấm vào màn → **popup HẾT LƯỢT** hiện;
      không đủ kim cương → nút xám; nạp kim cương → "HỒI ĐẦY - 20 KIM CƯƠNG" → lượt về 5/5, kim cương −20, popup tự đóng.
- [ ] (1') Nhiệm vụ ngày / thành tựu vẫn cập nhật sau khi chơi; nhận thưởng được.
- [ ] (1') Thoát app giữa chừng rồi mở lại: tiền, lượt, sao còn nguyên; đồng hồ hồi lượt chạy đúng.

---

## Cách kiểm tra biên dịch khi Unity không được focus

- Máy không có Unity CLI, dự án không có package `com.unity.pipeline` → không điều khiển được Editor từ xa.
- Dùng `dotnet build Assembly-CSharp-Editor.csproj` (build kèm Assembly-CSharp) với thư mục output
  và obj trong scratchpad của phiên → không tạo file rác trong dự án. csproj do Unity sinh đã liệt kê đủ file mới.
- Script Editor "chạy 1 lần" (runner) chỉ thực thi khi Unity được focus lại → kết quả của chúng ghi vào
  Editor.log với tiền tố riêng (vd. `[MAN4FIX]`) để kiểm tra sau.

## 01/12/2026

### Sửa tạm Màn 4 – kế hoạch ban đầu bằng runner (ĐÃ THAY THẾ, runner đã xoá – xem Giai đoạn 1 bên dưới)
- **Vấn đề:** Màn 4 dùng chung bài `Man3.wav` với Màn 3; chart cũ (track bass của `Man3.mid`)
  chỉ 132 nốt, 1.03 nốt/s (dễ hơn Màn 3: 1.9 nốt/s) và lệch nhạc ~160 ms; `sound_man4.mp3` có 110 ms im lặng đầu.
- **Runner `Assets/MusicGame/Editor/Man4FixTemp.cs`** sẽ:
  1. Tạo `StreamingAssets/MIDI/Man4_auto.mid` từ `Man3.wav` bằng Audio To Chart: 2.2 nốt/s,
     cách tối thiểu 0.3 s (cùng làn 0.35 s) vì Màn 4 có chống spam 0.15 s + cửa sổ trúng 0.15 s, bù trễ −75 ms.
  2. Giải mã `sound_man4.mp3`, cắt khoảng lặng đầu → `Audio/Sound Effect/sound_man4.wav` (giữ file mp3 gốc).
  3. `Level4.asset`: midiFileName = `Man4_auto.mid`, forcedTrackIndex −1, timeOffset 0, minNoteDistanceOverride 0.
  4. Scene Man4: MidiReader Content Mode Bass → Drums (danh sách pitch cho phép đã có 36/38);
     3 nhân vật (`PlayerControllerBoss4`) dùng `sound_man4.wav`. Tự lưu scene; nếu Man4 đang có chỉnh sửa
     chưa lưu thì KHÔNG ghi đè, chỉ báo trong Console.
- **Lý do không sửa YAML `Level4` ngay:** chart `Man4_auto.mid` chưa tồn tại cho tới khi runner chạy;
  sửa trước sẽ làm Màn 4 trỏ tới file thiếu. Để runner làm cả hai cùng lúc là an toàn nhất.
- **Sửa lỗi:** `dotnet build` báo runner dùng sai tên class (`PlayerController4` → tên thật `PlayerControllerBoss4`). Đã sửa.
- **Thêm vào tool:** `AudioToChartTool.Decoder.LoadRaw` (đọc âm thanh giữ nguyên số kênh, dùng để cắt âm).
- **Biên dịch:** `dotnet build` 0 lỗi (23 cảnh báo có sẵn từ code cũ).
- **Việc còn lại khi Unity chạy runner:** đo độ khớp chart Man4 bằng phép đo độc lập, xoá runner + file đánh dấu
  `Audio/Sound Effect/_man4fix.txt`.

### Giai đoạn 1 – Chốt sửa tạm Màn 4 & hoàn thiện Màn 2 (ĐÃ XONG, không cần Unity)
**Quyết định:** Unity không được focus nên runner `Man4FixTemp.cs` không chạy được. Thay bằng các bước ngoài Unity
(an toàn hơn chờ đợi): bản Python của Audio To Chart + `miniaudio` (giải mã MP3/WAV, cài bằng `pip --user`,
không cần ffmpeg) + sửa YAML giữ nguyên CRLF. Runner đã xoá để Unity không làm lại lần nữa.

- **Công cụ mới `Tools/chart/audio_to_chart.py`:** cùng thuật toán và tham số với `AudioToChartTool.cs`
  (dải trầm/cao, lưới phách, hạn mức mỗi đoạn 4 s, bù trễ, không đặt nốt trước 1.6 s, cân 2 làn, xuất MIDI kênh 10, 36/38).
  Dùng được để tạo chart không cần mở Unity.
- **Chart Màn 4 `StreamingAssets/MIDI/Man4_auto.mid`:** từ `Man3.wav`, BPM 120 (đã kiểm chứng trước đó),
  296 nốt, **2.20 nốt/s** (khó nhất game; Màn 3: 1.90), cách tối thiểu 0.3 s / cùng làn 0.35 s, bù trễ −75 ms.
  Đo độc lập: **khớp nhạc 86% ở 0 ms** (chart cũ: 2%), 0 cặp nốt sát < 0.35 s, đoạn dày nhất 5 nốt/s (gồm nốt đôi).
- **Phát hiện thêm – chart Màn 3:** 16 cặp nốt CÙNG LÀN sát < 0.30 s (vùng chống spam 0.15 + cửa sổ 0.15 của Màn 3
  → dễ Miss oan). Đã tạo lại `Man3_auto.mid` với cách cùng làn ≥ 0.35 s (giữ 1.9 nốt/s, −75 ms):
  khớp **85%** (trước 80%). Bản cũ sao lưu trong scratchpad. Màn 1/2 kiểm tra: 0 cặp vi phạm.
- **Tiếng đánh trúng Màn 4:** giải mã `sound_man4.mp3`, cắt 63 ms im lặng trước tiếng thật (số 110 ms đo trước đây
  gồm cả độ trễ đệm của bộ mã MP3), lưu `Audio/Sound Effect/sound_man4.wav` (PCM 16-bit, 0.45 s) + `.meta`
  chép cài đặt import của file mp3, GUID mới `55d85d35424a408c8a40a8764d7bf9bf`. File mp3 gốc giữ nguyên.
- **Gán:** `Level4.asset` → `Man4_auto.mid`, forcedTrackIndex −1 (timeOffset / minNoteDistanceOverride vốn đã 0).
  `Man4.unity` → MidiReader Content Mode 3 (Bass) → 2 (Drums) (danh sách pitch cho phép sẵn 36/38),
  3 `PlayerControllerBoss4` dùng `sound_man4.wav`. Cả hai file giữ CRLF, chỉ đổi đúng các dòng đó.
- **Biên dịch:** csproj của Unity còn liệt kê file runner đã xoá → kiểm bằng bản sao csproj tạm (bỏ file không tồn tại,
  thêm file .cs mới) rồi xoá bản sao: **0 lỗi** (32 cảnh báo có sẵn).
- **Màn 2 – rà soát (không sửa code):**
  - *Chữ combo đè cổng đá:* khu combo chỉ có chữ (không có ảnh nền); ô xám là phần trên cổng đá trong ảnh nền
    (`Canvas (1)/Ground/Midground`). Không dời UI khi chưa nhìn được bằng mắt → **cần kiểm tra trực quan**;
    nếu khó đọc: dời `Canvas/UICombo/Combo` xuống ~60–80 px hoặc thêm viền chữ.
  - *Animation "vỡ" 0.2 s khi trúng muộn:* đã kiểm lại – `EnemyMan2.MarkHit` huỷ quái đúng 0.2 s SAU lúc trúng và
    animation Vỡ bắt đầu ngay lúc trúng → luôn chạy đủ 6 frame dù trúng sớm hay muộn. **Không phải lỗi** (đánh giá trước là nhầm).
  - *Bài hát:* bài chính **Game Streaming chỉ dài 1:12** (khớp 96%) → màn chơi ngắn hơn mục tiêu 2:00–2:30;
    bài phụ **Monume Game khớp 51%** (phách yếu) → nên chơi thử, nếu lệch thì bỏ khỏi `Level2.extraSongs`.
    Đề xuất: tìm 1 bài 2:00–2:30, 110–130 BPM cho Màn 2.

### Giai đoạn 2 – Kinh tế A11–A13 & luồng toàn game (ĐÃ XONG)
- **A11 – Bảng Nạp (`SelectSong.unity`, giữ CRLF, bản cũ sao lưu `scratchpad/SelectSong_truoc_GD2.unity`):**
  - Gói vàng 500/5 000/20 000/50 000 → **300/800/1 500/3 000**; gói kim cương 60/180/500/1 000 → **20/50/100/200**.
    Sửa cả số cộng (`PurchasePanel.packs[].amount`) lẫn chữ hiển thị `SLNhanDuoc` của từng gói (chữ là text cố định, không tự cập nhật).
  - *Lý do:* 1 lần bấm 50 000 vàng mở được mọi màn + mọi nhân vật → phá vòng lặp chơi để kiếm tiền.
    Gói lớn nhất (3 000) giờ < giá mở Màn 4 (3 500).
  - `PurchasePanel.cs`: thêm nhãn **"DEMO - NẠP THỬ MIỄN PHÍ, KHÔNG DÙNG TIỀN THẬT"** tự tạo lúc chạy, đặt ở mép trên
    `Canvas/PurchasePanel` (tắt được bằng ô `showDemoBadge`). Không sửa scene để đặt nhãn → không đụng bố cục có sẵn.
    **Cần nhìn lại vị trí nhãn** (nếu đè tiêu đề: đổi `anchoredPosition` trong `CreateDemoBadge`).
  - Chưa sửa: `DailyDiscountPanel` ("50000 GOLDS") và `VIPPackPanel` ("100000 GOLDS") – chỉ là chữ trang trí, kiểm tra
    không có script nào cộng tiền từ 2 bảng này.
- **A12 – Giá mở màn (`LevelSelectionManager2.levels[].unlockCost`):** 0/1 400/3 000/5 000 → **0/1 400/2 500/3 500**.
  Giá hiển thị đọc từ code nên tự cập nhật. Thưởng sao đầu tiên ~300–900 vàng/màn → cần chơi lại 2–3 lần mỗi màn,
  không phải "cày" quá lâu trước buổi bảo vệ.
- **A13 – Chỗ tiêu Kim cương: `TurnShopPopup.cs` (mới, tự khởi tạo, không cần kéo thả):**
  - Trước đây hết lượt chỉ ghi log – `PlayTurnUI.notEnoughPanel` trong SelectSong trống, SelectChar không có UI nào
    → người chơi bấm vào màn mà không thấy gì xảy ra.
  - Nay: bắt sự kiện `PlayerDataManager.OnNotEnoughTurns` ở mọi scene → popup "HẾT LƯỢT CHƠI" (số lượt, đồng hồ hồi,
    số kim cương) + nút **"HỒI ĐẦY - 20 KIM CƯƠNG"** + "ĐÓNG". Tự đóng khi lượt đầy lại.
  - Chỉ gọi `SpendDiamond` + `RefillTurns` có sẵn → **không đổi** `UseTurn` / `RefundTurn` / `RecordLevelResult` / nhiệm vụ ngày.
  - Canvas thứ tự 31000 (dưới SceneFader 32000); sống qua đổi scene nên vẫn hiện khi `LevelFlow` đưa về SelectSong.
- **Kết thúc sau Màn 4:** `LevelFlow.IsNextLevelAvailable()` → không có màn 5 → nút Next tự ẩn, chỉ còn về menu.
  Không lỗi, nhưng **chưa có màn hình/cốt truyện kết thúc**. Không tự thêm (cần nội dung cốt truyện của nhóm) → ghi vào bàn giao.
- **Tutorial:** `Tutorial.unity` đang **TẮT trong Build Settings** và không scene nào mở nó (chỉ nút "chơi lại" trong chính nó);
  xong thì `SceneLoader.Load("Man1")` – bỏ qua trừ lượt và `SelectedLevelData`. Giữ nguyên (theo quyết định trước:
  giữ file Tutorial). Nếu muốn dùng: bật trong Build Settings + thêm nút "Hướng dẫn" ở MainMenu, đổi `nextSceneName` → `SelectSong`.
- **Biên dịch:** 0 lỗi (32 cảnh báo có sẵn).

### Giai đoạn 3 – Phát hành & tài liệu (ĐÃ XONG phần làm được ngoài Unity)
- **Package Name Android:** `com.DefaultCompany.urp_2d` → **`com.datn.beatrun`** (`ProjectSettings/ProjectSettings.asset`,
  giữ CRLF – lần đầu `sed` làm mất CRLF, đã khôi phục và kiểm tra lại: diff chỉ 1 dòng).
  - Giữ nguyên `companyName: DefaultCompany`: đổi nó sẽ đổi thư mục `persistentDataPath` trên Windows/Editor →
    mất `PlayerData.json` đang test. Trên Android dữ liệu đi theo package name (máy test cũ cần cài lại sạch).
  - Không đổi `Standalone` (không build PC).
- **Icon:** `m_Icons` đang trống (APK dùng icon Unity mặc định) và dự án chưa có ảnh icon riêng → **việc tay** (xem bàn giao).
- **Keystore:** không tìm thấy file `.keystore`/`.jks`, `androidUseCustomKeystore: 0` → build đang ký bằng debug key.
  Không tự tạo keystore (mật khẩu là bí mật của nhóm) → hướng dẫn trong phần bàn giao.
- **Asset không dùng:** `Docs/BaoCao_AssetThua.md` – quét tham chiếu GUID từ scene đang bật trong Build + Resources/
  StreamingAssets/Plugins/Editor + ProjectSettings: **1 820 file, ~420 MB** (lớn nhất: `Member/NTam` 132 MB,
  `Prefabs/Member` 66 MB, `Member/TTAM` 44 MB). **Chỉ liệt kê, không xoá.**
- **File tracker:** `git diff --cached` rỗng (không có gì đang staged). `.qldatn/tracker.json` có trong repo nhưng không đổi;
  `Assets/Editor/QLDATNSceneTracker.cs` nằm trong `.gitignore`. Không chạm 2 file này.
- **Credits:** `Docs/Credits.md` (bản nháp) – nhạc Pixabay (Monume, Alex Morgan), ảnh Gemini Màn 2, tên nhân vật
  lấy cảm hứng Scott Pilgrim, font OFL, các gói asset bên thứ ba. Phát hiện **2 bài nhạc thương mại có bản quyền**
  trong repo (Suga Suga, Pháo – 2 Phút Hơn) – không vào build nhưng nên xoá. Các nguồn chưa rõ ghi **[CẦN ĐIỀN]**.
- **Biên dịch:** 0 lỗi (32 cảnh báo có sẵn).

### Trước đó trong ngày (đã làm cùng trưởng nhóm, chưa commit)
- Màn 2: khói dịch chuyển boss (`Prefabs/TTAM/TeleportPuff.prefab`, gán qua API), phân thân đứng ở mép màn hình
  (`BossControler2.SummonCloneAt`, `BossSpawner2.SummonCloneForLane`, ô `cloneInsideEdge`),
  cắt 110 ms im lặng đầu `cú đấm.wav` (bản gốc sao lưu trong scratchpad).

### Sau khi trưởng nhóm mở lại Unity (01/12/2026)
- Editor.log: import xong `TurnShopPopup.cs`, `sound_man4.wav` (đúng GUID 55d85d35…), `Man4_auto.mid` (Unity tự tạo
  `Man4_auto.mid.meta` – cần commit cùng). **Không có lỗi biên dịch.** Các dòng `Curl error 35 … Cert verify failed`
  là lỗi mạng của dịch vụ Unity (chứng chỉ), không liên quan dự án.
- csproj đã sinh lại: có `TurnShopPopup.cs`, không còn runner `Man4FixTemp.cs`.
- Phát hiện thêm: `StreamingAssets/` vào APK nguyên thư mục → 20 file MIDI, nhiều bài không dùng và có bản quyền
  (Conan, Doraemon…). Ghi vào `Docs/Credits.md`, chưa xoá.
- **Sửa lỗi (08:45):** `PurchasePanel.CreateDemoBadge` gây `NullReferenceException` ở `TMP_Text.outlineWidth` vì bảng nạp đang
  tắt lúc `Awake` (TextMeshPro chưa có material). Console bật *Error Pause* → Unity dừng game ngay lúc vào SelectSong
  (màn đen, không bấm được). Sửa: không đặt outline bằng code (thay bằng nền tối sau chữ), gắn listener nút nạp TRƯỚC,
  bọc tạo nhãn trong try/catch. `TurnShopPopup` không bị lỗi này (canvas của nó đang bật khi tạo chữ). Biên dịch 0 lỗi.

### Bắt beat khó hơn / phím A-D khựng (01/12/2026, ~09:00)
Không có thay đổi cửa sổ chấm điểm (vẫn Perfect 0.08 / Great 0.15 / chống spam 0.15) và chart Màn 1–2 không đổi.
Nguyên nhân tìm được:
1. **Đồng hồ bài hát (`SongClock` trong `SongPause.cs`) dùng `AudioSettings.dspTime` thô.** dspTime nhảy theo từng khối
   âm thanh (~10–21 ms) không khớp khung hình → nốt bay giật, độ lệch chấm điểm dao động thêm ±10–20 ms (với cửa sổ
   Perfect ±80 ms là đáng kể). Từ 30/11 khoá 60 FPS + DSP buffer 512 làm nhịp nhảy dễ thấy hơn.
   **Sửa:** làm mượt (tiến theo thời gian thật mỗi khung, kéo 15% về dspTime; lệch > 50 ms thì bám thẳng).
   Dùng chung cho cả 4 màn (Boss1/BossSpawner2/Submarine/Boss4 + đếm ngược).
2. **Chế độ dự phòng kẹt cả bài:** Editor.log ghi `[SongClock] dspTime không chạy` ở Màn 4 → đồng hồ chuyển sang thời gian
   thật và KHÔNG BAO GIỜ quay lại → nốt lệch nhạc tới hết bài. **Sửa:** dspTime chạy lại thì quay về bám nhạc.
3. **Editor khoá 60 FPS với vSync = 0** (`AppPerformanceBoot`): Windows hẹn giờ không đều → giật; phím A/D (`Input.GetKeyDown`)
   chỉ đọc 60 lần/giây. **Sửa:** chỉ khoá 60 trên điện thoại thật; Editor/PC dùng vSync theo màn hình.
   (Device Simulator báo `isMobilePlatform = true` nên loại Editor ra riêng.)
4. **Device Simulator:** Editor.log có 480 dòng `[remote] Dropped touch events` – Simulator làm rơi sự kiện chạm;
   phím A/D chỉ nhận khi cửa sổ Simulator/Game đang được focus. → Test phím bằng tab **Game**, test chạm trên điện thoại.
- Biên dịch 0 lỗi.

### Kiểm tra số bài mỗi màn + dung lượng bản mobile (01/12/2026, ~09:30)
- **Số bài:** Màn 1 = 2 bài, Màn 2 = 2 bài, Màn 3 = 1 bài (`Man3.wav`), Màn 4 = 1 bài (cùng `Man3.wav`).
  - Thử chart 2 bài Pixabay còn thừa: `alex-morgan-fantasy-adventure-quest` khớp 36%, `monume-adventure` 40%
    (ngẫu nhiên ≈ 33%) → nhạc không có phách rõ, **không dùng**.
  - `apalonbeats-halloween-music` (Pixabay, 1:45): khớp 78% ở độ khó Màn 4 (2.2 nốt/s) → **thêm làm bài thứ 2 của Màn 4**
    (`Level4.asset → extraSongs: Halloween`, chart `StreamingAssets/MIDI/Man4_halloween_auto.mid`, Drums 36/38, −60 ms).
    Màn 4 giờ bốc ngẫu nhiên giữa Man3.wav và Halloween, không lặp bài liền nhau.
  - **Màn 3 vẫn thiếu bài thứ 2** – trong dự án không còn bài phù hợp → cần nhóm tìm (Pixabay, 110–140 BPM, trống rõ).
  - `Tools/chart/audio_to_chart.py`: sửa lỗi in tiếng Việt trên console Windows (UTF-8).
- **Dung lượng mobile (đã tốt):** IL2CPP + ARM64, Strip Engine Code, nén ảnh mặc định ASTC; nhạc Vorbis q0.7
  "Compressed In Memory"; SFX ngắn "Decompress On Load"; StreamingAssets 0.25 MB.
- **Chưa tối ưu:** 102 ảnh trong build để **không nén** (RGBA32) ≈ 172 MB dữ liệu ảnh thô. Lớn nhất là 3 ảnh nhân vật
  (Knives Chau 2458×3572 = 35 MB, Ramona 15 MB, Stephen 14 MB) và **mỗi ảnh có 2 bản** (`Scenes/TTAM/Char/` và
  `Prefabs/Member/Long/Characters/`), 3 ảnh nút UI 1536×1024 (6 MB mỗi ảnh), 5 ảnh vật phẩm Màn 1 (2.3 MB mỗi ảnh).
  Ảnh dùng lọc Point (pixel art) – từng bị mờ khi nén (vụ A5) → **không tự sửa**, chờ trưởng nhóm duyệt.
- **Giảm ảnh nhân vật (đã duyệt):** 6 file meta (Knives Chau, Ramona, Stephen × 2 bản) – thêm override Android:
  tối đa 2048 px, RGBA32 (KHÔNG nén), giữ lọc Point. Giữ CRLF, mỗi file đổi 3 dòng.
  Hiệu quả: Knives Chau 2458×3572 → 1409×2048, 35 → 11.5 MB mỗi bản (tiết kiệm ~47 MB cho 2 bản).
  Ramona (2033×1871) và Stephen (2066×1673) vốn ≈ 2048 nên gần như không đổi – muốn giảm tiếp cần mức 1024.
- **Hoàn tác (09:15):** trưởng nhóm thấy ảnh nhân vật bị xấu khi giảm 2048 → `git restore` 6 file meta, ảnh về như cũ.
  Kết luận: giữ ảnh nhân vật gốc (không nén) – chấp nhận APK nặng hơn.
- **Sẵn sàng build Android:** Build Profile Android: Development TẮT, nén LZ4HC; scene đầu = LoadingScene;
  IL2CPP + ARM64; package `com.datn.beatrun`; ký bằng debug key (cài thử được, chưa phát hành lên Store được).

### Lỗi mở khoá: Màn 3 mở được khi Màn 2 còn khoá (01/12/2026)
- Cơ chế: Màn 1 luôn mở. Màn N mở bằng nút Unlock khi (a) màn N−1 đạt ≥ `requiredStarsOnPrevious` (= 1) sao và
  (b) đủ vàng `unlockCost` (1 400 / 2 500 / 3 500). Danh sách màn đã mở lưu ở `PlayerData.json → progression.unlockedLevels`.
- Nguyên nhân: điều kiện (a) chỉ xét SAO của màn trước, không xét màn trước đã mở chưa. Save test có Màn 2 = 1 sao
  nhưng không nằm trong `unlockedLevels` (chơi thẳng scene Man2 trong Editor / Admin khoá lại) → Màn 3 được mở.
  Người chơi thật không gặp (không thể có sao ở màn chưa mở), nhưng dễ lộ khi demo.
- Sửa `LevelSelectionManager.IsRequirementMet`: màn trước phải ĐÃ MỞ **và** đủ sao; thông báo "Cần mở khóa X trước!".
  Không tự khoá lại màn đã mở trong save hiện tại (Màn 3, 4) – dùng Admin để dọn. Biên dịch 0 lỗi.

### Cân lại sao: chỉ ra 1 hoặc 3 sao, không ra 2 sao (01/12/2026)
- Cơ chế (`EndGameBase`): 3 điều kiện ĐỘC LẬP, mỗi cái 1 sao, ≥ 1 sao = qua màn:
  1. Điểm ≥ `scoreStarRatio` × (số nốt × 300). 2. Combo cao nhất ≥ `comboStarRatio` × số nốt (tối đa `comboStarCap`).
  3. Hạ boss – máu boss = số nốt × `bossHpRatio`, mỗi nốt trúng −1 máu, không hồi máu.
- Vì sao không có 2 sao: cũ 0.6 / 0.25 / cap 100 / boss 0.85 (M1–2), 0.9 (M3–4). Great = 200 = 2/3 Perfect →
  sao điểm cần trúng ~75–90% nốt; sao boss cần trúng 85–90% → 2 sao này gần như cùng đạt hoặc cùng trượt
  (đạt cả hai thì combo cũng thường đủ) → chỉ thấy 1 hoặc 3 sao.
- Sửa (4 scene + mặc định trong code): điểm **0.45**, combo **0.15** (tối đa **50**), boss **0.75** (M1–2) / **0.8** (M3–4).
  Ước tính: trúng ~55–65% → 1 sao; giữ được chuỗi combo khá → 2 sao; trúng ≥ 75–80% → hạ boss, 3 sao.
  Man1/Man3.unity đang ở dạng LF do Unity lưu → giữ nguyên LF (git autocrlf tự chuẩn hoá). Biên dịch 0 lỗi.

### S1 + S2: trang truyện mở đầu Màn 4 + cảnh kết thúc (02/12/2026)
- **Scene mới** (chép bố cục `StoryMan1`, GUID mới, giữ CRLF; ảnh bật Preserve Aspect để không méo):
  - `StoryMan4Intro.unity` – 3 khung `Story4_1` (The Graves, Gigadeon, 4 điểm neo), `Story4_2` (điểm neo cuối),
    `Story4_4` (bầy Medusa); ô 2 dời giữa 759×253, ô 4 rộng 1320×264, ô 3 và ô 5 tắt. Next → `StoryMan4`.
  - `StoryEnding.unity` – 5 khung `Story5_1…5` (Gigadeon xuất hiện), chữ cuối "TO BE CONTINUED..."
    (rộng 900, căn phải để không tràn màn hình). Next → `SelectSong`.
  - Cả hai đã thêm vào Build Settings (sau Man4).
- **`LevelFlow.cs`:** `GetEntryScene` ưu tiên `StoryMan{N}Intro`; thêm `IsFinalLevel` / `EndingScene`:
  ở màn cuối (không còn màn kế trong Build) và có `StoryEnding` → nút NEXT hiện khi thắng, mở cảnh kết thúc,
  **không trừ lượt**. Màn 1–3 không đổi (không có scene Intro, vẫn còn màn kế).
- `SelectSong.unity`: Màn 4 `sceneName` StoryMan4 → **StoryMan4Intro**.
- `BackgroundMusic` (code + danh sách trong LoadingScene): thêm `StoryMan4Intro` để tắt nhạc menu như StoryMan4.
  Cảnh kết thúc cố ý để nhạc menu chạy.
- Biên dịch 0 lỗi. **Cần xem bằng mắt** bố cục 2 scene mới.

### Màn 1: A1 nhạc trong dần + D2 kết thúc gọn sau khi hạ boss (02/12/2026)
- **A1 (`Boss1Spawner`):** lúc bắt đầu bài gắn `AudioLowPassFilter` vào nguồn nhạc (object "MIDI System" chỉ có nguồn nhạc,
  không ảnh hưởng READY/GO hay tiếng đòn). Tần số cắt 900 Hz → 22 kHz theo **phần máu boss đã mất** (thang log, ease-out:
  mất 50% máu ≈ 10 kHz – đã nghe khá rõ). Hạ boss → trong hẳn rồi tắt bộ lọc. Ô Inspector: `muffleUntilRestored`,
  `muffledCutoff`, `restoreSmoothTime` (tắt ô đầu = nhạc như cũ).
- **D2:** hạ boss → `SongEnding.EndEarly(now + endAfterDefeat)` (mặc định 4 s, đủ cho hồn boss bay lên), nhạc nhỏ dần
  1.5 s rồi hiện bảng kết quả. `CheckSongEnd` không chờ hết danh sách nốt khi đã hạ boss. Nút SKIP có sẵn vẫn dùng được.
  `endAfterDefeat = 0` = chạy hết bài như cũ. `SongEnding.EndEarly` là hàm mới, Màn 2–4 không gọi nên không đổi.
- Biên dịch 0 lỗi. Chưa nghe thử trong Unity.

### Phân tích tài nguyên/kinh tế + 2 chỗ tiêu/nguồn mới (02/12/2026, sau 12:00)
- Báo cáo `Docs/PhanTich_TaiNguyen_KinhTe.md`: vàng chỉ có chỗ tiêu 1 lần (mở màn 7 400 + nhân vật 4 000);
  kim cương chỉ tiêu ở "hồi đầy lượt" (20) trong khi thành tựu cho ≈ 1 495; vật phẩm trong màn không được lưu.
- **T1 `TurnShopPopup.cs`:** thêm nút "+1 LƯỢT - 300 VÀNG" (SpendCoin + AddTurns(1)) cạnh nút hồi đầy bằng kim cương.
- **T2 `DailyLoginReward.cs` (mới) + `PlayerData.loginReward`:** popup tự tạo, hiện 1 lần/ngày ở SelectSong,
  chuỗi 7 ngày 200/300/5💎/500/600/800/30💎, bỏ 1 ngày về ngày 1. Save cũ tự tạo trường mới.
- Biên dịch bằng dotnet (Assembly-CSharp): 0 lỗi. **Chưa chạy thử trong Editor** – cần xem bố cục 2 popup.

### Bảng kết quả: sao sáng từ trái qua phải (02/12/2026)
- `EndGameBase` (bảng kết quả mới, cả 4 màn): xếp điều kiện đã đạt lên trước (giữ thứ tự gốc trong nhóm) rồi mới
  truyền cho `ResultPanelUI` → 1 sao = sao trái, 2 sao = 2 sao trái; chữ dưới mỗi sao đi cùng điều kiện của nó.
  Cách tính sao, lưu save, thưởng vàng không đổi (vẫn dùng mảng `earned` gốc). Biên dịch 0 lỗi.

### Màn 1: A3 nốt nhạc bay lên khi đánh trúng (02/12/2026)
- Phát hiện: 5 vật phẩm vốn đã dùng `VFX_SingleNote` – đó chỉ là chùm hạt chung, không phải hình nốt nhạc
  (đề xuất A3 trong `PhanTich_Man1.md` ghi nhầm). Giữ chùm hạt cũ, **thêm** nốt nhạc bay lên.
- `NoteRiseVfx.cs` (mới): tạo SpriteRenderer bằng code, nốt bật to, bay lên, lắc nhẹ, mờ dần ~0.8 s rồi tự huỷ.
- `Boss1Item`: ô `riseNoteSprites` (+ số nốt, kích thước, độ cao, thời gian); `PlayHit(bool perfect)`.
  Perfect = 3 nốt, nốt đầu màu **vàng**; Great = 1 nốt tím/xanh. `Boss1Spawner` truyền Perfect theo `ComboSystem.PerfectWindow`.
- Ảnh: `Prefabs/TTAM/Bộ ba nốt nhạc neon rực rỡ.png` (đã cắt sẵn 3 sprite: _1 vàng, _0 tím, _2 xanh), gán vào
  `Item1–5.prefab` (giữ CRLF). Để trống ô ảnh = tắt hiệu ứng. Biên dịch 0 lỗi; chưa xem trong Unity.

### Hiệu ứng mốc combo dùng chung Màn 1–4 (02/12/2026)
- Quyết định của trưởng nhóm: **kết hợp, tự dựng** – hình hạt theo màn (cốt truyện), màu theo nhân vật.
- `ComboSystem`: thêm sự kiện tĩnh `ComboHit(combo)` (mỗi nốt trúng) và `ComboBroken(comboCũ)` (mất combo), thuộc tính
  `ComboAnchor`. Không đổi cách tính điểm / combo / Miss.
- `ComboMilestoneFx.cs` (mới, tự tạo khi vào scene `Man1..Man4`, không sửa scene): canvas thứ tự 475
  (trên HUD 470, dưới bảng kết quả 490 / Pause 500), tắt GraphicRaycaster → không chặn bấm.
  - Hình (vẽ pixel bằng code, màu trắng để nhuộm): Màn 1 nốt nhạc · 2 tàn nến (bốc lên, to dần) · 3 bong bóng (nổi, lắc) · 4 pha lê (bắn ra, rơi).
  - Màu: Ramona xanh ngọc · Knives Chau hồng tím · Stephen đỏ cam (theo tên nhân vật đang bật / tên chọn ở Select Char, dự phòng theo thứ tự 0/1/2).
  - Mốc: 10 chữ + 14 hạt · 25 + viền sáng thở nhẹ · 50 "ON FIRE!" + viền loé mỗi nốt trúng · 100 mưa 40 hạt,
    sau đó mỗi 50 combo chữ + hạt · mất combo khi ≥ 10: "COMBO BREAK" xám, mảnh vỡ rơi, tắt viền.
  - Tối đa 70 hạt dùng lại (pool), không tạo thêm khi đầy. Chữ/hạt bắn ra tại chữ số combo; viền chỉ ở mép.
- Biên dịch 0 lỗi. Chưa xem bằng mắt.

### Sửa sau khi test: bộ đếm combo, mốc 5/10/15+, làn trái Màn 1 (02/12/2026)
- **Bộ đếm combo mới** (`ComboMilestoneFx`): "x12 / COMBO" chữ to, màu nhân vật, viền đen, bật to mỗi nốt trúng,
  **hiện từ combo 2**, tự ẩn sau 2.5 s không trúng hoặc khi mất combo. Đặt ở chỗ chữ combo cũ nếu nằm gọn trong màn hình,
  không thì giữa, ngay dưới thanh HUD. `ComboSystem.ExternalCounter = true` → ẩn chữ "COMBO / xN" cũ của scene
  (vẫn đếm combo, chấm điểm, hiện ảnh PERFECT/GREAT như cũ). Áp dụng Màn 1–4.
- **Mốc hiệu ứng:** 5 nhẹ (chữ + 10 hạt) · 10 vừa (16 hạt + viền sáng) · từ 15 cứ mỗi 5 combo giống nhau
  (20 hạt, viền sáng hơn, loé theo mỗi nốt trúng). Bỏ mưa hạt mốc 100. "COMBO BREAK" khi mất combo ≥ 5.
- **Làn trái (điểm bấm dưới – HitBot) Màn 1 khó trúng – kiểm tra thông số:**
  - Vị trí (thế giới): HitBot (-5.29, 0.02), HitTop (-5.30, 2.45); nhân vật (-7.3, 0) – HitBot ngang tầm thân nhân vật,
    cách 2 đơn vị. Boss thả đồ từ phải (~x 6.9, y 2.1) → làn trên gần như bay ngang, làn dưới vừa bay ngang vừa rơi 2.1 đơn vị.
  - **Vật phẩm cùng lớp vẽ + cùng thứ tự với nhân vật** (lớp Player, order 0) → khi rơi vào vòng dưới có thể bị thân /
    đòn đánh của nhân vật che. Sửa: `m_SortingOrder` 0 → **10** cho 5 prefab vật phẩm (vẫn dưới vòng tròn bấm – lớp UI).
  - Quỹ đạo ngang `xSnapPower = 2`: vật phẩm tới ~91% quãng ngang ở 70% thời gian rồi gần như đứng yên → trông như
    "đã tới" sớm 0.3–0.45 s → dễ bấm sớm, rơi vào vùng chống spam (sớm 0.15–0.30 s = Miss). Sửa: **1.4** → vật phẩm vẫn
    còn trượt ngang lúc chạm vòng, mốc chạm rõ hơn. Cửa sổ chấm (±0.15) và chống spam không đổi.
- Biên dịch 0 lỗi. Cần chơi thử để xác nhận.

### Mục 4 (khói khi trượt) + Mục 5 (pháo hoa khi thắng) – 02/12/2026
- `ComboMilestoneFx`:
  - **Trượt nốt:** nghe `RhythmEvents.NoteMissed` (cả 4 màn đều phát, kèm vị trí) → 7 cụm khói xám nhỏ phồng ra, bay nhẹ lên,
    tắt sau ~0.5 s tại chỗ nốt biến mất. **Bỏ qua Màn 4** (đã có Medusa nổ khi trượt).
  - **Thắng màn (≥ 1 sao):** `EndGameBase.ResultStarsShown(stars)` (sự kiện mới, phát ngay sau khi lưu kết quả) →
    sau 0.9 s bắn pháo hoa hai bên + phía trên bảng kết quả: 1 sao 3 phát · 2 sao 5 phát · 3 sao 8 phát + mưa hạt.
    Màu: màu nhân vật / vàng / trắng xen kẽ; 1/3 số hạt là hình theo màn (nốt nhạc, tàn nến, bong bóng, pha lê).
    Vẽ trên lớp riêng thứ tự 495 (trên bảng kết quả 490, dưới Pause 500), không chặn bấm nút. Thua (0 sao) không bắn.
- Biên dịch 0 lỗi. Chưa xem bằng mắt.

### Gắn 7 VFX pixelfx.io (MIT) vào 4 màn (02/12/2026)
- Giấy phép MIT (pixelfx.io/license) – ghi thông báo bản quyền trong `Docs/Credits.md`.
- Ảnh trong `Member/NTam/Asset/VFX/` đang cắt kiểu Automatic (vỡ thành 90–198 mảnh) → **không dùng sprite cắt sẵn**;
  `SheetFx.cs` cắt theo lưới lúc chạy (Sprite.Create, cache) – không cần sửa ảnh.
- `VfxLibrary.cs` + `Assets/Resources/VfxLibrary.asset`: lưới / số khung / fps / điểm neo từng sheet
  (sword 5×4·15 · arcane 6×9·51 · blink 6×8·38 · rune 10×12·120 · necro 9×10·90 · fish 10×15·144 · jelly 11×9·96),
  điểm neo đo từ ảnh (vd. arcane neo tại chỗ nổ 0.75/0.46, rune neo tại tâm vòng 0.49/0.27).
- `BossVfxDirector.cs` (tự tạo ở Man1–4, không sửa scene):
  - Mỗi nốt trúng: sword-slash tại thân boss (Perfect 100%, Great 70% cỡ), xoay/lật ngẫu nhiên, tối đa 6 cùng lúc;
    màu: Màn 1, 3 giữ gốc, Màn 2 tím, Màn 4 tím pha lê. Vẽ trên boss (+10), dưới UI.
  - Mỗi 10 combo: arcane-missiles, chỗ nổ trùng thân boss.
  - Hạ boss (`BossGate.Defeated`): blink-out tại boss – Màn 1, 2, 4 (Màn 3 đã có nổ tàu ngầm).
  - Màn 2: rune-circle lặp dưới chân phù thủy, theo boss khi dịch chuyển, độ đậm 30%→100% theo máu; máu ≤ 30% thêm
    necro-skulls quanh boss; hạ boss → cả hai mờ dần. Boss thật = bản có máu (bỏ qua phân thân).
  - Màn 3: 2 đàn cá bơi ngang nửa trên + 2 sứa trôi lên (x ±0.4 khung, tránh 2 điểm bấm ở mép), lớp "Map" thứ tự
    10–11 (trên ảnh nền, dưới nốt/boss/nhân vật), độ trong 0.5–0.55.
- Biên dịch 0 lỗi. Chưa xem bằng mắt – cần chỉnh cỡ / vị trí sau khi chơi thử.
- **Chỉnh sau test (02/12):** Màn 2 vòng phù chú quá to → cỡ = cạnh nhỏ thân boss × 0.85 (trước: bề ngang × 1.9 –
  sprite phù thủy có áo choàng rộng nên bề ngang phình); lửa đầu lâu × 1.2 cạnh nhỏ. Màn 3 vệt chém không hợp tàu ngầm →
  `WaterSplashFx.cs` (mới, vẽ bằng code): vệt sóng cong quét qua + gợn sóng tròn dẹt lan ra + giọt nước bắn + bong bóng
  nổi; Perfect nhiều hơn; chiêu kết Màn 3 = sóng lớn (3 gợn, 16 giọt, 12 bong bóng) thay tên lửa phép. Biên dịch 0 lỗi.

### Phòng luyện tập + Hướng dẫn lần đầu (02/12/2026) – theo `Docs/KeHoach_PhongLuyenTap.md`
- **Scene mới `Practice.unity`** = bản sao `Man1.unity` (GUID mới), chỉ đổi `LevelManager.currentLevel` → `LevelPractice`;
  thêm vào Build Settings. **`Data/LevelPractice.asset`**: 4 bài (Gameplay Shorts, Theme Game Music, Game Streaming, Monume Game).
- **`PracticeMode.cs`**: `InScene`, `IsTutorial`, `OpenPractice/OpenTutorial/Replay/BackToLobby`, cờ `TutorialDone`
  (PlayerPrefs, trùng tên cờ cũ), kỷ lục luyện tập theo bài (`PracticeBest_<bài>`). Vào sảnh lần đầu (chưa có cờ) → tự mở hướng dẫn.
  Rời hướng dẫn bằng HOME / BỎ QUA = coi như đã xem (không ép vào lại).
- **`Boss1Spawner`** (chỉ khi ở scene Practice): boss máu cực lớn, không bị trừ máu, ẩn hình + animator, không rung màn,
  không nhạc đục; API hướng dẫn `BeginDrill / DropDrillNote / EndDrill / EndSongAt`. Màn 1 không đổi.
- **`GameCharSelector`**: Practice luôn Ramona. **`LevelManager`**: hướng dẫn dùng bài chính, không bốc ngẫu nhiên; lưu `CurrentSongName`.
- **`EndGameBase`**: Practice → `LiveBossHpFraction = -1` (HUD ẩn thanh máu boss); hết bài → `PracticeResultUI` thay bảng
  sao: không lưu kết quả, không vàng, không hoàn lượt, không nhiệm vụ. **`LevelFlow.Retry/BackToSelect`**: Practice →
  chơi lại không tốn lượt / về sảnh. **`RhythmCountdown`**: hướng dẫn giữ READY/GO tới khi xong các bước.
- **`PracticeResultUI.cs`**: độ chính xác % (Perfect 100 / Great 70 / Good 40), Perfect / Great / Miss, combo cao nhất,
  kỷ lục / "KỶ LỤC MỚI!"; nút CHƠI LẠI · SẢNH (hướng dẫn: VÀO SẢNH · LUYỆN TIẾP, lưu cờ).
- **`PracticeTutorial.cs`**: giới thiệu → vòng dưới / trên nhấp nháy → 3 nốt chậm làn dưới → 3 làn trên → 4 xen kẽ →
  canh nhịp (tốc độ thật) → chơi thử 35 s với nhạc. Nốt thả lần lượt, chờ trúng, trượt thì thả lại. Nút BỎ QUA.
- **`PracticeButton.cs`**: gắn vào Button bất kỳ ở sảnh = vào luyện tập; sảnh chưa có thì tự tạo nút neon "LUYỆN TẬP"
  (dưới, giữa SETTING và PLAY), chèn ngay sau nhóm "Buttons" để popup vẫn đè lên.
- **`ComboMilestoneFx`** chạy cả ở Practice (hình nốt nhạc). Menu Editor **Tools › BeatRun › Reset hướng dẫn lần đầu**.
- Biên dịch 0 lỗi. Chưa chạy thử trong Unity.
- Ghi chú: `Man1.unity` hiện `bossHpRatio: 0.59` (trưởng nhóm tự chỉnh sau mốc 0.75 của Claude) – để nguyên.
- **Font + nút sảnh (02/12):** font chính HollyBerryPop **không có chữ tiếng Việt** (thiếu 134/134 chữ có dấu, kiểm bằng
  fontTools) → chữ tiếng Việt bị đổi sang LiberationSans, lẫn 2 font. Đổi toàn bộ chữ Hướng dẫn / bảng Luyện tập / nút sang
  **tiếng Anh** (giống HUD: SCORE, STAGE CLEAR…) → chỉ dùng HollyBerryPop. Nút sảnh: menu **Tools › BeatRun › Tạo nút PRACTICE
  trong sảnh** tạo object thật `PracticeButton` trong Canvas SelectSong (ảnh "Khung giao diện pixel neon xanh tím", chữ
  HollyBerryPop tự co, OnClick → `PracticeButton.Open` hiện trong Inspector). Có object này thì nút tự tạo bằng code không xuất hiện.
- **Màn 1 – tên boss + bỏ Cafe (02/12):** `EndGameBase` thêm ô **Boss Name** (Inspector, để trống = tên mặc định của màn) +
  `DefaultBossName` (Màn 1 = **VARGO**, các màn khác "BOSS" như cũ); `NeonSongHUD` hiện tên này trên thanh máu, chữ tự co.
  Bỏ `Item1` (lon **Cafe**) khỏi `itemPrefabs` của `Man1.unity` và `Practice.unity` (còn Cassette, Drone, DVD, Micro).
  Biên dịch 0 lỗi.
- **Trả lại lon Cafe + mục #3 câu kết (02/12):** trả `Item1` (Cafe) vào `itemPrefabs` của Man1 + Practice (theo trưởng nhóm).
  `EndGameBase`: ô **Win Story** (TextArea, trống = câu mặc định của màn, `DefaultWinStory`) → `ResultPanelUI.Data.story`.
  Bảng kết quả: khi thắng, sau khi nút hiện, gõ từng chữ ở **dải trên cùng màn hình ngay trên thẻ** (thẻ cao 960/1080 đã kín),
  chữ xanh, tự co 18–32. Màn 1: *"MUSIC RETURNS TO MELODIA! BUT A GRAVE MARK WAS FOUND ON VARGO'S WRIST..."*.
  Màn 2–4 chưa có câu (trống = không hiện) – điền ô Win Story là xong. Biên dịch 0 lỗi.
- **Câu kết Màn 2–4 (02/12):** `DefaultWinStory` – Màn 2 *"THE RITUAL IS BROKEN! THE SAME GRAVE MARK GLOWS ON THE ALTAR..."*;
  Màn 3 *"THE SUBMARINE SINKS! IN THE CHEST: AN OLD MAP OF ASTERISK... AND A THIRD GRAVE MARK."*;
  Màn 4 *"THE LAST ANCHOR FALLS! THE GRAVES' FORMATION COLLAPSES - ASTERISK IS SAFE!"*. Sửa được ở ô Win Story. Biên dịch 0 lỗi.

### Đăng nhập / đăng ký (03/12/2026)
- `AuthManager.cs`: kiểm tra dạng email trước khi gửi; báo lỗi riêng theo `AuthError`; khóa nút khi đang xử lý; báo khi Firebase
  chưa sẵn sàng; xoá mật khẩu khi đổi bảng; chuyển scene bằng SceneFader; lỗi chỉ ghi Warning (Error Pause không dừng game).
  Còn phiên cũ → bảng "WELCOME BACK!" CONTINUE / SWITCH ACCOUNT (đăng xuất).
- `Login.unity` (CRLF): USERNAME → EMAIL (2 chỗ), tiêu đề bảng đăng ký SIGN IN → SIGN UP.
- `buildcheck.sh` (scratchpad): bỏ qua `Assets/firebase/` (asmdef riêng, trước đó báo lỗi giả). Biên dịch 0 lỗi, chưa chạy thử.
- Chưa làm: Canvas Constant Pixel Size; Firebase trong mainTemplate.gradle; lưu dữ liệu theo tài khoản.

### ADMIN ở MainMenu + ẩn thưởng đăng nhập (03/12/2026)
- `MainMenu.unity` (CRLF): object thật `Canvas/AdminButton` (chép từ AdminToggle của sảnh, font HollyBerryPop, góc phải trên) + `MainMenuAdmin.cs`:
  RESET TUTORIAL xoá cờ TutorialDone → vào sảnh tự chạy hướng dẫn. Ô `onlyInDebugBuild` (đang tắt = hiện cả bản phát hành).
- `DailyLoginReward`: `Enabled = false` → tạm ẩn popup, dữ liệu streak giữ nguyên. Biên dịch 0 lỗi, chưa chạy thử.
- **Panel hướng dẫn mới (03/12):** `PracticeTutorial` – thanh gọn 1000×150 ở đáy màn hình (trước 1180×300 ở trên, che combo): ô phím màu theo làn,
  tên bước, 1 câu ngắn, STEP x/9, chấm tiến độ; quầng sáng ở nút làn cần bấm; SKIP nhỏ góc phải dưới; tạm dừng không tính là chạm tiếp. Biên dịch 0 lỗi.
- **Đồng bộ giao diện bảng dựng bằng code (03/12):** thêm `UiTheme.cs` + `Resources/UiTheme.asset` (ô khung bảng, nút; để trống = vẽ bằng code).
  Đang dùng "Khung giao diện pixel neon xanh tím" (cùng ảnh nút PRACTICE ở sảnh), cắt 9 mảnh lúc chạy, không sửa ảnh gốc.
  `NeonUI.FrameSprite/ThemedButtonSprite/SetButtonColor`; `ThinFrameSprite` giữ khung mảnh cho HUD + thanh hướng dẫn.
  Màu ý nghĩa của nút chuyển sang chữ (`PauseMenuUI`, `TurnShopPopup` sửa theo). Biên dịch 0 lỗi, chưa chạy thử trong Unity.

### Rà soát tồn đọng trước khi nộp (04/12/2026)
- `PracticeTutorial`: bỏ "press A / press D" (game chỉ chạy điện thoại), ô phím A/D → L/R.
- Chữ tiếng Việt người chơi thấy → tiếng Anh: TurnShopPopup, DailyLoginReward, PlayTurnUI, ArchivementPanel, PurchasePanel (nhãn DEMO, đổi tên ô thành `demoLabel`), LevelSelectionManager.
- Mới `NeonToast`, `LobbyButtons`: Energy "+" mở bảng hồi lượt; VIP/Discount/Share báo COMING SOON; Rate báo cảm ơn. Không sửa scene.
- Mở khoá màn không được → hiện lý do (toast); nhận thành tựu → toast (2 ô này chưa gán trong scene).
- PRACTICE: bài + độ khó đã chọn có tác dụng (`PracticeSettings.Active`), kỷ lục riêng theo độ khó, vào qua PracticeMode.OpenPractice.
- Vàng nạp DEMO không tính vào thành tựu kiếm vàng (`CurrencyData.purchasedCoin`); save cũ đã tính thì giữ nguyên.
- `SelectLevel`: phím G/R gian lận chỉ còn trong Editor. `AuthManager`: canvas Login co theo màn hình 1920×1080.
- Biên dịch 0 lỗi, chưa chạy thử. Còn: Firebase chưa có trong mainTemplate.gradle (Force Resolve), MainMenu AdminButton hiện ở bản phát hành.
- **Màn 1 mất nhạc (04/12):** `Boss1Spawner` – gắn bộ lọc nhạc đục trước khi lên lịch phát; độ đục đầu bài 900 → 1800 Hz (ô mới `startCutoff`);
  `GuardMusic`: nhạc không chạy quá 0.5 s thì phát lại đúng vị trí, ghi `[Man1] Nhạc:` / `[Man1] Mất nhạc` ra Console.
  `BackgroundMusic`: vào Practice tắt nhạc sảnh (trước đó chồng 2 nhạc). Chưa tái hiện được lỗi, biên dịch 0 lỗi, chưa chạy thử.
- **Màn 1 – nhạc loa hỏng + thành phố sáng dần (04/12):** `Boss1Spawner` – lúc đầu nhạc rè, mỏng, không rõ (cắt trầm 450 Hz, cắt cao 1100 Hz, méo 0.75,
  cộng hưởng 2.5), trong hẳn sau 18 nốt TRÚNG (`notesToRestore`), thay cho theo máu boss; trượt không tụt. `MelodiaCityLight.cs` (mới, tự tạo ở Man1):
  nền + đường tối lúc đầu, sáng 70% theo âm thanh + 30% theo máu boss, rực lên khi hạ boss. Không sửa scene. Biên dịch 0 lỗi, chưa chạy thử.
- **Màn 2 – gói A + B (04/12):** không sửa scene/prefab. `BossSpawner2`: hạ boss xong kết thúc sau 4 s (`endAfterDefeat`); vật phẩm chưa tới giai đoạn vẫn ra thưa
  (`lockedWeight`); bay vào từ cao hơn (`entryHeight` 4.2 thay `edgeHeight` 1.2) để không bị nút làn che; phân thân không đứng xa hơn điểm A/B; quái lỡ lao vào cắn.
  `EnemyMan2`: kiểu bay theo loại (dơi sóng, đầu lâu zic-zac, ma mờ-hiện, cầu máu đập nhịp), quầng sáng, vẽ trước nhân vật; `EnemyRhythm.DestroyOnComplete` để kịp chạy Burst.
  `Man2RitualDirector.cs` (mới, tự tạo): 5 nến nghi lễ theo combo (khớp mốc sao 2, phá xong boss mất 5% máu), trăng máu, linh hồn, chớp đỏ khi bị cắn, chữ dẫn truyện, chữ chấm điểm nhỏ 80%.
  Boss tên NOCTIS; sao: CLEANSE BEASTS / BREAK RITUAL / DEFEAT NOCTIS (`EndGameBase`, `EndGameManager`); `NeonSongHUD` nhãn tên boss nằm gọn trong khung (mọi màn).
  Không trừ điểm khi bị cắn. Biên dịch 0 lỗi, chưa chạy thử.
- **Nhịp nhạc Màn 1, 2, Practice (04/12):** đo bằng bộ dò hiệu chuẩn (sai số 3–4 ms): 4 chart `monume-*_auto.mid` sớm hơn nhạc 60–72 ms (do bù trễ −60 của tool).
  Gắn lại từng nốt vào lưới phách / điểm nhấn thật, dời hoặc bỏ nốt rơi vào chỗ không có tiếng: 4 bài về 0 ms. Không đổi nhạc.
  `AudioToChartTool` + `audio_to_chart.py`: bù trễ mặc định −60 → +10 ms. `MIDIReader`: khoảng cách tối thiểu nới 20 ms (nốt cách đúng 0.30 s từng có thể bị bỏ).
  Sửa tiếp: `Man3_auto.mid`, `Man4_auto.mid` (sớm 82 ms), `Man4_halloween_auto.mid` (sớm 72 ms): dời về đúng lưới phách, giữ nguyên số nốt. Biên dịch 0 lỗi, chưa nghe thử trên điện thoại.
- **Màn 2 – 6 ảnh mới + sửa Pause (04/12):** `Man2Art.cs` + `Resources/Man2Art.asset` (nến, lửa, linh hồn, trăng máu, thánh giá, chén máu, cắt từ `BeatRun Asset (29).png`).
  Thánh giá: cứ 17 nốt, trúng dập 1 nến. Chén máu: cứ 12 nốt, lỡ thì boss hồi 2 máu. Trăng máu hiện đúng chỗ mặt trăng nền ở giai đoạn 2–3. Không sửa scene.
  `SongClock.Resume`: dspTime đứng yên lúc pause bị hiểu nhầm là âm thanh kẹt → nốt lệch nhạc sau khi tiếp tục (thấy trong Editor.log); lấy thẳng dspTime. Biên dịch 0 lỗi, chưa chạy thử.
- **Sửa lỗi cơ bản (04/12):** `LevelData.musicGain` + `LevelManager`: cân âm lượng theo bài, Game Streaming = 0.6 (Level2, LevelPractice). `Man2.unity`: 3 chữ "Trên 500 điểm" → "Score over 500".
  Biên dịch 0 lỗi, chưa chạy thử. Không tự sửa gradle Firebase (cần Force Resolve để tạo AAR từ .srcaar).
- **Monume Game bỏ nốt yếu (04/12):** `monume-game-636273_auto.mid` 108 → 79 nốt (bỏ 29 nốt rơi vào tiếng nhẹ; trái 30 / phải 49). Đoạn 42.6–48.6 s trống nốt,
  nốt cuối 85.8 s. Máu boss, mốc sao tự tính theo số nốt. Dùng chung cho Màn 2 và Practice. Chưa nghe thử.
  Nhóm chốt: giữ nút ADMIN ở MainMenu, không đổi co giãn Canvas, không thêm tính năng Màn 1.
- **Màn 2 – bỏ chén máu (04/12):** xoá hẳn vật phẩm chén máu (hồi máu boss, chữ dẫn, ảnh trong `Man2Art`) theo yêu cầu; còn thánh giá. `BossSpawner2`, `Man2RitualDirector`, `EnemyMan2`, `Man2Art`. Chưa chạy thử.
- **Bảng PRACTICE MODE (04/12):** `PracticeSettingsManager`: nghe thử tắt nhạc sảnh rồi trả lại, âm lượng theo thanh trượt + cân bài, đổi bài vẫn nghe tiếp; nút độ khó sáng/tối + phóng to
  (bỏ nhuộm xanh); nhớ bài + độ khó lần trước; hiện kỷ lục, thời lượng, mô tả độ khó; lỗi báo toast; chặn bấm Start 2 lần. `PracticeMode.RecordKey` dùng chung với `PracticeResultUI`.
  `SelectSong.unity`: xếp lại panel (thẻ 1360×754 đúng tỉ lệ, 2 khung, scale 1), nền tối che nút sảnh/ADMIN, 4 chữ mới. Vẫn là object thật. Biên dịch 0 lỗi, chưa chạy thử.
- **Practice Hard dày nốt (04/12):** 4 chart mới `monume-*_auto_hard.mid` (thêm nốt móc đơn đúng chỗ có tiếng): Shorts 175→280, Theme 109→174, Streaming 96→153, Monume Game 79→126.
  `LevelData.HardCopy`, `LevelManager`: chỉ dùng ở Practice độ khó Hard; Màn 1, 2 không đổi. Biên dịch 0 lỗi, chưa chơi thử.
- **PRACTICE MODE xếp lại lần 2 (04/12):** `SelectSong.unity`: thẻ 1520×780, 2 khung 640×372 dùng ảnh mới `NTam/UI/PracticeFrame.png` (cắt sát viền, 9-slice, hiện đúng cả khi chưa Play), chữ to hơn,
  nền tối 98%. Bỏ bước thay khung lúc chạy. Tên bài Music 1–4 (`LevelPractice.asset` + scene); kỷ lục Practice tính lại theo tên mới. Biên dịch 0 lỗi, chưa chạy thử.
- **Lấy chọn lọc từ nhánh MRV (04/12):** không merge (MRV kèm BuildGame ~810 MB, đường dẫn gradle ổ E, đổi tên google-services.json). Chép riêng:
  4 ảnh bìa bài + nút LOGOUT (`LogoutManager`, hỏi lại trước khi thoát); `PracticeMode`: cờ hướng dẫn riêng từng tài khoản (chưa đăng nhập dùng cờ máy); `firebase_url` vào `google-services.json`.
  `SelectSong.unity`: ảnh bìa trong bảng Practice, nút LOGOUT cạnh SETTING. Biên dịch 0 lỗi, chưa chạy thử.
- **Rà soát Màn 3, 4 (04/12):** `SubmarineSpawner`, `Boss4Spawner`: hạ boss xong kết thúc sau 5 s / 4 s (`endAfterDefeat`) như Màn 1, 2, không còn chờ trống tới hết bài.
  `Level4.asset`: Halloween musicGain 0.75 (to hơn Man3.wav 2.5 dB). `StoryMan4.unity`: khung cuối đổi sang "So you're the true form of Gigadeon... FINAL BATTLE!"
  (khung cũ "The final anchor is here..." ở ngoài cửa hang, sai thứ tự). `Story3-2.png`: sửa chính tả "submanine" → "submarine". Chưa chạy thử.
- **Gói A Màn 3, 4 (04/12):** `Level4.asset`: Màn 4 chỉ dùng Halloween (không trùng nhạc Màn 3; file `Man4_auto.mid` vẫn giữ). Tên boss HUD: SUBMARINE, GIGADEON (`EndManagerMan3/4`).
  `StoryEnding.unity`: cảnh kết 3 khung mới (`StoryBG/Ending/Ending_1..3.png`, sửa lời thoại từ khung có sẵn), nền tối, chữ THE END; khung 4, 5 cũ chỉ tắt. Không đổi tên 3 sao. Chưa chạy thử.
- **Màn 4 bấm không bắt nốt (04/12):** `Man4.unity`: Ramona gán phím mũi tên (Màn 1–3 và 2 nhân vật kia là A/D) → nút lún mà không đánh. Đổi về A/D;
  `PlayerController1–4` nhận cả A/D và mũi tên, khớp hiệu ứng nút. Biên dịch 0 lỗi, chưa chạy thử.
