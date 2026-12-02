# BeatRun – Credits / Nguồn tài nguyên

> Bản nháp tạo tự động 01/12/2026 từ các file đang dùng trong bản build. Mục ghi **[CẦN ĐIỀN]** là nguồn
> Claude không xác định được: nhóm cần điền trước khi nộp. Dùng nội dung này cho trang Credits trong game
> và phần "Tài liệu tham khảo / Tài nguyên" của báo cáo đồ án.

## Nhóm phát triển
- Nguyễn Ngọc Tâm (trưởng nhóm) – [CẦN ĐIỀN vai trò]
- [CẦN ĐIỀN thành viên 2] – [vai trò]
- [CẦN ĐIỀN thành viên 3] – [vai trò]

## Âm nhạc
Nhạc từ **Pixabay** (Pixabay Content License – dùng miễn phí, kể cả thương mại, không bắt buộc ghi nguồn; vẫn ghi để minh bạch):

| Dùng ở | File | Tác giả (Pixabay) |
|---|---|---|
| Màn 1 (bài chính / ngẫu nhiên) | `monume-theme-game-music-636271.mp3`, `monume-gameplay-shorts-636280.mp3` | Monume |
| Màn 2 (bài chính / ngẫu nhiên) | `monume-game-streaming-636275.mp3`, `monume-game-636273.mp3` | Monume |
| (có trong dự án, chưa dùng) | `monume-adventure-577987.mp3` | Monume |
| (có trong dự án, chưa dùng) | `alex-morgan-fantasy-adventure-quest-537478.mp3` | Alex Morgan |

| Dùng ở | File | Nguồn |
|---|---|---|
| Màn 3 + Màn 4 (tạm dùng chung) | `Music/TTAM/Man3.wav` | **[CẦN ĐIỀN]** |
| Nhạc nền menu (LoadingScene) | `Music/TTAM/BG.mp3` | **[CẦN ĐIỀN]** |
| Giọng READY / GO | `Ready 1.mp3`, `GO.mp3` | **[CẦN ĐIỀN]** |
| Tiếng đánh trúng | `cú đấm.wav`, `Audio/Sound Effect/sound_man4.*` và các SFX Màn 1/3 | **[CẦN ĐIỀN]** |

**⚠ Bản quyền – cần xử lý trước khi nộp:**
- `Pháo - 2 Phút Hơn (KAIZ Remix)` (gán trong `LevelTutorial.asset`) và `Baby Bash - Suga Suga (Rex Hooligan Bootleg)`
  là nhạc thương mại có bản quyền. Hiện **không vào bản build** (Tutorial đang tắt, Suga Suga không được tham chiếu),
  nhưng vẫn nằm trong repo. Khuyến nghị xoá khỏi dự án hoặc thay bằng nhạc Pixabay trước khi nộp / công khai repo.
- **`Assets/StreamingAssets/` được đóng gói NGUYÊN THƯ MỤC vào APK** (không lọc theo tham chiếu). Trong đó còn các MIDI
  `Conan.mid`, `Doraemon*.mid`, `Ghosts.mid`, `Baby Bash - Suga Suga ...-edited.mid`… (giai điệu có bản quyền, không màn nào dùng)
  → nên xoá khỏi `StreamingAssets/MIDI`. Chỉ cần giữ: `monume-gameplay-shorts-636280_auto.mid`,
  `monume-theme-game-music-636271_auto.mid`, `monume-game-streaming-636275_auto.mid`, `monume-game-636273_auto.mid`,
  `Man3_auto.mid`, `Man4_auto.mid` (+ file .meta). Level5/LevelTutorial trỏ tới MIDI khác nhưng không có trong build.
- `apalonbeats-halloween-music-597071.mp3` (Pixabay, Apalonbeats) gán cho `Level5.asset` – chưa có Màn 5 trong build.

## Hình ảnh
- **Ảnh tạo bằng AI (Google Gemini):** quái và vật phẩm Màn 2 trong `MusicGame/Art/Enemy/Man2/`
  (dơi máu, huyết cầu, đầu lâu nguyền, hồn ma, khói dịch chuyển). Khung hình động được tách nền và dựng bằng
  `Tools/sprite_anim/animate_item.py`. [CẦN ĐIỀN: các ảnh AI khác nếu có – nền, cốt truyện, avatar]
