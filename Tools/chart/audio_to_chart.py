"""Audio To Chart (bản Python, chạy ngoài Unity) - cùng thuật toán với Assets/MusicGame/Editor/AudioToChartTool.cs.

Tạo chart .mid từ file nhạc: tiếng trầm (kick) -> làn trái (nốt 36), tiếng cao (snare) -> làn phải (nốt 38),
kênh trống (kênh 10). MidiReader chế độ Drums (Map Drums By Type) đọc được ngay.

Cách dùng (từ thư mục gốc dự án):
    python Tools/chart/audio_to_chart.py Assets/MusicGame/Music/TTAM/Man3.wav --name Man4 --density 2.2 \
        --min-gap 0.3 --min-gap-lane 0.35
Kết quả: Assets/StreamingAssets/MIDI/<name>_auto.mid
Cần: numpy, miniaudio (pip install --user numpy miniaudio)
"""
import argparse, os, struct, sys
sys.stdout.reconfigure(encoding="utf-8")
import numpy as np
import miniaudio

ap = argparse.ArgumentParser()
ap.add_argument("audio")
ap.add_argument("--name", required=True)
ap.add_argument("--density", type=float, default=1.9, help="nốt / giây")
ap.add_argument("--min-gap", type=float, default=0.15, help="giây giữa 2 nốt bất kỳ (trừ hợp âm)")
ap.add_argument("--min-gap-lane", type=float, default=0.15, help="giây giữa 2 nốt cùng làn")
ap.add_argument("--latency", type=float, default=10.0, help="bù khâu phân tích (ms); -60 cũ làm nốt sớm 70 ms")
ap.add_argument("--bpm", type=float, default=0.0, help="0 = tự dò")
ap.add_argument("--subdivision", type=int, default=2)
ap.add_argument("--no-chords", action="store_true")
ap.add_argument("--out", default=None)
args = ap.parse_args()

BPM_MIN, BPM_MAX = 80.0, 180.0
MIN_STRENGTH, CHORD_RATIO, MAX_LANE_SHARE, MIN_SECTION_SHARE, MIN_START = 0.18, 0.85, 0.62, 0.5, 1.6

# ---------------------------------------------------------------- đọc nhạc -> mono
snd = miniaudio.decode_file(args.audio, output_format=miniaudio.SampleFormat.FLOAT32)
raw = np.frombuffer(snd.samples, dtype=np.float32).reshape(-1, snd.nchannels)
mono = raw.mean(axis=1)
sr = snd.sample_rate
duration = len(mono) / sr

