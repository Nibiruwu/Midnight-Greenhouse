using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class NotificationUI : MonoBehaviour
{
    public static NotificationUI Instance;

    public enum NotificationType
    {
        Info,
        Success,
        Warning,
        Danger,
        Chronos
    }

    private class ToastEntry
    {
        public GameObject obj;
        public string message;
        public CanvasGroup cg;
        public float remainingHoldTime;
    }

    [Header("Pengaturan Notifikasi")]
    public int maxVisibleNotifications = 5;
    public float displayDuration = 3.2f;
    public float fadeDuration = 0.35f;

    private RectTransform containerRect;
    private Font uiFont;
    private readonly List<ToastEntry> activeToasts = new List<ToastEntry>();
    private string lastRemovedMessage;
    private float lastRemovedTime = -10f;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        BuildCanvas();
    }

    public static void Show(string message, NotificationType type = NotificationType.Info)
    {
        if (string.IsNullOrEmpty(message)) return;

        if (Instance == null)
        {
            GameObject obj = new GameObject("NotificationUI");
            Instance = obj.AddComponent<NotificationUI>();
        }

        Instance.PushNotification(message, type);
    }

    private void BuildCanvas()
    {
        uiFont = UIFontProvider.GetFont(false);

        GameObject canvasObj = new GameObject("NotificationCanvas");
        canvasObj.transform.SetParent(transform, false);

        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 150;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject containerObj = new GameObject("NotificationContainer");
        containerObj.transform.SetParent(canvasObj.transform, false);
        containerRect = containerObj.AddComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(1f, 1f);
        containerRect.anchorMax = new Vector2(1f, 1f);
        containerRect.pivot = new Vector2(1f, 1f);
        containerRect.anchoredPosition = new Vector2(-20f, -20f);
        containerRect.sizeDelta = new Vector2(520f, 360f);

        VerticalLayoutGroup layout = containerObj.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 4f; // Tighter vertical gap between stacked notifications
        layout.childAlignment = TextAnchor.UpperRight;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
    }

    private void PushNotification(string message, NotificationType type)
    {
        if (containerRect == null)
        {
            BuildCanvas();
        }

        // Prevent duplicate notifications from showing twice or more
        for (int i = activeToasts.Count - 1; i >= 0; i--)
        {
            ToastEntry entry = activeToasts[i];
            if (entry.obj == null)
            {
                activeToasts.RemoveAt(i);
                continue;
            }

            if (string.Equals(entry.message, message, StringComparison.Ordinal))
            {
                entry.remainingHoldTime = displayDuration;
                return;
            }
        }

        if (string.Equals(lastRemovedMessage, message, StringComparison.Ordinal) &&
            Time.unscaledTime - lastRemovedTime < 1.0f)
        {
            return;
        }

        while (activeToasts.Count >= maxVisibleNotifications)
        {
            ToastEntry oldest = activeToasts[0];
            activeToasts.RemoveAt(0);
            if (oldest.obj != null) Destroy(oldest.obj);
        }

        GameObject toastObj = new GameObject("Toast");
        toastObj.transform.SetParent(containerRect, false);

        CanvasGroup cg = toastObj.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.blocksRaycasts = false;
        cg.interactable = false;

        Image bg = toastObj.AddComponent<Image>();
        bg.color = new Color(0.10f, 0.13f, 0.15f, 0.88f);
        bg.raycastTarget = false;

        Color accent = GetDesaturatedAccentColor(type);

        Outline border = toastObj.AddComponent<Outline>();
        border.effectColor = new Color(accent.r, accent.g, accent.b, 0.78f);
        border.effectDistance = new Vector2(1.5f, -1.5f);

        HorizontalLayoutGroup hLayout = toastObj.AddComponent<HorizontalLayoutGroup>();
        hLayout.padding = new RectOffset(12, 14, 6, 6);
        hLayout.spacing = 8f;
        hLayout.childAlignment = TextAnchor.MiddleLeft;
        hLayout.childControlWidth = true;
        hLayout.childControlHeight = true;
        hLayout.childForceExpandWidth = false;
        hLayout.childForceExpandHeight = false;

        ContentSizeFitter fitter = toastObj.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Desaturated color indicator strip on the left
        GameObject barObj = new GameObject("AccentBar");
        barObj.transform.SetParent(toastObj.transform, false);
        Image barImg = barObj.AddComponent<Image>();
        barImg.color = accent;
        barImg.raycastTarget = false;
        LayoutElement barLE = barObj.AddComponent<LayoutElement>();
        barLE.minWidth = 5f;
        barLE.preferredWidth = 5f;
        barLE.minHeight = 20f;
        barLE.flexibleHeight = 1f;

        // Notification message text using Pixelify Sans
        GameObject textObj = new GameObject("MessageText");
        textObj.transform.SetParent(toastObj.transform, false);
        Text textComp = textObj.AddComponent<Text>();
        textComp.font = uiFont;
        textComp.text = message;
        textComp.fontSize = 19;
        textComp.color = new Color(0.89f, 0.90f, 0.88f, 1f);
        textComp.alignment = TextAnchor.MiddleLeft;
        textComp.horizontalOverflow = HorizontalWrapMode.Wrap;
        textComp.verticalOverflow = VerticalWrapMode.Overflow;
        textComp.raycastTarget = false;

        Outline textOutline = textObj.AddComponent<Outline>();
        textOutline.effectColor = new Color(0f, 0f, 0f, 0.82f);
        textOutline.effectDistance = new Vector2(1f, -1f);

        LayoutElement textLE = textObj.AddComponent<LayoutElement>();
        textLE.preferredWidth = 440f;

        ToastEntry newEntry = new ToastEntry
        {
            obj = toastObj,
            message = message,
            cg = cg,
            remainingHoldTime = displayDuration
        };

        activeToasts.Add(newEntry);
        StartCoroutine(AnimateToast(newEntry));
    }

    private IEnumerator AnimateToast(ToastEntry entry)
    {
        float t = 0f;
        float fadeInTime = 0.18f;
        while (t < fadeInTime)
        {
            if (entry.obj == null) yield break;
            t += Time.unscaledDeltaTime;
            entry.cg.alpha = Mathf.Clamp01(t / fadeInTime);
            yield return null;
        }
        if (entry.obj == null) yield break;
        entry.cg.alpha = 1f;

        while (entry.remainingHoldTime > 0f)
        {
            if (entry.obj == null) yield break;
            entry.remainingHoldTime -= Time.unscaledDeltaTime;
            yield return null;
        }

        t = 0f;
        while (t < fadeDuration)
        {
            if (entry.obj == null) yield break;
            t += Time.unscaledDeltaTime;
            entry.cg.alpha = 1f - Mathf.Clamp01(t / fadeDuration);
            yield return null;
        }

        if (entry.obj != null)
        {
            lastRemovedMessage = entry.message;
            lastRemovedTime = Time.unscaledTime;
            activeToasts.Remove(entry);
            Destroy(entry.obj);
        }
    }

    private Color GetDesaturatedAccentColor(NotificationType type)
    {
        switch (type)
        {
            case NotificationType.Success: return new Color(0.45f, 0.60f, 0.50f, 1f); // Dusty sage
            case NotificationType.Warning: return new Color(0.72f, 0.61f, 0.44f, 1f); // Muted antique ochre
            case NotificationType.Danger:  return new Color(0.68f, 0.43f, 0.44f, 1f); // Dusty crimson
            case NotificationType.Chronos: return new Color(0.47f, 0.63f, 0.69f, 1f); // Muted slate-cyan
            default:                       return new Color(0.56f, 0.62f, 0.64f, 1f); // Desaturated steel
        }
    }
}
