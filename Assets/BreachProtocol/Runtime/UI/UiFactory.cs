using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace BreachProtocol
{
    // 统一的战术视觉语言：低饱和灰黑底、灰绿信息色，橙色只用于危险和关键行动。
    public static class UiTheme
    {
        public static readonly Color BgDeep = new Color(0.027f, 0.032f, 0.030f, 1f);
        public static readonly Color Panel = new Color(0.052f, 0.061f, 0.056f, 0.86f);
        public static readonly Color PanelSolid = new Color(0.052f, 0.060f, 0.055f, 0.97f);
        public static readonly Color Card = new Color(0.078f, 0.089f, 0.082f, 0.84f);
        public static readonly Color CardRaised = new Color(0.108f, 0.122f, 0.110f, 0.92f);
        public static readonly Color Border = new Color(0.56f, 0.62f, 0.56f, 0.34f);
        public static readonly Color BorderStrong = new Color(0.66f, 0.73f, 0.66f, 0.76f);
        public static readonly Color Text = new Color(0.95f, 0.95f, 0.90f, 1f);
        public static readonly Color TextSecondary = new Color(0.72f, 0.75f, 0.69f, 1f);
        public static readonly Color TextMuted = new Color(0.50f, 0.55f, 0.50f, 1f);
        public static readonly Color Orange = new Color(0.94f, 0.36f, 0.10f, 1f);
        public static readonly Color OrangeBright = new Color(1f, 0.54f, 0.20f, 1f);
        public static readonly Color Cyan = new Color(0.42f, 0.73f, 0.64f, 1f);
        public static readonly Color Green = new Color(0.50f, 0.78f, 0.55f, 1f);
        public static readonly Color Gold = new Color(0.93f, 0.69f, 0.28f, 1f);
        public static readonly Color Red = new Color(0.95f, 0.28f, 0.20f, 1f);
        public static readonly Color Violet = new Color(0.64f, 0.59f, 0.76f, 1f);

        public static Color A(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }

    public static class UiFactory
    {
        private static Font _font;
        private static Font _displayFont;
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();
        private static readonly Queue<string> SpriteCacheOrder = new Queue<string>();
        private static readonly Dictionary<string, Sprite> SceneSpriteCache = new Dictionary<string, Sprite>();
        private static readonly Queue<string> SceneSpriteCacheOrder = new Queue<string>();
        private const int SpriteCacheLimit = 64;
        private const int SceneSpriteCacheLimit = 4;

        public static Font ChineseFont
        {
            get
            {
                if (_font)
                    return _font;
                _font = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Noto Sans CJK SC", "Arial Unicode MS" }, 24);
                if (!_font)
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        public static Font DisplayFont
        {
            get
            {
                if (_displayFont)
                    return _displayFont;
                _displayFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Segoe UI Semibold", "Segoe UI", "Bahnschrift", "Arial" }, 32);
                if (!_displayFont)
                    _displayFont = ChineseFont;
                return _displayFont;
            }
        }

        public static Canvas CreateCanvas(string name, Transform parent, int sortingOrder = 0)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        public static void EnsureEventSystem(Transform parent, InputActionAsset preferredActions)
        {
            EventSystem existing = UnityEngine.Object.FindObjectOfType<EventSystem>();
            if (existing)
            {
                if (BreachGame.Instance && !existing.transform.IsChildOf(BreachGame.Instance.transform))
                    existing.transform.SetParent(BreachGame.Instance.transform, false);
                return;
            }

            Transform root = BreachGame.Instance ? BreachGame.Instance.transform : parent;
            GameObject go = new GameObject("EventSystem");
            go.SetActive(false);
            go.transform.SetParent(root, false);
            go.AddComponent<EventSystem>();
            InputSystemUIInputModule module = go.AddComponent<InputSystemUIInputModule>();
            InputActionAsset asset = preferredActions != null ? preferredActions : InputSystem.actions;
            if (asset != null && asset.FindActionMap("UI", false) != null)
            {
                module.actionsAsset = asset;
                module.point = InputActionReference.Create(asset.FindAction("UI/Point", true));
                module.move = InputActionReference.Create(asset.FindAction("UI/Navigate", true));
                module.submit = InputActionReference.Create(asset.FindAction("UI/Submit", true));
                module.cancel = InputActionReference.Create(asset.FindAction("UI/Cancel", true));
                module.leftClick = InputActionReference.Create(asset.FindAction("UI/Click", true));
                module.scrollWheel = InputActionReference.Create(asset.FindAction("UI/ScrollWheel", true));
            }
            else
                module.AssignDefaultActions();
            go.SetActive(true);
        }

        public static RectTransform Rect(GameObject go, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            if (!rt)
                rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(GameObject go, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            RectTransform rt = go.GetComponent<RectTransform>();
            if (!rt)
                rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        public static Image Panel(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Rect(go, anchor, pivot, position, size);
            Image image = go.GetComponent<Image>();
            image.color = color;
            return image;
        }

        public static Sprite LoadSprite(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath))
                return null;
            bool sceneBackground = IsSceneSpritePath(resourcePath);
            Dictionary<string, Sprite> cache = sceneBackground ? SceneSpriteCache : SpriteCache;
            Queue<string> order = sceneBackground ? SceneSpriteCacheOrder : SpriteCacheOrder;
            if (cache.TryGetValue(resourcePath, out Sprite cached) && cached)
                return cached;
            Sprite sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite)
            {
                cache[resourcePath] = sprite;
                order.Enqueue(resourcePath);
                int limit = sceneBackground ? SceneSpriteCacheLimit : SpriteCacheLimit;
                while (cache.Count > limit && order.Count > 0)
                {
                    string oldest = order.Dequeue();
                    // 只从字典移出引用，不销毁 Sprite，当前界面仍可能在显示它。
                    cache.Remove(oldest);
                }
            }
            return sprite;
        }

        /// <summary>移除缓存的精灵引用，供场景切换或后续内存回收使用。</summary>
        public static void ClearSpriteCache()
        {
            SpriteCache.Clear();
            SpriteCacheOrder.Clear();
            SceneSpriteCache.Clear();
            SceneSpriteCacheOrder.Clear();
        }

        private static bool IsSceneSpritePath(string resourcePath)
        {
            return resourcePath.StartsWith("Art/Scenes/", StringComparison.Ordinal) ||
                   resourcePath.StartsWith("Art/Spare/Scenes/", StringComparison.Ordinal);
        }

        public static Image Picture(Transform parent, string name, string resourcePath, Color tint,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, bool preserveAspect = true)
        {
            Image image = Panel(parent, name, tint, anchor, pivot, position, size);
            Sprite sprite = LoadSprite(resourcePath);
            image.sprite = sprite;
            image.preserveAspect = preserveAspect;
            image.raycastTarget = false;
            if (!sprite)
                image.color = new Color(tint.r, tint.g, tint.b, 0f);
            return image;
        }

        public static Image Sliced(Transform parent, string name, string spriteName, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, bool raycast = false)
        {
            Image image = Panel(parent, name, color, anchor, pivot, position, size);
            Sprite sprite = LoadSprite("UI/" + spriteName);
            if (sprite)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
            }
            image.raycastTarget = raycast;
            return image;
        }

        public static Image SlicedStretch(Transform parent, string name, string spriteName, Color color, bool raycast = false)
        {
            Image image = Sliced(parent, name, spriteName, color, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, raycast);
            Stretch(image.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return image;
        }

        public static Image Icon(Transform parent, string name, string iconName, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, bool preserveAspect = true)
        {
            Image image = Panel(parent, name, color, anchor, pivot, position, size);
            Sprite sprite = LoadSprite("UI/" + iconName);
            image.sprite = sprite;
            image.preserveAspect = preserveAspect;
            image.raycastTarget = false;
            if (!sprite)
                image.color = new Color(color.r, color.g, color.b, 0f);
            return image;
        }

        public static Image FramePanel(Transform parent, string name, Color fill, Color border,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, bool raycast = false)
        {
            Image root = Sliced(parent, name, "panel_fill", fill, anchor, pivot, position, size, raycast);
            SlicedStretch(root.transform, "面板描边", "panel_outline", border);
            return root;
        }

        // 模态面板在切角描边内加一层不透明衬底，线性色彩空间下也能挡住下层界面，避免文字背景穿透。
        public static Image ModalPanel(Transform parent, string name, Color fill, Color border,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            Image root = FramePanel(parent, name, fill, border, anchor, pivot, position, size);
            Color backingColor = Color.Lerp(fill, new Color(0.022f, 0.027f, 0.024f, 1f), 0.35f);
            backingColor.a = 1f;
            Image backing = Panel(root.transform, "模态衬底", backingColor,
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Stretch(backing.gameObject, Vector2.zero, Vector2.one, new Vector2(16f, 16f), new Vector2(-16f, -16f));
            backing.raycastTarget = false;
            backing.transform.SetAsFirstSibling();
            return root;
        }

        public static Image CardPanel(Transform parent, string name, Color fill, Color border,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, bool raycast = false)
        {
            Image root = Sliced(parent, name, "card_fill", fill, anchor, pivot, position, size, raycast);
            SlicedStretch(root.transform, "卡片描边", "card_outline", border);
            return root;
        }

        public static Image BracketFrame(Transform parent, string name, Color color)
        {
            return SlicedStretch(parent, name, "bracket_frame", color);
        }

        public static Image Glow(Transform parent, string name, Color color, Vector2 anchor, Vector2 pivot,
            Vector2 position, Vector2 size)
        {
            return Icon(parent, name, "glow_radial", color, anchor, pivot, position, size, false);
        }

        public static RawImage GridOverlay(Transform parent, string name, Color color, float tilePixels = 128f)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            Stretch(go, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            RawImage raw = go.GetComponent<RawImage>();
            Sprite tile = LoadSprite("UI/grid_tile");
            raw.texture = tile ? tile.texture : Resources.Load<Texture2D>("UI/grid_tile");
            raw.color = color;
            raw.raycastTarget = false;
            raw.uvRect = new Rect(0f, 0f, 1920f / Mathf.Max(16f, tilePixels), 1080f / Mathf.Max(16f, tilePixels));
            return raw;
        }

        public static Image Scanlines(Transform parent, Color color)
        {
            Image image = Icon(parent, "扫描线", "scanlines", color, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, false);
            Stretch(image.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return image;
        }

        public static AspectRatioFitter FitAspect(GameObject go, float aspect, AspectRatioFitter.AspectMode mode)
        {
            AspectRatioFitter fitter = go.GetComponent<AspectRatioFitter>();
            if (!fitter)
                fitter = go.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = mode;
            fitter.aspectRatio = aspect;
            return fitter;
        }

        public static Text Text(Transform parent, string name, string content, int fontSize, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, TextAnchor alignment = TextAnchor.MiddleCenter,
            bool bold = false, bool shadow = false)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Rect(go, anchor, pivot, position, size);
            Text text = go.GetComponent<Text>();
            text.font = ChineseFont;
            text.fontSize = fontSize;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = content;
            if (shadow || (bold && fontSize >= 28))
            {
                Shadow effect = go.AddComponent<Shadow>();
                effect.effectColor = new Color(0f, 0f, 0f, 0.62f);
                effect.effectDistance = new Vector2(0f, -2f);
                effect.useGraphicAlpha = true;
            }
            return text;
        }

        public static Text DisplayText(Transform parent, string name, string content, int fontSize, Color color,
            Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, TextAnchor alignment = TextAnchor.MiddleCenter,
            bool shadow = false)
        {
            // 英文与数字使用静态半粗体显示字体；含中文的展示文本回退到中文字体，避免缺字和模拟粗体发糊。
            bool containsChinese = HasChinese(content);
            Text text = Text(parent, name, content, fontSize, color, anchor, pivot, position, size, alignment,
                containsChinese, shadow || fontSize >= 34);
            if (!containsChinese)
            {
                text.font = DisplayFont;
                text.fontStyle = FontStyle.Normal;
            }
            return text;
        }

        private static bool HasChinese(string content)
        {
            if (string.IsNullOrEmpty(content))
                return false;
            for (int i = 0; i < content.Length; i++)
            {
                if (content[i] >= 0x2E80)
                    return true;
            }
            return false;
        }

        public static Button Button(Transform parent, string label, Vector2 anchor, Vector2 pivot, Vector2 position,
            Vector2 size, Action onClick, Color? baseColor = null, int fontSize = 26)
        {
            Color color = baseColor ?? new Color(0.10f, 0.13f, 0.11f, 0.96f);
            Image image = Sliced(parent, label + "按钮", "button_fill", color, anchor, pivot, position, size, true);
            Button button = image.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(0.78f, 0.84f, 0.90f, 1f);
            colors.selectedColor = new Color(1.10f, 1.10f, 1.10f, 1f);
            colors.disabledColor = new Color(0.45f, 0.48f, 0.52f, 0.7f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.targetGraphic = image;
            if (onClick != null)
            {
                button.onClick.AddListener(() =>
                {
                    if (BreachGame.Instance && BreachGame.Instance.Audio)
                        BreachGame.Instance.Audio.PlayUi();
                    onClick();
                });
            }
            Image sheen = Panel(image.transform, "按钮高光", new Color(1f, 1f, 1f, 0.11f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(size.x - 18f, 2f));
            sheen.raycastTarget = false;
            Text text = Text(image.transform, "文字", label, fontSize, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(16f, 6f),
                TextAnchor.MiddleCenter, true, true);
            Stretch(text.gameObject, Vector2.zero, Vector2.one, new Vector2(12f, 4f), new Vector2(-12f, -4f));
            return button;
        }

        public static Slider Slider(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position,
            Vector2 size, float minimum, float maximum, float value, Action<float> onChanged)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Slider));
            root.transform.SetParent(parent, false);
            Rect(root, anchor, pivot, position, size);

            Image background = Sliced(root.transform, "背景", "bar_track", new Color(0.055f, 0.065f, 0.057f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size.x, 12f));
            RectTransform bgRt = background.rectTransform;
            bgRt.anchorMin = new Vector2(0f, 0.5f);
            bgRt.anchorMax = new Vector2(1f, 0.5f);
            bgRt.pivot = new Vector2(0.5f, 0.5f);
            bgRt.offsetMin = new Vector2(0f, -6f);
            bgRt.offsetMax = new Vector2(0f, 6f);

            Image fillArea = Panel(root.transform, "填充区域", new Color(1f, 1f, 1f, 0f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            RectTransform fillAreaRt = fillArea.rectTransform;
            fillAreaRt.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRt.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRt.offsetMin = new Vector2(6f, -4f);
            fillAreaRt.offsetMax = new Vector2(-6f, 4f);
            Image fill = Sliced(fillArea.transform, "填充", "bar_fill", UiTheme.Cyan,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Stretch(fill.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            Image handleArea = Panel(root.transform, "拖动区", new Color(1f, 1f, 1f, 0f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            RectTransform handleAreaRt = handleArea.rectTransform;
            handleAreaRt.anchorMin = new Vector2(0f, 0f);
            handleAreaRt.anchorMax = new Vector2(1f, 1f);
            handleAreaRt.offsetMin = new Vector2(8f, 0f);
            handleAreaRt.offsetMax = new Vector2(-8f, 0f);
            Image handle = Icon(handleArea.transform, "把手", "key_badge", Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 28f), false);
            Shadow handleShadow = handle.gameObject.AddComponent<Shadow>();
            handleShadow.effectColor = new Color(0.42f, 0.73f, 0.64f, 0.45f);
            handleShadow.effectDistance = new Vector2(0f, 0f);

            Slider slider = root.GetComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = minimum;
            slider.maxValue = maximum;
            slider.value = value;
            if (onChanged != null)
                slider.onValueChanged.AddListener(v => onChanged(v));
            return slider;
        }

        public static Toggle Toggle(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position,
            Vector2 size, bool value, Action<bool> onChanged)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Toggle));
            root.transform.SetParent(parent, false);
            Rect(root, anchor, pivot, position, size);
            Image track = SlicedStretch(root.transform, "轨道", "pill_fill", new Color(0.10f, 0.13f, 0.11f, 1f), true);
            Image knob = Icon(root.transform, "滑块", "key_badge", Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(28f, 28f), false);
            RectTransform knobRect = knob.rectTransform;

            Toggle toggle = root.GetComponent<Toggle>();
            toggle.targetGraphic = track;
            toggle.graphic = null;
            toggle.transition = Selectable.Transition.None;

            void Apply(bool on)
            {
                if (track)
            track.color = on ? new Color(0.20f, 0.48f, 0.41f, 0.95f) : new Color(0.10f, 0.13f, 0.11f, 1f);
                if (knob)
            knob.color = on ? UiTheme.Cyan : new Color(0.64f, 0.67f, 0.61f, 1f);
                if (knobRect)
                    knobRect.anchoredPosition = new Vector2(on ? Mathf.Max(4f, size.x - 32f) : 4f, 0f);
            }

            Apply(value);
            toggle.isOn = value;
            toggle.onValueChanged.AddListener(v =>
            {
                Apply(v);
                onChanged?.Invoke(v);
            });
            return toggle;
        }
    }
}
