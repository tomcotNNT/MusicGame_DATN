# Hướng dẫn tìm VFX: (1) Đòn trúng boss · (2) Hạ boss

## 0. Yêu cầu chung cho mọi file tải về
| Mục | Yêu cầu |
|---|---|
| Định dạng | **PNG sprite sheet** (các khung xếp thành 1 hàng hoặc lưới) hoặc **thư mục PNG từng khung**. Không lấy GIF/MP4 |
| Nền | **Trong suốt** (xem trước thấy ô caro xám-trắng). Tránh nền đen/xanh lá |
| Kích thước khung | 32×32 đến 128×128 px (pixel art). Nổ lớn có thể tới 192 px |
| Số khung | Tia lửa: **4–8 khung** · Nổ: **8–16 khung** |
| Phong cách | Pixel art, nét rõ, ít khử răng cưa – hợp với nhân vật/boss hiện tại |
| Màu | Ưu tiên **bản trắng/xám sáng** (tôi nhuộm màu theo màn/nhân vật được). Bản có màu sẵn vẫn dùng được |
| Giấy phép | **CC0**, hoặc "free for commercial/personal use", "credit appreciated". Tránh "personal use only" nếu không rõ, tránh mọi file "ripped from…" |
| Ghi lại | Link trang tải + tên tác giả + tên giấy phép → gửi kèm để ghi `Docs/Credits.md` |

Nơi tìm: **itch.io** (`itch.io/game-assets/free/tag-pixel-art/tag-vfx`), **OpenGameArt.org** (lọc License: CC0),
**pixelfx.io** (đọc trang License trước), **CraftPix.net** mục Freebies (đọc license).

---

## 1. ĐÒN TRÚNG BOSS (hit spark / impact)

### Dùng lúc nào
- **Mỗi lần đánh trúng nốt** → hiện tại boss ở vị trí boss (lệch ngẫu nhiên một chút), chạy 1 lần ~0.25–0.35 s.
- **Perfect**: bản to/sáng hơn (hoặc 2 tia chồng nhau) · **Great**: bản nhỏ.
- **Chiêu kết mỗi 10 combo** (nhân vật ra Special): dùng bản **impact lớn** (vòng sóng xung kích).
- Tần suất cao (1–2 lần/giây) → phải **ngắn, gọn**, không che boss quá lâu.

### Hình dạng cần tìm
- **Tia lửa nổ hình sao 4–8 cánh** bung ra từ một điểm, có **vòng tròn trắng loé** ở giữa, tắt nhanh.
- Hoặc **vệt chém chéo** (slash) + vài mảnh nhỏ văng ra.
- Bản lớn cho chiêu kết: **vòng sóng xung kích** (shockwave ring) lan ra rồi mờ.

### Từ khóa (tiếng Anh)
- Chung: `pixel hit spark`, `pixel hit effect`, `pixel impact effect`, `hit flash sprite sheet`, `impact vfx pixel art`,
  `punch impact pixel`, `slash impact pixel`, `star burst pixel`, `spark burst sprite sheet`
- Bản lớn: `pixel shockwave`, `shockwave ring sprite sheet`, `impact ring pixel`, `pixel power hit`

### Biến thể theo màn (nếu muốn khớp truyện – không bắt buộc)
| Màn | Boss | Hình gợi ý | Từ khóa thêm |
|---|---|---|---|
| 1 Melodia | Maestro Vargo (bóng đen) | Tia lửa **điện neon** / sóng âm | `electric hit pixel`, `lightning impact pixel`, `sound wave pixel` |
| 2 Nhà thờ | Phù thủy trùm mũ | Mảnh **ma thuật tím** vỡ | `magic hit pixel`, `arcane impact pixel`, `dark magic burst pixel` |
| 3 Đáy biển | Tàu ngầm | **Tia lửa kim loại** + bong bóng | `metal sparks pixel`, `bullet impact pixel`, `water splash pixel` |
| 4 Hang động | Mother Maw | **Mảnh pha lê / năng lượng** vỡ | `crystal hit pixel`, `energy impact pixel`, `shard burst pixel` |

→ Nếu chỉ tìm được **1 bộ trắng chung** là đủ: tôi nhuộm màu theo màn (vàng-neon / tím / xanh nước / tím-pha lê).

---

## 2. HẠ BOSS (boss defeat / big explosion)

