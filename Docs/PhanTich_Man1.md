# Màn 1 – Giai điệu đã mất: phân tích chuyên sâu (02/12/2026)

Nguồn: đọc code `Boss1Spawner`, `Boss1Controller`, `Boss1Item`, `PlayerController1` (`PlayerControllerBoss1`),
`ComboSystem`, `AttackPicker`, `EndManagerMan1`, `EndGameBase`, cấu hình `Man1.unity`, `Level1.asset`, prefab vật phẩm,
5 khung `StoryMan1`, và đo nhạc / chart.

---

## 1. Lối chơi hiện tại (theo code)

| Hạng mục | Thực tế trong game |
|---|---|
| **Luồng** | SelectSong → SelectChar (chọn 1/3 nhân vật) → StoryMan1 (5 khung truyện) → Man1 → bảng kết quả |
| **Bài hát** | Bốc ngẫu nhiên 1/2 bài, không lặp liền: *Gameplay Shorts* 2:24 – 184 nốt – khớp nhạc 88% · *Theme Game Music* 1:28 – 110 nốt – khớp 87% |
| **Nốt** | Boss **ném** vật phẩm từ tay xuống 2 vòng tròn (trái / phải), rơi 1.5 s, quỹ đạo cong. 5 loại ngẫu nhiên không lặp liền: **Cafe, Cassette, Drone, DVD, Micro** |
| **Phán định** | Perfect ±0.08 s (300đ) · Great ±0.15 s (200đ) · không có Good (cửa sổ trúng = cửa sổ Great). Trễ quá 0.2 s = Miss. Bấm sớm 0.15–0.30 s = Miss (chống spam) |
| **Đếm ngược** | 3 s trước nốt đầu |
| **Boss** | Máu = 75% số nốt (138 / 83). Mỗi nốt trúng −1 máu, không hồi. Khiêu khích lúc vào trận và sau 3 lần trượt; choáng mỗi 15 đòn trúng; **nổi giận** (nhấp nháy đỏ) khi máu < 30%; ra đòn mạnh khi thả 2 nốt cùng lúc; chết → hồn bay lên, ngừng ra nốt, nhạc chạy tới hết |
| **Người chơi** | Đòn đánh theo phán định (trượt = nhẹ, Great = vừa, Perfect = mạnh), mỗi 10 combo ra chiêu kết. Bị trượt → animation trúng đòn. **Không có máu – không thể thua giữa bài** |
| **Sao** | Điểm ≥ 45% tối đa · Combo ≥ 15% số nốt (tối đa 50) · Hạ boss. ≥ 1 sao = qua màn, hoàn lượt, mở Màn 2 |

---

## 2. Cốt truyện Màn 1 (bản hoàn chỉnh) đối chiếu gameplay

| Cốt truyện nói | Gameplay hiện có | Khớp? |
|---|---|---|
| Melodia mất âm thanh | Nhạc phát đầy đủ ngay từ giây đầu | ❌ Người chơi không cảm nhận được "mất âm thanh" |
| Âm thanh bị nhốt trong đồ âm nhạc, phải thu hồi | Boss **ném** đồ vào người chơi; đánh trúng = đồ biến mất + VFX chung | ⚠️ Đọc ra là "đỡ đòn", không phải "thu hồi" |
| Đồ âm nhạc: CD, cassette, micro… | Có thêm **Cafe** và **Drone** | ❌ Lệch chủ đề |
| Maestro Vargo – nhạc trưởng | Sprite boss là **NegaScott** (bản sao bóng tối áo đen của Scott Pilgrim) – không có đũa chỉ huy, không giống nhạc trưởng | ❌ |
| Bóng đen bí ẩn ở khung 4–5: *"So… you're here too?"* | Boss khiêu khích (Taunt) lúc vào trận | ✅ Hợp |
| Kết màn: âm nhạc trở lại, thấy dấu ấn bia mộ | Hết bài → bảng kết quả, không có lời kết | ❌ Mất cầu nối sang Màn 2 |
| Màn đầu tiên – người chơi mới | Tutorial đang tắt; Màn 1 không có hướng dẫn nào | ❌ Người mới không biết bấm gì |

