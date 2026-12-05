using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Bảng kết thúc màn dùng chung cho mọi màn chơi.
///   Sao 1: điểm >= scoreForStar
///   Sao 2: combo cao nhất >= comboForStar
///   Sao 3: do từng màn quy định (Man1: ít Miss, Man2/Man3: hạ boss)
/// Thứ tự hiển thị giống nhau ở mọi màn: cuộn điểm -> cuộn coin -> từng hàng điều kiện.
/// Lưu kết quả (coin, kỷ lục, thống kê Good/Great/Perfect) vào PlayerDataManager đúng 1 lần.
/// </summary>
public abstract class EndGameBase : MonoBehaviour
{
    [System.Serializable]
    public class ConditionRow
    {
        [Tooltip("Chữ mô tả điều kiện (sẽ được gõ từng chữ)")]
        public TMP_Text label;
        [Tooltip("Dấu '-' / 'X' đỏ ở đầu hàng")]
        public TMP_Text status;
        [Tooltip("Sao nhỏ nằm ở hàng, sẽ bay lên ô sao chính (để tắt sẵn)")]
        public Image flyStar;
        [Tooltip("Ô sao chính trên hàng sao")]
        public Image mainStar;
        [Tooltip("Mẫu chữ. {0} = mốc cần đạt, {1} = số thực tế")]
        public string text = "";
    }

    [Header("References")]
    [SerializeField] protected ScoreSystem scoreSystem;
    [SerializeField] protected ComboSystem comboSystem;

    [Header("Level Data")]
    [SerializeField] protected int levelId = 1;

    [Header("Cuộn số")]
    [SerializeField] private float rollDuration = 1.5f;
    [Tooltip("Thời gian giữa 2 lần đổi chữ số ngẫu nhiên (giây)")]
    [SerializeField] private float rollInterval = 0.05f;
    [Tooltip("Giữ các chữ số cùng độ rộng để số không bị rung ngang khi cuộn")]
    [SerializeField] private bool useMonospace = true;
    [SerializeField] private float monospaceEm = 0.6f;

    [Header("Coin Reward")]
    [Tooltip("Thưởng LẦN ĐẦU đạt từng mốc sao của màn này: [0] = sao 1, [1] = sao 2, [2] = sao 3. " +
             "Chỉ nhận 1 lần cho mỗi mốc (lần sau đạt lại không được nữa)")]
    [SerializeField] private int[] firstStarBonus = { 300, 400, 500 };
    [Tooltip("Thưởng lần đầu tăng theo màn: x (1 + giá trị này x (levelId - 1)). 0.25 -> M1 x1, M2 x1.25, M3 x1.5, M4 x1.75")]
    [SerializeField, Min(0f)] private float firstBonusScalePerLevel = 0.25f;
    [Tooltip("Thưởng mỗi lượt chơi (kể cả chơi lại) khi đạt >= 1 sao")]
    [SerializeField, Min(0)] private int replayBaseCoin = 50;
    [Tooltip("Cộng thêm cho mỗi sao của lượt chơi (chơi lại vẫn nhận)")]
    [SerializeField, Min(0)] private int replayCoinPerStar = 50;

    [Header("Lượt chơi (tim)")]
    [Tooltip("Đạt >= 1 sao thì trả lại lượt đã dùng để vào màn (chỉ thua mới mất lượt)")]
    [SerializeField] private bool refundTurnOnWin = true;

    [SerializeField] private TMP_Text coinRewardText;

    [Header("Panel")]
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text scoreText;

    [Header("3 hàng điều kiện: 0 = điểm, 1 = combo, 2 = điều kiện riêng của màn")]
    [SerializeField] private ConditionRow[] rows = new ConditionRow[3];

    [Header("Sprite")]
    [SerializeField] private Sprite starOn;
    [SerializeField] private Sprite starOff;

    [Header("Mốc đạt sao")]
    [Tooltip("Bật = mốc sao tự tính theo số nốt thật của lượt chơi (đúng cho mọi màn / mọi bài). Tắt = dùng 2 số cố định bên dưới.")]
    [SerializeField] protected bool autoStarThresholds = true;
    [Tooltip("Sao 1: điểm >= tỉ lệ này x điểm tối đa (số nốt x điểm Perfect)")]
    [SerializeField, Range(0.1f, 1f)] protected float scoreStarRatio = 0.45f;
    [Tooltip("Sao 2: combo cao nhất >= tỉ lệ này x số nốt")]
    [SerializeField, Range(0.05f, 1f)] protected float comboStarRatio = 0.15f;
    [Tooltip("Mốc combo tối đa (cũ 100, hạ 50 cho dễ đạt 2 sao)")]
    [SerializeField, Min(1)] protected int comboStarCap = 50;
    [SerializeField] protected int scoreForStar = 10000;
    [SerializeField] protected int comboForStar = 20;