- **Gói asset bên thứ ba có trong dự án** (kiểm tra giấy phép đi kèm, ghi đúng tên tác giả):
  - `Matthew Guz/Hits Effects FREE` (Unity Asset Store) – hiệu ứng trúng đòn
  - `Evil Wizard 2`, `Evil Wizard 3`, `Monsters Creatures Fantasy 2`, `Knight vs Undead` – [CẦN ĐIỀN tác giả / nguồn]
  - `Scenes/LONG/ManChoi/Tile_Man4_Man5/Pixel-Art-Battlegrounds` (có License.txt), `DebtsInTheDepthsAssets`,
    `Parallax_Backgrounds_Cave`, `MotherMaw` – [CẦN ĐIỀN]
  - `MusicGame/Prefabs/Member/TTam/Cyberpunk_Man1` (có public-license.pdf) – [CẦN ĐIỀN]
  - Asset nào nằm trong `Docs/BaoCao_AssetThua.md` thì không vào bản build – không bắt buộc ghi, nhưng nên xoá.

## Hiệu ứng VFX – pixelfx.io (MIT)
- File: `Assets/MusicGame/Member/NTam/Asset/VFX/` – `sword-slash`, `blink-out`, `arcane-missiles`, `necro-skulls`,
  `rune-circle`, `fish-school`, `jellyfish` (tải 02/12/2026 từ https://pixelfx.io).
- Giấy phép **MIT** (https://pixelfx.io/license): dùng được cả phi thương mại lẫn thương mại, **bắt buộc giữ thông báo bản quyền**.
  Ghi trong màn Credits / báo cáo:
  > *Pixel VFX from pixelfx.io – Copyright (c) 2026 Patch; portions Copyright (c) 2026 Hugo Duprez (Sprite Fusion).
  > Licensed under the MIT License.*
- Nên tải thêm `https://pixelfx.io/LICENSE.txt` và `https://pixelfx.io/NOTICE.txt` để vào thư mục VFX (kèm theo bản nộp).

## Phông chữ
- Liberation Sans (TextMesh Pro) – SIL Open Font License.
- Orbitron, Press Start 2P (`UI,UX/Orbitron,Press_Start_2P`) – SIL Open Font License (Google Fonts).
- HollyBerryPop – **[CẦN ĐIỀN nguồn + giấy phép]**.

## Nhân vật & boss Màn 1 – sprite từ Scott Pilgrim (⚠ SỬA LẠI 02/12/2026)
- Bản trước ghi "chỉ lấy cảm hứng tên" là **SAI**. Kiểm tra ảnh cho thấy các sprite sheet sau là **ảnh trích nguyên
  từ game thương mại *Scott Pilgrim vs. the World: The Game* (Ubisoft, 2010)**, trên ảnh ghi "ripped by Maverick PK":
  - Nhân vật chơi được: `Knives Chau.png`, `RamonaFlower.png` / `RamonaFlower 1.png`, `Stephen Stills.png`
    (mỗi ảnh có 2 bản: `Scenes/TTAM/Char/` và `MusicGame/Prefabs/Member/Long/Characters/`).
  - Boss Màn 1: `MusicGame/Member/Viet/Boss/Xbox 360.png` (nhân vật **NegaScott**).
- Nhân vật gốc thuộc bộ truyện *Scott Pilgrim* của Bryan Lee O'Malley.
- Cách ghi trong báo cáo / credits: *"Sprite nhân vật và boss Màn 1 trích từ Scott Pilgrim vs. the World: The Game
  (© Ubisoft / Bryan Lee O'Malley), bản trích bởi Maverick PK – chỉ dùng cho mục đích học tập, phi thương mại."*
- **Không** phát hành bản có các sprite này lên cửa hàng ứng dụng. Hướng phát triển: thay bằng sprite tự tạo.
- [CẦN XÁC NHẬN] các sprite khác do thành viên đưa vào (boss Màn 3, 4, hiệu ứng…) – hỏi người đưa vào về nguồn gốc.

## Thư viện / công cụ
- Unity 6000.3.24f1, Universal Render Pipeline 2D, TextMesh Pro.
- Google Mobile Ads SDK (`Assets/GoogleMobileAds`, Apache 2.0).
- Python (numpy, miniaudio) cho công cụ tạo chart ngoài Unity `Tools/chart/audio_to_chart.py`.