---

## 3. Lỗ hổng còn trong Màn 1

### 3.1 Nghiêm trọng
1. **Bản quyền hình ảnh.** `MusicGame/Member/Viet/Boss/Xbox 360.png` là sprite sheet **NegaScott** trích từ
   *Scott Pilgrim vs. the World: The Game* (Ubisoft), trên ảnh ghi "ripped by Maverick PK". Ba nhân vật chơi được
   (`Knives Chau.png`, `RamonaFlower.png`, `Stephen Stills.png`) cũng vậy. `Docs/Credits.md` đang ghi "chỉ lấy cảm hứng tên" → **sai, phải sửa**.
   Với đồ án học tập phi thương mại thường chấp nhận được **nếu ghi nguồn rõ ràng**; tuyệt đối không đưa lên cửa hàng ứng dụng.
2. **Không có hướng dẫn cho người mới.** Tutorial tắt trong Build, Màn 1 vào thẳng nhạc sau 3 s đếm ngược.
   Người chơi lần đầu không biết: chạm nửa trái / phải, chạm lúc nào, bấm sớm bị tính Miss.

### 3.2 Trung bình
3. **Khoảng chết sau khi hạ boss.** Boss chết khi đã trúng 75% số nốt → nếu chơi tốt, boss chết ở ~80% bài,
   **20–30 giây cuối không còn nốt nào**, chỉ có hồn boss lơ lửng. Người chơi tưởng game treo.
4. **Hai bài chênh lệch lớn:** 2:24 / 184 nốt và 1:28 / 110 nốt. Lượt chơi ngắn kiếm ít điểm, ít combo hơn
   (mốc sao tự tính theo số nốt nên vẫn công bằng về sao, nhưng điểm cao/kỷ lục không so được giữa 2 bài).
5. **Vật phẩm không có âm thanh riêng** (`collectClip` của cả 5 prefab đang trống) → đánh trúng CD hay micro nghe như nhau.
6. **Không có áp lực thua.** Trượt chỉ mất combo/điểm; animation boss "Attack" không gây hậu quả gì.
   Với Màn 1 (màn dễ) thì chấp nhận được, nhưng boss ra đòn mà không có tác dụng nhìn như lỗi.

### 3.3 Nhỏ
7. Không bao giờ hiện phán định **Good** (cửa sổ trúng 0.15 = cửa sổ Great) – sprite Good trong ComboSystem thừa.
8. Hàng sao trong scene vẫn để chữ cũ "Score >= 10000", "Combo >= 20" (bảng kết quả mới không dùng, nhưng gây nhầm khi nhóm mở Inspector).
9. Khung truyện tiếng Anh, giao diện tiếng Việt.

---

## 4. Đề xuất cải thiện (gắn truyện ↔ gameplay)

Nhãn: 🟢 < 1 giờ, chỉ chữ/cấu hình · 🟡 1–3 giờ code nhỏ · 🔴 lớn, để sau nộp

### A. Cho người chơi *cảm nhận* "trả âm thanh cho Melodia"
| # | Đề xuất | Cách làm | Công sức |
|---|---|---|---|
| A1 | **Nhạc bị bóp nghẹt lúc đầu, trong dần theo % nốt trúng** | Gắn `AudioLowPassFilter` vào nguồn nhạc: tần số cắt đi từ ~800 Hz (nghe như qua tường) lên 22 kHz theo tỉ lệ nốt đã trúng; trượt thì tụt nhẹ | 🟡 1–2 giờ |
| A2 | **Đèn neon thành phố sáng dần** | Phủ một lớp màu tối lên nền, độ tối giảm theo cùng tỉ lệ với A1 | 🟡 1 giờ |
| A3 | Đánh trúng → **nốt nhạc nhỏ bay lên trời** thay VFX chung | Đổi `hitVfxPrefab` của 5 vật phẩm sang hiệu ứng nốt nhạc (đã có `VFX_SingleNote.prefab`) | 🟢 30 phút |
| A4 | **Mỗi loại đồ một âm thanh**: CD = tiếng scratch, cassette = tiếng tua băng, micro = tiếng "la"… | Điền `collectClip` 5 prefab (âm ngắn < 0.3 s, nhỏ hơn tiếng đòn) | 🟢 nếu có file âm |

