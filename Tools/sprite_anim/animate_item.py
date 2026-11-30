"""Tạo animation cho vật phẩm / quái bay của BeatRun từ 1 hình gốc (vẽ bằng AI hoặc tay).

Cùng kỹ thuật với Assets/Scenes/TTAM/vampire_lord_anim/animate.py: hình gốc giữ nguyên nét,
chuyển động đến từ trường biến dạng mượt (cánh vỗ, thân nhún) + hiệu ứng vẽ thêm (quầng sáng, giọt, vòng vỡ).

Xuất 3 animation, mỗi animation = các frame PNG + 1 dải ngang + 1 GIF xem trước:
    fly    : bay lặp lại (mặc định 8 frame, 12 fps)
    burst  : vỡ khi bị đánh trúng (6 frame)
    appear : hiện ra (4 frame)

Cách dùng (chạy từ thư mục gốc dự án):
    python Tools/sprite_anim/animate_item.py <hinh_goc.png> --name blood_bat --mode bat
    python Tools/sprite_anim/animate_item.py orb.png --name blood_orb --mode orb --size 128

    --mode bat   : 2 cánh trái/phải vỗ lên xuống (dơi, chim, quái có cánh)
    --mode orb   : đập nhịp + xoay nhẹ (quả cầu, đầu lâu, ngọn lửa)
    --mode float : nhún + nghiêng nhẹ (vật thể bất kỳ)
Hình gốc: nền trong suốt, hoặc nền xanh lá #00FF00 (script tự tách nền). Nên nhìn ngang, hướng sang PHẢI.
Kết quả mặc định: Assets/MusicGame/Art/Enemy/Man2/<name>/
"""
import argparse, math, os, random
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as ndi

ap = argparse.ArgumentParser()
ap.add_argument("src")
ap.add_argument("--name", default="item")
ap.add_argument("--mode", choices=["bat", "orb", "float"], default="bat")
ap.add_argument("--size", type=int, default=128, help="cạnh mỗi frame (px)")
ap.add_argument("--fill", type=float, default=0.72, help="vật phẩm chiếm bao nhiêu phần khung")
ap.add_argument("--fly-frames", type=int, default=8)
ap.add_argument("--fps", type=int, default=12)
ap.add_argument("--glow", default="255,40,60", help="màu quầng sáng R,G,B (rỗng = tắt)")
ap.add_argument("--pixel", action="store_true", help="thu nhỏ kiểu pixel (nearest) thay vì mượt")
ap.add_argument("--wings", choices=["both", "left", "right"], default="both", help="bat: cánh nằm ở đâu (left = 1 cánh dang sang trái, đầu bên phải)")
ap.add_argument("--pivot", type=float, default=0.5, help="bat 1 cánh: vai ở bao nhiêu phần chiều ngang (0 = mép trái)")
ap.add_argument("--out", default=None)
args = ap.parse_args()

S = args.size
SS = 3                       # vẽ ở độ phân giải gấp 3 rồi thu nhỏ: mép mượt, không răng cưa
C = S * SS
OUT = args.out or os.path.join("Assets", "MusicGame", "Art", "Enemy", "Man2", args.name)
os.makedirs(OUT, exist_ok=True)
GLOW = tuple(int(v) for v in args.glow.split(",")) if args.glow else None
random.seed(7)

