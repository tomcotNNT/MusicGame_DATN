using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Popup "DAILY REWARD" 7 ngày, tự tạo bằng code (không cần kéo thả trong scene).
/// Hiện 1 lần/ngày khi vào scene chọn màn (SelectSong) nếu hôm nay chưa nhận.
/// Nhận liên tiếp mỗi ngày -> phần thưởng tăng dần, ngày 7 thưởng Kim cương lớn; bỏ 1 ngày -> về lại ngày 1.
/// Mục đích: kéo người chơi quay lại hằng ngày + là nguồn Kim cương đều đặn cho chỗ tiêu "Hồi đầy lượt".
/// Chỉ dùng API có sẵn (AddCoin / AddDiamond) và trường mới PlayerData.loginReward.
/// </summary>
public class DailyLoginReward : MonoBehaviour
{
    // Tạm ẩn popup thưởng đăng nhập (03/12/2026), đổi thành true để bật lại. static readonly: tránh cảnh báo code không chạy tới
    private static readonly bool Enabled = false;

    private const string TargetScene = "SelectSong";
    private const float ShowDelay = 0.6f;            // chờ SceneFader mờ vào xong

    private struct Reward { public int coin, diamond; }

    // Ngày 1..7. Tổng 1 vòng: 2 400 vàng + 35 kim cương (≈ 1,5 lần hồi đầy lượt / tuần)
    private static readonly Reward[] Rewards =
    {
        new Reward { coin = 200 },
        new Reward { coin = 300 },
        new Reward { diamond = 5 },
        new Reward { coin = 500 },
        new Reward { coin = 600 },
        new Reward { coin = 800 },
        new Reward { diamond = 30 },
    };

    private static DailyLoginReward instance;

    private GameObject root;
    private Image[] tiles;
    private TMP_Text[] tileTexts;
    private TMP_Text infoText;


