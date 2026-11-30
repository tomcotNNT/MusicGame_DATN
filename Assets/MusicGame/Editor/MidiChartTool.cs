using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > BeatRun > MIDI Chart Tool  (chỉ chạy trong Editor, không vào bản build)
///
/// Biến 1 file MIDI bất kỳ trong StreamingAssets/MIDI thành chart cho game:
///   1. Đọc chuẩn SMF format 0/1: PPQ, bảng tempo (mọi lần đổi BPM), ghép Note On / Note Off
///      (kể cả Note On velocity 0) -> thời điểm + thời lượng từng nốt.
///   2. Lọc: track, channel, pitch, velocity, khoảng thời gian, thời lượng tối thiểu, gộp hợp âm,
///      khoảng cách tối thiểu, tối đa nốt/giây.
///   3. Quantize theo lưới nhịp (1/4, 1/8, 1/16, 1/12) tính bằng tick -> đúng cả khi bài đổi tempo.
///   4. Chia làn Trái/Phải (theo cao độ, đường giai điệu, xen kẽ, loại trống) + nốt Hold (đủ dài).
///   5. Offset (giây) để bù lệch đầu bài.
///   6. Xem trước timeline 2 làn, thống kê, cảnh báo (nốt quá sát, lệch làn, đoạn quá dày, nốt quá sớm).
///   7. Xuất "chart cho game": MIDI kênh trống (kênh 10), nốt 36 = làn trái, 38 = làn phải
///      -> MidiReader chế độ Drums đọc được ngay, giữ đúng làn đã chia. Kèm JSON để xem lại / báo cáo.
///      Gán vào LevelData có xác nhận + Undo.
/// Lưu ý: game hiện chưa có Hold note (spawner Màn 1-4 bỏ qua thời lượng) -> nốt Hold chơi như nốt chạm.
/// </summary>
public class MidiChartTool : EditorWindow
{
    // ================= DỮ LIỆU MIDI =================

    private class Note
    {
        public int track, channel, pitch, velocity;
        public long startTick, endTick;
        public double time, duration;
        // Kết quả xử lý
        public long qTick;          // tick sau quantize
        public int lane;
        public bool hold;

        public Note Clone() => (Note)MemberwiseClone();
    }

    private class TrackInfo
    {
        public int index;
        public string name = "";
        public int noteCount;
        public HashSet<int> channels = new HashSet<int>();
        public int minPitch = 127, maxPitch = 0;
        public bool include = true;
    }

    private struct TempoEvent { public long tick; public int usPerQuarter; }

    private enum LaneRule { PitchSplit, Contour, Alternate, DrumType }

    private string[] files = new string[0];
    private int fileIndex;
    private string loadedPath;
    private int format, tpq = 480;
    private List<Note> allNotes = new List<Note>();
    private List<TrackInfo> tracks = new List<TrackInfo>();
    private List<TempoEvent> tempos = new List<TempoEvent>();
    private List<byte[]> metaTrackEvents = new List<byte[]>();   // tempo / time signature để xuất lại

    // ================= BỘ LỌC =================

    private int channelFilter = -1;                 // -1 = mọi channel
    private int minPitch = 0, maxPitch = 127;
    private float fromSec = 0f, toSec = 0f;         // toSec = 0 -> đến hết bài
    private float minDuration = 0f;                 // bỏ nốt ngắn hơn (giây)
    private float minGap = 0.15f;                   // giây giữa 2 nốt giữ lại
    private int maxPerSecond = 0;                   // 0 = không giới hạn
    private int minVelocity = 1;

    // Quantize
    private static readonly string[] QuantNames = { "Không", "1/4 (phách)", "1/8", "1/16", "1/12 (chùm ba)" };
    private static readonly int[] QuantDiv = { 0, 1, 2, 4, 3 };      // số ô trong 1 phách
    private int quantIndex = 0;

    // Chia làn + Hold + offset
    private LaneRule laneRule = LaneRule.Contour;
    private int splitPitch = 60;
    private int maxSameLane = 3;
    private bool allowChords = true;
    private bool useHold = true;
    private float holdMin = 0.5f;                   // = MidiReader longNoteMinDuration
    private float offsetSec = 0f;

    // Gán vào LevelData
    private LevelData targetLevel;

    private List<Note> filtered = new List<Note>();
    private float maxQuantShiftMs, avgQuantShiftMs;
    private Vector2 scroll;
    private float viewStart, viewLength = 20f;

    [MenuItem("Tools/BeatRun/MIDI Chart Tool")]
    private static void Open() => GetWindow<MidiChartTool>("MIDI Chart Tool");

    private static string MidiFolder => Path.Combine(Application.streamingAssetsPath, "MIDI");

    private void OnEnable() => RefreshFileList();

    private void RefreshFileList()
    {
        files = Directory.Exists(MidiFolder)
            ? Directory.GetFiles(MidiFolder, "*.mid").Select(Path.GetFileName).OrderBy(n => n).ToArray()
            : new string[0];
        fileIndex = Mathf.Clamp(fileIndex, 0, Mathf.Max(0, files.Length - 1));
    }

    // ================= GIAO DIỆN =================

    private void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView(scroll);

