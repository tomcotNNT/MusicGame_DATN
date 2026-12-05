using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gắn vào bảng Purchase (1 script duy nhất cho cả bảng).
/// Thêm từng gói vào List "Packs": kéo Button vào, chọn loại tiền, ghi số lượng.
/// Bấm nút nào sẽ cộng đúng số của gói đó vào currency (PlayerData.json).
/// </summary>
public class PurchasePanel : MonoBehaviour
{
    [Serializable]
    public class PurchasePack
    {
        [Tooltip("Tên gói (chỉ để dễ nhìn trong Inspector)")]
        public string name = "Pack";

        [Tooltip("Nút bấm của gói")]
        public Button button;

        [Tooltip("Loại tiền được cộng")]
        public CurrencyManager.CurrencyType currencyType = CurrencyManager.CurrencyType.Coin;

        [Tooltip("Số lượng được cộng khi bấm")]
        [Min(1)] public int amount = 100;

        [Tooltip("(Tùy chọn) Text hiển thị số lượng của gói")]
        public TMP_Text amountText;
    }

    [Header("Danh sách gói nạp")]
    [SerializeField] private List<PurchasePack> packs = new List<PurchasePack>();

    [Header("Hiển thị số lượng (tùy chọn)")]
    [Tooltip("Chữ phía trước số, VD: \"+\"")]
    [SerializeField] private string prefix = "";
    [Tooltip("Chữ phía sau số, VD: \" Coin\"")]
    [SerializeField] private string suffix = "";

    [Header("Nhãn DEMO (đồ án: nạp thử, không thanh toán thật)")]
    [SerializeField] private bool showDemoBadge = true;
    [SerializeField] private string demoLabel = "DEMO - FREE TEST PURCHASE, NO REAL MONEY";

    private void Awake()
    {
        foreach (PurchasePack pack in packs)
        {
            if (pack == null || pack.button == null)
                continue;

            PurchasePack p = pack; // tránh lỗi closure trong vòng lặp
            pack.button.onClick.AddListener(() => Buy(p));
        }

        // Nhãn chỉ để trang trí: lỗi gì cũng không được làm hỏng nút nạp / chặn scene
        if (showDemoBadge)
        {
            try { CreateDemoBadge(); }
            catch (Exception e) { Debug.LogWarning("PurchasePanel: không tạo được nhãn DEMO - " + e.Message); }
        }
    }

    private void Start()
    {
        RefreshTexts();
    }

    // Gắn dòng chữ DEMO lên đầu bảng nạp (cha chung của các gói: Canvas/PurchasePanel)
    private void CreateDemoBadge()
    {
        Button first = null;
        foreach (PurchasePack p in packs)
            if (p != null && p.button != null) { first = p.button; break; }
        if (first == null) return;

        Transform panel = first.transform;
        while (panel.parent != null && panel.parent.GetComponent<Canvas>() == null)
            panel = panel.parent;                       // đi lên tới con trực tiếp của Canvas
        if (panel.Find("DemoBadge") != null) return;

        // Lưu ý: bảng nạp đang TẮT lúc Awake -> TextMeshPro chưa khởi tạo material,
        // nên KHÔNG đặt outline/material bằng code (sẽ NullReference). Dùng nền tối phía sau cho dễ đọc.
        TMP_Text sample = first.GetComponentInChildren<TMP_Text>(true);

        var go = new GameObject("DemoBadge", typeof(RectTransform));
        go.transform.SetParent(panel, false);
        var bg = go.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.03f, 0.12f, 0.85f);
        bg.raycastTarget = false;
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -12f);
        rt.sizeDelta = new Vector2(1100f, 52f);

        var textGo = new GameObject("Text", typeof(RectTransform));
        textGo.transform.SetParent(go.transform, false);
        var trt = (RectTransform)textGo.transform;
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = trt.offsetMax = Vector2.zero;
        var t = textGo.AddComponent<TextMeshProUGUI>();
        if (sample != null && sample.font != null) t.font = sample.font;
        t.text = demoLabel;
        t.fontSize = 30;
        t.color = new Color32(255, 214, 64, 255);
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;

        go.transform.SetAsLastSibling();
    }

    private void OnValidate()
    {
        // Cập nhật text ngay trong Editor khi sửa số
        RefreshTexts();
    }

    private void OnDestroy()
    {
        foreach (PurchasePack pack in packs)
        {
            if (pack != null && pack.button != null)
                pack.button.onClick.RemoveAllListeners();
        }
    }

    private void RefreshTexts()
    {
        if (packs == null) return;

        foreach (PurchasePack pack in packs)
        {
            if (pack != null && pack.amountText != null)
                pack.amountText.text = prefix + pack.amount.ToString("N0") + suffix;
        }
    }

    private void Buy(PurchasePack pack)
    {
        AddCurrency(pack.currencyType, pack.amount);
    }

    /// <summary>Mua gói theo vị trí trong List (có thể gán vào OnClick nếu muốn).</summary>
    public void BuyByIndex(int index)
    {
        if (index < 0 || index >= packs.Count)
        {
            Debug.LogWarning("PurchasePanel: index gói không hợp lệ: " + index);
            return;
        }

        Buy(packs[index]);
    }

    /// <summary>Cộng tiền với loại và số lượng tùy ý (có thể gọi từ code khác).</summary>
    public static bool AddCurrency(CurrencyManager.CurrencyType type, int value)
    {
        if (PlayerDataManager.Instance == null)
        {
            Debug.LogWarning("PurchasePanel: Không tìm thấy PlayerDataManager trong scene!");
            return false;
        }

        if (value <= 0) return false;

        switch (type)
        {
            case CurrencyManager.CurrencyType.Coin:
                PlayerDataManager.Instance.AddPurchasedCoin(value);   // nạp không tính vào thành tựu "kiếm vàng"
                break;

            case CurrencyManager.CurrencyType.Diamond:
                PlayerDataManager.Instance.AddDiamond(value);
                break;
        }

        Debug.Log($"Đã cộng {value} {type}.");
        return true;
    }
}