### Hiện trạng – màn nào thật sự cần
| Màn | Đang có | Cần thêm? |
|---|---|---|
| 1 | Boss ngã + **hồn bay lên**, rung màn | **Cần** – thêm cú nổ lớn trước khi hồn bay lên |
| 2 | Phù thủy tan/biến mất | **Cần** – thêm nổ ma thuật |
| 3 | Tàu ngầm **đã có** chuỗi nổ (`explosionFrames`) | Không bắt buộc |
| 4 | Mother Maw **đã có** đá vụn (`rubbleVfx`) | Tuỳ chọn – thêm vụ nổ năng lượng |

### Dùng lúc nào
- **Ngay khi máu boss về 0**: 1 vụ nổ lớn ở giữa thân boss (~0.8–1.2 s), cùng lúc rung màn mạnh + loé trắng màn hình.
- Có thể nổ **2–3 lần liên tiếp** lệch vị trí (cách nhau 0.15 s) cho đã mắt.
- Sau đó mới tới hồn bay lên (Màn 1) → nhạc nhỏ dần → bảng kết quả (đã có sẵn, 4 s).

### Hình dạng cần tìm
- **Vụ nổ tròn lớn**: loé trắng → quả cầu lửa/năng lượng phồng to → khói tan, có **vòng sóng** lan ra.
- Hoặc **cột sáng** bắn lên trời (hợp Màn 1 "âm thanh được giải phóng", Màn 2 "nghi thức bị phá").

### Từ khóa
- Chung: `pixel explosion`, `pixel explosion large`, `big explosion sprite sheet`, `boss explosion pixel`,
  `pixel death explosion`, `pixel blast`, `explosion 8-bit sprite sheet`, `pixel shockwave explosion`
- Cột sáng / phép: `light pillar pixel`, `magic pillar pixel`, `holy light beam pixel`, `energy burst pixel`

### Theo màn
| Màn | Hình gợi ý | Từ khóa thêm |
|---|---|---|
| 1 | Nổ **neon / điện** + cột sáng nốt nhạc | `neon explosion pixel`, `electric explosion pixel`, `light pillar pixel` |
| 2 | Nổ **ma thuật tím**, vòng phù chú vỡ | `magic explosion pixel`, `dark magic explosion`, `magic circle break pixel` |
| 4 | Nổ **năng lượng tím** + mảnh pha lê | `energy explosion pixel`, `void explosion pixel`, `crystal shatter pixel` |

---

## 3. Gợi ý nhanh trên trang pixelfx.io (đang mở)
Mục **Arcane magic** có sẵn: *Mana burst*, *Magic circle cast*, *Rune circle*, *Blink out*, *Star fall* –
hợp cho **Màn 2** (đòn trúng = *Mana burst*, hạ boss = *Magic circle cast* hoặc *Blink out*).
Hãy tìm thêm mục **Impact / Hit / Explosion** trên cùng trang. **Trước khi tải: mở trang License/FAQ của pixelfx.io**,
chụp lại điều khoản và gửi cùng file.

---

## 4. Nếu không tìm được file phù hợp: tự tạo bằng Gemini (như vật phẩm Màn 2)
Prompt mẫu (tiếng Anh cho kết quả ổn định hơn):
> *"Pixel art sprite sheet of a hit spark impact effect, 6 frames in a single horizontal row, each frame 64x64,
> white and light yellow sparks bursting from the center with a bright flash, transparent background,
> clean pixel art, no anti-aliasing, game VFX."*
>
> *"Pixel art sprite sheet of a large explosion, 10 frames in one row, each frame 128x128, white flash then
> purple energy fireball expanding with a shockwave ring, then smoke fading, transparent background, 16-bit style."*

Ảnh Gemini thường không đều khung / nền không trong suốt → gửi tôi, tôi tách nền và chia khung bằng
`Tools/sprite_anim` (như đã làm với dơi, đầu lâu, hồn ma Màn 2).

---

## 5. Gửi cho Claude
Chép file vào ví dụ `Assets/MusicGame/Art/VFX/<ten_hieu_ung>/` (hoặc để ở Downloads và báo đường dẫn) + link nguồn
+ giấy phép. Tôi sẽ: cắt khung → tạo animation → gắn vào lúc boss trúng đòn / hạ boss cho cả 4 màn → ghi Credits.