# ---------------------------------------------------------------- điểm nhấn theo dải (N=2048, hop 10 ms)
N = 2048
hop = max(1, sr // 100)
frames = max(1, (len(mono) - N) // hop)
win = 0.5 - 0.5 * np.cos(2 * np.pi * np.arange(N) / (N - 1))
bin_hz = sr / N
lowA, lowB = max(1, round(35 / bin_hz)), round(160 / bin_hz)
highA, highB = round(1500 / bin_hz), min(N // 2 - 1, round(9000 / bin_hz))
fps = sr / hop
time_shift = N * 0.5 / sr

idx = np.arange(frames)[:, None] * hop + np.arange(N)[None, :]
low = np.zeros(frames, np.float32); high = np.zeros(frames, np.float32); full = np.zeros(frames, np.float32)
prev = np.zeros(highB + 1, np.float32)
CH = 512
for s in range(0, frames, CH):
    blk = mono[idx[s:s + CH]] * win
    mag = np.log1p(1000.0 * np.abs(np.fft.rfft(blk, axis=1))[:, :highB + 1]).astype(np.float32)
    mag[:, 0] = 0
    d = np.diff(np.vstack([prev[None, :], mag]), axis=0)
    prev = mag[-1]
    d = np.maximum(d, 0)
    full[s:s + CH] = d[:, 1:].sum(axis=1)
    low[s:s + CH] = d[:, lowA:lowB + 1].sum(axis=1)
    high[s:s + CH] = d[:, highA:].sum(axis=1)


def normalize(x):
    w = max(1, round(0.5 * fps))
    c = np.concatenate([[0.0], np.cumsum(x, dtype=np.float64)])
    i = np.arange(len(x)); a = np.maximum(0, i - w); b = np.minimum(len(x), i + w + 1)
    y = np.maximum(0, x - (c[b] - c[a]) / (b - a))
    pos = np.sort(y[y > 0])
    p98 = pos[int(len(pos) * 0.98)] if len(pos) else 1.0
    return np.minimum(1.5, y / (p98 if p98 > 0 else 1.0)).astype(np.float32)


low, high, allx = normalize(low), normalize(high), normalize(full)


def sample(x, f):
    f = np.asarray(f, np.float64); i = f.astype(int); fr = f - i
    ok = (i >= 0) & (i + 1 < len(x))
    out = np.zeros_like(f); out[ok] = x[i[ok]] * (1 - fr[ok]) + x[i[ok] + 1] * fr[ok]
    return out


def peak_near(x, f, r=2):
    c = int(round(f)); a, b = max(0, c - r), min(len(x) - 1, c + r)
    return float(x[a:b + 1].max()) if b >= a else 0.0


# ---------------------------------------------------------------- BPM + phách đầu
def beat_mean(bpm):
    period = fps * 60 / bpm; best = 0.0
    for ph in np.arange(0, period, 1.0):
        ts = np.arange(ph, len(allx), period)
        vals = [peak_near(allx, t, 1) for t in ts]
        best = max(best, float(np.mean(vals)) if vals else 0.0)
    return best


def best_phase(bpm):
    period = fps * 60 / bpm; best, phase = -1.0, 0.0
    for ph in np.arange(0, period, 0.5):
        ts = np.arange(ph, len(allx), period)
        s = sample(allx, ts).sum() + 0.5 * sample(allx, ts + period * 0.5).sum()
        if s > best: best, phase = s, ph / fps + time_shift
    return best, phase


def refine(around):
    best, bb, bp = -1, around, 0
    for bpm in np.arange(around - 1.5, around + 1.5001, 0.02):
        s, ph = best_phase(bpm)
        if s > best: best, bb, bp = s, bpm, ph
    return bb, bp


if args.bpm > 0:
    bpm = args.bpm; _, phase = best_phase(bpm)
else:
    auto = []
    for b in np.arange(BPM_MIN, BPM_MAX + 0.001, 0.5):
        lag = fps * 60 / b
        i = np.arange(0, int(len(allx) - lag * 4), 2)
        sc = (allx[i] * (sample(allx, i + lag) + 0.5 * sample(allx, i + 2 * lag) + 0.5 * sample(allx, i + 4 * lag))).mean() if len(i) else 0
        auto.append((b, sc))
    peaks = [auto[k][0] for k in range(1, len(auto) - 1) if auto[k][1] >= auto[k - 1][1] and auto[k][1] >= auto[k + 1][1]]
    peaks = sorted(peaks, key=lambda b: -dict(auto)[b])[:4]
    cands = []
    for p in peaks:
        for r in (1, 2, 0.5, 1.5, 2 / 3, 4 / 3, 0.75):
            b = p * r
            if BPM_MIN - 0.01 <= b <= BPM_MAX + 0.01 and all(abs(c - b) >= 1 for c in cands): cands.append(b)
    mean = allx.mean()
    scored = sorted(((b, beat_mean(b) / max(1e-4, mean)) for b in cands), key=lambda x: -x[1])
    top = scored[0]
    for c in scored:
        if c[0] > top[0] and c[1] >= scored[0][1] * 0.92: top = c
    bpm, phase = refine(top[0])

# ---------------------------------------------------------------- tạo nốt
step = 60 / bpm / max(1, args.subdivision)
cands = []
k = 0; t = phase
while t < duration - 0.2:
    fr = (t - time_shift) * fps
    lo, hi = peak_near(low, fr), peak_near(high, fr)
    on = 1.15 if k % max(1, args.subdivision) == 0 else 1.0
    lo *= on; hi *= on; strong = max(lo, hi)
    if strong >= MIN_STRENGTH:
        if not args.no_chords and min(lo, hi) >= CHORD_RATIO * strong and min(lo, hi) >= 0.5:
            cands += [(t, 0, lo), (t, 1, hi)]
        else:
            cands.append((t, 0 if lo >= hi else 1, strong))
    k += 1; t = phase + k * step

first = min(c[0] for c in cands); last = max(c[0] for c in cands)
target = round(args.density * max(1.0, last - first))
picked = []


def fits(c):
    for p in picked:
        dt = abs(p[0] - c[0])
        if p[1] == c[1] and dt < args.min_gap_lane: return False
        if dt > 0.001 and dt < args.min_gap: return False
    return True


quota = max(1, round(args.density * 4 * MIN_SECTION_SHARE))
groups = {}
for c in cands: groups.setdefault(int(c[0] / 4), []).append(c)
for g in groups.values():
    taken = 0
    for c in sorted(g, key=lambda x: -x[2]):
        if taken >= quota or len(picked) >= target: break
        if fits(c): picked.append(c); taken += 1
chosen = set(picked)
for c in sorted(cands, key=lambda x: -x[2]):
    if len(picked) >= target: break
    if c not in chosen and fits(c): picked.append(c)

lat = args.latency / 1000
picked = [(max(0.0, t + lat), l, s) for t, l, s in picked]
picked = sorted([p for p in picked if p[0] >= MIN_START], key=lambda x: (x[0], x[1]))

# cân bằng 2 làn
for _ in range(2):
    left = sum(1 for p in picked if p[1] == 0)
    more = 0 if left > len(picked) - left else 1
    excess = max(left, len(picked) - left) - round(len(picked) * MAX_LANE_SHARE)
    if excess <= 0: break
    other = high if more == 0 else low
    def partner(i): return any(j != i and abs(picked[j][0] - picked[i][0]) < 0.001 for j in (i - 1, i + 1) if 0 <= j < len(picked))
    order = sorted([i for i, p in enumerate(picked) if p[1] == more and not partner(i)],
                   key=lambda i: -peak_near(other, (picked[i][0] - time_shift) * fps) / max(0.01, picked[i][2]))
    for i in order:
        if excess <= 0: break
        if any(p[1] == 1 - more and abs(p[0] - picked[i][0]) < args.min_gap_lane for p in picked): continue
        t, l, s = picked[i]; picked[i] = (t, 1 - more, s); excess -= 1

# ---------------------------------------------------------------- xuất MIDI (giống WriteMidi trong tool Unity)
def vlq(v):
    out = [v & 0x7F]; v >>= 7
    while v: out.insert(0, (v & 0x7F) | 0x80); v >>= 7
    return bytes(out)


def track(events):
    body = b""; last = 0
    for tk, data in events: body += vlq(tk - last) + data; last = tk
    body += b"\x00\xff\x2f\x00"
    return b"MTrk" + struct.pack(">I", len(body)) + body


TPQ = 480
us = round(60000000 / bpm)
tempo = [(0, b"\xff\x03" + vlq(5) + b"Tempo"), (0, b"\xff\x51\x03" + us.to_bytes(3, "big")), (0, b"\xff\x58\x04\x04\x02\x18\x08")]
ev = [(0, b"\xff\x03" + vlq(18) + b"Drums (auto chart)")]
for t, l, s in picked:
    tk = round(t * bpm / 60 * TPQ); p = 36 if l == 0 else 38
    vel = int(np.clip(round(70 + 57 * min(1, s)), 1, 127))
    ev += [(tk, bytes([0x99, p, vel])), (tk + TPQ // 8, bytes([0x89, p, 0]))]
ev.sort(key=lambda e: (e[0], 0 if (e[1][0] & 0xF0) == 0x80 else 1))
out = args.out or os.path.join("Assets", "StreamingAssets", "MIDI", args.name + "_auto.mid")
with open(out, "wb") as f:
    f.write(b"MThd" + struct.pack(">IHHH", 6, 1, 2, TPQ) + track(tempo) + track(ev))
left = sum(1 for p in picked if p[1] == 0)
print(f"{out}: bpm {bpm:.2f}, {len(picked)} nốt, {len(picked) / max(1, picked[-1][0] - picked[0][0]):.2f} nốt/s, trái {left} / phải {len(picked) - left}, nốt đầu {picked[0][0]:.2f}s")
