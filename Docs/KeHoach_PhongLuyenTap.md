# Kế hoạch: Phòng luyện tập + Hướng dẫn chơi lần đầu (02/12/2026)

## 1. Yêu cầu (trưởng nhóm)
1. **Hướng dẫn lần đầu:** người chơi mới bắt buộc qua phần hướng dẫn cơ chế 2 làn và cách bấm canh nhịp.
2. **Phòng luyện tập:** nút ở sảnh (SelectSong) → vào thẳng màn chơi, **không chọn nhân vật** (luôn Ramona),
   **không boss**, chỉ có nốt rơi; nhạc lấy **ngẫu nhiên 1 trong 4 bài của Màn 1 + Màn 2**.
3. Dựa trên gameplay Màn 1, dùng bộ UI có sẵn (`Prefabs/Member/Long/UIPack/New`).

## 2. Hiện trạng liên quan (đã kiểm tra code)
| Thứ có sẵn | Dùng lại được? |
|---|---|
| `Tutorial.unity` + `TutorialFlow` (giới thiệu 2 điểm bấm, nốt lần lượt chờ người chơi bấm, nốt dài) | **Không nên**: dùng `PianoKeySpawner` kiểu cũ (phím đàn), khác hẳn gameplay Màn 1 → người chơi học xong vào Màn 1 lại thấy khác. Chỉ mượn **ý tưởng các bước** |
| Cờ `TutorialDone` (PlayerPrefs) trong `TutorialFlow` / `SelectLevel` | **Dùng lại** tên cờ này |
| Gameplay Màn 1 (`Boss1Spawner`, vật phẩm rơi, 2 vòng bấm, chấm Perfect/Great, chống spam) | **Dùng lại** – sao chép scene Man1 |
| `LevelData.extraSongs` + bốc ngẫu nhiên không lặp | **Dùng lại** – 1 asset LevelPractice chứa 4 bài |
| `GameplayCharacterSelector` | Ép Ramona bằng 1 ô mới |
| Hiệu ứng combo, bộ đếm combo (chỉ chạy ở Man1–4) | Mở thêm cho scene luyện tập (hình nốt nhạc) |
| Lượt chơi / vàng / sao / nhiệm vụ ngày (`EndGameBase`, `LevelFlow`) | **Tắt** trong luyện tập (xem mục 4) |

## 3. Thiết kế đề xuất

### 3.1 Một scene `Practice.unity` cho cả 2 chế độ
Sao chép `Man1.unity` → `Practice.unity`, chạy 2 chế độ bằng cờ tĩnh `PracticeMode.IsTutorial`:

| | **Hướng dẫn lần đầu** | **Phòng luyện tập** |
|---|---|---|
| Vào từ | Tự động lần đầu bấm PLAY ở MainMenu (cờ `TutorialDone` = 0) | Nút **"LUYỆN TẬP"** ở sảnh SelectSong |
| Nhạc | Bài ngắn nhất (*Theme Game Music* 1:28), chậm hơn ở phần hướng dẫn | Ngẫu nhiên 1/4 bài Màn 1 + Màn 2 |
| Boss | Không (ẩn boss, ẩn thanh máu boss) | Không |
| Nốt rơi từ | Điểm thả cố định phía trên bên phải (chỗ boss Màn 1 đứng) | như bên trái |
| Nhân vật | Ramona | Ramona |
| Hết bài | Lưu `TutorialDone = 1` → về sảnh (hoặc vào thẳng Màn 1) | Bảng kết quả luyện tập |

### 3.2 Các bước hướng dẫn (chạy trên gameplay thật, trước khi nhạc bắt đầu)
1. **"Đây là 2 vòng bấm"**: vòng dưới nhấp nháy + chữ *"Chạm nửa TRÁI màn hình (phím A)"*; vòng trên + *"nửa PHẢI (phím D)"*. Chạm để tiếp.
2. **Làn dưới:** thả 3 nốt **chậm** (rơi 2.5 s) chỉ ở làn dưới, **chờ** người chơi bấm trúng từng nốt; trượt thì thả lại.
3. **Làn trên:** tương tự 3 nốt.
4. **Xen kẽ:** 4 nốt trái–phải.
5. **Canh nhịp:** chữ *"Bấm đúng lúc đồ vật chạm giữa vòng → PERFECT. Bấm sớm quá sẽ bị MISS!"*; 4 nốt, hiện PERFECT/GREAT.
6. **Chơi thử với nhạc** 30–40 giây (nốt thật của bài), cuối cùng *"Hoàn thành hướng dẫn!"* → lưu cờ → về sảnh.
   Có nút **BỎ QUA** ở góc (cho người đã biết chơi) – vẫn lưu cờ.

