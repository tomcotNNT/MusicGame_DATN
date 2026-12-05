using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Thông báo ngắn tự mất (chữ tiếng Anh), dùng ở bất kỳ scene nào: NeonToast.Show("...").</summary>
public class NeonToast : MonoBehaviour
{
    private const float ShowTime = 2.2f;

    private static NeonToast instance;

    private CanvasGroup group;
    private RectTransform bar;
    private TMP_Text label;
    private float t;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { instance = null; }

    public static void Show(string message)
    {
        if (instance == null)
        {
            instance = new GameObject("NeonToast (auto)").AddComponent<NeonToast>();
            instance.Build();
        }
        instance.label.text = message;
        instance.t = 0f;
        instance.Animate();
    }

    private void Build()
    {
        NeonUI.MakeCanvas(gameObject, 31500);            // trên popup hết lượt, dưới SceneFader
        group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        bar = NeonUI.Img("Toast", transform, NeonUI.ThinFrameSprite(), Color.white, new Vector2(900, 110)).rectTransform;
        label = NeonUI.Text("Label", bar, "", 38, NeonUI.Yellow, Vector2.zero, new Vector2(820, 80), NeonUI.FindGameFont());
        label.enableAutoSizing = true;
        label.fontSizeMin = 20f;
        label.fontSizeMax = 38f;
    }

    private void Update()
    {
        t += Time.unscaledDeltaTime;
        if (t >= ShowTime) { Destroy(gameObject); return; }
        Animate();
    }

    private void Animate()
    {
        float k = NeonUI.EaseOut(Mathf.Clamp01(t / 0.2f));
        group.alpha = Mathf.Min(k, Mathf.Clamp01((ShowTime - t) / 0.4f));
        bar.anchoredPosition = new Vector2(0f, 300f - 30f * (1f - k));
    }
}