    [Header("Hiển thị")]
    [Tooltip("Chờ bao nhiêu giây sau khi bài kết thúc mới hiện bảng tổng kết")]
    [SerializeField] private float showDelay = 1f;
    [SerializeField] private float letterDelay = 0.04f;
    [SerializeField] private float rowPause = 0.25f;
    [SerializeField] private float flyDuration = 0.6f;
    [SerializeField] private float flyScale = 1.5f;
    [SerializeField] private float starPopScale = 1.4f;

    [Header("Bảng kết quả mới (neon, dựng bằng code)")]
    [Tooltip("Bật = dùng bảng kết quả mới cùng phong cách menu Pause. Tắt = dùng End Panel cũ trong scene")]
    [SerializeField] private bool useNewResultPanel = true;
    [SerializeField] private AudioClip starSfx;
    [SerializeField] private AudioClip rollTickSfx;

    [Header("HUD máu boss + thời gian bài (dựng bằng code)")]
    [Tooltip("Bật = hiện thanh máu boss + thanh thời gian neon ở giữa mép trên, ẩn TimeLineBar / HPBoss cũ trong scene")]
    [SerializeField] private bool showSongHud = true;
    [Tooltip("Vị trí so với giữa mép trên màn hình (khung 1920x1080). Y âm = dịch xuống")]
    [SerializeField] private Vector2 songHudPosition = new Vector2(0f, -18f);

    /// <summary>Bảng kết quả đang hiện / chuẩn bị hiện -> menu Pause không được mở chồng lên.</summary>
    public static bool ResultShowing { get; private set; }

    /// <summary>Vừa tính xong số sao, sắp hiện bảng kết quả (hiệu ứng pháo hoa khi thắng dùng).</summary>
    public static event System.Action<int> ResultStarsShown;

