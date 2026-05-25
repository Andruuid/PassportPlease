using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GateCheck.UI
{
    internal static class GateCheckUiFactory
    {
        private static TMP_FontAsset fallbackFontAsset;
        private static bool fallbackFontResolved;

        public static RectTransform CreateCanvas(string name, Transform parent)
        {
            GameObject root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);

            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;

            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(MobileLayoutProfile.ReferenceWidth, MobileLayoutProfile.ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            root.AddComponent<GraphicRaycaster>();
            Image background = root.AddComponent<Image>();
            background.color = GateCheckTheme.Background;
            background.raycastTarget = false;

            RectTransform rect = root.GetComponent<RectTransform>();
            Stretch(rect);
            EnsureEventSystem();
            return rect;
        }

        public static RectTransform CreatePanel(Transform parent, string name, Color color)
        {
            GameObject panel = new GameObject(name, typeof(RectTransform));
            panel.transform.SetParent(parent, false);
            Image image = panel.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return panel.GetComponent<RectTransform>();
        }

        public static TMP_Text CreateText(Transform parent, string name, string value, float size, Color color, FontStyles style = FontStyles.Normal, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
        {
            GameObject textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
            ApplyTextFontFallback(text);
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.fontStyle = style;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Truncate;
            text.raycastTarget = false;
            return text;
        }

        public static Button CreateButton(Transform parent, string name, string label, Color color, Color textColor, float fontSize)
        {
            RectTransform rect = CreatePanel(parent, name, color);
            Image image = rect.GetComponent<Image>();
            image.raycastTarget = true;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = ButtonColors(color);

            TMP_Text buttonText = CreateText(rect, "Label", label, fontSize, textColor, FontStyles.Bold, TextAlignmentOptions.Center);
            buttonText.textWrappingMode = TextWrappingModes.NoWrap;
            buttonText.enableAutoSizing = true;
            buttonText.fontSizeMin = 9f;
            buttonText.fontSizeMax = fontSize;
            buttonText.overflowMode = TextOverflowModes.Ellipsis;
            Stretch(buttonText.rectTransform);
            buttonText.margin = new Vector4(4f, 3f, 4f, 3f);
            return button;
        }

        public static RectTransform CreateVerticalGroup(Transform parent, string name, float spacing, RectOffset padding, Color? background = null)
        {
            RectTransform rect = background.HasValue
                ? CreatePanel(parent, name, background.Value)
                : CreateEmpty(parent, name);

            VerticalLayoutGroup layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return rect;
        }

        public static RectTransform CreateHorizontalGroup(Transform parent, string name, float spacing, RectOffset padding, Color? background = null)
        {
            RectTransform rect = background.HasValue
                ? CreatePanel(parent, name, background.Value)
                : CreateEmpty(parent, name);

            HorizontalLayoutGroup layout = rect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.padding = padding;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return rect;
        }

        public static RectTransform CreateEmpty(Transform parent, string name)
        {
            GameObject empty = new GameObject(name, typeof(RectTransform));
            empty.transform.SetParent(parent, false);
            return empty.GetComponent<RectTransform>();
        }

        public static ScrollRect CreateScrollView(Transform parent, string name, bool horizontal, bool vertical)
        {
            RectTransform root = CreatePanel(parent, name, new Color(0f, 0f, 0f, 0f));
            ScrollRect scroll = root.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = horizontal;
            scroll.vertical = vertical;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = true;
            scroll.scrollSensitivity = 18f;

            RectTransform viewport = CreatePanel(root, "Viewport", new Color(0f, 0f, 0f, 0f));
            Image viewportImage = viewport.GetComponent<Image>();
            viewportImage.raycastTarget = true;
            Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = CreateEmpty(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(horizontal ? 0f : 1f, 1f);
            content.pivot = new Vector2(0f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;

            if (vertical)
            {
                VerticalLayoutGroup verticalLayout = content.gameObject.AddComponent<VerticalLayoutGroup>();
                verticalLayout.spacing = 8f;
                verticalLayout.padding = new RectOffset(0, 0, 0, 8);
                verticalLayout.childControlWidth = true;
                verticalLayout.childControlHeight = true;
                verticalLayout.childForceExpandWidth = true;
                verticalLayout.childForceExpandHeight = false;
            }
            else
            {
                HorizontalLayoutGroup horizontalLayout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
                horizontalLayout.spacing = 8f;
                horizontalLayout.padding = new RectOffset(0, 0, 0, 0);
                horizontalLayout.childControlWidth = true;
                horizontalLayout.childControlHeight = true;
                horizontalLayout.childForceExpandWidth = false;
                horizontalLayout.childForceExpandHeight = true;
            }

            ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = horizontal ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = vertical ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;

            scroll.viewport = viewport;
            scroll.content = content;
            return scroll;
        }

        public static LayoutElement Layout(GameObject gameObject, float minHeight = -1f, float preferredHeight = -1f, float flexibleHeight = -1f, float minWidth = -1f, float preferredWidth = -1f)
        {
            LayoutElement layout = gameObject.GetComponent<LayoutElement>();
            if (layout == null)
            {
                layout = gameObject.AddComponent<LayoutElement>();
            }

            if (minHeight >= 0f)
            {
                layout.minHeight = minHeight;
            }

            if (preferredHeight >= 0f)
            {
                layout.preferredHeight = preferredHeight;
            }

            if (flexibleHeight >= 0f)
            {
                layout.flexibleHeight = flexibleHeight;
            }

            if (minWidth >= 0f)
            {
                layout.minWidth = minWidth;
            }

            if (preferredWidth >= 0f)
            {
                layout.preferredWidth = preferredWidth;
            }

            return layout;
        }

        public static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public static void SetButtonColor(Button button, Color color)
        {
            Image image = button.targetGraphic as Image;
            if (image != null)
            {
                image.color = color;
            }

            button.colors = ButtonColors(color);
        }

        private static ColorBlock ButtonColors(Color color)
        {
            return new ColorBlock
            {
                normalColor = color,
                highlightedColor = Lerp(color, Color.white, 0.14f),
                pressedColor = Lerp(color, Color.black, 0.15f),
                selectedColor = Lerp(color, Color.white, 0.10f),
                disabledColor = new Color(color.r * 0.45f, color.g * 0.45f, color.b * 0.45f, 0.65f),
                colorMultiplier = 1f,
                fadeDuration = 0.08f
            };
        }

        private static Color Lerp(Color a, Color b, float t)
        {
            return new Color(
                Mathf.Lerp(a.r, b.r, t),
                Mathf.Lerp(a.g, b.g, t),
                Mathf.Lerp(a.b, b.b, t),
                Mathf.Lerp(a.a, b.a, t));
        }

        private static void ApplyTextFontFallback(TMP_Text text)
        {
            TMP_FontAsset fallback = GetFallbackFontAsset();
            if (fallback != null && text.font == null)
            {
                text.font = fallback;
            }
        }

        private static TMP_FontAsset GetFallbackFontAsset()
        {
            if (fallbackFontResolved)
            {
                return fallbackFontAsset;
            }

            fallbackFontResolved = true;
            try
            {
                if (TMP_Settings.defaultFontAsset != null)
                {
                    fallbackFontAsset = TMP_Settings.defaultFontAsset;
                    return fallbackFontAsset;
                }

                Font builtInFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (builtInFont == null)
                {
                    builtInFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }

                if (builtInFont != null)
                {
                    fallbackFontAsset = TMP_FontAsset.CreateFontAsset(builtInFont);
                }
            }
            catch (Exception)
            {
                fallbackFontAsset = null;
            }

            return fallbackFontAsset;
        }

        private static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystem = new GameObject("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }
    }
}
