# Báo cáo asset không dùng trong bản build (CHỈ LIỆT KÊ – CHƯA XOÁ)

Tạo tự động 01/12/2026 bằng quét tham chiếu GUID từ các scene đang bật trong Build Settings,
thư mục Resources/StreamingAssets/Plugins/Editor, và ProjectSettings. Script .cs không tính.
**Cảnh báo:** asset chỉ được nạp bằng tên qua code (vd. `Resources.Load`, đường dẫn chuỗi) đã được giữ vì nằm trong Resources;
scene Tutorial đang tắt trong Build nên asset riêng của Tutorial xuất hiện ở đây. Kiểm tra lại trong Unity
(chuột phải asset → *Find References In Scene* / *Select Dependencies*) trước khi xoá. Nên xoá theo thư mục rồi build thử.

**Tổng: 1820 file, 420.7 MB** (dung lượng file nguồn trên đĩa, không phải dung lượng APK).

## Theo thư mục (≥ 1 MB)

| Thư mục | MB |
|---|---:|
| `Assets/MusicGame/Member/NTam` | 132.2 |
| `Assets/MusicGame/Prefabs/Member` | 65.5 |
| `Assets/MusicGame/Member/TTAM` | 44.4 |
| `Assets/Matthew Guz/Hits Effects FREE/Textures` | 22.5 |
| `Assets/Scenes/TTAM/vampire_lord_anim` | 16.6 |
| `Assets/Scenes/TTAM/celtic_cross_beat` | 14.4 |
| `Assets/MusicGame/Music/NTAM` | 12.3 |
| `Assets/Scenes/LONG/ManChoi` | 9.2 |
| `Assets/MusicGame/Music/TTAM` | 8.7 |
| `Assets/Scenes/LONG/StoryScene` | 7.5 |
| `Assets/Knight vs Undead/eps/Enemy2.eps` | 7.3 |
| `Assets/Matthew Guz/Hits Effects FREE/Materials` | 7.2 |
| `Assets/Knight vs Undead/eps/Hero1.eps` | 7.1 |
| `Assets/Knight vs Undead/eps/Hero2.eps` | 6.7 |
| `Assets/UI,UX/e.mp4` | 6.3 |
| `Assets/Matthew Guz/Hits Effects FREE/Prefab` | 6.2 |
| `Assets/MusicGame/Audio/Man1` | 5.5 |
| `Assets/Scenes/VIET/asset` | 4.0 |
| `Assets/Settings/Lit2DSceneTemplate.scenetemplate` | 3.9 |
| `Assets/Knight vs Undead/ai/Enemy2.ai` | 2.8 |
| `Assets/Knight vs Undead/ai/Hero2.ai` | 2.5 |
| `Assets/Knight vs Undead/png/hero2` | 2.5 |
| `Assets/Knight vs Undead/png/hero1` | 2.4 |
| `Assets/UI,UX/BGG.png` | 2.4 |
| `Assets/Knight vs Undead/ai/Hero1.ai` | 2.4 |
| `Assets/MusicGame/Art/Enemy` | 2.3 |
| `Assets/Knight vs Undead/png/enemy` | 2.0 |
| `Assets/UI,UX/LG.png` | 1.9 |
| `Assets/Scenes/TTAM/pumpkin_hitpoint` | 1.8 |
| `Assets/UI,UX/Biểu tượng tạm dừng neon pixel cyberpunk.png` | 1.3 |
| `Assets/UI,UX/Play.png` | 1.3 |
| `Assets/UI,UX/Options.png` | 1.2 |

## 60 file lớn nhất