    /// <summary>Scene đang dùng bảng kết quả mới -> các panel kết quả cũ (ResultSystem) không tự hiện.</summary>
    public static bool UsingNewPanel { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { ResultShowing = false; UsingNewPanel = false; }

    [Header("Màu")]
    [SerializeField] private Color pendingColor = new Color(0.6f, 0.6f, 0.6f);
    [SerializeField] private Color successColor = new Color(0.4f, 1f, 0.4f);
    [SerializeField] private Color failColor = new Color(1f, 0.25f, 0.25f);

    private bool shown;
    private int earnedCoin;

    public int Stars { get; private set; }
    public int LevelId => levelId;

    // ================= HOOK CHO TỪNG MÀN =================

    /// <summary>Đăng ký / huỷ đăng ký sự kiện hết bài của spawner màn này.</summary>
    protected abstract void SubscribeSongEnded(bool subscribe);

    /// <summary>Sao thứ 3. <paramref name="arg0"/>/<paramref name="arg1"/> điền vào mẫu chữ của hàng 3.</summary>
    protected abstract bool EvaluateThirdStar(out object arg0, out object arg1);

    /// <summary>Màn chơi có cho hiện bảng kết quả không (ví dụ: đã Game Over thì không).</summary>
    protected virtual bool CanShowResult() => !IsAnyPlayerDead();

    /// <summary>
    /// Tổng số nốt của bài, lấy từ spawner khi bài đã bắt đầu (0 = chưa biết).
    /// Có số này thì mốc sao 1, 2 tính từ đầu bài -> thanh sao lúc chơi và bảng kết quả dùng CÙNG một mốc.
    /// </summary>
    protected virtual int LiveTotalNotes => 0;

    /// <summary>Tiến độ sao 3 lúc đang chơi (0..1, 1 = đã đạt). -1 = màn này không theo dõi được -> ẩn ô sao 3.</summary>
    protected virtual float LiveThirdStarProgress => -1f;

    /// <summary>Máu boss còn lại lúc đang chơi (1 = đầy, 0 = đã hạ). -1 = màn này không theo dõi được boss.</summary>
    public float LiveBossHpFraction
    {
        get
        {
            if (PracticeMode.InScene) return -1f;           // luyện tập: không boss -> HUD ẩn thanh máu
            float p = LiveThirdStarProgress;
            return p < 0f ? -1f : 1f - Mathf.Clamp01(p);
        }
    }

    /// <summary>Chữ ngắn dưới ô sao 3 trên thanh sao.</summary>
    protected virtual string ThirdStarShortLabel => "BOSS";

    [Header("Tên boss trên thanh máu (HUD)")]
    [Tooltip("Để trống = dùng tên mặc định của màn (Màn 1: VARGO). Chữ tiếng Anh để đúng font HollyBerryPop")]
    [SerializeField] private string bossName = "";

    // Tên 3 sao trên bảng kết quả (màn đổi theo cốt truyện). BossStarName trống = chữ trong scene
    protected virtual string ScoreStarName => "SCORE";
    protected virtual string ComboStarName => "COMBO";
    protected virtual string BossStarName => "";

    /// <summary>Mốc combo của sao 2. 0 = bài chưa bắt đầu.</summary>
    public int LiveComboGoal
    {
        get
        {
            if (LiveTotalNotes <= 0) return 0;
            ResolveStarThresholds(out _, out int goal);
            return goal;
        }
    }

    /// <summary>Tên mặc định của boss màn này khi ô Boss Name để trống.</summary>
    protected virtual string DefaultBossName => "BOSS";

    [Header("Câu kết nhiệm vụ (bảng kết quả, khi thắng)")]
    [Tooltip("Để trống = câu mặc định của màn. Chữ tiếng Anh (font HollyBerryPop không có tiếng Việt)")]
    [SerializeField, TextArea(1, 3)] private string winStory = "";

    /// <summary>Câu kết mặc định của màn (cốt truyện). Trống = không hiện.</summary>
    protected virtual string DefaultWinStory => "";

    public string WinStory => string.IsNullOrWhiteSpace(winStory) ? DefaultWinStory : winStory.Trim();

    /// <summary>Tên boss hiện trên thanh máu HUD.</summary>
    public string BossDisplayName => string.IsNullOrWhiteSpace(bossName) ? DefaultBossName : bossName.Trim().ToUpperInvariant();

    /// <summary>
    /// Thanh sao gọi mỗi khung hình: tiến độ 3 sao (0..1) + chữ dưới mỗi ô.
    /// Trả về false khi chưa biết mốc (bài chưa bắt đầu).
    /// </summary>
    public bool GetLiveStarProgress(float[] progress, string[] labels)
    {
        if (progress == null || progress.Length < 3 || labels == null || labels.Length < 3)
            return false;

        if (scoreSystem == null || LiveTotalNotes <= 0)
            return false;

        ResolveStarThresholds(out int scoreGoal, out int comboGoal);

        int score = scoreSystem.GetScore();
        int combo = comboSystem != null ? comboSystem.MaxCombo : 0;

        progress[0] = score >= scoreGoal ? 1f : Mathf.Clamp01((float)score / Mathf.Max(1, scoreGoal));
        progress[1] = combo >= comboGoal ? 1f : Mathf.Clamp01((float)combo / Mathf.Max(1, comboGoal));
        progress[2] = LiveThirdStarProgress;

        // Chưa đạt thì không bao giờ hiện 100% (tránh "100%" mà sao chưa sáng)
        int scorePct = progress[0] >= 1f ? 100 : Mathf.Min(99, Mathf.FloorToInt(progress[0] * 100f));
        labels[0] = "SCORE " + scorePct + "%";
        labels[1] = "COMBO " + Mathf.Min(combo, comboGoal) + "/" + comboGoal;
        labels[2] = progress[2] < 0f
            ? ThirdStarShortLabel
            : ThirdStarShortLabel + " " + (progress[2] >= 1f ? 100 : Mathf.Min(99, Mathf.FloorToInt(progress[2] * 100f))) + "%";

        return true;
    }

    /// <summary>Tiến độ hạ boss theo máu: 1 khi boss đã chết, còn lại tối đa 0.99.</summary>
    protected static float BossProgress(int currentHp, int maxHp, bool defeated)
    {
        if (defeated) return 1f;
        if (maxHp <= 0) return 0f;
        return Mathf.Min(0.99f, 1f - (float)currentHp / maxHp);
    }

    protected virtual void Awake()
    {
        if (scoreSystem == null) scoreSystem = FindFirstObjectByType<ScoreSystem>();
        if (comboSystem == null) comboSystem = FindFirstObjectByType<ComboSystem>();
    }

    protected virtual void Start()
    {
        shown = false;
        ResultShowing = false;
        UsingNewPanel = useNewResultPanel;

        if (endPanel != null)
            endPanel.SetActive(false);

        SubscribeSongEnded(true);

        if (showSongHud)
            NeonSongHUD.Create(this, songHudPosition);
    }

    protected virtual void OnDestroy()
    {
        SubscribeSongEnded(false);
    }

    /// <summary>Gọi khi bài hát kết thúc.</summary>
    protected void OnSongEnded()
    {
        if (shown || !CanShowResult()) return;
        ResultShowing = true;
        StartCoroutine(ShowRoutine());
    }

    protected static bool IsAnyPlayerDead()
    {
        foreach (PlayerHealth hp in FindObjectsByType<PlayerHealth>(FindObjectsSortMode.None))
        {
            if (hp.IsDead)
                return true;
        }
        return false;
    }

    // ================= XEM THỬ (không cần chơi hết bài) =================

    /// <summary>
    /// Hiện bảng kết quả mới với dữ liệu giả, KHÔNG lưu coin / kỷ lục. Chỉ dùng khi đang Play.
    /// Gọi từ menu Tools > BeatRun > Xem thử UI, hoặc chuột phải component -> "Xem thử bảng kết quả".
    /// Bấm nút bất kỳ trên bảng để đóng.
    /// </summary>
    public static void PreviewResultPanel(int stars)
    {
        if (!Application.isPlaying) { Debug.LogWarning("[EndGame] Bấm Play trước rồi mới xem thử."); return; }

        foreach (var old in FindObjectsByType<ResultPanelUI>(FindObjectsSortMode.None)) Destroy(old.gameObject);

        var host = FindFirstObjectByType<EndGameBase>();
        int lv = host != null ? host.levelId : LevelFlow.CurrentLevelId;
        stars = Mathf.Clamp(stars, 0, 3);

        var ui = ResultPanelUI.Create();
        if (host != null) { ui.starClip = host.starSfx; ui.tickClip = host.rollTickSfx; }
        System.Action close = () => { if (ui != null) Destroy(ui.gameObject); };
        ui.OnReplay = close; ui.OnNext = close; ui.OnHome = close;
        ui.StartCoroutine(ui.Play(new ResultPanelUI.Data
        {
            levelId = lv,
            score = 12345 + stars * 9000,
            maxCombo = 16 + stars * 30,
            coin = stars == 3 ? 1000 : stars == 2 ? 500 : stars == 1 ? 200 : 0,
            stars = stars,
            earned = new[] { stars >= 1, stars >= 2, stars >= 3 },
            captions = new[] { "SCORE 19,800", "COMBO 28", "DEFEAT BOSS" },
            perfect = 8 + stars * 20, great = 13, good = 7, miss = Mathf.Max(0, 72 - stars * 24),
            nextAvailable = true,
        }));
    }

    [ContextMenu("Xem thử bảng kết quả (3 sao)")] private void PreviewWin() => PreviewResultPanel(3);
    [ContextMenu("Xem thử bảng kết quả (1 sao)")] private void PreviewOne() => PreviewResultPanel(1);
    [ContextMenu("Xem thử bảng kết quả (thua)")] private void PreviewLose() => PreviewResultPanel(0);

    // ================= HIỂN THỊ =================

    private IEnumerator ShowRoutine()
    {
        shown = true;
        yield return new WaitForSecondsRealtime(showDelay);

        // Luyện tập / hướng dẫn: không sao, không vàng, không lưu kết quả, không hoàn lượt -> bảng riêng
        if (PracticeMode.InScene)
        {
            if (endPanel != null) endPanel.SetActive(false);
            PracticeResultUI.Show(scoreSystem, comboSystem);
            yield break;
        }

        // Thua trong lúc chờ hiện bảng
        if (!CanShowResult())
        {
            ResultShowing = false;
            yield break;
        }

        int score = scoreSystem != null ? scoreSystem.GetScore() : 0;
        int maxCombo = comboSystem != null ? comboSystem.MaxCombo : 0;

        bool third = EvaluateThirdStar(out object arg0, out object arg1);

        ResolveStarThresholds(out int scoreGoal, out int comboGoal);

        bool[] earned =
        {
            score >= scoreGoal,
            maxCombo >= comboGoal,
            third
        };

        string[] labels =
        {
            FormatRow(0, scoreGoal, score),
            FormatRow(1, comboGoal, maxCombo),
            FormatRow(2, arg0, arg1)
        };

        Stars = 0;
        foreach (bool e in earned)
            if (e) Stars++;

        // Đọc số sao cũ TRƯỚC khi lưu, để biết mốc sao nào là lần đầu đạt
        int previousBestStars = PlayerDataManager.Instance != null
            ? PlayerDataManager.Instance.GetBestStars(levelId)
            : 0;

        earnedCoin = CalculateCoinReward(Stars, previousBestStars);
        SaveResult(score, maxCombo, previousBestStars);
        ResultStarsShown?.Invoke(Stars);

        if (Stars > 0) PlayVictoryPose();

        if (useNewResultPanel)
        {
            if (endPanel != null) endPanel.SetActive(false);
            var ui = ResultPanelUI.Create();
            ui.starClip = starSfx;
            ui.tickClip = rollTickSfx;
            ui.OnReplay = LevelFlow.Retry;
            ui.OnNext = LevelFlow.NextLevel;
            ui.OnHome = LevelFlow.BackToSelect;

            string[] captions =
            {
                ScoreStarName + " " + scoreGoal.ToString("#,##0", CultureInfo.InvariantCulture),
                ComboStarName + " " + comboGoal,
                (string.IsNullOrEmpty(BossStarName) ? labels[2] ?? "" : BossStarName).ToUpperInvariant(),
            };

            // Sao sáng luôn từ trái qua phải (1 sao = sao trái): đưa điều kiện ĐÃ ĐẠT lên trước,
            // giữ thứ tự gốc trong mỗi nhóm; chữ dưới sao đi cùng điều kiện của nó
            int[] order = { 0, 1, 2 };
            System.Array.Sort(order, (a, b) => earned[a] != earned[b] ? (earned[a] ? -1 : 1) : a.CompareTo(b));
            bool[] shownEarned = new bool[3];
            string[] shownLabels = new string[3];
            string[] shownCaptions = new string[3];
            for (int i = 0; i < 3; i++)
            {
                shownEarned[i] = earned[order[i]];
                shownLabels[i] = labels[order[i]];
                shownCaptions[i] = captions[order[i]];
            }

            yield return ui.Play(new ResultPanelUI.Data
            {
                levelId = levelId,
                score = score,
                maxCombo = maxCombo,
                coin = earnedCoin,
                stars = Stars,
                earned = shownEarned,
                labels = shownLabels,
                captions = shownCaptions,
                perfect = scoreSystem != null ? scoreSystem.PerfectCount : 0,
                great = scoreSystem != null ? scoreSystem.GreatCount : 0,
                good = scoreSystem != null ? scoreSystem.GoodCount : 0,
                miss = scoreSystem != null ? scoreSystem.MissCount : 0,
                nextAvailable = LevelFlow.IsNextLevelAvailable(),
                story = WinStory,
            });
            yield break;
        }

        if (endPanel != null)
        {
            endPanel.SetActive(true);
            UpdateNextButton();
        }

        if (scoreText != null)
            yield return StartCoroutine(RollNumber(scoreText, score, ""));

        if (coinRewardText != null)
            yield return StartCoroutine(RollNumber(coinRewardText, earnedCoin, "+"));

        // Trạng thái ban đầu: mọi hàng là "-", chưa có chữ, sao tắt
        foreach (ConditionRow r in rows)
        {
            if (r == null) continue;

            if (r.label != null) r.label.text = "";

            if (r.status != null)
            {
                r.status.text = "-";
                r.status.color = pendingColor;
            }

            if (r.flyStar != null) r.flyStar.gameObject.SetActive(false);

            if (r.mainStar != null)
            {
                r.mainStar.sprite = starOff;
                r.mainStar.transform.localScale = Vector3.one;
            }
        }

        // Lần lượt từng hàng
        for (int i = 0; i < rows.Length && i < earned.Length; i++)
        {
            ConditionRow row = rows[i];
            if (row == null) continue;

            yield return new WaitForSecondsRealtime(rowPause);

            if (row.label != null)
            {
                row.label.color = pendingColor;

                for (int c = 1; c <= labels[i].Length; c++)
                {
                    row.label.text = labels[i].Substring(0, c);
                    yield return new WaitForSecondsRealtime(letterDelay);
                }
            }

            yield return new WaitForSecondsRealtime(0.15f);

            if (earned[i])
            {
                if (row.label != null) row.label.color = successColor;
                if (row.status != null) row.status.text = "";   // nhường chỗ cho sao nhỏ

                yield return StartCoroutine(FlyStar(row));
            }
            else
            {
                if (row.label != null) row.label.color = failColor;

                if (row.status != null)
                {
                    row.status.text = "X";
                    row.status.color = failColor;
                }
            }
        }
    }

    // Mốc sao 1 và 2. Tự tính: số nốt = Good + Great + Perfect + Miss của lượt này
    private void ResolveStarThresholds(out int scoreGoal, out int comboGoal)
    {
        scoreGoal = scoreForStar;
        comboGoal = comboForStar;

        if (!autoStarThresholds || scoreSystem == null)
            return;

        // Ưu tiên tổng nốt của bài (biết từ đầu) để mốc không đổi giữa lúc chơi và lúc kết thúc.
        // Màn không cung cấp thì đếm số nốt đã chấm như cũ.
        int notes = LiveTotalNotes > 0
            ? LiveTotalNotes
            : scoreSystem.GoodCount + scoreSystem.GreatCount + scoreSystem.PerfectCount + scoreSystem.MissCount;
        if (notes <= 0)
            return;

        // Làm tròn cho đẹp: điểm theo bội 100
        scoreGoal = Mathf.Max(100, Mathf.RoundToInt(notes * scoreSystem.PerfectScore * scoreStarRatio / 100f) * 100);
        comboGoal = Mathf.Clamp(Mathf.CeilToInt(notes * comboStarRatio), 1, comboStarCap);
    }

    private string FormatRow(int index, object arg0, object arg1)
    {
        if (rows == null || index >= rows.Length || rows[index] == null)
            return "";

        string template = rows[index].text ?? "";

        try
        {
            return string.Format(template, arg0, arg1);
        }
        catch (System.FormatException)
        {
            return template;
        }
    }

    private void SaveResult(int score, int maxCombo, int previousBestStars)
    {
        PlayerDataManager data = PlayerDataManager.Instance;

        if (data == null)
        {
            Debug.LogWarning("[EndGame] Không có PlayerDataManager (mở thẳng scene màn chơi?) - kết quả không được lưu.");
            return;
        }

        data.AddCoin(earnedCoin);

        // Kỷ lục + thống kê Good/Great/Perfect + tiến độ nhiệm vụ ngày (1 lần ghi file)
        data.RecordLevelResult(
            levelId, score, maxCombo,
            scoreSystem != null ? scoreSystem.GoodCount : 0,
            scoreSystem != null ? scoreSystem.GreatCount : 0,
            scoreSystem != null ? scoreSystem.PerfectCount : 0,
            Stars);

        // Thắng -> trả lại lượt (chỉ thua mới mất lượt). ShowRoutine chỉ chạy 1 lần nên không hoàn 2 lần
        if (refundTurnOnWin && Stars >= 1)
            data.RefundTurn();

        Debug.Log($"[EndGame] Level {levelId} | Stars: {Stars} (cũ: {previousBestStars}) | Coin: +{earnedCoin} | Score: {score} | MaxCombo: {maxCombo}" +
                  (scoreSystem != null ? $" | Miss: {scoreSystem.MissCount}" : ""));
    }

    // Nút "Next" trong bảng chỉ hiện khi vào được màn kế (đã mở khóa + có trong build)
    /// <summary>Thắng (có ít nhất 1 sao): nhân vật đang chơi chuyển sang tư thế ăn mừng (trigger Victory).</summary>
    private static void PlayVictoryPose()
    {
        foreach (GameObject go in GameObject.FindGameObjectsWithTag("Player"))
        {
            Animator a = go.GetComponentInChildren<Animator>();
            if (a == null || !AnimatorSafe.Has(a, "Victory")) continue;
            a.updateMode = AnimatorUpdateMode.UnscaledTime;   // bảng kết quả có thể dừng thời gian
            a.SetTrigger("Victory");
        }
    }

    private void UpdateNextButton()
    {
        foreach (Button b in endPanel.GetComponentsInChildren<Button>(true))
        {
            if (b.gameObject.name == "Next")
                b.gameObject.SetActive(LevelFlow.IsNextLevelAvailable());
        }
    }

    // ================= HIỆU ỨNG =================

    // Sao nhỏ ở hàng bay lên ô sao chính, rồi ô sao chính sáng + pop
    private IEnumerator FlyStar(ConditionRow row)
    {
        if (row.mainStar == null)
            yield break;

        if (row.flyStar != null)
        {
            Transform t = row.flyStar.transform;
            Vector3 startPos = t.position;
            Vector3 startScale = t.localScale;
            Vector3 endPos = row.mainStar.transform.position;

            row.flyStar.sprite = starOn;
            row.flyStar.gameObject.SetActive(true);

            float time = 0f;
            while (time < flyDuration)
            {
                time += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, time / flyDuration);

                t.position = Vector3.Lerp(startPos, endPos, k);

                // To lên giữa chặng bay cho có cảm giác "bay"
                float bump = Mathf.Sin(k * Mathf.PI);
                t.localScale = startScale * Mathf.Lerp(1f, flyScale, bump);

                yield return null;
            }

            t.position = startPos;
            t.localScale = startScale;
            row.flyStar.gameObject.SetActive(false);
        }

        row.mainStar.sprite = starOn;
        yield return StartCoroutine(Pop(row.mainStar.transform));
    }