# ---------------------------------------------------------------- đọc + tách nền + căn giữa
src = Image.open(args.src).convert("RGBA")
a = np.array(src).astype(np.float32) / 255.0
if a[..., 3].min() > 0.99:                       # không có nền trong suốt -> tách nền
    corners = np.array([a[0, 0, :3], a[0, -1, :3], a[-1, 0, :3], a[-1, -1, :3]])
    bg = np.median(corners, axis=0)
    mx, mn = a[..., :3].max(axis=2), a[..., :3].min(axis=2)
    sat = (mx - mn) / np.maximum(mx, 1e-4)
    if (bg.max() - bg.min()) < 0.12:
        # Nền xám / nền caro giả (AI hay vẽ ô caro thay vì trong suốt) + logo xám: giữ vùng đậm màu
        alpha = np.clip((sat - 0.22) / 0.14, 0, 1)
    else:
        d = np.linalg.norm(a[..., :3] - bg, axis=2)
        alpha = np.clip((d - 0.12) / 0.18, 0, 1)
        if bg[1] > 0.6 and bg[0] < 0.4 and bg[2] < 0.4:   # nền xanh lá (kể cả caro xanh sáng/tối)
            g = a[..., 1]; m = np.maximum(a[..., 0], a[..., 2])
            alpha = np.minimum(alpha, np.clip((0.16 - (g - m)) / 0.1, 0, 1))   # xanh trội -> nền
            a[..., 1] = np.where(g > m, m + (g - m) * 0.2, g)                 # khử viền xanh
    # Chỉ giữ khối liền lớn nhất (bỏ đốm nền, logo), lấp lỗ bên trong
    solid = alpha > 0.5
    lab, n = ndi.label(solid)
    if n > 1:
        # giữ khối lớn nhất + các mảnh đáng kể (giọt, tia lửa bay quanh), bỏ đốm nhiễu / logo
        sizes = np.array(ndi.sum(solid, lab, range(1, n + 1)))
        keep = np.nonzero(sizes >= max(40, sizes.max() * 0.004))[0] + 1
        solid = np.isin(lab, keep)
    solid = ndi.binary_fill_holes(solid)
    alpha = np.where(solid, np.maximum(alpha, ndi.binary_erosion(solid, iterations=2).astype(np.float32)), 0)
    a[..., 3] = ndi.gaussian_filter(alpha, 0.6) * solid
src = Image.fromarray((a * 255).astype(np.uint8))
bbox = src.getbbox()
if bbox is None:
    raise SystemExit("Hình gốc trống hoàn toàn (không tìm thấy vật thể).")
src = src.crop(bbox)

box = int(C * args.fill)
k = box / max(src.size)
src = src.resize((max(1, round(src.width * k)), max(1, round(src.height * k))),
                 Image.NEAREST if args.pixel else Image.LANCZOS)
base = Image.new("RGBA", (C, C), (0, 0, 0, 0))
OX, OY = (C - src.width) // 2, (C - src.height) // 2
base.paste(src, (OX, OY), src)

A = np.array(base).astype(np.float32) / 255.0
PRE = A.copy(); PRE[..., :3] *= PRE[..., 3:4]
yy, xx = np.mgrid[0:C, 0:C].astype(np.float32)
CX, CY = C / 2, C / 2
HW = src.width / 2

# Trọng số cánh: 0 ở thân giữa, tăng dần ra đầu cánh (trái + phải)
core = HW * 0.28
if args.wings == "both":
    W_WING = np.clip((np.abs(xx - CX) - core) / max(1.0, HW - core), 0, 1) ** 1.3
else:
    # 1 cánh: vai ở pivot, đầu cánh ở mép trái (hoặc phải); thân + đầu đứng yên
    left, right = OX, OX + src.width
    px = left + args.pivot * src.width
    if args.wings == "left":
        W_WING = np.clip((px - xx) / max(1.0, px - left), 0, 1) ** 1.2
    else:
        W_WING = np.clip((xx - px) / max(1.0, right - px), 0, 1) ** 1.2
    W_WING = W_WING * (yy < OY + src.height * 0.75)   # phần dưới (giọt máu) không vỗ
W_WING = ndi.gaussian_filter(W_WING, C / 60)