→ A1 + A3 là điểm nhấn mạnh nhất khi demo: hội đồng *nghe* thấy âm thanh trở lại mà không cần đọc chữ.

### B. Vật phẩm và boss khớp truyện
| # | Đề xuất | Công sức |
|---|---|---|
| B1 | Thay **Cafe** → guitar / trống / tai nghe (tạo ảnh theo quy trình vật phẩm Màn 2: Gemini + `Tools/sprite_anim`). **Drone** giữ lại, gọi là "loa bay" | 🟢 nếu có ảnh |
| B2 | Boss: **đổi truyện cho khớp sprite** thay vì đổi sprite – NegaScott là "bản sao bóng tối" → Maestro Vargo là *"kẻ bóng đen tự xưng nhạc trưởng"*, dùng chính âm thanh đánh cắp để tạo hình. Khớp luôn khung truyện 4–5 (bóng đen cười). Tên "Maestro Vargo" hiện trên thanh máu boss | 🟢 chữ + ô tên boss 🟡 30 phút |
| B3 | (Sau nộp) Thay sprite boss bằng ảnh tự tạo để hết vướng bản quyền | 🔴 |

### C. Người mới hiểu cách chơi ngay trong Màn 1
| # | Đề xuất | Công sức |
|---|---|---|
| C1 | **Gợi ý lần đầu:** 3 nốt đầu tiên của lần chơi đầu có mũi tên + chữ *"Chạm nửa TRÁI khi đồ vật chạm vòng tròn"* / *"nửa PHẢI"*; tự tắt sau khi trúng 3 nốt; lưu cờ "đã xem" vào save | 🟡 2 giờ |
| C2 | Chữ **SỚM / MUỘN** nhỏ dưới phán định khi không Perfect | 🟡 1 giờ |

### D. Lấp khoảng chết sau khi hạ boss → "Encore"
| # | Đề xuất | Công sức |
|---|---|---|
| D1 | Boss chết → **không ngừng ra nốt**: phần còn lại thành **nốt vàng "Encore"** (thành phố ăn mừng), chỉ cộng điểm/vàng thưởng, trượt không mất combo; chữ *"ENCORE!"* lớn giữa màn hình. Thưởng người chơi giỏi, không còn 20–30 s trống | 🟡 2–3 giờ |
| D2 | Cách rẻ hơn: boss chết → kết thúc bài sớm 3 s sau khi hồn bay lên (nhạc nhỏ dần) | 🟢/🟡 1 giờ |

### E. Cầu nối cốt truyện sang Màn 2
| # | Đề xuất | Công sức |
|---|---|---|
| E1 | **Lời kết nhiệm vụ** trên bảng kết quả khi thắng: *"Âm nhạc đã trở lại Melodia. Trên cổ tay Vargo có một dấu ấn hình bia mộ…"* (1 dòng chữ, mỗi màn một câu) | 🟡 45 phút (dùng chung 4 màn) |
| E2 | 3 sao đổi tên theo nhiệm vụ: *Thu hồi âm thanh · Giữ nhịp cho thành phố · Đánh bại Maestro Vargo* | 🟡 (ô tên mục tiêu – dùng chung 4 màn) |

### F. Cân bằng
| # | Đề xuất | Công sức |
|---|---|---|
| F1 | Bài *Theme Game Music* (1:28) dùng làm bài chính cho **lần chơi đầu** (ngắn, dễ – kiểu màn khởi động), bài 2:24 cho các lần sau | 🟡 30 phút |
| F2 | Xoá chữ cũ "Score >= 10000 / Combo >= 20" trong Inspector, thay bằng tên mục tiêu (cùng E2) | 🟢 |