    private bool checkedThisScene;
    private float sceneTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("DailyLoginReward (auto)");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<DailyLoginReward>();
    }

    private void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }
    private void OnDisable() { SceneManager.sceneLoaded -= OnSceneLoaded; }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void OnSceneLoaded(Scene s, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        checkedThisScene = false;
        sceneTime = 0f;
        Hide();                                      // không để popup đè lên màn chơi
    }

    private void Update()
    {
        if (!Enabled) return;
        if (checkedThisScene) return;
        if (SceneManager.GetActiveScene().name != TargetScene) { checkedThisScene = true; return; }

        sceneTime += Time.unscaledDeltaTime;
        if (sceneTime < ShowDelay) return;

        PlayerDataManager pdm = PlayerDataManager.Instance;
        if (pdm == null || pdm.Data == null) return; // chờ PlayerDataManager nạp xong

        checkedThisScene = true;
        if (CanClaimToday(pdm.Data)) Show();
    }

    // ---------------------------------------------------------------- Logic
    private static LoginRewardData GetData(PlayerData data)
    {
        if (data.loginReward == null) data.loginReward = new LoginRewardData();
        return data.loginReward;
    }

    private static bool CanClaimToday(PlayerData data)
    {
        return GetData(data).lastClaimDay != DailyMissions.Today;
    }

    /// <summary>Ngày (0..6) sẽ nhận hôm nay: liên tiếp từ hôm qua thì +1, còn lại về 0.</summary>
    private static int TodayIndex(PlayerData data)
    {
        LoginRewardData d = GetData(data);
        string yesterday = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
        if (d.lastClaimDay == yesterday && d.streak > 0)
            return d.streak % Rewards.Length;        // ngày 7 xong -> quay về ngày 1
        return 0;
    }

    private void Claim()
    {
        PlayerDataManager pdm = PlayerDataManager.Instance;
        if (pdm == null || pdm.Data == null || !CanClaimToday(pdm.Data)) { Hide(); return; }

        int index = TodayIndex(pdm.Data);
        LoginRewardData d = GetData(pdm.Data);
        d.lastClaimDay = DailyMissions.Today;
        d.streak = index + 1;

        // Ghi ngày nhận TRƯỚC khi cộng tiền: AddCoin/AddDiamond tự SaveData -> 1 lần ghi chứa cả hai
        Reward r = Rewards[index];
        if (r.coin > 0) pdm.AddCoin(r.coin);
        if (r.diamond > 0) pdm.AddDiamond(r.diamond);
        if (r.coin <= 0 && r.diamond <= 0) pdm.SaveData();

        Debug.Log($"[DailyLogin] Ngày {index + 1}: +{r.coin} vàng, +{r.diamond} kim cương.");
        Hide();
    }

    // ---------------------------------------------------------------- UI
    private void Show()
    {
        if (root == null) Build();
        root.SetActive(true);
        Refresh();
    }

    private void Hide()
    {
        if (root != null) root.SetActive(false);
    }

    private void Build()
{
    TMP_FontAsset font = Resources.Load<TMP_FontAsset>(
    "Font/HollyBerryPop-LVxvE SDF");

if (font == null)
{
    Debug.LogWarning("Khong tim thay Font HollyBerryPop!");
    font = NeonUI.FindGameFont();
}
else
{
    Debug.Log("Da tai Font HollyBerryPop thanh cong!");
}

        root = new GameObject("DailyLoginCanvas");
        root.transform.SetParent(transform, false);
        NeonUI.MakeCanvas(root, 30500);              // dưới TurnShopPopup (31000) và SceneFader (32000)

        var dim = NeonUI.Img("Dim", root.transform, null, NeonUI.Dim, Vector2.zero, false);
        NeonUI.Stretch(dim.rectTransform);

        var frame = NeonUI.Img("Frame", root.transform, NeonUI.FrameSprite(), Color.white, new Vector2(1240f, 600f));
        Transform p = frame.transform;

        NeonUI.Text("Title", p, "DAILY REWARD", 60, NeonUI.Pink, new Vector2(0, 215), new Vector2(1100, 80), font);
        infoText = NeonUI.Text("Info", p, "", 30, NeonUI.Cyan, new Vector2(0, 145), new Vector2(1100, 50), font);

        tiles = new Image[Rewards.Length];
        tileTexts = new TMP_Text[Rewards.Length];
        const float step = 160f;
        float startX = -step * (Rewards.Length - 1) / 2f;
        for (int i = 0; i < Rewards.Length; i++)
        {
            Image tile = NeonUI.Img("Day" + (i + 1), p, NeonUI.ButtonSprite(), NeonUI.Slate, new Vector2(145f, 180f));
            tile.rectTransform.anchoredPosition = new Vector2(startX + step * i, 10f);
            tiles[i] = tile;

            Reward r = Rewards[i];
            string amount = r.diamond > 0 ? r.diamond + "\nDIAMONDS" : r.coin + "\nGOLD";
            tileTexts[i] = NeonUI.Text("Label", tile.rectTransform, "DAY " + (i + 1) + "\n\n" + amount, 24,
                Color.white, Vector2.zero, new Vector2(140f, 170f), font);
        }

        NeonUI.MakeButton(p, "CLAIM", NeonUI.Mint, new Vector2(-150, -190), new Vector2(380, 90), 34, Claim, font);
        NeonUI.MakeButton(p, "LATER", NeonUI.Slate, new Vector2(190, -190), new Vector2(240, 80), 30, Hide, font);
    }

    private void Refresh()
    {
        PlayerDataManager pdm = PlayerDataManager.Instance;
        if (pdm == null || pdm.Data == null) return;

        int today = TodayIndex(pdm.Data);
        for (int i = 0; i < tiles.Length; i++)
        {
            Color c = i < today ? NeonUI.Violet : i == today ? NeonUI.Yellow : NeonUI.Slate;
            tiles[i].color = c;
            tileTexts[i].color = i == today ? NeonUI.Ink : Color.white;
            tileTexts[i].outlineWidth = i == today ? 0f : 0.2f;
        }

        infoText.text = today == 0
            ? "Log in daily for bigger rewards - day 7: 30 diamonds!"
            : $"{today} day streak - don't miss tomorrow!";
    }
}
