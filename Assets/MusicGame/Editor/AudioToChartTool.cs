using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Tools > BeatRun > Audio To Chart
///
/// Tạo chart (file .mid) từ file nhạc, không cần MIDI có sẵn:
///   1. Đọc file nhạc (wav/mp3/ogg), tìm điểm nhấn theo 2 dải tần:
///      tiếng trầm (kick, bass) -> làn TRÁI, tiếng cao (snare, clap) -> làn PHẢI.
///   2. Dò BPM + vị trí phách đầu, gắn nốt vào lưới phách (1/2 hoặc 1/4 phách) cho đúng nhịp.
///   3. Giữ các điểm nhấn mạnh nhất cho đủ mật độ mong muốn (nốt/giây), đoạn nghỉ của nhạc để trống.
///   4. Xuất MIDI kênh trống (kênh 10): nốt 36 = làn trái, 38 = làn phải.
///      MidiReader ở chế độ Drums (Map Drums By Type) đọc được ngay, không cần sửa code game.
/// File xuất: StreamingAssets/MIDI/&lt;tên bài&gt;_auto.mid (không ghi đè chart cũ).
/// Chart tự động nên được chơi thử và chỉnh tay thêm trong MIDI Chart Tool.
/// </summary>
public class AudioToChartTool : EditorWindow
{
    // ================= CÀI ĐẶT =================

    [Serializable]
    public class Settings
    {
        public float bpmOverride = 0f;        // 0 = tự dò
        public float bpmMin = 80f, bpmMax = 180f;
        public int subdivision = 2;           // 2 = nửa phách (nốt móc đơn), 4 = 1/4 phách
        public float notesPerSecond = 1.9f;
        public float minGapSameLane = 0.15f;
        public float minGapAny = 0.15f;       // giữa 2 nốt bất kỳ (trừ hợp âm 2 làn cùng lúc)
        public bool allowChords = true;
        public float chordRatio = 0.85f;      // 2 dải mạnh gần bằng nhau -> nốt 2 làn
        public float minStrength = 0.18f;     // yếu hơn -> bỏ (đoạn nghỉ không có nốt)
        public bool balanceLanes = true;
        public float maxLaneShare = 0.62f;    // 1 làn không quá 62% tổng nốt
        public float minSectionShare = 0.5f;  // mỗi đoạn 4 s có điểm nhấn: tối thiểu 50% mật độ mục tiêu
        public float minStartTime = 1.6f;     // không đặt nốt trước mốc này: nốt cần 1.5 s để rơi / bay tới vạch
        public float latencyCompMs = 10f;     // bù khâu phân tích: lưới dò được sớm hơn tiếng thật ~10 ms (đo lại 04/12; mức -60 cũ làm nốt sớm 70 ms)
    }

    public class Analysis
    {
        public string name;
        public float duration;
        public float frameRate;               // khung / giây của đường điểm nhấn
        public float timeShift;               // giây: khung i ứng với thời điểm i / frameRate + timeShift (giữa cửa sổ FFT)
        public float[] low, high, all;        // điểm nhấn đã chuẩn hoá 0..~1
        public float bpm, phase;              // phase = giây của phách đầu
        public float bpmAuto;
        public float[] bpmCandidates = new float[0];   // 3 BPM gợi ý, tốt nhất trước
    }

    public struct ChartNote { public float time; public int lane; public float strength; }

    private Settings settings = new Settings();
    private AudioClip clip;
    private Analysis analysis;
    private List<ChartNote> notes = new List<ChartNote>();
    private string status = "";
    private Vector2 scroll;

    [MenuItem("Tools/BeatRun/Audio To Chart")]
    private static void Open() => GetWindow<AudioToChartTool>("Audio To Chart");

    // ================= GIAO DIỆN =================