def warp(dx, dy, rot=0.0, scale=1.0, shift=(0.0, 0.0)):
    """Ánh xạ ngược: (dx,dy) = mỗi điểm ảnh ra đã dịch bao nhiêu."""
    sx = xx - dx - shift[0]
    sy = yy - dy - shift[1]
    if rot or scale != 1.0:
        c, s = math.cos(-rot), math.sin(-rot)
        rx, ry = (sx - CX) / scale, (sy - CY) / scale
        sx = CX + rx * c - ry * s
        sy = CY + rx * s + ry * c
    out = np.empty_like(PRE)
    for ch in range(4):
        out[..., ch] = ndi.map_coordinates(PRE[..., ch], [sy, sx], order=1, mode="constant", cval=0.0)
    al = out[..., 3:4]
    rgb = np.where(al > 1e-4, out[..., :3] / np.maximum(al, 1e-4), 0)
    return np.dstack([rgb, al])


def img(arr):
    return Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8))


def comp(*layers):
    out = Image.new("RGBA", (C, C), (0, 0, 0, 0))
    for l in layers:
        if l is not None:
            out = Image.alpha_composite(out, l)
    return out


def glow_of(sprite, strength=1.0, blur=None):
    """Quầng sáng theo đúng hình dáng vật phẩm."""
    if GLOW is None or strength <= 0:
        return None
    al = np.array(sprite)[..., 3].astype(np.float32) / 255.0
    al = ndi.gaussian_filter(ndi.grey_dilation(al, size=(5, 5)), blur or C / 22)
    lay = np.zeros((C, C, 4), np.float32)
    lay[..., :3] = np.array(GLOW) / 255.0
    lay[..., 3] = np.clip(al * 0.85 * strength, 0, 1)
    return img(lay)


def tint(sprite, color, k):
    arr = np.array(sprite).astype(np.float32) / 255.0
    arr[..., :3] = arr[..., :3] * (1 - k) + np.array(color) / 255.0 * k
    return img(arr)


def fade(sprite, k):
    arr = np.array(sprite).astype(np.float32) / 255.0
    arr[..., 3] *= k
    return img(arr)


def sample_colors(n):
    """Lấy màu từ chính vật phẩm cho giọt / mảnh vỡ."""
    arr = np.array(base)
    ys, xs = np.nonzero(arr[..., 3] > 200)
    if len(xs) == 0:
        return [(255, 60, 80)] * n
    idx = np.random.default_rng(3).choice(len(xs), n)
    return [tuple(int(v) for v in arr[ys[i], xs[i], :3]) for i in idx]


def finish(im):
    return im.resize((S, S), Image.NEAREST if args.pixel else Image.LANCZOS)


# ---------------------------------------------------------------- animation
TRAIL_COL = sample_colors(24)


def trail_layer(t):
    """Giọt nhỏ trôi về phía sau (bên trái) rồi mờ dần."""
    lay = Image.new("RGBA", (C, C), (0, 0, 0, 0))
    d = ImageDraw.Draw(lay)
    for i in range(6):
        p = (t + i / 6) % 1.0
        x = CX - HW * 0.55 - p * C * 0.28
        y = CY + math.sin((i * 1.7 + p * 6)) * C * 0.05 + p * C * 0.04
        r = C * 0.035 * (1 - p) + 1
        col = TRAIL_COL[i % len(TRAIL_COL)]
        d.ellipse((x - r, y - r, x + r, y + r), fill=col + (int(230 * (1 - p)),))
    return lay


def fly():
    n = args.fly_frames
    frames = []
    for i in range(n):
        ph = 2 * math.pi * i / n
        if args.mode == "bat":
            flap = math.sin(ph)
            dy = -flap * C * 0.13 * W_WING                                  # đầu cánh lên / xuống
            dx = -(xx - CX) * 0.10 * W_WING * (0.5 - 0.5 * math.cos(ph))   # cánh khép lại khi vỗ xuống
            spr = img(warp(dx, dy, shift=(0, -math.sin(ph + 0.8) * C * 0.02)))
        elif args.mode == "orb":
            sc = 1 + 0.05 * math.sin(ph)
            spr = img(warp(0, 0, rot=0.06 * math.sin(ph), scale=sc, shift=(0, math.sin(ph) * C * 0.015)))
        else:
            spr = img(warp(0, 0, rot=0.08 * math.sin(ph), shift=(0, math.sin(ph) * C * 0.03)))
        g = glow_of(spr, 0.75 + 0.25 * math.sin(ph))
        frames.append(finish(comp(trail_layer(i / n), g, spr)))
    return frames