| File | MB |
|---|---:|
| `Assets/MusicGame/Member/NTam/2D Game UI Kit/Sprite Source File/UI pack_Source.ai` | 36.10 |
| `Assets/Matthew Guz/Hits Effects FREE/Textures/1-Smoke.tiff` | 16.78 |
| `Assets/Knight vs Undead/eps/Enemy2.eps` | 7.31 |
| `Assets/Knight vs Undead/eps/Hero1.eps` | 7.15 |
| `Assets/MusicGame/Music/NTAM/alex-morgan-fantasy-adventure-quest-537478.mp3` | 6.69 |
| `Assets/Knight vs Undead/eps/Hero2.eps` | 6.69 |
| `Assets/UI,UX/e.mp4` | 6.27 |
| `Assets/Matthew Guz/Hits Effects FREE/Materials/Floor/Texture/Albedo.png` | 5.90 |
| `Assets/MusicGame/Music/NTAM/monume-adventure-577987.mp3` | 5.63 |
| `Assets/MusicGame/Music/TTAM/Baby Bash - Suga Suga (Rex Hooligan Bootleg) (Free Download) - RELEVANT DNB.mp3` | 5.31 |
| `Assets/MusicGame/Member/NTam/Asset/Items man2/blood_orb.png` | 5.08 |
| `Assets/MusicGame/Member/NTam/Asset/Items man2/ghost.png` | 4.07 |
| `Assets/MusicGame/Member/NTam/Asset/Items man2/cursed_skull.png` | 4.06 |
| `Assets/MusicGame/Member/NTam/Midi/Doraemon - Doraemon no Uta.mp3` | 3.99 |
| `Assets/Settings/Lit2DSceneTemplate.scenetemplate` | 3.94 |
| `Assets/MusicGame/Member/NTam/Midi/Detective Conan - Meitantei Conan Theme.mp3` | 3.53 |
| `Assets/MusicGame/Audio/Man1/Man1.2.mp3` | 3.40 |
| `Assets/MusicGame/Music/TTAM/apalonbeats-halloween-music-597071.mp3` | 3.35 |
| `Assets/MusicGame/Member/NTam/Midi/Midnight at Mystery Manor - Custom - 4 4 - G minor - 85BPM.mp3` | 3.28 |
| `Assets/MusicGame/Member/TTAM/Asset/BG/BG Cave/BG OVERVIEW.png` | 3.24 |
| `Assets/MusicGame/Member/NTam/Asset/BG/BG Cave/BG OVERVIEW.png` | 3.24 |
| `Assets/MusicGame/Member/NTam/Midi/Ghosts and Giggles - Custom - 4 4 - F  minor - 110BPM.mp3` | 3.17 |
| `Assets/MusicGame/Member/TTAM/Asset/BG/BG Tokyo/BG OVERVIEW.png` | 2.90 |
| `Assets/Knight vs Undead/ai/Enemy2.ai` | 2.77 |
| `Assets/MusicGame/Member/TTAM/Asset/BG/BG Cave/BG2.png` | 2.63 |
| `Assets/MusicGame/Member/NTam/Asset/BG/BG Cave/BG2.png` | 2.63 |
| `Assets/Scenes/TTAM/vampire_lord_anim/sheets/vampire_lord_die.png` | 2.59 |
| `Assets/Scenes/TTAM/vampire_lord_anim/sheets/vampire_lord_summon.png` | 2.53 |
| `Assets/Knight vs Undead/ai/Hero2.ai` | 2.48 |
| `Assets/MusicGame/Member/NTam/Asset/BG/BG Tokyo/Phố đêm pixel bên ánh trăng.png` | 2.47 |
| `Assets/UI,UX/BGG.png` | 2.44 |
| `Assets/Scenes/TTAM/vampire_lord_anim/sheets/vampire_lord_idle.png` | 2.44 |
| `Assets/MusicGame/Member/NTam/Asset/BG/BG Tokyo/Ga Tàu Cyberpunk Dưới Trăng Xanh.png` | 2.44 |
| `Assets/MusicGame/Member/NTam/Asset/BG/BG_Story_Man1.png` | 2.39 |
| `Assets/MusicGame/Member/NTam/Asset/BG/BG Tokyo/Ga Tàu Cyberpunk Dưới Trăng Hồng.png` | 2.38 |
| `Assets/Knight vs Undead/ai/Hero1.ai` | 2.38 |
| `Assets/MusicGame/Member/NTam/Asset/BG/BG_Story_Man1.2.png` | 2.36 |
| `Assets/MusicGame/Prefabs/Member/Long/Background/BG1.png` | 2.20 |
| `Assets/MusicGame/Member/NTam/Asset/BG/BG Tokyo/Thành phố cyberpunk bên sông ánh trăng.png` | 2.20 |
| `Assets/MusicGame/Member/NTam/2D Game UI Kit/Sprite Source File/UI pack_Source_1.ai` | 2.17 |
| `Assets/MusicGame/Member/TTAM/Asset/BG/BG Tokyo/BG1.png` | 2.09 |
| `Assets/MusicGame/Member/NTam/Asset/BG/BG Tokyo/BG1.png` | 2.09 |
| `Assets/MusicGame/Member/TTAM/Asset/anime-ki-blast-teal-sheet.png` | 2.09 |
| `Assets/Scenes/LONG/StoryScene/StoryBG/Man4/Trận chiến cuối trong hang động tím-5.png` | 2.05 |
| `Assets/MusicGame/Audio/Man1/Man1.1.mp3` | 2.02 |
| `Assets/MusicGame/Member/TTAM/Asset/others/75c60a74-2f09-4220-9b9e-3a9351d0bec5.png` | 1.96 |
| `Assets/MusicGame/Member/NTam/Asset/others/75c60a74-2f09-4220-9b9e-3a9351d0bec5.png` | 1.96 |
| `Assets/MusicGame/Member/TTAM/Asset/GlowLine.png` | 1.90 |
| `Assets/UI,UX/LG.png` | 1.89 |
| `Assets/MusicGame/Member/TTAM/Asset/BG/BG hoanghon/BG OVERVIEW.png` | 1.87 |
| `Assets/MusicGame/Member/NTam/Asset/BG/BG hoanghon/BG OVERVIEW.png` | 1.87 |
| `Assets/MusicGame/Member/TTAM/Asset/BG/BG Tokyo/BG3.png` | 1.78 |
| `Assets/MusicGame/Member/NTam/Asset/BG/BG Tokyo/BG3.png` | 1.78 |
| `Assets/Scenes/TTAM/celtic_cross_beat/gif/celtic_cross_gold_120bpm.gif` | 1.75 |
| `Assets/Scenes/TTAM/celtic_cross_beat/gif/celtic_cross_cyan_120bpm.gif` | 1.75 |
| `Assets/MusicGame/Prefabs/Member/Long/UIPack/New/Vòng quay neon tím hồng вось ô.png` | 1.68 |
| `Assets/Scenes/LONG/ManChoi/Tile_Man4_Man5/Gigadeon.png` | 1.60 |
| `Assets/MusicGame/Member/TTAM/Asset/others/Background.png` | 1.58 |
| `Assets/MusicGame/Member/NTam/Asset/others/Background.png` | 1.58 |
| `Assets/MusicGame/Prefabs/Member/Long/UIPack/Old/UIPack2.png` | 1.56 |

## Ghi chú bản quyền
- `Music/TTAM/Baby Bash - Suga Suga ...mp3` và `Pháo - 2 Phút Hơn (KAIZ Remix)...mp3` là nhạc thương mại có bản quyền → nên xoá đầu tiên (xem `Docs/Credits.md`).
- Tổng thực tế đo được là ~420 MB (ước tính trước đây ~395 MB) vì có thêm vài file mới không dùng.