        EditorGUILayout.LabelField("1. File MIDI (StreamingAssets/MIDI)", EditorStyles.boldLabel);
        EditorGUILayout.BeginHorizontal();
        fileIndex = EditorGUILayout.Popup(fileIndex, files);
        if (GUILayout.Button("↻", GUILayout.Width(26))) RefreshFileList();
        GUI.enabled = files.Length > 0;
        if (GUILayout.Button("Đọc", GUILayout.Width(60))) Load(Path.Combine(MidiFolder, files[fileIndex]));
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();

        if (allNotes.Count == 0)
        {
            EditorGUILayout.HelpBox("Chọn file rồi bấm 'Đọc'.", MessageType.Info);
            EditorGUILayout.EndScrollView();
            return;
        }

        double length = allNotes.Max(n => n.time + n.duration);
        EditorGUILayout.LabelField($"Format {format} · PPQ {tpq} · {tempos.Count} mốc tempo · dài ~{length:F1}s · tổng {allNotes.Count} nốt");
        DrawTempoMap();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Track (bỏ tick để loại)", EditorStyles.boldLabel);
        foreach (TrackInfo t in tracks)
        {
            if (t.noteCount == 0) continue;
            t.include = EditorGUILayout.ToggleLeft(
                $"#{t.index} \"{t.name}\" · {t.noteCount} nốt · ch {string.Join(",", t.channels.Select(c => c + 1))}" +
                $"{(t.channels.Contains(9) ? " (trống)" : "")} · pitch {t.minPitch}-{t.maxPitch}",
                t.include);
        }

        EditorGUI.BeginChangeCheck();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("2. Lọc nốt", EditorStyles.boldLabel);
        channelFilter = EditorGUILayout.IntSlider("Channel (0 = tất cả)", channelFilter + 1, 0, 16) - 1;
        EditorGUILayout.BeginHorizontal();
        minPitch = EditorGUILayout.IntField("Pitch từ", minPitch);
        maxPitch = EditorGUILayout.IntField("đến", maxPitch);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();
        fromSec = EditorGUILayout.FloatField("Thời gian từ (s)", fromSec);
        toSec = EditorGUILayout.FloatField("đến (0 = hết)", toSec);
        EditorGUILayout.EndHorizontal();
        minVelocity = EditorGUILayout.IntSlider("Velocity tối thiểu", minVelocity, 1, 127);
        minDuration = EditorGUILayout.Slider(new GUIContent("Thời lượng tối thiểu (s)", "Bỏ nốt quá ngắn (nốt nhiễu, nốt lướt)"), minDuration, 0f, 0.5f);
        minGap = EditorGUILayout.Slider("Khoảng cách tối thiểu (s)", minGap, 0f, 1f);
        maxPerSecond = EditorGUILayout.IntSlider("Tối đa nốt / giây (0 = không)", maxPerSecond, 0, 12);

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("3. Nhịp + chia làn", EditorStyles.boldLabel);
        quantIndex = EditorGUILayout.Popup("Quantize (kéo về lưới nhịp)", quantIndex, QuantNames);
        laneRule = (LaneRule)EditorGUILayout.Popup("Chia làn", (int)laneRule,
            new[] { "Theo cao độ (dưới mốc = trái)", "Theo đường giai điệu (lên = phải)", "Xen kẽ trái / phải", "Theo loại trống (kick trái, snare phải)" });
        if (laneRule == LaneRule.PitchSplit) splitPitch = EditorGUILayout.IntSlider("Mốc cao độ", splitPitch, 0, 127);
        if (laneRule != LaneRule.Alternate) maxSameLane = EditorGUILayout.IntSlider(new GUIContent("Tối đa liên tiếp cùng làn", "0 = không giới hạn"), maxSameLane, 0, 8);
        allowChords = EditorGUILayout.Toggle(new GUIContent("Nốt 2 làn cùng lúc", "Hợp âm / kick+snare cùng lúc -> 1 nốt mỗi làn"), allowChords);
        useHold = EditorGUILayout.Toggle(new GUIContent("Nhận nốt Hold", "Nốt đủ dài -> Hold. Game hiện CHƯA có Hold: nốt Hold chơi như nốt chạm"), useHold);
        if (useHold) holdMin = EditorGUILayout.Slider("Hold khi dài từ (s)", holdMin, 0.2f, 2f);
        offsetSec = EditorGUILayout.Slider(new GUIContent("Offset (s)", "+ = nốt ra muộn hơn, - = sớm hơn. Bù lệch đầu bài"), offsetSec, -1f, 1f);

        if (EditorGUI.EndChangeCheck()) ApplyFilter();

        if (filtered.Count > 0)
        {
            EditorGUILayout.Space();
            DrawSummary(length);
            DrawTimeline();
            DrawWarnings();
            DrawExport();
        }