def burst():
    spr0 = img(warp(0, 0))
    cols = sample_colors(18)
    drops = [(random.uniform(0, 2 * math.pi), random.uniform(0.25, 0.48) * C, random.uniform(0.03, 0.055) * C, cols[i])
             for i in range(18)]
    frames = []
    n = 6
    for i in range(n):
        p = i / (n - 1)
        layers = []
        if i == 0:                                                   # chớp trắng
            spr = tint(img(warp(0, 0, scale=1.08)), (255, 255, 255), 0.75)
            layers += [glow_of(spr, 1.4), spr]
        else:
            spr = fade(img(warp(0, 0, scale=1.0 + 0.35 * p)), max(0.0, 1 - p * 1.6))
            ring = Image.new("RGBA", (C, C), (0, 0, 0, 0))
            rr = C * (0.18 + 0.32 * p)
            ImageDraw.Draw(ring).ellipse((CX - rr, CY - rr, CX + rr, CY + rr),
                                         outline=(255, 210, 220, int(255 * (1 - p))), width=max(2, int(C * 0.025 * (1 - p)) + 1))
            dl = Image.new("RGBA", (C, C), (0, 0, 0, 0))
            dd = ImageDraw.Draw(dl)
            for ang, dist, r, col in drops:
                x = CX + math.cos(ang) * dist * p
                y = CY + math.sin(ang) * dist * p + C * 0.18 * p * p      # rơi xuống
                rad = r * (1 - 0.6 * p)
                dd.ellipse((x - rad, y - rad, x + rad, y + rad), fill=col + (int(255 * (1 - p ** 1.5)),))
            layers += [glow_of(spr, 1 - p), ring.filter(ImageFilter.GaussianBlur(C / 200)), spr, dl]
        frames.append(finish(comp(*layers)))
    return frames


def appear():
    frames = []
    for i, (sc, al) in enumerate([(0.35, 0.3), (0.75, 0.7), (1.08, 1.0), (1.0, 1.0)]):
        spr = fade(img(warp(0, 0, scale=sc)), al)
        if i < 2:
            spr = tint(spr, GLOW or (255, 255, 255), 0.5 - i * 0.2)
        frames.append(finish(comp(glow_of(spr, 1.3 - i * 0.2), spr)))
    return frames


def save(anim, frames, fps, loop):
    d = os.path.join(OUT, anim)
    os.makedirs(d, exist_ok=True)
    for i, f in enumerate(frames):
        f.save(os.path.join(d, f"{args.name}_{anim}_{i:02d}.png"))
    strip = Image.new("RGBA", (S * len(frames), S), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        strip.paste(f, (i * S, 0))
    strip.save(os.path.join(OUT, f"{args.name}_{anim}.png"))
    # GIF xem trước trên nền tối (GIF không giữ được bán trong suốt)
    prev = [Image.alpha_composite(Image.new("RGBA", (S, S), (30, 24, 44, 255)), f).convert("P", palette=Image.ADAPTIVE) for f in frames]
    prev[0].save(os.path.join(OUT, f"_preview_{anim}.gif"), save_all=True, append_images=prev[1:],
                 duration=int(1000 / fps), loop=0 if loop else 1, disposal=2)
    return strip


strips = [save("fly", fly(), args.fps, True), save("burst", burst(), 15, False), save("appear", appear(), 15, False)]

# Ảnh tổng quan để xem nhanh cả 3 animation
w = max(s.width for s in strips)
ov = Image.new("RGBA", (w, S * 3), (30, 24, 44, 255))
for i, s in enumerate(strips):
    ov.alpha_composite(s, (0, i * S))
ov.save(os.path.join(OUT, "_overview.png"))
print("Đã xuất vào", OUT)