### 3.3 Phòng luyện tập
- Không tốn lượt, **không cộng vàng / sao / nhiệm vụ / thành tựu** (tránh lách: chơi vô hạn để cày tiền).
- Bảng kết quả riêng: **độ chính xác %**, Perfect / Great / Miss, combo cao nhất, **kỷ lục luyện tập** (lưu riêng từng bài),
  nút **CHƠI LẠI** (bốc bài khác) · **SẢNH**. Không có NEXT.
- Vẫn có: bộ đếm combo, hiệu ứng mốc combo, nốt nhạc bay lên, nút Pause.
- Không có: boss, thanh máu boss, nhạc đục (A1), nút SKIP, pháo hoa sao.

### 3.4 Nút ở sảnh (UI có sẵn)
- Vị trí đề xuất: hàng dưới, **giữa nút SETTING và nút PLAY** (đang trống), hoặc dưới cụm tiền ở góc trên trái.
- Sprite: *"Nút Chơi Pixel Neon"* / khung *"Nút neon pixel"* trong `UIPack/New` + chữ **LUYỆN TẬP** (font HollyBerryPop).
- Trưởng nhóm đặt nút trong Unity (kéo prefab/ảnh cho đúng ý), gán OnClick → `PracticeLauncher.OpenPractice()`.
  Claude viết sẵn script; hoặc Claude tạo nút bằng code ở vị trí đề xuất (không đụng scene) nếu muốn nhanh.

## 4. Can thiệp code (dự kiến)
| File | Thay đổi | Ảnh hưởng màn khác |
|---|---|---|
| `PracticeMode.cs` (mới) | Cờ chế độ, `OpenPractice()`, `OpenTutorial()`, kiểm tra lần đầu ở MainMenu | Không |
| `PracticeTutorialFlow.cs` (mới) | 6 bước hướng dẫn, dùng spawner Màn 1 ở chế độ "thả tay" | Không |
| `PracticeResult.cs` (mới) | Bảng kết quả luyện tập (dựng bằng NeonUI như bảng kết quả hiện có) | Không |
| `Boss1Spawner.cs` | Ô `practiceMode`: không boss (thả từ điểm cố định, boss không mất máu / không chết), tắt nhạc đục, API thả nốt thủ công cho hướng dẫn | Màn 1 mặc định tắt ô này → không đổi |
| `GameCharSelector.cs` | Ô `forceCharacterIndex` (Practice = Ramona) | Không |
| `EndGameBase.cs` | Bỏ qua lưu kết quả / vàng / hoàn lượt khi là luyện tập | Màn 1–4 không đổi |
| `NeonSongHUD.cs` | Ẩn thanh máu boss khi luyện tập | Không |
| `ComboMilestoneFx.cs` | Chạy thêm ở scene `Practice` | Không |
| `Data/LevelPractice.asset` (mới) | 4 bài: 2 của Màn 1 + 2 của Màn 2 | Không |
| `Practice.unity` (mới, chép Man1) + Build Settings | | Không |
| MainMenu: nút PLAY lần đầu → hướng dẫn | 1 dòng trong script nút PLAY hiện có | Chỉ lần đầu |

## 5. Rủi ro & lưu ý
- **Thời gian:** ~6–8 giờ cho cả hai (luyện tập ~3 giờ, hướng dẫn ~4 giờ). Nộp 04/12 → nên làm **luyện tập trước**,
  hướng dẫn sau; nếu không kịp, hướng dẫn rút gọn còn bước 1, 5, 6.
- Bài Màn 2 dày hơn Màn 1 (khớp 51% ở *Monume Game*) – nên thay bài phụ Màn 2 trước, hoặc chỉ dùng 3 bài.
- Người chơi cũ (đã có save) sẽ không bị ép hướng dẫn nếu cờ `TutorialDone` đã có; muốn test lại: xoá cờ bằng Admin
  (Claude thêm nút "Reset hướng dẫn" vào panel Admin).
- Scene sao chép từ Man1 mang theo Story/EndGame/Boss → dọn những gì không cần bằng cờ code, hạn chế sửa tay scene.

## 6. Cách kiểm tra (khi làm xong)
1. Xoá cờ hướng dẫn (Admin) → MainMenu bấm PLAY → vào hướng dẫn, đi đủ 6 bước, bấm BỎ QUA cũng phải lưu cờ.
2. Lần 2 bấm PLAY → vào sảnh bình thường.
3. Sảnh → LUYỆN TẬP → vào thẳng màn, Ramona, không boss, không trừ lượt; chơi 3 lần thấy đổi bài.
4. Hết bài → bảng luyện tập (không có sao/vàng); vàng, sao, nhiệm vụ không đổi.
5. Màn 1–4 chơi lại bình thường (boss, sao, vàng, lượt).