    private void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);
        EditorGUILayout.HelpBox("Tạo chart từ file nhạc: tiếng trầm (kick) -> làn trái, tiếng cao (snare) -> làn phải. " +
                                "Xuất MIDI kênh trống (36/38) cho MidiReader chế độ Drums.", MessageType.Info);

        clip = (AudioClip)EditorGUILayout.ObjectField("File nhạc", clip, typeof(AudioClip), false);

        using (new EditorGUI.DisabledScope(clip == null || Decoder.Busy))
        {
            if (GUILayout.Button(Decoder.Busy ? "Đang đọc nhạc..." : "1. Phân tích nhạc"))
            {
                string path = AssetDatabase.GetAssetPath(clip);
                status = "Đang đọc " + Path.GetFileName(path) + "...";
                Decoder.Load(path, (mono, sr) =>
                {
                    analysis = Analyze(Path.GetFileNameWithoutExtension(path), mono, sr, settings);
                    notes = Generate(analysis, settings);
                    status = "";
                    Repaint();
                }, err => { status = err; Repaint(); });
            }
        }

        if (!string.IsNullOrEmpty(status)) EditorGUILayout.HelpBox(status, MessageType.Warning);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Nhịp", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        float oldBpm = settings.bpmOverride;
        settings.bpmOverride = EditorGUILayout.FloatField(new GUIContent("BPM (0 = tự dò)", "Biết BPM của bài thì nhập vào cho chuẩn nhất"), settings.bpmOverride);
        settings.subdivision = EditorGUILayout.IntPopup("Lưới nốt", settings.subdivision, new[] { "1 phách", "1/2 phách", "1/4 phách" }, new[] { 1, 2, 4 });

        EditorGUILayout.LabelField("Độ khó", EditorStyles.boldLabel);
        settings.notesPerSecond = EditorGUILayout.Slider(new GUIContent("Mật độ (nốt/giây)", "Màn 1 ~1.3, Màn 2 ~1.6, Màn 3 ~1.9, Màn 4 ~2.2"), settings.notesPerSecond, 0.5f, 3.5f);
        settings.minGapSameLane = EditorGUILayout.Slider("Cách tối thiểu cùng làn (s)", settings.minGapSameLane, 0.08f, 0.5f);
        settings.minGapAny = EditorGUILayout.Slider("Cách tối thiểu 2 nốt (s)", settings.minGapAny, 0f, 0.5f);
        settings.allowChords = EditorGUILayout.Toggle(new GUIContent("Cho nốt 2 làn cùng lúc", "Kick + snare cùng mạnh -> 2 nốt"), settings.allowChords);
        settings.minStrength = EditorGUILayout.Slider(new GUIContent("Ngưỡng điểm nhấn", "Cao hơn = bỏ bớt nốt ở đoạn nhẹ"), settings.minStrength, 0f, 0.8f);
        settings.balanceLanes = EditorGUILayout.Toggle("Cân bằng 2 làn", settings.balanceLanes);
        settings.latencyCompMs = EditorGUILayout.Slider(new GUIContent("Bù trễ phân tích (ms)", "Âm = nốt ra sớm hơn. Chỉnh khi nghe thấy nốt chạm vạch trễ/sớm so với trống"), settings.latencyCompMs, -200f, 200f);
        bool changed = EditorGUI.EndChangeCheck();

        if (changed && analysis != null)
        {
            if (!Mathf.Approximately(oldBpm, settings.bpmOverride))
                RefreshTempo(analysis, settings);   // dò lại phách chỉ khi đổi BPM (nặng)
            notes = Generate(analysis, settings);
        }

        if (analysis != null)
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Kết quả", EditorStyles.boldLabel);
            int left = notes.Count(n => n.lane == 0);
            float span = notes.Count > 1 ? notes[notes.Count - 1].time - notes[0].time : 1f;
            EditorGUILayout.LabelField("Bài", $"{analysis.name}  ({analysis.duration:F1} s)");
            EditorGUILayout.LabelField("BPM", $"{analysis.bpm:F2}  (tự dò: {analysis.bpmAuto:F2})   phách đầu: {analysis.phase:F3} s");
            if (analysis.bpmCandidates.Length > 1)
            {
                // Nghe thấy nhịp sai? Bấm 1 BPM gợi ý khác (hoặc nhập tay ở ô BPM)
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PrefixLabel("BPM gợi ý");
                foreach (float b in analysis.bpmCandidates)
                    if (GUILayout.Button(b.ToString("0.#"), GUILayout.Width(60)))
                    {
                        settings.bpmOverride = b;
                        RefreshTempo(analysis, settings);
                        notes = Generate(analysis, settings);
                    }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.LabelField("Số nốt", $"{notes.Count}  ({notes.Count / Mathf.Max(1f, span):F2} nốt/s)   trái {left} / phải {notes.Count - left}");
            DrawDensity();

            if (GUILayout.Button("2. Xuất MIDI (StreamingAssets/MIDI/" + analysis.name + "_auto.mid)", GUILayout.Height(28)))
            {
                string path = ExportPath(analysis.name);
                if (!File.Exists(path) || EditorUtility.DisplayDialog("Ghi đè?", path + " đã có. Ghi đè?", "Ghi đè", "Huỷ"))
                {
                    WriteMidi(path, notes, analysis.bpm);
                    AssetDatabase.Refresh();
                    status = "Đã xuất " + path + ". Đặt tên file này vào LevelData (Midi File Name) để chơi thử.";
                }
            }
        }
        EditorGUILayout.EndScrollView();
    }

    // Mật độ nốt từng đoạn 10 giây (thanh ngang)
    private void DrawDensity()
    {
        int bins = Mathf.CeilToInt(analysis.duration / 10f);
        var count = new int[bins];
        foreach (var n in notes) count[Mathf.Clamp((int)(n.time / 10f), 0, bins - 1)]++;
        int max = Mathf.Max(1, count.Max());
        for (int i = 0; i < bins; i++)
        {
            Rect r = EditorGUILayout.GetControlRect(false, 14);
            EditorGUI.LabelField(new Rect(r.x, r.y, 70, r.height), $"{i * 10}-{i * 10 + 10}s", EditorStyles.miniLabel);
            Rect bar = new Rect(r.x + 72, r.y + 2, (r.width - 120) * count[i] / max, r.height - 4);
            EditorGUI.DrawRect(bar, new Color(0.3f, 0.75f, 1f));
            EditorGUI.LabelField(new Rect(r.xMax - 44, r.y, 44, r.height), (count[i] / 10f).ToString("F1") + "/s", EditorStyles.miniLabel);
        }
    }

    public static string ExportPath(string songName) =>
        Path.Combine(Application.streamingAssetsPath, "MIDI", songName + "_auto.mid").Replace('\\', '/');

    // ================= PHÂN TÍCH =================

    public static Analysis Analyze(string name, float[] mono, int sr, Settings s)
    {
        const int N = 2048;
        int hop = Mathf.Max(1, sr / 100);                    // 10 ms mỗi khung
        int frames = Mathf.Max(1, (mono.Length - N) / hop);
        var win = new float[N];
        for (int i = 0; i < N; i++) win[i] = 0.5f - 0.5f * Mathf.Cos(2 * Mathf.PI * i / (N - 1));

        float binHz = (float)sr / N;
        int lowA = Mathf.Max(1, Mathf.RoundToInt(35 / binHz)), lowB = Mathf.RoundToInt(160 / binHz);
        int highA = Mathf.RoundToInt(1500 / binHz), highB = Mathf.Min(N / 2 - 1, Mathf.RoundToInt(9000 / binHz));

        var low = new float[frames]; var high = new float[frames]; var full = new float[frames];
        var re = new float[N]; var im = new float[N];
        var prev = new float[N / 2];
        for (int f = 0; f < frames; f++)
        {
            int start = f * hop;
            for (int i = 0; i < N; i++) { re[i] = mono[start + i] * win[i]; im[i] = 0; }
            FFT(re, im);
            float l = 0, h = 0, w = 0;
            for (int k = 1; k <= highB; k++)
            {
                float m = Mathf.Log(1f + 1000f * Mathf.Sqrt(re[k] * re[k] + im[k] * im[k]));
                float d = m - prev[k]; prev[k] = m;
                if (d <= 0) continue;
                w += d;   // toàn dải: dùng để dò nhịp
                if (k >= lowA && k <= lowB) l += d;
                else if (k >= highA) h += d;
            }
            low[f] = l; high[f] = h; full[f] = w;
        }

        var a = new Analysis
        {
            name = name,
            duration = mono.Length / (float)sr,
            frameRate = sr / (float)hop,
            timeShift = N * 0.5f / sr,
            low = Normalize(low, sr / (float)hop),
            high = Normalize(high, sr / (float)hop),
        };

        a.all = Normalize(full, sr / (float)hop);   // nhịp dò trên toàn dải (trống thường nằm cả ở dải giữa)
        a.bpmAuto = EstimateBpm(a, s);
        RefreshTempo(a, s);
        return a;
    }

    // Trừ nền cục bộ (±0.5 s), bỏ phần âm, chia cho mức 98% -> 0..~1
    private static float[] Normalize(float[] x, float fps)
    {
        int w = Mathf.Max(1, Mathf.RoundToInt(0.5f * fps));
        var prefix = new double[x.Length + 1];
        for (int i = 0; i < x.Length; i++) prefix[i + 1] = prefix[i] + x[i];
        var y = new float[x.Length];
        for (int i = 0; i < x.Length; i++)
        {
            int a = Mathf.Max(0, i - w), b = Mathf.Min(x.Length, i + w + 1);
            float mean = (float)((prefix[b] - prefix[a]) / (b - a));
            y[i] = Mathf.Max(0f, x[i] - mean);
        }
        var sorted = y.Where(v => v > 0).OrderBy(v => v).ToArray();
        float p98 = sorted.Length > 0 ? sorted[(int)(sorted.Length * 0.98f)] : 1f;
        if (p98 <= 0) p98 = 1f;
        for (int i = 0; i < y.Length; i++) y[i] = Mathf.Min(1.5f, y[i] / p98);
        return y;
    }

    // Tự tương quan của đường điểm nhấn -> chu kỳ phách
    // 1) Tự tương quan -> các đỉnh ứng viên.
    // 2) Thêm nhịp liên quan (x2, x1.5, x2/3, x1/2, x4/3, x3/4) vì nhạc nhịp 3-3-2 hay làm lệch sang 2/3.
    // 3) Chấm "độ nổi bật của phách": điểm nhấn trung bình trên phách (pha tốt nhất) / trung bình cả bài.
    //    Nhịp đúng trúng mọi phách mạnh; nhịp sai trúng lẫn phách yếu nên điểm thấp hơn.
    private static float EstimateBpm(Analysis a, Settings s)
    {
        var auto = new List<(float bpm, float score)>();
        for (float bpm = s.bpmMin; bpm <= s.bpmMax; bpm += 0.5f)
        {
            float lag = a.frameRate * 60f / bpm;
            double sum = 0;
            int n = 0;
            for (int i = 0; i + lag * 4 < a.all.Length; i += 2, n++)
                sum += a.all[i] * (Sample(a.all, i + lag) + 0.5f * Sample(a.all, i + 2 * lag) + 0.5f * Sample(a.all, i + 4 * lag));
            auto.Add((bpm, (float)(sum / Mathf.Max(1, n))));
        }

        var peaks = new List<float>();
        for (int i = 1; i < auto.Count - 1; i++)
            if (auto[i].score >= auto[i - 1].score && auto[i].score >= auto[i + 1].score) peaks.Add(auto[i].bpm);
        peaks = peaks.OrderByDescending(b => auto.First(x => x.bpm == b).score).Take(4).ToList();

        var cands = new List<float>();
        float[] ratios = { 1f, 2f, 0.5f, 1.5f, 2f / 3f, 4f / 3f, 0.75f };
        foreach (float p in peaks)
            foreach (float r in ratios)
            {
                float b = p * r;
                if (b >= s.bpmMin - 0.01f && b <= s.bpmMax + 0.01f && !cands.Any(c => Mathf.Abs(c - b) < 1f)) cands.Add(b);
            }
        if (cands.Count == 0) cands.Add(120f);

        float mean = a.all.Average();
        var scored = cands.Select(b => (bpm: b, score: BeatMean(a, b) / Mathf.Max(1e-4f, mean)))
                          .OrderByDescending(x => x.score).ToList();

        // Điểm gần bằng nhau (trong 8%) -> chọn nhịp nhanh hơn (tránh chọn một nửa)
        var top = scored[0];
        foreach (var c in scored)
            if (c.bpm > top.bpm && c.score >= scored[0].score * 0.92f) top = c;

        a.bpmCandidates = scored.Select(x => Mathf.Round(x.bpm * 2f) / 2f).Distinct().Take(3).ToArray();
        return RefineBpm(a, top.bpm, out _);
    }

    // Trung bình điểm nhấn ngay trên phách, với pha tốt nhất
    private static float BeatMean(Analysis a, float bpm)
    {
        float period = a.frameRate * 60f / bpm;
        float best = 0;
        for (float ph = 0; ph < period; ph += 1f)
        {
            double sum = 0; int n = 0;
            for (float t = ph; t < a.all.Length; t += period, n++) sum += PeakNear(a.all, t, 1);
            best = Mathf.Max(best, (float)(sum / Mathf.Max(1, n)));
        }
        return best;
    }

    // Tinh chỉnh BPM ±1.5 và tìm phách đầu: điểm nhấn trên lưới phách mạnh nhất
    private static float RefineBpm(Analysis a, float around, out float phase)
    {
        float bestScore = -1, bestBpm = around; phase = 0;
        for (float bpm = around - 1.5f; bpm <= around + 1.5f; bpm += 0.02f)
        {
            float score = BestPhase(a, bpm, out float ph);
            if (score > bestScore) { bestScore = score; bestBpm = bpm; phase = ph; }
        }
        return bestBpm;
    }

    private static float BestPhase(Analysis a, float bpm, out float phase)
    {
        float period = a.frameRate * 60f / bpm;
        float best = -1; phase = 0;
        for (float ph = 0; ph < period; ph += 0.5f)
        {
            double sum = 0;
            for (float t = ph; t < a.all.Length; t += period) sum += Sample(a.all, t) + 0.5f * Sample(a.all, t + period * 0.5f);
            if (sum > best) { best = (float)sum; phase = ph / a.frameRate + a.timeShift; }
        }
        return best;
    }

    public static void RefreshTempo(Analysis a, Settings s)
    {
        if (s.bpmOverride > 0f)
        {
            a.bpm = s.bpmOverride;
            BestPhase(a, a.bpm, out a.phase);
        }
        else
        {
            a.bpm = RefineBpm(a, a.bpmAuto, out a.phase);
        }
    }

    private static float Sample(float[] x, float idx)
    {
        int i = (int)idx;
        if (i < 0 || i + 1 >= x.Length) return 0f;
        float f = idx - i;
        return x[i] * (1 - f) + x[i + 1] * f;
    }

    private static float PeakNear(float[] x, float frame, int radius)
    {
        int c = Mathf.RoundToInt(frame);
        float m = 0;
        for (int i = Mathf.Max(0, c - radius); i <= Mathf.Min(x.Length - 1, c + radius); i++) m = Mathf.Max(m, x[i]);
        return m;
    }

    // ================= TẠO NỐT =================

    public static List<ChartNote> Generate(Analysis a, Settings s)
    {
        float step = 60f / a.bpm / Mathf.Max(1, s.subdivision);
        var cands = new List<ChartNote>();
        int k = 0;
        for (float t = a.phase; t < a.duration - 0.2f; t = a.phase + (++k) * step)
        {
            float fr = (t - a.timeShift) * a.frameRate;
            float lo = PeakNear(a.low, fr, 2), hi = PeakNear(a.high, fr, 2);   // ±20 ms
            float onBeat = k % Mathf.Max(1, s.subdivision) == 0 ? 1.15f : 1f;
            lo *= onBeat; hi *= onBeat;
            float strong = Mathf.Max(lo, hi);
            if (strong < s.minStrength) continue;

            if (s.allowChords && Mathf.Min(lo, hi) >= s.chordRatio * strong && Mathf.Min(lo, hi) >= 0.5f)
            {
                cands.Add(new ChartNote { time = t, lane = 0, strength = lo });
                cands.Add(new ChartNote { time = t, lane = 1, strength = hi });
            }
            else
            {
                cands.Add(new ChartNote { time = t, lane = lo >= hi ? 0 : 1, strength = strong });
            }
        }

        // Giữ các điểm nhấn mạnh nhất cho đủ mật độ:
        //   lượt 1: mỗi đoạn 4 s có điểm nhấn được tối thiểu minSectionShare mật độ (không bỏ trống intro / đoạn nhẹ)
        //   lượt 2: phần còn lại chia cho các điểm nhấn mạnh nhất cả bài
        float first = cands.Count > 0 ? cands.Min(c => c.time) : 0f;
        float last = cands.Count > 0 ? cands.Max(c => c.time) : 0f;
        int target = Mathf.RoundToInt(s.notesPerSecond * Mathf.Max(1f, last - first));
        var picked = new List<ChartNote>();

        bool Fits(ChartNote c)
        {
            foreach (var p in picked)
            {
                float dt = Mathf.Abs(p.time - c.time);
                if (p.lane == c.lane && dt < s.minGapSameLane) return false;
                if (dt > 0.001f && dt < s.minGapAny) return false;
            }
            return true;
        }

        const float section = 4f;
        int quota = Mathf.Max(1, Mathf.RoundToInt(s.notesPerSecond * section * s.minSectionShare));
        foreach (var grp in cands.GroupBy(c => (int)(c.time / section)))
        {
            int taken = 0;
            foreach (var c in grp.OrderByDescending(c => c.strength))
            {
                if (taken >= quota || picked.Count >= target) break;
                if (Fits(c)) { picked.Add(c); taken++; }
            }
        }
        var chosen = new HashSet<ChartNote>(picked);
        foreach (var c in cands.OrderByDescending(c => c.strength))
        {
            if (picked.Count >= target) break;
            if (!chosen.Contains(c) && Fits(c)) picked.Add(c);
        }

        // Bù trễ khâu phân tích
        if (Mathf.Abs(s.latencyCompMs) > 0.01f)
            for (int i = 0; i < picked.Count; i++) { var n = picked[i]; n.time = Mathf.Max(0f, n.time + s.latencyCompMs / 1000f); picked[i] = n; }

        picked.RemoveAll(n => n.time < s.minStartTime);
        picked.Sort((x, y) => x.time != y.time ? x.time.CompareTo(y.time) : x.lane.CompareTo(y.lane));

        if (s.balanceLanes) Balance(picked, a, s);
        return picked;
    }

    // Một làn chiếm quá nhiều -> chuyển các nốt có dải kia cũng khá mạnh sang làn ít hơn
    private static void Balance(List<ChartNote> notes, Analysis a, Settings s)
    {
        if (notes.Count < 10) return;
        for (int pass = 0; pass < 2; pass++)
        {
            int left = notes.Count(n => n.lane == 0);
            int more = left > notes.Count - left ? 0 : 1;
            int excess = Mathf.Max(left, notes.Count - left) - Mathf.RoundToInt(notes.Count * s.maxLaneShare);
            if (excess <= 0) return;

            float[] other = more == 0 ? a.high : a.low;
            var order = Enumerable.Range(0, notes.Count)
                .Where(i => notes[i].lane == more && !HasPartner(notes, i))
                .OrderByDescending(i => PeakNear(other, (notes[i].time - a.timeShift) * a.frameRate, 2) / Mathf.Max(0.01f, notes[i].strength))
                .ToList();
            foreach (int i in order)
            {
                if (excess-- <= 0) break;
                if (!LaneFree(notes, i, 1 - more, s.minGapSameLane)) { excess++; continue; }
                var n = notes[i]; n.lane = 1 - more; notes[i] = n;
            }
        }
    }

    private static bool HasPartner(List<ChartNote> notes, int i)
    {
        for (int j = Mathf.Max(0, i - 1); j <= Mathf.Min(notes.Count - 1, i + 1); j++)
            if (j != i && Mathf.Abs(notes[j].time - notes[i].time) < 0.001f) return true;
        return false;
    }

    private static bool LaneFree(List<ChartNote> notes, int i, int lane, float gap)
    {
        foreach (var n in notes)
            if (n.lane == lane && Mathf.Abs(n.time - notes[i].time) < gap) return false;
        return true;
    }

    // ================= XUẤT MIDI =================

    public static void WriteMidi(string path, List<ChartNote> notes, float bpm)
    {
        const int tpq = 480;
        int usPerQuarter = Mathf.RoundToInt(60000000f / bpm);
        Func<float, long> tick = t => (long)Math.Round(t * bpm / 60.0 * tpq);

        var tempo = new List<(long, byte[])>
        {
            (0, Meta(0x03, Encoding.ASCII.GetBytes("Tempo"))),
            (0, Meta(0x51, new[] { (byte)(usPerQuarter >> 16), (byte)(usPerQuarter >> 8), (byte)usPerQuarter })),
            (0, Meta(0x58, new byte[] { 4, 2, 24, 8 })),
        };

        var drum = new List<(long, byte[])> { (0, Meta(0x03, Encoding.ASCII.GetBytes("Drums (auto chart)"))) };
        foreach (var n in notes)
        {
            byte pitch = (byte)(n.lane == 0 ? 36 : 38);
            byte vel = (byte)Mathf.Clamp(Mathf.RoundToInt(70 + 57 * Mathf.Clamp01(n.strength)), 1, 127);
            long t = tick(n.time);
            drum.Add((t, new byte[] { 0x99, pitch, vel }));
            drum.Add((t + tpq / 8, new byte[] { 0x89, pitch, 0 }));
        }
        drum.Sort((x, y) => x.Item1 != y.Item1 ? x.Item1.CompareTo(y.Item1) : (x.Item2[0] & 0xF0).CompareTo(y.Item2[0] & 0xF0) * -1);

        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using (var fs = new FileStream(path, FileMode.Create))
        {
            WriteStr(fs, "MThd"); WriteU32(fs, 6); WriteU16(fs, 1); WriteU16(fs, 2); WriteU16(fs, tpq);
            WriteTrack(fs, tempo);
            WriteTrack(fs, drum);
        }
    }

    private static byte[] Meta(byte type, byte[] data)
    {
        var b = new List<byte> { 0xFF, type };
        b.AddRange(Vlq(data.Length));
        b.AddRange(data);
        return b.ToArray();
    }

    private static void WriteTrack(Stream s, List<(long tick, byte[] data)> events)
    {
        var body = new List<byte>();
        long last = 0;
        foreach (var (t, d) in events)
        {
            body.AddRange(Vlq((int)(t - last)));
            body.AddRange(d);
            last = t;
        }
        body.AddRange(new byte[] { 0x00, 0xFF, 0x2F, 0x00 });
        WriteStr(s, "MTrk"); WriteU32(s, (uint)body.Count);
        s.Write(body.ToArray(), 0, body.Count);
    }

    private static IEnumerable<byte> Vlq(int v)
    {
        var bytes = new Stack<byte>();
        bytes.Push((byte)(v & 0x7F));
        while ((v >>= 7) > 0) bytes.Push((byte)((v & 0x7F) | 0x80));
        return bytes;
    }

    private static void WriteStr(Stream s, string t) { byte[] b = Encoding.ASCII.GetBytes(t); s.Write(b, 0, b.Length); }
    private static void WriteU32(Stream s, uint v) { s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }
    private static void WriteU16(Stream s, int v) { s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }

    internal static void FFT(float[] re, float[] im)
    {
        int n = re.Length;
        for (int i = 1, j = 0; i < n; i++)
        {
            int bit = n >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i < j) { (re[i], re[j]) = (re[j], re[i]); (im[i], im[j]) = (im[j], im[i]); }
        }
        for (int len = 2; len <= n; len <<= 1)
        {
            double ang = -2 * Math.PI / len;
            float wr = (float)Math.Cos(ang), wi = (float)Math.Sin(ang);
            for (int i = 0; i < n; i += len)
            {
                float cr = 1, ci = 0;
                for (int k = 0; k < len / 2; k++)
                {
                    int a = i + k, b = a + len / 2;
                    float tr = re[b] * cr - im[b] * ci, ti = re[b] * ci + im[b] * cr;
                    re[b] = re[a] - tr; im[b] = im[a] - ti; re[a] += tr; im[a] += ti;
                    float nr = cr * wr - ci * wi; ci = cr * wi + ci * wr; cr = nr;
                }
            }
        }
    }

    // ================= ĐỌC FILE NHẠC =================
    // Nhạc trong game để Compressed In Memory nên AudioClip.GetData không đọc được:
    // giải mã lại thẳng từ file gốc bằng UnityWebRequest.

    public static class Decoder
    {
        private static UnityWebRequest req;
        private static Action<float[], int> onDone;
        private static Action<float[], int, int> onRaw;   // dữ liệu gốc xen kẽ kênh, số kênh, tần số
        private static Action<string> onError;
        public static bool Busy => req != null;

        /// <summary>Đọc file, trả dữ liệu gốc (xen kẽ kênh) + số kênh + tần số (dùng để cắt / sửa âm thanh).</summary>
        public static void LoadRaw(string assetPath, Action<float[], int, int> done, Action<string> error)
        {
            if (Busy) return;
            Load(assetPath, null, error);
            onRaw = done;
        }

        public static void Load(string assetPath, Action<float[], int> done, Action<string> error)
        {
            if (Busy) return;
            onRaw = null;
            string full = Path.GetFullPath(assetPath).Replace('\\', '/');
            string ext = Path.GetExtension(full).ToLowerInvariant();
            AudioType type = ext == ".wav" ? AudioType.WAV : ext == ".ogg" ? AudioType.OGGVORBIS : AudioType.MPEG;
            req = UnityWebRequestMultimedia.GetAudioClip("file:///" + full, type);
            var h = (DownloadHandlerAudioClip)req.downloadHandler;
            h.streamAudio = false;
            h.compressed = false;
            onDone = done; onError = error;
            req.SendWebRequest();
            EditorApplication.update += Poll;
        }

        private static void Poll()
        {
            if (req == null || !req.isDone) return;
            EditorApplication.update -= Poll;
            var r = req; req = null;
            try
            {
                if (r.result != UnityWebRequest.Result.Success) { onError?.Invoke("Không đọc được file: " + r.error); return; }
                AudioClip c = DownloadHandlerAudioClip.GetContent(r);
                var raw = new float[c.samples * c.channels];
                c.GetData(raw, 0);
                if (onRaw != null) { onRaw(raw, c.channels, c.frequency); return; }
                var mono = new float[c.samples];
                for (int i = 0; i < c.samples; i++)
                {
                    float s = 0;
                    for (int ch = 0; ch < c.channels; ch++) s += raw[i * c.channels + ch];
                    mono[i] = s / c.channels;
                }
                onDone?.Invoke(mono, c.frequency);
            }
            catch (Exception e) { onError?.Invoke("Lỗi phân tích: " + e.Message); Debug.LogException(e); }
            finally { r.Dispose(); }
        }
    }
}