---

## 5. Gói đề xuất theo thời gian

| Gói | Nội dung | Tổng công sức | Ảnh hưởng chức năng khác |
|---|---|---|---|
| **Trước nộp – bắt buộc** | Sửa `Docs/Credits.md` ghi đúng nguồn sprite (mục 3.1) · B2 đổi mô tả boss | < 30 phút | Không |
| **Trước nộp – nên làm** | A1 (nhạc trong dần) · A3 (VFX nốt nhạc) · C1 (gợi ý lần đầu) · D2 (kết thúc sớm sau khi hạ boss) · E1 + E2 (lời kết, tên mục tiêu – dùng chung 4 màn) | ~6–7 giờ | Chỉ Màn 1; E1/E2 chạm `EndGameBase` + `ResultPanelUI` (cả 4 màn, chỉ thêm chữ) |
| **Sau nộp** | A2, A4, B1, B3, C2, D1, F1 | | |

**Cách kiểm tra (khi làm gói "nên làm"):** chơi Màn 1 hai lần – lần 1 bỏ nửa đầu bài (nhạc phải còn đục), lần 2 chơi tốt
(nhạc trong dần, hạ boss xong bài kết thúc gọn); xoá save để thấy gợi ý lần đầu; thắng → bảng kết quả có lời kết + tên mục tiêu;
Màn 2–4 vẫn như cũ.

---

## 6. Rà lại sau các thay đổi (02/12/2026 chiều)

### Đã khớp cốt truyện ↔ gameplay
| Cốt truyện | Gameplay hiện tại |
|---|---|
| Melodia mất âm thanh, phải trả lại | Nhạc đục lúc đầu, **trong dần theo máu boss mất**, hạ boss = trong hẳn (A1) |
| Âm thanh bị nhốt trong đồ vật, đánh trúng = giải phóng | Đánh trúng → **nốt nhạc bay lên** (Perfect có nốt vàng) (A3) + vệt chém tại boss |
| Bóng đen khiêu khích ("So… you're here too?") | Boss khiêu khích lúc vào trận và sau 3 lần trượt, nổi giận đỏ khi máu < 30% |
| Hạ Vargo → âm nhạc trở lại | Boss tan thành hạt + cột sáng (blink-out), nhạc trong hẳn, 4 s sau kết thúc gọn (D2) |
| Hội Mạo Hiểm Giả, Ramona mở đầu | Hướng dẫn = "Training Room" của Hội, dùng Ramona; hiệu ứng combo hình nốt nhạc, màu nhân vật |
| Truyện tranh tiếng Anh | Toàn bộ chữ trong game giờ tiếng Anh, 1 font HollyBerryPop |

### Chưa khớp
1. **Tên boss không xuất hiện ở đâu trong game** – HUD ghi "BOSS", sao ghi "DEFEAT BOSS"; "Maestro Vargo" chỉ có trong tài liệu.
2. **3 sao / bảng kết quả chung chung** ("SCORE / COMBO / DEFEAT BOSS") – chưa nói gì về nhiệm vụ trả âm thanh.
3. **Không có câu kết màn** – manh mối "dấu ấn bia mộ" (nối sang Màn 2–4) chỉ có trong tài liệu.
4. **Vật phẩm Cafe** vẫn lẫn trong 5 món rơi (lon cà phê – không liên quan âm nhạc). Drone chấp nhận được ("loa bay").
5. Truyện tranh chỉ vẽ cô gái tóc xanh; chọn Stephen / Knives không có lời giải thích trong game (chỉ trong tài liệu).
6. Sprite boss là NegaScott (bản quyền Ubisoft) – về truyện đã "hợp thức" là *kẻ bóng đen*, về bản quyền vẫn cần ghi nguồn.
