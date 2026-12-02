# BeatRun – Phân tích tài nguyên trong game & đề xuất tạo chỗ tiêu, tăng độ hấp dẫn (02/12/2026)

> Bổ sung cho `Docs/PhanTich_NangCap.md` (tập trung cốt truyện / trải nghiệm). Tài liệu này tập trung vào
> **tài nguyên người chơi** (Vàng, Kim cương, Lượt chơi, Vật phẩm, Sao) và **tài nguyên asset** (ảnh, nhạc, plugin).
> Số liệu đọc trực tiếp từ code + giá trị trong scene (`SelectSong.unity`, `Man1.unity`).

---

## 1. Bản đồ kinh tế hiện tại

### 1.1 Vàng (Coin)
| Nguồn VÀO | Giá trị | Code |
|---|---|---|
| Lần đầu đạt sao 1/2/3 | 300 / 400 / 500, nhân `1 + 0.25 × (màn − 1)` → phá 3★ cả 4 màn ≈ **6 600** | `EndGameBase.CalculateCoinReward` |
| Mỗi lần thắng (kể cả chơi lại) | 50 + 50 × sao = **100–200** | như trên |
| 3 nhiệm vụ ngày | 3 × 500 = **1 500 / ngày** | `DailyMissionData.cs` |
| Xem quảng cáo | 500 | `WatchAdsUI` |
| Cửa hàng (DEMO, miễn phí) | 300 / 800 / 1 500 / 3 000 | `PurchasePanel` |

| Chỗ TIÊU | Giá | Loại |
|---|---|---|
| Mở Màn 2 / 3 / 4 | 1 400 / 2 500 / 3 500 = **7 400** | 1 lần |
| Mở nhân vật 2 / 3 | 1 500 / 2 500 = **4 000** | 1 lần |

**Kết luận:** tổng chỗ tiêu = **11 400 vàng, tất cả là tiêu 1 lần**. Người chơi chăm (nhiệm vụ ngày + phá màn)
gom đủ sau **3–4 ngày**; từ đó vàng **không còn dùng vào việc gì** → con số tăng mãi, mất giá trị, phần thưởng
nhiệm vụ / bảng kết quả không còn hấp dẫn.

### 1.2 Kim cương (Diamond)
| Nguồn VÀO | Giá trị |
|---|---|
| 14 thành tựu | tổng ≈ **1 495** kim cương |
| Cửa hàng DEMO | 20 / 50 / 100 / 200 |

| Chỗ TIÊU | Giá |
|---|---|
| Hồi đầy lượt (`TurnShopPopup`) | 20 |

**Kết luận:** chỉ 1 chỗ tiêu, mà chỗ tiêu đó hiếm khi cần (xem 1.3). Thành tựu cho ≈ 75 lần hồi lượt → kim cương **dư thừa**.

### 1.3 Lượt chơi (Turn)
- Tối đa 5, hồi 1 lượt / 10 phút, **thắng được hoàn lượt** (`RefundTurn`) → chỉ mất lượt khi thua.
- Người chơi khá gần như không bao giờ hết lượt → popup hết lượt (chỗ tiêu duy nhất của kim cương) ít xuất hiện.

### 1.4 Vật phẩm trong màn (DVD, Cassette, Micro, Drone, Cafe…)
- Chỉ dùng để làm đầy **thanh Fever** trong 1 lượt chơi (`ItemFeverBar`), **không được lưu** sau khi kết thúc màn.
- Trong khi cốt truyện Màn 1 chính là "thu hồi các món đồ âm nhạc" → đang bỏ phí một vòng lặp sưu tầm rất tự nhiên.

### 1.5 Sao
- Dùng làm điều kiện mở màn (≥ 1★ màn trước) + tính vàng lần đầu. **Sao 2–3 không mở khoá gì** ngoài vàng.

---

## 2. Tài nguyên asset (dung lượng & mức sử dụng)

| Nhóm | Hiện trạng | Đề xuất |
|---|---|---|
| Asset không dùng | **≈ 420 MB / 1 820 file** (xem `BaoCao_AssetThua.md`) | Xoá theo thư mục sau khi nộp; **hoặc tái sử dụng** (dòng dưới) |
| `Matthew Guz/Hits Effects FREE` (35 MB) | Phần lớn chưa dùng | Làm **hiệu ứng chạm bán trong cửa hàng** (E3) – có sẵn, không cần vẽ |
| `Knight vs Undead`, `Evil Wizard 2/3`, `Monsters Creatures Fantasy 2` | Phần lớn chưa dùng | Quái cho **Màn 5 / chế độ Vô tận** (E8) |
| Nhạc `MusicGame/Music` (67 MB) | Mỗi màn 1–2 bài | Mở khoá bài phụ bằng vàng/sao (E5) |
| Ảnh nhân vật (≈ 170 MB thô, không nén) | Giữ gốc theo quyết định 01/12 | Sau nộp: vẽ bản 1024 riêng cho mobile |
| `GoogleMobileAds` | Dùng **Test Ad ID** | Thay ID thật khi phát hành |
| `StreamingAssets` MIDI | Còn bài có bản quyền | Xoá trước khi phát hành |

---

## 3. Đã làm trong phiên này (code, không sửa scene)

