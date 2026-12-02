# BeatRun – Phân tích, việc cần xử lý & đề xuất nâng cấp (02/12/2026)

> Mốc: **code freeze 02/12 12:00**, nộp **04/12**. Mỗi mục có nhãn thời điểm:
> **[TRƯỚC FREEZE]** làm ngay, rủi ro thấp · **[TRƯỚC NỘP]** chỉnh nội dung/asset, không đụng logic lõi ·
> **[SAU NỘP]** tính năng mới, để phiên bản sau / phần "hướng phát triển" trong báo cáo.

---

## 1. Cốt truyện hiện tại (đọc từ 21 khung truyện)

| Màn | Bối cảnh | Nội dung khung truyện | Gameplay hiện có |
|---|---|---|---|
| 1 | Thành phố neon mất âm nhạc | Cô gái tóc xanh quyết **thu hồi các món đồ âm nhạc** (CD, băng cassette, micro) để mang nhạc trở lại; bóng đen bí ẩn: *"So… you're here too?"* | Đánh rơi đồ (DVD, Cassette, Micro, Drone, Cafe) – **khớp truyện** |
| 2 | Nhà thờ bị nguyền | Dơi, **pháp sư trùm mũ** đứng sau mọi chuyện | Dơi / huyết cầu / đầu lâu / hồn ma, boss pháp sư dịch chuyển + phân thân – **khớp truyện** |
| 3 | Tàu đắm dưới biển | Kho báu; **tàu ngầm** đối thủ bắn tên lửa, rác bay tới | Boss tàu ngầm – **khớp truyện** |
| 4 | Hang động tím | Bầy Medusa một đầu, quái nhiều đầu, **"thân thật của Gigadeon"** (Mother Maw), *FINAL BATTLE!* | Boss Mother Maw, đầu Medusa – **khớp truyện** |
| (5) | Sâu nhất trong hang | Gigadeon dạng người xuất hiện: *"Prepare yourselves… for the final battle!"* | **Chưa có màn** – 5 khung `Story5_*` đang bỏ không |

### Lỗ hổng cốt truyện phát hiện được
1. **StoryMan4 bỏ sót 3 khung quan trọng nhất**: `Story4_1` (cả 3 vụ đều liên quan tổ chức **The Graves**,
   thủ lĩnh **Gigadeon**, họ dựng **4 điểm neo** ở 4 góc thành phố), `Story4_2` (*"điểm neo cuối ở góc tây nam"*),
   `Story4_4`. Hiện người chơi gặp tên Gigadeon ở Màn 4 mà **chưa từng được giới thiệu**.
   → Đây là sợi chỉ nối 4 màn: mỗi boss = 1 điểm neo của The Graves. Nên đưa vào. **[TRƯỚC NỘP]**
2. **Không có kết thúc**: thắng Màn 4 → nút Next ẩn → về menu. Truyện để lửng ở *"FINAL BATTLE!"*.
3. **Ngôn ngữ lệch**: khung truyện tiếng Anh, toàn bộ UI tiếng Việt. Hội đồng chấm tiếng Việt → nên có phụ đề
   tiếng Việt dưới mỗi khung (1 dòng TMP), hoặc ghi rõ lựa chọn "truyện tiếng Anh" trong báo cáo.
4. **Nhân vật chính không khớp nhân vật chọn được**: truyện là cô gái tóc xanh (+ cậu tóc đỏ, cô bạn tóc xanh lá
   xuất hiện ở Màn 4–5), còn màn Chọn nhân vật là Ramona / Knives / Stephen (tên Scott Pilgrim). Cần 1 câu
   giải thích trong báo cáo, hoặc đặt tên/tiểu sử nhân vật cho khớp truyện.

---

## 2. Việc cần xử lý (lỗi / rủi ro)