    private IEnumerator Pop(Transform t)
    {
        const float dur = 0.2f;
        float time = 0f;

        while (time < dur)
        {
            time += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(time / dur);
            t.localScale = Vector3.one * Mathf.Lerp(starPopScale, 1f, k);
            yield return null;
        }

        t.localScale = Vector3.one;
    }

    // Cuộn số kiểu máy đánh bạc: chữ số trái chốt sớm, chữ số phải chốt cuối
    private IEnumerator RollNumber(TMP_Text label, int target, string prefix)
    {
        string final = prefix + target.ToString("#,##0", CultureInfo.InvariantCulture);
        int len = final.Length;

        int digitCount = 0;
        for (int i = 0; i < len; i++)
            if (char.IsDigit(final[i])) digitCount++;

        float[] lockTime = new float[len];
        int d = 0;
        for (int i = 0; i < len; i++)
        {
            if (!char.IsDigit(final[i])) continue;

            float p = digitCount > 1 ? (float)d / (digitCount - 1) : 1f;
            lockTime[i] = rollDuration * Mathf.Lerp(0.4f, 1f, p);
            d++;
        }

        char[] buffer = new char[len];
        float time = 0f;
        float nextChange = 0f;

        while (time < rollDuration)
        {
            time += Time.unscaledDeltaTime;

            if (time >= nextChange)
            {
                nextChange = time + rollInterval;

                for (int i = 0; i < len; i++)
                {
                    if (!char.IsDigit(final[i]) || time >= lockTime[i])
                        buffer[i] = final[i];
                    else
                        buffer[i] = (char)('0' + Random.Range(0, 10));
                }

                label.text = FormatRoll(new string(buffer));
            }

            yield return null;
        }

        label.text = FormatRoll(final);
        yield return StartCoroutine(Pop(label.transform));
    }

    private string FormatRoll(string s)
    {
        return useMonospace ? "<mspace=" + monospaceEm + "em>" + s + "</mspace>" : s;
    }

    // Coin = thưởng lần đầu cho các mốc sao MỚI đạt + thưởng chơi lại.
    // VD Màn 1: lần đầu 2 sao = 300 + 400 + (50 + 2x50) = 850; chơi lại 2 sao = 150; sau đó lên 3 sao = 500 + 200 = 700
    private int CalculateCoinReward(int stars, int previousBestStars)
    {
        stars = Mathf.Clamp(stars, 0, 3);
        if (stars <= 0) return 0;

        float scale = 1f + firstBonusScalePerLevel * Mathf.Max(0, levelId - 1);

        int firstBonus = 0;
        for (int s = Mathf.Max(0, previousBestStars); s < stars; s++)   // s = 0 là sao 1
        {
            if (firstStarBonus != null && s < firstStarBonus.Length)
                firstBonus += Mathf.Max(0, firstStarBonus[s]);
        }

        int replay = replayBaseCoin + replayCoinPerStar * stars;

        return Mathf.RoundToInt(firstBonus * scale) + replay;
    }
}