        EditorGUILayout.EndScrollView();
    }

    private void DrawTempoMap()
    {
        var sb = new StringBuilder();
        int shown = 0;
        foreach (TempoEvent t in tempos)
        {
            if (shown++ >= 6) { sb.Append($"  … +{tempos.Count - 6} mốc"); break; }
            sb.Append($"  {TickToSec(t.tick):F2}s: {60000000.0 / t.usPerQuarter:F2} BPM");
        }
        EditorGUILayout.LabelField("Tempo:" + sb, EditorStyles.wordWrappedMiniLabel);
    }

    private void DrawSummary(double length)
    {
        int left = filtered.Count(n => n.lane == 0);
        int holds = filtered.Count(n => n.hold);
        float first = (float)(filtered[0].time + offsetSec), last = (float)(filtered[filtered.Count - 1].time + offsetSec);
        EditorGUILayout.LabelField("4. Kết quả", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"{filtered.Count} nốt · {filtered.Count / Math.Max(1.0, last - first):F2} nốt/s · trái {left} / phải {filtered.Count - left} · Hold {holds}");
        EditorGUILayout.LabelField($"Nốt đầu {first:F2}s · nốt cuối {last:F2}s" +
                                   (quantIndex > 0 ? $" · quantize dịch tối đa {maxQuantShiftMs:F0} ms (TB {avgQuantShiftMs:F0} ms)" : ""));
        EditorGUILayout.HelpBox(DensityReport(filtered, length), MessageType.None);
    }

    // Timeline 2 làn: kéo thanh trượt để xem từng đoạn
    private void DrawTimeline()
    {
        float total = (float)(filtered[filtered.Count - 1].time + offsetSec) + 2f;
        EditorGUILayout.BeginHorizontal();
        viewLength = EditorGUILayout.Slider("Khung xem (s)", viewLength, 5f, 60f);
        EditorGUILayout.EndHorizontal();
        viewStart = EditorGUILayout.Slider("Bắt đầu (s)", viewStart, 0f, Mathf.Max(0f, total - viewLength));

        Rect r = GUILayoutUtility.GetRect(10, 70, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(r, new Color(0.12f, 0.12f, 0.14f));
        float laneH = (r.height - 10) / 2f;
        EditorGUI.LabelField(new Rect(r.x + 2, r.y + 2, 40, 14), "Trái", EditorStyles.miniLabel);
        EditorGUI.LabelField(new Rect(r.x + 2, r.y + 6 + laneH, 40, 14), "Phải", EditorStyles.miniLabel);

        float x0 = r.x + 40, w = r.width - 44;
        // vạch giây
        for (int s = Mathf.CeilToInt(viewStart); s <= viewStart + viewLength; s++)
        {
            float x = x0 + (s - viewStart) / viewLength * w;
            EditorGUI.DrawRect(new Rect(x, r.y, 1, r.height), s % 5 == 0 ? new Color(1, 1, 1, 0.18f) : new Color(1, 1, 1, 0.06f));
        }

        foreach (Note n in filtered)
        {
            float t = (float)(n.time + offsetSec);
            if (t + n.duration < viewStart || t > viewStart + viewLength) continue;
            float x = x0 + (t - viewStart) / viewLength * w;
            float y = r.y + 4 + n.lane * (laneH + 2);
            float len = n.hold ? Mathf.Max(4f, (float)n.duration / viewLength * w) : 4f;
            EditorGUI.DrawRect(new Rect(x, y, len, laneH - 2), n.lane == 0 ? new Color(0.3f, 0.75f, 1f) : new Color(1f, 0.45f, 0.7f));
        }
    }

    // Những chỗ dễ gây khó chịu khi chơi
    private void DrawWarnings()
    {
        var w = new List<string>();
        float runtimeGap = targetLevel != null ? targetLevel.GetMinNoteDistance() : 0.15f;

        int close = 0;
        for (int i = 1; i < filtered.Count; i++)
            if (filtered[i].lane == filtered[i - 1].lane && filtered[i].time - filtered[i - 1].time < runtimeGap) close++;
        if (close > 0) w.Add($"{close} nốt cùng làn cách nhau < {runtimeGap:F2}s: game sẽ tự bỏ (khoảng cách tối thiểu của LevelData).");

        int left = filtered.Count(n => n.lane == 0);
        float share = Mathf.Max(left, filtered.Count - left) / (float)filtered.Count;
        if (share > 0.65f) w.Add($"Một làn chiếm {share:P0} số nốt: spawner Màn 1/3/4 có 'Balance Lanes' sẽ tự đổi bớt làn.");

        int early = filtered.Count(n => n.time + offsetSec < 1.6);
        if (early > 0) w.Add($"{early} nốt trước 1.6s: không đủ thời gian rơi/bay (1.5s), sẽ hiện đột ngột.");

        // đoạn 2 giây quá dày
        int worst = 0; float worstAt = 0;
        for (int i = 0, j = 0; i < filtered.Count; i++)
        {
            while (filtered[i].time - filtered[j].time > 2.0) j++;
            if (i - j + 1 > worst) { worst = i - j + 1; worstAt = (float)(filtered[j].time + offsetSec); }
        }
        if (worst / 2f > 4f) w.Add($"Đoạn dày nhất: {worst / 2f:F1} nốt/s quanh {worstAt:F1}s (trên 4 nốt/s khó chơi trên điện thoại).");

        int holds = filtered.Count(n => n.hold);
        if (holds > 0) w.Add($"{holds} nốt Hold: game hiện chưa hỗ trợ Hold, sẽ chơi như nốt chạm.");

        if (w.Count > 0) EditorGUILayout.HelpBox("Kiểm tra:\n• " + string.Join("\n• ", w), MessageType.Warning);
        else EditorGUILayout.HelpBox("Kiểm tra: không có cảnh báo.", MessageType.Info);
    }

    private void DrawExport()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("5. Xuất + áp dụng", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Chart cho game = MIDI kênh trống, 36 = trái, 38 = phải (giữ đúng làn đã chia). " +
            "Màn dùng chart này cần MidiReader: Content Mode = Drums, Map Drums By Type = bật " +
            "(Màn 1, 3 đang vậy; Màn 2 đang Melody, Màn 4 đang Bass -> phải đổi trong scene).", MessageType.Info);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Xuất chart cho game (+ JSON)", GUILayout.Height(26))) ExportGameChart();
        if (GUILayout.Button("Xuất MIDI sạch (giữ cao độ)", GUILayout.Height(26))) ExportMidi();
        if (GUILayout.Button("CSV", GUILayout.Height(26), GUILayout.Width(50))) ExportCsv();
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();
        targetLevel = (LevelData)EditorGUILayout.ObjectField("LevelData", targetLevel, typeof(LevelData), false);
        GUI.enabled = targetLevel != null && !string.IsNullOrEmpty(lastExported);
        if (GUILayout.Button("Gán chart vừa xuất", GUILayout.Width(140))) AssignToLevel();
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();
        if (!string.IsNullOrEmpty(lastExported)) EditorGUILayout.LabelField("Vừa xuất: " + lastExported, EditorStyles.miniLabel);
    }

    // ================= ĐỌC MIDI =================

    private void Load(string path)
    {
        allNotes.Clear(); tracks.Clear(); tempos.Clear(); metaTrackEvents.Clear(); filtered.Clear();

        try
        {
            byte[] d = File.ReadAllBytes(path);
            int p = 0;
            if (ReadStr(d, ref p, 4) != "MThd") throw new Exception("Không phải file MIDI");
            int hlen = (int)ReadU32(d, ref p);
            int hstart = p;
            format = ReadU16(d, ref p);
            int ntrk = ReadU16(d, ref p);
            tpq = ReadU16(d, ref p);
            if ((tpq & 0x8000) != 0) throw new Exception("Chưa hỗ trợ MIDI chia thời gian SMPTE");
            if (format == 2) throw new Exception("MIDI format 2 (nhiều bài độc lập) không dùng làm chart được");
            p = hstart + hlen;

            for (int ti = 0; ti < ntrk && p + 8 <= d.Length; ti++)
            {
                string id = ReadStr(d, ref p, 4);
                int len = (int)ReadU32(d, ref p);
                int end = Mathf.Min(d.Length, p + len);
                if (id != "MTrk") { p = end; ti--; continue; }

                TrackInfo info = new TrackInfo { index = ti };
                ParseTrack(d, p, end, info);
                tracks.Add(info);
                p = end;
            }

            tempos.Sort((a, b) => a.tick.CompareTo(b.tick));
            if (tempos.Count == 0 || tempos[0].tick > 0)
                tempos.Insert(0, new TempoEvent { tick = 0, usPerQuarter = 500000 });

            foreach (Note n in allNotes)
            {
                n.time = TickToSec(n.startTick);
                n.duration = TickToSec(n.endTick) - n.time;
            }
            allNotes.Sort((a, b) => a.time != b.time ? a.time.CompareTo(b.time) : a.pitch.CompareTo(b.pitch));

            loadedPath = path;
            lastExported = null;
            toSec = 0f;
            bool drums = tracks.Any(t => t.channels.Contains(9) && t.noteCount > 0);
            laneRule = drums ? LaneRule.DrumType : LaneRule.Contour;
            ApplyFilter();
        }
        catch (Exception e)
        {
            EditorUtility.DisplayDialog("MIDI Chart Tool", "Lỗi đọc MIDI: " + e.Message, "OK");
        }
    }

    private void ParseTrack(byte[] d, int p, int end, TrackInfo info)
    {
        long tick = 0;
        int status = 0;
        var open = new Dictionary<int, Note>();   // key = channel*128 + pitch

        while (p < end)
        {
            tick += ReadVar(d, ref p);
            int b = d[p];

            if (b == 0xFF)
            {
                int type = d[p + 1];
                p += 2;
                int len = (int)ReadVar(d, ref p);

                if (type == 0x03) info.name = Encoding.UTF8.GetString(d, p, len);
                if (type == 0x51 && len == 3)
                    tempos.Add(new TempoEvent { tick = tick, usPerQuarter = (d[p] << 16) | (d[p + 1] << 8) | d[p + 2] });
                if (type == 0x51 || type == 0x58)
                {
                    // Lưu lại để xuất: tick(8 byte) + type + data
                    byte[] ev = new byte[9 + len];
                    BitConverter.GetBytes(tick).CopyTo(ev, 0);
                    ev[8] = (byte)type;
                    Array.Copy(d, p, ev, 9, len);
                    metaTrackEvents.Add(ev);
                }
                p += len;
                if (type == 0x2F) break;   // hết track
                continue;
            }

            if (b == 0xF0 || b == 0xF7)
            {
                p++;
                int len = (int)ReadVar(d, ref p);
                p += len;
                continue;
            }

            if ((b & 0x80) != 0) { status = b; p++; }
            if (status == 0) { p++; continue; }   // dữ liệu hỏng: bỏ qua byte

            int hi = status & 0xF0, ch = status & 0x0F;

            if (hi == 0xC0 || hi == 0xD0) { p += 1; continue; }

            int a1 = d[p], a2 = d[p + 1];
            p += 2;

            int key = ch * 128 + a1;
            if (hi == 0x90 && a2 > 0)
            {
                // Nốt cùng cao độ chưa tắt mà bật lại -> đóng nốt cũ tại đây
                if (open.TryGetValue(key, out Note prev)) prev.endTick = tick;
                Note n = new Note { track = info.index, channel = ch, pitch = a1, velocity = a2, startTick = tick, endTick = tick };
                open[key] = n;
                allNotes.Add(n);

                info.noteCount++;
                info.channels.Add(ch);
                info.minPitch = Mathf.Min(info.minPitch, a1);
                info.maxPitch = Mathf.Max(info.maxPitch, a1);
            }
            else if (hi == 0x80 || (hi == 0x90 && a2 == 0))
            {
                if (open.TryGetValue(key, out Note n)) { n.endTick = tick; open.Remove(key); }
            }
        }

        // Nốt không có Note Off -> coi dài 1/16 nốt đen
        foreach (Note n in open.Values)
            if (n.endTick <= n.startTick) n.endTick = n.startTick + tpq / 4;
    }

    private double TickToSec(long tick)
    {
        double sec = 0;
        long prevTick = 0;
        int us = 500000;
        foreach (TempoEvent t in tempos)
        {
            if (t.tick >= tick) break;
            sec += (t.tick - prevTick) * (double)us / tpq / 1e6;
            prevTick = t.tick;
            us = t.usPerQuarter;
        }
        return sec + (tick - prevTick) * (double)us / tpq / 1e6;
    }

    private long SecToTick(double sec)
    {
        if (sec <= 0) return 0;
        double acc = 0;
        long prevTick = 0;
        int us = 500000;
        foreach (TempoEvent t in tempos)
        {
            double segSec = (t.tick - prevTick) * (double)us / tpq / 1e6;
            if (t.tick > prevTick && acc + segSec >= sec) break;
            acc += segSec;
            prevTick = t.tick;
            us = t.usPerQuarter;
        }
        return prevTick + (long)Math.Round((sec - acc) * 1e6 * tpq / us);
    }

    // ================= LỌC + XỬ LÝ =================

    private void ApplyFilter()
    {
        HashSet<int> keepTracks = new HashSet<int>(tracks.Where(t => t.include).Select(t => t.index));
        double to = toSec > 0 ? toSec : double.MaxValue;

        List<Note> list = allNotes.Where(n =>
            keepTracks.Contains(n.track) &&
            (channelFilter < 0 || n.channel == channelFilter) &&
            n.pitch >= minPitch && n.pitch <= maxPitch &&
            n.velocity >= minVelocity &&
            n.duration >= minDuration &&
            n.time >= fromSec && n.time <= to).Select(n => n.Clone()).ToList();   // bản sao: dữ liệu gốc giữ nguyên

        // Quantize theo tick (đúng cả khi bài đổi tempo)
        maxQuantShiftMs = avgQuantShiftMs = 0;
        int div = QuantDiv[quantIndex];
        double shiftSum = 0;
        foreach (Note n in list)
        {
            n.qTick = n.startTick;
            if (div > 0)
            {
                double grid = (double)tpq / div;
                n.qTick = (long)Math.Round(Math.Round(n.startTick / grid) * grid);
                float ms = (float)Math.Abs(TickToSec(n.qTick) - n.time) * 1000f;
                maxQuantShiftMs = Mathf.Max(maxQuantShiftMs, ms);
                shiftSum += ms;
            }
        }
        if (div > 0 && list.Count > 0) avgQuantShiftMs = (float)(shiftSum / list.Count);
        foreach (Note n in list)
        {
            double dur = n.duration;
            n.time = TickToSec(n.qTick);
            n.duration = dur;
        }
        list.Sort((a, b) => a.time != b.time ? a.time.CompareTo(b.time) : a.pitch.CompareTo(b.pitch));

        // Nhóm nốt cùng lúc (< 30 ms)
        var groups = new List<List<Note>>();
        foreach (Note n in list)
        {
            if (groups.Count > 0 && n.time - groups[groups.Count - 1][0].time < 0.03) groups[groups.Count - 1].Add(n);
            else groups.Add(new List<Note> { n });
        }

        // Chia làn từng nhóm; hợp âm -> 1 nốt mỗi làn (nếu cho phép) hoặc giữ 1 nốt
        var result = new List<Note>();
        int median = list.Count > 0 ? list.OrderBy(n => n.pitch).ElementAt(list.Count / 2).pitch : 60;
        int lastPitch = -1, lastLane = -1, same = 0, alt = 0;
        foreach (var g in groups)
        {
            Note top = g.OrderByDescending(n => n.pitch).First();
            int lane = PickLane(top, median, ref lastPitch, lastLane, ref alt);

            if (laneRule != LaneRule.Alternate && maxSameLane > 0 && lane == lastLane && same >= maxSameLane)
                lane = 1 - lane;

            if (allowChords && g.Count > 1)
            {
                // kick/snare thật -> theo loại; còn lại: thấp nhất trái, cao nhất phải
                Note a = g.OrderBy(n => n.pitch).First(), b = top;
                if (laneRule == LaneRule.DrumType)
                {
                    a = g.FirstOrDefault(n => DrumLane(n.pitch) == 0) ?? a;
                    b = g.FirstOrDefault(n => DrumLane(n.pitch) == 1) ?? b;
                }
                if (a != b)
                {
                    a.lane = 0; b.lane = 1;
                    result.Add(a); result.Add(b);
                    lastLane = -1; same = 0;
                    continue;
                }
            }

            top.lane = lane;
            result.Add(top);
            same = lane == lastLane ? same + 1 : 1;
            lastLane = lane;
        }

        // Khoảng cách tối thiểu (cùng làn và giữa 2 nốt bất kỳ, trừ 2 nốt của cùng 1 hợp âm)
        if (minGap > 0f)
        {
            var spaced = new List<Note>();
            double lastAny = double.MinValue;
            var lastLaneTime = new[] { double.MinValue, double.MinValue };
            foreach (Note n in result)
            {
                bool sameChord = spaced.Count > 0 && Math.Abs(n.time - spaced[spaced.Count - 1].time) < 0.001;
                if (!sameChord && n.time - lastAny < minGap) continue;
                if (n.time - lastLaneTime[n.lane] < minGap) continue;
                spaced.Add(n);
                lastAny = n.time;
                lastLaneTime[n.lane] = n.time;
            }
            result = spaced;
        }

        // Tối đa N nốt trong cửa sổ 1 giây trượt
        if (maxPerSecond > 0)
        {
            var capped = new List<Note>();
            var window = new Queue<double>();
            foreach (Note n in result)
            {
                while (window.Count > 0 && n.time - window.Peek() >= 1.0) window.Dequeue();
                if (window.Count >= maxPerSecond) continue;
                window.Enqueue(n.time);
                capped.Add(n);
            }
            result = capped;
        }

        // Hold: nốt đủ dài, cắt bớt để không đè nốt kế tiếp cùng làn
        for (int i = 0; i < result.Count; i++)
        {
            Note n = result[i];
            n.hold = false;
            if (!useHold || n.duration < holdMin) continue;
            double next = double.MaxValue;
            for (int j = i + 1; j < result.Count; j++)
                if (result[j].lane == n.lane) { next = result[j].time; break; }
            n.duration = Math.Min(n.duration, next - n.time - 0.25);   // = longNoteTailGap của MidiReader
            n.hold = n.duration >= holdMin;
        }

        filtered = result;
        Repaint();
    }

    private int PickLane(Note n, int median, ref int lastPitch, int lastLane, ref int alt)
    {
        int lane;
        switch (laneRule)
        {
            case LaneRule.PitchSplit: lane = n.pitch < splitPitch ? 0 : 1; break;
            case LaneRule.Alternate: lane = alt++ % 2; break;
            case LaneRule.DrumType: lane = DrumLane(n.pitch); break;
            default:
                if (lastPitch < 0) lane = n.pitch >= median ? 1 : 0;
                else if (n.pitch > lastPitch) lane = 1;
                else if (n.pitch < lastPitch) lane = 0;
                else lane = lastLane < 0 ? 0 : lastLane;
                break;
        }
        lastPitch = n.pitch;
        return lane;
    }

    // General MIDI: kick 35/36 trái; snare/clap 38/39/40 phải; hi-hat phải; tom thấp trái, còn lại phải
    private static int DrumLane(int pitch)
    {
        if (pitch == 35 || pitch == 36 || pitch == 41 || pitch == 43 || pitch == 45) return 0;
        return 1;
    }

    private static string DensityReport(List<Note> notes, double length)
    {
        StringBuilder sb = new StringBuilder("Mật độ (nốt / 10 giây):\n");
        int buckets = Mathf.Max(1, Mathf.CeilToInt((float)length / 10f));
        int[] count = new int[buckets];
        foreach (Note n in notes)
            count[Mathf.Clamp((int)(n.time / 10.0), 0, buckets - 1)]++;

        int max = Mathf.Max(1, count.Max());
        for (int i = 0; i < buckets; i++)
            sb.AppendLine($"{i * 10,4}-{i * 10 + 10,-4}s {new string('█', Mathf.CeilToInt(count[i] * 30f / max))} {count[i]}");

        sb.Append($"Trung bình {notes.Count / Math.Max(1.0, length):F2} nốt/giây");
        return sb.ToString();
    }

    // ================= XUẤT =================

    private string lastExported;

    private List<(long tick, byte[] data)> TempoTrack()
    {
        var t = metaTrackEvents
            .Select(ev => (BitConverter.ToInt64(ev, 0), MetaEvent(ev[8], ev.Skip(9).ToArray())))
            .OrderBy(e => e.Item1).ToList();
        if (!t.Any(e => e.Item2[1] == 0x51))
            t.Insert(0, (0L, MetaEvent(0x51, new byte[] { 0x07, 0xA1, 0x20 })));   // 120 BPM mặc định
        return t;
    }

    // Thời điểm (đã offset) -> tick theo bảng tempo gốc
    private long OutTick(Note n) => offsetSec == 0f ? n.qTick : SecToTick(n.time + offsetSec);

    private void ExportGameChart()
    {
        string name = Path.GetFileNameWithoutExtension(loadedPath);
        string path = EditorUtility.SaveFilePanel("Xuất chart cho game", MidiFolder, name + "_chart", "mid");
        if (string.IsNullOrEmpty(path)) return;

        int dropped = filtered.Count(n => n.time + offsetSec < 0);
        var notes = filtered.Where(n => n.time + offsetSec >= 0).ToList();

        var track = new List<(long tick, byte[] data)> { (0, MetaEvent(0x03, Encoding.UTF8.GetBytes("Drums (game chart)"))) };
        foreach (Note n in notes)
        {
            byte pitch = (byte)(n.lane == 0 ? 36 : 38);
            long start = OutTick(n);
            long end = n.hold ? SecToTick(n.time + offsetSec + n.duration) : start + Math.Max(1, tpq / 8);
            track.Add((start, new byte[] { 0x99, pitch, (byte)Mathf.Clamp(n.velocity, 1, 127) }));
            track.Add((Math.Max(start + 1, end), new byte[] { 0x89, pitch, 0 }));
        }
        track = track.OrderBy(e => e.Item1).ThenBy(e => (e.Item2[0] & 0xF0) == 0x80 ? 0 : 1).ToList();

        WriteMidiFile(path, TempoTrack(), track);

        // JSON để xem lại / đưa vào báo cáo (game không đọc file này)
        var sb = new StringBuilder();
        sb.Append("{\n  \"source\": \"").Append(Path.GetFileName(loadedPath)).Append("\",\n");
        sb.Append("  \"offset\": ").Append(offsetSec.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)).Append(",\n  \"notes\": [\n");
        for (int i = 0; i < notes.Count; i++)
        {
            Note n = notes[i];
            sb.Append("    {\"time\": ").Append((n.time + offsetSec).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture))
              .Append(", \"lane\": \"").Append(n.lane == 0 ? "L" : "R")
              .Append("\", \"type\": \"").Append(n.hold ? "hold" : "tap")
              .Append("\", \"duration\": ").Append((n.hold ? n.duration : 0).ToString("0.000", System.Globalization.CultureInfo.InvariantCulture))
              .Append("}").Append(i < notes.Count - 1 ? ",\n" : "\n");
        }
        sb.Append("  ]\n}\n");
        string json = Path.ChangeExtension(path, ".json");
        File.WriteAllText(json, sb.ToString(), new UTF8Encoding(false));

        lastExported = Path.GetFileName(path);
        AssetDatabase.Refresh();
        RefreshFileList();
        EditorUtility.DisplayDialog("MIDI Chart Tool",
            $"Đã xuất {notes.Count} nốt{(dropped > 0 ? $" (bỏ {dropped} nốt bị offset về trước 0s)" : "")}:\n{Path.GetFileName(path)}\n{Path.GetFileName(json)}\n\n" +
            "Gán vào LevelData bằng nút 'Gán chart vừa xuất' (Forced Track Index = -1). " +
            "Scene của màn đó cần MidiReader: Content Mode = Drums.", "OK");
    }

    private void AssignToLevel()
    {
        string msg = $"{targetLevel.name}:\n" +
                     $"  Midi File Name: {targetLevel.midiFileName} -> {lastExported}\n" +
                     $"  Forced Track Index: {targetLevel.forcedTrackIndex} -> -1\n" +
                     $"  Time Offset: giữ {targetLevel.timeOffset} (offset của tool đã nằm trong chart)\n";
        if (targetLevel.minNoteDistanceOverride > minGap + 0.001f)
            msg += $"\nChú ý: Min Note Distance Override = {targetLevel.minNoteDistanceOverride} lớn hơn khoảng cách tool đang dùng ({minGap}) -> game sẽ bỏ bớt nốt. Nên đặt về 0.";
        if (!EditorUtility.DisplayDialog("Gán chart vào LevelData?", msg, "Gán", "Huỷ")) return;

        Undo.RecordObject(targetLevel, "Gán chart MIDI");
        targetLevel.midiFileName = lastExported;
        targetLevel.forcedTrackIndex = -1;
        EditorUtility.SetDirty(targetLevel);
        AssetDatabase.SaveAssets();
    }

    private void ExportCsv()
    {
        string path = EditorUtility.SaveFilePanel("Xuất CSV", MidiFolder, Path.GetFileNameWithoutExtension(loadedPath) + "_notes", "csv");
        if (string.IsNullOrEmpty(path)) return;

        StringBuilder sb = new StringBuilder("time_sec,duration_sec,lane,type,pitch,velocity,track,channel\n");
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        foreach (Note n in filtered)
            sb.AppendLine($"{(n.time + offsetSec).ToString("F4", inv)},{n.duration.ToString("F4", inv)},{(n.lane == 0 ? "L" : "R")},{(n.hold ? "hold" : "tap")},{n.pitch},{n.velocity},{n.track},{n.channel + 1}");

        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        EditorUtility.RevealInFinder(path);
    }

    // MIDI giữ cao độ gốc (cho MidiReader chế độ Melody), không khoá làn
    private void ExportMidi()
    {
        string defName = Path.GetFileNameWithoutExtension(loadedPath) + "_clean";
        string path = EditorUtility.SaveFilePanel("Xuất MIDI sạch", MidiFolder, defName, "mid");
        if (string.IsNullOrEmpty(path)) return;

        var noteTrack = new List<(long tick, byte[] data)>
        {
            (0, MetaEvent(0x03, Encoding.UTF8.GetBytes("Main Melody (clean)")))
        };
        foreach (Note n in filtered.Where(n => n.time + offsetSec >= 0))
        {
            long start = OutTick(n);
            long endTick = Math.Max(start + 1, SecToTick(n.time + offsetSec + Math.Max(0.01, n.duration)));
            int ch = n.channel == 9 ? 0 : n.channel;   // tránh kênh trống để MidiReader Melody đọc được
            noteTrack.Add((start, new[] { (byte)(0x90 | ch), (byte)n.pitch, (byte)Mathf.Max(1, n.velocity) }));
            noteTrack.Add((endTick, new[] { (byte)(0x80 | ch), (byte)n.pitch, (byte)0 }));
        }
        // note-off trước note-on khi cùng tick
        noteTrack = noteTrack.OrderBy(e => e.Item1).ThenBy(e => (e.Item2[0] & 0xF0) == 0x80 ? 0 : 1).ToList();

        WriteMidiFile(path, TempoTrack(), noteTrack);
        lastExported = Path.GetFileName(path);
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("MIDI Chart Tool",
            $"Đã xuất {filtered.Count} nốt:\n{Path.GetFileName(path)}\n\n" +
            "Dùng với MidiReader chế độ Melody (game tự chia làn lại). Muốn giữ đúng làn đã chia -> 'Xuất chart cho game'.", "OK");
        RefreshFileList();
    }

    private void WriteMidiFile(string path, List<(long tick, byte[] data)> tempoTrack, List<(long tick, byte[] data)> noteTrack)
    {
        using (MemoryStream ms = new MemoryStream())
        {
            WriteStr(ms, "MThd"); WriteU32(ms, 6); WriteU16(ms, 1); WriteU16(ms, 2); WriteU16(ms, tpq);
            WriteTrack(ms, tempoTrack);
            WriteTrack(ms, noteTrack);
            File.WriteAllBytes(path, ms.ToArray());
        }
    }

    private static byte[] MetaEvent(int type, byte[] data)
    {
        List<byte> b = new List<byte> { 0xFF, (byte)type };
        b.AddRange(VarLen(data.Length));
        b.AddRange(data);
        return b.ToArray();
    }

    private static void WriteTrack(Stream s, List<(long tick, byte[] data)> events)
    {
        using (MemoryStream body = new MemoryStream())
        {
            long last = 0;
            foreach (var e in events)
            {
                byte[] dt = VarLen((int)Math.Max(0, e.tick - last));
                body.Write(dt, 0, dt.Length);
                body.Write(e.data, 0, e.data.Length);
                last = Math.Max(last, e.tick);
            }
            byte[] eot = { 0x00, 0xFF, 0x2F, 0x00 };
            body.Write(eot, 0, eot.Length);

            WriteStr(s, "MTrk");
            WriteU32(s, (uint)body.Length);
            body.WriteTo(s);
        }
    }

    // ================= BYTE HELPERS =================

    private static string ReadStr(byte[] d, ref int p, int n) { string s = Encoding.ASCII.GetString(d, p, n); p += n; return s; }
    private static uint ReadU32(byte[] d, ref int p) { uint v = (uint)(d[p] << 24 | d[p + 1] << 16 | d[p + 2] << 8 | d[p + 3]); p += 4; return v; }
    private static int ReadU16(byte[] d, ref int p) { int v = d[p] << 8 | d[p + 1]; p += 2; return v; }
    private static long ReadVar(byte[] d, ref int p)
    {
        long v = 0;
        while (true)
        {
            byte b = d[p++];
            v = (v << 7) | (uint)(b & 0x7F);
            if ((b & 0x80) == 0) return v;
        }
    }

    private static byte[] VarLen(int value)
    {
        List<byte> bytes = new List<byte> { (byte)(value & 0x7F) };
        value >>= 7;
        while (value > 0)
        {
            bytes.Insert(0, (byte)((value & 0x7F) | 0x80));
            value >>= 7;
        }
        return bytes.ToArray();
    }

    private static void WriteStr(Stream s, string t) { byte[] b = Encoding.ASCII.GetBytes(t); s.Write(b, 0, b.Length); }
    private static void WriteU32(Stream s, uint v) { s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }
    private static void WriteU16(Stream s, int v) { s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }
}