| # | Việc | Mức | Thời điểm | Ghi chú |
|---|---|---|---|---|
| 1 | Commit các thay đổi hôm nay (đồng hồ nhịp, mở khoá màn, ngưỡng sao, bài Halloween Màn 4) | Cao | **TRƯỚC FREEZE** | Chưa commit |
| 2 | Chơi thử 4 màn sau khi đổi ngưỡng sao + đồng hồ mượt | Cao | **TRƯỚC FREEZE** | Kiểm tra ra được 2 sao, bấm không trễ |
| 3 | Cài NDK r27c → build APK thử | Cao | TRƯỚC NỘP | Nếu không kịp: Mono + ARMv7 |
| 4 | Xoá MIDI/nhạc có bản quyền (Conan, Doraemon, Suga Suga, Pháo) | Trung bình | TRƯỚC NỘP | `StreamingAssets` vào APK nguyên thư mục |
| 5 | Màn 3 chỉ có 1 bài | Trung bình | TRƯỚC NỘP | Tìm 1 bài Pixabay 110–140 BPM, Claude tạo chart |
| 6 | Màn 2: bài chính chỉ 1:12; bài phụ Monume Game khớp 51% | Trung bình | TRƯỚC NỘP | Thay bài phụ |
| 7 | Icon app (đang icon Unity) | Trung bình | TRƯỚC NỘP | Player Settings › Icon |
| 8 | Điền `Docs/Credits.md` các mục [CẦN ĐIỀN] | Trung bình | TRƯỚC NỘP | Phục vụ báo cáo |
| 9 | Tutorial tắt trong Build, không có đường vào | Thấp | TRƯỚC NỘP | Hoặc để nguyên, giải thích "học ngay ở Màn 1" |
| 10 | Input Handling "Both" | Thấp | SAU NỘP | Chuyển A/D sang Input System |
| 11 | Ảnh nhân vật không nén (~170 MB thô) | Thấp | SAU NỘP | Vẽ lại ảnh nhỏ hơn thay vì nén |
| 12 | ~420 MB asset không dùng | Thấp | SAU NỘP | Xem `Docs/BaoCao_AssetThua.md` |

---

## 3. Nâng cấp trải nghiệm chơi (không đổi luồng game)

| # | Đề xuất | Lợi ích | Công sức | Thời điểm |
|---|---|---|---|---|
| U1 | **Hiệu chỉnh độ trễ âm thanh** trong Setting (bấm theo 8 tiếng tick → tự đo, lưu ms) | Hết cảm giác "bấm đúng mà chấm trễ" khác nhau giữa máy / tai nghe Bluetooth | 2–3 giờ | SAU NỘP (hoặc trước nộp nếu test máy thật thấy trễ) |
| U2 | **Chữ phán định nổi tại hit point** (PERFECT / GREAT / MISS + độ lệch "EARLY / LATE") | Người chơi biết mình sớm hay muộn để sửa | 1–2 giờ | TRƯỚC NỘP |
| U3 | **Thanh sao sống** hiện mốc 1★ / 2★ ngay trên HUD | Có mục tiêu rõ khi đang chơi (đã có dữ liệu `LiveThirdStarProgress`) | 1 giờ | TRƯỚC NỘP |
| U4 | **Rung nhẹ khi Perfect / bị đánh** (Handheld.Vibrate, có nút tắt) | Cảm giác "đã tay" trên điện thoại | 30 phút | TRƯỚC NỘP |
| U5 | **Chế độ luyện tập**: chơi lại 1 đoạn 15 s khó nhất, tốc độ 0.75× | Giảm nản ở Màn 3–4 | 4–6 giờ | SAU NỘP |
| U6 | **Bảng kết quả**: thêm biểu đồ lệch sớm/muộn + "Kỷ lục mới!" | Tăng động lực chơi lại | 2 giờ | SAU NỘP |
| U7 | **Độ khó Dễ / Thường / Khó** = 3 mật độ chart sinh tự động (1.4 / 1.9 / 2.4 nốt/s) | Một bài dùng 3 lần; tool `audio_to_chart.py` đã sẵn | 3–4 giờ | SAU NỘP |

---

## 4. Tính năng gameplay gắn với cốt truyện

### 4.1 Làm được trước khi nộp (nội dung, ít code)
- **S1 – Hoàn thiện truyện Màn 4** **[TRƯỚC NỘP]**: thêm `Story4_1`, `Story4_2` vào đầu StoryMan4 (kéo ảnh vào
  `comicPanels` của StoryController). Không cần code.
