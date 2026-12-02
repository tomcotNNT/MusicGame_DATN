using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PasswordToggle : MonoBehaviour
{
    [Header("Password Input")]
    public TMP_InputField passwordInput;

    [Header("Eye Icon")]
    public Image eyeIcon;
    public Sprite eyeOpen;
    public Sprite eyeClosed;

    private bool isVisible = false;

    private void OnEnable()
    {
        isVisible = false;
        UpdatePassword();
    }

    public void TogglePassword()
    {
        isVisible = !isVisible;
        UpdatePassword();
    }

    private void UpdatePassword()
    {
        if (passwordInput == null) return;

        passwordInput.contentType = isVisible
            ? TMP_InputField.ContentType.Standard
            : TMP_InputField.ContentType.Password;

        passwordInput.ForceLabelUpdate();

        if (eyeIcon != null)
        {
            eyeIcon.sprite = isVisible
                ? eyeOpen
                : eyeClosed;
        }
    }
}