| # | Tính năng | File | Vai trò kinh tế |
|---|---|---|---|
| T1 | **Mua 1 lượt bằng 300 vàng** – nút vàng cạnh nút "Hồi đầy – 20 kim cương" trong popup hết lượt; popup hiện cả số vàng + kim cương | `TurnShopPopup.cs` | **Chỗ tiêu vàng không giới hạn** đầu tiên của game |
| T2 | **Thưởng đăng nhập 7 ngày** – tự hiện 1 lần/ngày ở `SelectSong`; 200 → 300 → 5💎 → 500 → 600 → 800 → **30💎**; bỏ 1 ngày về ngày 1 | `DailyLoginReward.cs` (mới), `PlayerData.cs` (+ `loginReward`) | Giữ chân người chơi hằng ngày; nguồn kim cương đều, nhỏ |

- Cả hai tự tạo UI bằng `NeonUI` (giống `TurnShopPopup`), **không cần kéo thả**, không đổi luồng trừ/hoàn lượt.
- Save cũ không có `loginReward` → code tự tạo, không lỗi.
- Biên dịch `Assembly-CSharp` bằng dotnet: **0 lỗi**. **Chưa chạy thử trong Editor** (bố cục popup cần xem bằng mắt).

---

## 4. Đề xuất tiếp theo (xếp theo hiệu quả / công sức)

### 4.1 Chỗ tiêu dùng lại được (quan trọng nhất)
| # | Đề xuất | Tiêu gì | Gắn với code có sẵn | Công sức |
|---|---|---|---|---|
| E1 | **Booster trước trận** (chọn trong màn chọn màn, mất khi dùng): *Khiên combo* (1 lần trượt không đứt combo) 200 vàng · *Vàng ×2* 300 vàng · *Máu +1* 250 vàng | Vàng | `ComboSystem`, `EndGameBase.earnedCoin`, `PlayerHealth` | 4–6 giờ |
| E2 | **Hồi sinh khi hết máu** – tiếp tục từ chỗ chết: 10 kim cương **hoặc** xem quảng cáo (1 lần/màn) | Kim cương / Ads | `PlayerHealth`, `RewardedAdsManager.ShowRewarded` | 3–4 giờ |
| E3 | **Cửa hàng trang trí**: hiệu ứng chạm (dùng `Matthew Guz`), màu nốt, khung avatar – 1 000–3 000 vàng hoặc 50–150 kim cương | Vàng + KC | `TouchVFXController` | 4–6 giờ |
| E4 | **Nâng cấp nhân vật** (Lv 1→10, giá tăng dần 500 → 5 000): mỗi cấp +2% vàng nhận, cấp 5/10 mở nội tại (xem F1 trong `PhanTich_NangCap.md`) | Vàng (vô hạn) | `ListCharController`, `PlayerData` | 6–8 giờ |
| E6 | **×2 thưởng cuối màn bằng quảng cáo** – nút trên bảng kết quả | Ads | `ResultPanelUI`, `RewardedAdsManager` | 1–2 giờ |

### 4.2 Vòng lặp sưu tầm & mục tiêu dài hạn
| # | Đề xuất | Lý do |
|---|---|---|
| E5 | **Album "Mảnh âm nhạc"**: vật phẩm nhặt trong màn (DVD, Cassette, Micro…) được **lưu lại**; đủ bộ → mở khoá bài nhạc phụ / thưởng kim cương | Đúng cốt truyện "thu hồi đồ âm nhạc"; cho sao 2–3 và việc chơi lại có ý nghĩa |
| E7 | **Nhiệm vụ tuần + Sổ thành tích mùa** (30 bậc, đi bằng điểm nhiệm vụ) – nhánh miễn phí + nhánh trả phí | Mục tiêu dài 2–4 tuần; mô hình doanh thu chính của game mobile |
| E8 | **Chế độ Vô tận / Thử thách ngày** – tốc độ tăng dần, chung 1 đề cho mọi người, **bảng xếp hạng** (Unity Gaming Services Leaderboards) | Nội dung chơi mãi không cần làm màn mới; tận dụng quái chưa dùng |
| E9 | **Mở khoá sao**: mốc 6★ / 9★ / 12★ tổng → thưởng rương / nhân vật ẩn | Cho sao 2–3 giá trị thật |

### 4.3 Cân bằng lại
- **Kim cương thành tựu quá nhiều** (≈ 1 495): giảm còn ≈ 300–400 **sau khi** đã có E2/E3; nếu không có chỗ tiêu mới thì giữ nguyên.
- **Lượt chơi**: giữ hoàn lượt khi thắng (thân thiện), nhưng cân nhắc tối đa 5 → 3 khi có Booster/Hồi sinh để popup lượt có ý nghĩa.
- **Nhiệm vụ ngày**: 1 500 vàng/ngày là lớn so với chỗ tiêu → khi có E1/E4 thì giữ, nếu không thì giảm còn 200/300/500.

### 4.4 Thương mại hoá thật (sau khi nộp)
1. Thay `PurchasePanel` DEMO bằng **Unity IAP**: gói Khởi đầu (1 lần, giá rẻ), gói kim cương, **Bỏ quảng cáo**.
2. AdMob: thay Test Ad ID, thêm giới hạn số lần xem / ngày, chỉ dùng quảng cáo có thưởng (không ép xem).
3. Phân tích (Unity Analytics): đo tỉ lệ thắng mỗi màn, nơi người chơi bỏ cuộc, tỉ lệ dùng popup lượt → chỉnh giá.

---

## 5. Thứ tự khuyến nghị
1. **Trước nộp:** chơi thử T1, T2 trong Editor (xem bố cục), commit. Không thêm gì khác (đã qua code freeze 12:00).
2. **Báo cáo:** mục 1 (sơ đồ nguồn/tiêu) + mục 4 làm phần "Hướng phát triển – thiết kế kinh tế".
3. **Sau nộp:** E6 → E2 → E1 → E5 → E3/E4 → E8 → IAP thật.