- **S2 – Kết thúc tạm "To be continued"** **[TRƯỚC NỘP]**: scene `StoryEnding` dùng 5 khung `Story5_*`
  (Gigadeon xuất hiện) + dòng cuối *"Còn tiếp… Màn 5: Gigadeon"*, rồi về menu. Code: `LevelFlow.NextLevel()`
  khi không còn màn → mở `StoryEnding` nếu có trong Build Settings. ~1 giờ, rủi ro thấp.
  → Người chơi có cảm giác "phá đảo", đồng thời mở hướng phát triển cho báo cáo.
- **S3 – Phụ đề tiếng Việt cho khung truyện** **[TRƯỚC NỘP]**: StoryController thêm mảng `subtitles[]`,
  1 dòng chữ dưới mỗi khung. ~1 giờ + dịch 25 câu.
- **S4 – "Mảnh nhạc thu hồi"** **[TRƯỚC NỘP]**: bảng kết quả đổi chữ "Notes hit" thành *"Đã thu hồi 142 mảnh âm nhạc"*
  và thanh tiến độ chung *"Âm nhạc thành phố: 2/4 điểm neo đã phá"* ở màn chọn màn. Chỉ đổi chữ + đếm số màn có ≥1★.
  Gắn trực tiếp mục tiêu truyện Màn 1 vào toàn game.

### 4.2 Sau khi nộp (tính năng mới)
- **F1 – Kỹ năng nhân vật theo truyện**: hiện 3 nhân vật chỉ khác ngoại hình. Mỗi người 1 nội tại:
  - *Ramona* – cửa sổ Perfect +15 ms (dành cho người mới);
  - *Knives* – "Khiên combo": 1 lần trượt không mất combo mỗi bài;
  - *Stephen* – +20% vàng/sao (người cày tiền).
  Hiển thị ở màn Chọn nhân vật → giá 1 500 / 2 500 vàng có ý nghĩa.
- **F2 – Cơ chế riêng mỗi điểm neo** (mỗi boss = 1 "phép" của The Graves):
  - Màn 2 *Nhà thờ*: **nốt ẩn** – nốt mờ đi giữa đường khi boss niệm phép (đã có phân thân, thêm hiệu ứng ẩn);
  - Màn 3 *Tàu ngầm*: **tên lửa = nốt giữ** (hold note) phải giữ tới khi nổ – đã có `LongNote` trong Tutorial;
  - Màn 4 *Gigadeon*: **đảo làn** – trong đoạn cuồng nộ, nốt trái/phải đổi màu báo trước 1 nhịp.
- **F3 – Màn 5 "Gigadeon"**: khung truyện đã có sẵn 5 ảnh; boss dạng người, nhạc nhanh nhất (2.5 nốt/s),
  gộp cơ chế 3 điểm neo trước. Là đích đến tự nhiên cho cốt truyện.
- **F4 – Bộ sưu tập "Đĩa nhạc"**: mỗi màn đạt 3★ mở khoá 1 đĩa (CD / cassette / micro / đĩa Gigadeon) trong menu,
  bấm vào nghe lại bài → phần thưởng cho người chơi giỏi, đúng chủ đề "mang âm nhạc trở lại".
- **F5 – Nhiệm vụ ngày theo truyện**: đổi tên nhiệm vụ cho có bối cảnh ("Dọn rác dưới biển: 50 Perfect ở Màn 3").

---

## 5. Thứ tự khuyến nghị
1. **Sáng nay (trước 12:00):** mục 2.1–2.2 (commit + chơi thử). Không thêm tính năng mới.
2. **02–03/12 (chỉ nội dung):** S1, S2, S3, S4, U2–U4, nhạc Màn 2–3, icon, credits, xoá nhạc bản quyền, build APK.
3. **Báo cáo:** mục 4.2 (F1–F5) + U1, U5–U7 đưa vào phần **"Hướng phát triển"** – có minh chứng là
   khung truyện Màn 5 và công cụ tạo chart đã sẵn.
