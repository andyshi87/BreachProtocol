using System;
using System.Collections.Generic;
using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BreachProtocol
{
    public sealed class SettingsPanel : MonoBehaviour
    {
        private GameSettings _settings;
        private Action<GameSettings> _onChanged;
        private Action _onClosed;
        private GameObject _root;
        private Text _sensitivityValue;
        private Text _fovValue;
        private Text _volumeValue;
        private Text _resolutionValue;
        private Text _qualityValue;
        private Text _qualitySummary;
        private List<Vector2Int> _resolutionOptions = new List<Vector2Int>();
        private int _resolutionIndex;
        private bool _settingsDirty;
        private BreachInput _input;
        private GameObject _rebindRoot;
        private Text _rebindHint;
        private GameObject _audioRoot;
        private Text _sfxValue;
        private Text _musicValue;
        private Text _ambientValue;
        private Text _uiValue;
        private string _activeRebindAction;
        private InputBindingScheme _bindingScheme = InputBindingScheme.KeyboardMouse;
        private Button _keyboardSchemeButton;
        private Button _gamepadSchemeButton;
        private readonly List<BindingRow> _bindingRows = new List<BindingRow>();

        private sealed class BindingRow
        {
            public string ActionName;
            public Text Value;
            public Button Button;
        }

        public bool IsOpen => _root && _root.activeSelf;
        public bool IsBindingPanelOpen => _rebindRoot && _rebindRoot.activeSelf;

        public void Build(Transform parent, GameSettings settings, Action<GameSettings> onChanged, Action onClosed,
            BreachInput input = null)
        {
            _settings = settings;
            _onChanged = onChanged;
            _onClosed = onClosed;
            _input = input;

            Image dim = UiFactory.Panel(parent, "设置遮罩", new Color(0.006f, 0.008f, 0.006f, 0.985f),
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            _root = dim.gameObject;
            UiFactory.Stretch(_root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UiFactory.GridOverlay(dim.transform, "设置网格", new Color(0.60f, 0.70f, 0.62f, 0.07f), 148f);
            UiFactory.Scanlines(dim.transform, new Color(1f, 1f, 1f, 0.18f));

            UiFactory.Glow(dim.transform, "设置环境光", new Color(0.32f, 0.52f, 0.45f, 0.16f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1180f, 880f));
            Image panel = UiFactory.ModalPanel(dim.transform, "设置面板", UiTheme.PanelSolid, UiTheme.BorderStrong,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(908f, 980f));
            UiFactory.BracketFrame(panel.transform, "设置面板框线", UiTheme.A(UiTheme.BorderStrong, 0.55f));

            UiFactory.Panel(panel.transform, "标题强调条", UiTheme.Orange,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(46f, -40f), new Vector2(5f, 46f));
            UiFactory.Text(panel.transform, "标题", "系统设置", 38, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, -34f), new Vector2(360f, 54f),
                TextAnchor.MiddleLeft, true);
            UiFactory.DisplayText(panel.transform, "英文副标题", "SYSTEM CONFIGURATION", 16, UiTheme.TextMuted,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(70f, -84f), new Vector2(400f, 22f),
                TextAnchor.MiddleLeft);
            UiFactory.Sliced(panel.transform, "按键提示胶囊", "pill_fill", UiTheme.A(UiTheme.CardRaised, 0.92f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-44f, -46f), new Vector2(150f, 34f));
            UiFactory.Text(panel.transform, "按键提示", "ESC 返回", 16, UiTheme.TextSecondary,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-44f, -46f), new Vector2(150f, 34f),
                TextAnchor.MiddleCenter, true);
            UiFactory.Panel(panel.transform, "顶部分隔线", UiTheme.A(UiTheme.Border, 0.55f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(816f, 1.5f));

            _sensitivityValue = AddSliderRow(panel.transform, 0, "鼠标灵敏度", "控制第一人称视角的转动速度",
                "icon_accuracy", UiTheme.Cyan, 0.02f, 0.6f, settings.MouseSensitivity,
                value => { settings.MouseSensitivity = value; _settingsDirty = true; Notify(); UpdateLabels(); });
            _fovValue = AddSliderRow(panel.transform, 1, "水平视野", "16:9 基准水平视野，范围 70° 至 110°",
                "icon_vision", UiTheme.Green, GameRules.MinimumHorizontalFov, GameRules.MaximumHorizontalFov,
                settings.HorizontalFov,
                value => { settings.HorizontalFov = value; _settingsDirty = true; Notify(); UpdateLabels(); });
            _volumeValue = AddSliderRow(panel.transform, 2, "主音量", "统一调整枪械、技能与界面提示音量",
                "icon_lan", UiTheme.Gold, 0f, 1f, settings.MasterVolume,
                value => { settings.MasterVolume = value; _settingsDirty = true; Notify(); UpdateLabels(); });

            Image resolutionCard = UiFactory.CardPanel(panel.transform, "画面分辨率设置行", UiTheme.A(UiTheme.Card, 0.78f),
                UiTheme.A(UiTheme.Border, 0.36f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -130f), new Vector2(800f, 86f));
            UiFactory.Panel(resolutionCard.transform, "强调条", UiTheme.Cyan,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(4f, 58f));
            UiFactory.Icon(resolutionCard.transform, "分辨率图标", "icon_settings", UiTheme.Cyan,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(42f, 42f));
            UiFactory.Text(resolutionCard.transform, "分辨率标签", "画面分辨率", 24, UiTheme.Text,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(86f, 14f), new Vector2(300f, 34f),
                TextAnchor.MiddleLeft, true);
            UiFactory.Text(resolutionCard.transform, "分辨率说明", "点击切换当前显示器支持的标准分辨率", 16, UiTheme.TextMuted,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(86f, -16f), new Vector2(480f, 24f),
                TextAnchor.MiddleLeft);
            Button resolutionButton = UiFactory.Button(resolutionCard.transform, "画面分辨率切换", new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(210f, 48f), CycleResolution,
                new Color(0.09f, 0.19f, 0.18f, 0.98f), 20);
            _resolutionValue = resolutionButton.GetComponentInChildren<Text>();

            Image qualityCard = UiFactory.CardPanel(panel.transform, "图形质量设置行", UiTheme.A(UiTheme.Card, 0.78f),
                UiTheme.A(UiTheme.Border, 0.36f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -232f), new Vector2(800f, 86f));
            UiFactory.Panel(qualityCard.transform, "强调条", UiTheme.Green,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(4f, 58f));
            UiFactory.Icon(qualityCard.transform, "画质图标", "icon_vision", UiTheme.Green,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(42f, 42f));
            UiFactory.Text(qualityCard.transform, "画质标签", "图形质量", 24, UiTheme.Text,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(86f, 14f), new Vector2(300f, 34f),
                TextAnchor.MiddleLeft, true);
            _qualitySummary = UiFactory.Text(qualityCard.transform, "画质说明",
                GameSettings.GraphicsQualitySummary(settings.GraphicsQuality),
                16, UiTheme.TextMuted, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(86f, -16f),
                new Vector2(480f, 24f), TextAnchor.MiddleLeft);
            Button qualityButton = UiFactory.Button(qualityCard.transform, "图形质量切换", new Vector2(1f, 0.5f),
                new Vector2(1f, 0.5f), new Vector2(-22f, 0f), new Vector2(210f, 48f), CycleGraphicsQuality,
                new Color(0.10f, 0.20f, 0.15f, 0.98f), 20);
            _qualityValue = qualityButton.GetComponentInChildren<Text>();

            Image shakeCard = UiFactory.CardPanel(panel.transform, "震动开关行", UiTheme.A(UiTheme.Card, 0.78f),
                UiTheme.A(UiTheme.Border, 0.36f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -334f), new Vector2(800f, 86f));
            UiFactory.Icon(shakeCard.transform, "震动图标", "icon_shock", UiTheme.Violet,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(42f, 42f));
            UiFactory.Text(shakeCard.transform, "震动标签", "屏幕震动", 24, UiTheme.Text,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(86f, 14f), new Vector2(420f, 34f),
                TextAnchor.MiddleLeft, true);
            UiFactory.Text(shakeCard.transform, "震动说明", "受击、开火和爆发时叠加镜头震动反馈", 17, UiTheme.TextMuted,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(86f, -16f), new Vector2(520f, 26f),
                TextAnchor.MiddleLeft);
            UiFactory.Text(shakeCard.transform, "震动状态", settings.CameraShake ? "已开启" : "已关闭", 17, UiTheme.TextSecondary,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-106f, 0f), new Vector2(84f, 30f),
                TextAnchor.MiddleRight);
            Text shakeState = shakeCard.transform.Find("震动状态").GetComponent<Text>();
            UiFactory.Toggle(shakeCard.transform, "屏幕震动开关", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-22f, 0f), new Vector2(72f, 36f), settings.CameraShake, value =>
                {
                    settings.CameraShake = value;
                    if (shakeState)
                        shakeState.text = value ? "已开启" : "已关闭";
                    settings.Save();
                    _settingsDirty = false;
                    Notify();
                });

            Button bindings = UiFactory.Button(panel.transform, "按键设置", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-280f, 44f), new Vector2(230f, 60f), OpenBindings,
                new Color(0.10f, 0.16f, 0.22f, 0.98f), 22);
            bindings.GetComponent<Image>().color = new Color(0.10f, 0.16f, 0.22f, 0.98f);
            Button audio = UiFactory.Button(panel.transform, "分类音频设置", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-30f, 44f), new Vector2(230f, 60f), OpenAudio,
                new Color(0.10f, 0.18f, 0.16f, 0.98f), 22);
            audio.GetComponent<Image>().color = new Color(0.10f, 0.18f, 0.16f, 0.98f);
            Button close = UiFactory.Button(panel.transform, "保存并返回", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(235f, 44f), new Vector2(280f, 60f), Close, new Color(0.12f, 0.25f, 0.20f, 0.98f), 24);
            close.GetComponent<Image>().color = new Color(0.12f, 0.25f, 0.20f, 0.98f);
            BuildBindingsOverlay(_root.transform);
            BuildAudioOverlay(_root.transform);
            RefreshResolutionOptions();
            UpdateLabels();
            _root.SetActive(false);
        }

        private void BuildBindingsOverlay(Transform parent)
        {
            Image overlay = UiFactory.Panel(parent, "按键绑定遮罩", new Color(0.006f, 0.008f, 0.006f, 0.96f),
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            _rebindRoot = overlay.gameObject;
            UiFactory.Stretch(_rebindRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            Image panel = UiFactory.ModalPanel(overlay.transform, "按键绑定面板", UiTheme.PanelSolid,
                UiTheme.BorderStrong, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(840f, 880f));
            UiFactory.BracketFrame(panel.transform, "按键绑定框线", UiTheme.A(UiTheme.BorderStrong, 0.55f));
            UiFactory.Panel(panel.transform, "标题强调条", UiTheme.Cyan,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -32f), new Vector2(5f, 42f));
            UiFactory.Text(panel.transform, "标题", "按键设置", 36, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(62f, -26f), new Vector2(360f, 52f),
                TextAnchor.MiddleLeft, true);
            UiFactory.Text(panel.transform, "说明",
                "选择键鼠或手柄页签后点击「改键」，按下对应设备的新输入，Esc 取消；同方案重复输入会自动交换。",
                16, UiTheme.TextMuted, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64f, -78f),
                new Vector2(760f, 26f), TextAnchor.MiddleLeft);

            _keyboardSchemeButton = UiFactory.Button(panel.transform, "键鼠方案页签", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-86f, 304f), new Vector2(156f, 36f),
                () => SwitchBindingScheme(InputBindingScheme.KeyboardMouse), new Color(0.10f, 0.18f, 0.24f, 0.98f), 17);
            _keyboardSchemeButton.GetComponentInChildren<Text>().text = "键盘 / 鼠标";
            _gamepadSchemeButton = UiFactory.Button(panel.transform, "手柄方案页签", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(86f, 304f), new Vector2(156f, 36f),
                () => SwitchBindingScheme(InputBindingScheme.Gamepad), new Color(0.08f, 0.10f, 0.09f, 0.98f), 17);
            _gamepadSchemeButton.GetComponentInChildren<Text>().text = "手柄";

            string[] actions =
            {
                "Fire", "Aim", "Reload", "Melee", "CallAlly", "Jump", "Sprint", "Crouch",
                "AbilityQ", "AbilityE", "ThrowGrenade", "Ultimate", "Weapon1", "Weapon2", "Weapon3",
                "Weapon4", "Weapon5", "Pause"
            };
            string[] labels =
            {
                "开火", "开镜", "换弹", "近战", "呼叫救援", "跳跃", "冲刺", "蹲伏",
                "技能 Q", "技能 E", "手榴弹", "终极技能", "1 号武器", "2 号武器", "3 号武器",
                "4 号武器", "5 号武器", "暂停"
            };
            Color[] accents =
            {
                UiTheme.Orange, UiTheme.Cyan, UiTheme.Green, UiTheme.OrangeBright, UiTheme.Cyan, UiTheme.Cyan,
                UiTheme.Green, UiTheme.Gold,
                UiTheme.Gold, UiTheme.Gold, UiTheme.OrangeBright, UiTheme.Violet, UiTheme.Cyan, UiTheme.Cyan,
                UiTheme.Cyan, UiTheme.Cyan, UiTheme.Cyan, UiTheme.Red
            };
            for (int i = 0; i < actions.Length; i++)
            {
                int column = i % 3;
                int row = i / 3;
                float x = -264f + column * 264f;
                float y = 246f - row * 87f;
                Image card = UiFactory.CardPanel(panel.transform, labels[i] + "键位行",
                    UiTheme.A(UiTheme.Card, 0.78f), UiTheme.A(UiTheme.Border, 0.36f),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, y),
                    new Vector2(248f, 76f));
                UiFactory.Panel(card.transform, "强调条", accents[i],
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(3f, 50f));
                UiFactory.Text(card.transform, "动作标签", labels[i], 17, UiTheme.Text,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -7f),
                    new Vector2(142f, 25f), TextAnchor.MiddleLeft, true);
                Text value = UiFactory.Text(card.transform, "当前键位", "", 14, accents[i],
                    new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(14f, 9f),
                    new Vector2(142f, 23f), TextAnchor.MiddleLeft);
                string actionName = actions[i];
                Button button = UiFactory.Button(card.transform, "改键", new Vector2(1f, 0.5f),
                    new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(78f, 36f),
                    () => StartBindingRebind(actionName), new Color(0.10f, 0.18f, 0.24f, 0.98f), 15);
                _bindingRows.Add(new BindingRow
                {
                    ActionName = actionName,
                    Value = value,
                    Button = button
                });
            }

            _rebindHint = UiFactory.Text(panel.transform, "改键提示", "", 15, UiTheme.TextMuted,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -340f),
                new Vector2(710f, 24f), TextAnchor.MiddleCenter);
            UiFactory.Button(panel.transform, "恢复默认键位", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-160f, -392f), new Vector2(280f, 54f), ResetBindings,
                new Color(0.12f, 0.16f, 0.18f, 0.98f), 20);
            UiFactory.Button(panel.transform, "返回设置", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(160f, -392f), new Vector2(280f, 54f), CloseBindings,
                new Color(0.12f, 0.25f, 0.20f, 0.98f), 20);
            _rebindRoot.SetActive(false);
        }

        private void BuildAudioOverlay(Transform parent)
        {
            Image overlay = UiFactory.Panel(parent, "分类音频遮罩", new Color(0.006f, 0.008f, 0.006f, 0.96f),
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            _audioRoot = overlay.gameObject;
            UiFactory.Stretch(_audioRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UiFactory.GridOverlay(overlay.transform, "音频网格", new Color(0.60f, 0.70f, 0.62f, 0.06f), 148f);
            Image panel = UiFactory.ModalPanel(overlay.transform, "分类音频面板", UiTheme.PanelSolid,
                UiTheme.BorderStrong, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(880f, 780f));
            UiFactory.Panel(panel.transform, "音频强调条", UiTheme.Green,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(46f, -40f), new Vector2(5f, 46f));
            UiFactory.Text(panel.transform, "音频标题", "分类音频", 36, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(68f, -34f), new Vector2(360f, 52f),
                TextAnchor.MiddleLeft, true);
            UiFactory.Text(panel.transform, "音频说明", "主音量在上页调整；这里分别控制战斗音效、音乐、环境层和界面提示。",
                16, UiTheme.TextMuted, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(70f, -82f),
                new Vector2(740f, 26f), TextAnchor.MiddleLeft);
            _sfxValue = AddSliderRow(panel.transform, 0, "战斗音效", "枪声、命中、技能、受击与敌人预警",
                "icon_damage", UiTheme.Orange, 0f, 1f, _settings.CombatSfxVolume,
                value => { _settings.CombatSfxVolume = value; _settingsDirty = true; Notify(); UpdateLabels(); });
            _musicValue = AddSliderRow(panel.transform, 1, "音乐", "战斗与非战斗背景音乐",
                "icon_wave", UiTheme.Gold, 0f, 1f, _settings.MusicVolume,
                value => { _settings.MusicVolume = value; _settingsDirty = true; Notify(); UpdateLabels(); });
            _ambientValue = AddSliderRow(panel.transform, 2, "环境音", "工业环境底噪与场景氛围层",
                "icon_vision", UiTheme.Green, 0f, 1f, _settings.AmbientVolume,
                value => { _settings.AmbientVolume = value; _settingsDirty = true; Notify(); UpdateLabels(); });
            _uiValue = AddSliderRow(panel.transform, 3, "界面音效", "菜单点击、结算提示与界面反馈",
                "icon_settings", UiTheme.Cyan, 0f, 1f, _settings.UiVolume,
                value => { _settings.UiVolume = value; _settingsDirty = true; Notify(); UpdateLabels(); });
            UiFactory.Button(panel.transform, "返回系统设置", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -328f), new Vector2(300f, 56f), CloseAudio,
                new Color(0.12f, 0.25f, 0.20f, 0.98f), 22);
            _audioRoot.SetActive(false);
        }

        public void OpenAudio()
        {
            if (_audioRoot == null)
                return;
            UpdateLabels();
            _audioRoot.SetActive(true);
        }

        public void CloseAudio()
        {
            CommitSettings();
            if (_audioRoot)
                _audioRoot.SetActive(false);
        }

        public void OpenBindings()
        {
            if (_rebindRoot == null)
                return;
            if (_rebindHint)
                _rebindHint.text = _input ? "" : "当前场景未接入输入配置。";
            RefreshBindingRows();
            UpdateBindingSchemeTabs();
            _rebindRoot.SetActive(true);
        }

        public void CloseBindings()
        {
            if (_input != null)
                _input.CancelKeyRebind();
            _activeRebindAction = null;
            if (_rebindRoot)
                _rebindRoot.SetActive(false);
        }

        public bool HandleBack()
        {
            if (!IsOpen)
                return false;
            if (IsBindingPanelOpen)
            {
                CloseBindings();
                return true;
            }
            if (_audioRoot && _audioRoot.activeSelf)
            {
                CloseAudio();
                return true;
            }
            Close();
            return true;
        }

        private void SwitchBindingScheme(InputBindingScheme scheme)
        {
            if (!string.IsNullOrEmpty(_activeRebindAction))
                return;
            _bindingScheme = scheme;
            if (_rebindHint)
                _rebindHint.text = string.Empty;
            UpdateBindingSchemeTabs();
            RefreshBindingRows();
        }

        private void UpdateBindingSchemeTabs()
        {
            SetBindingSchemeButton(_keyboardSchemeButton, _bindingScheme == InputBindingScheme.KeyboardMouse);
            SetBindingSchemeButton(_gamepadSchemeButton, _bindingScheme == InputBindingScheme.Gamepad);
        }

        private static void SetBindingSchemeButton(Button button, bool selected)
        {
            if (!button)
                return;
            Image image = button.GetComponent<Image>();
            if (image)
                image.color = selected
                    ? new Color(0.11f, 0.29f, 0.27f, 1f)
                    : new Color(0.07f, 0.09f, 0.08f, 0.98f);
        }

        private void StartBindingRebind(string actionName)
        {
            if (!string.IsNullOrEmpty(_activeRebindAction))
                return;
            if (_input == null)
            {
                if (_rebindHint)
                    _rebindHint.text = "当前场景未接入输入配置，无法改键。";
                return;
            }
            _activeRebindAction = actionName;
            if (_rebindHint)
                _rebindHint.text = _bindingScheme == InputBindingScheme.Gamepad
                    ? "请按下手柄上的新按键或扳机，按键盘 Esc 取消。"
                    : "请按下新的键盘按键或鼠标键，按 Esc 取消。";
            RefreshBindingRows();
            bool started = _input.BeginRebind(actionName, _bindingScheme, success =>
            {
                _activeRebindAction = null;
                if (_rebindHint)
                    _rebindHint.text = success ? "新键位已保存。" : "已取消改键，保留原键位。";
                RefreshBindingRows();
            });
            if (!started)
            {
                _activeRebindAction = null;
                if (_rebindHint)
                    _rebindHint.text = "该动作暂时无法改键。";
                RefreshBindingRows();
            }
        }

        private void ResetBindings()
        {
            if (_input == null)
                return;
            _input.CancelKeyRebind();
            _activeRebindAction = null;
            _input.ResetBindingOverrides(_bindingScheme);
            if (_rebindHint)
                _rebindHint.text = "已恢复当前方案的默认键位。";
            RefreshBindingRows();
        }

        private void RefreshBindingRows()
        {
            bool waiting = !string.IsNullOrEmpty(_activeRebindAction);
            for (int i = 0; i < _bindingRows.Count; i++)
            {
                BindingRow row = _bindingRows[i];
                if (row == null)
                    continue;
                bool current = row.ActionName == _activeRebindAction;
                if (row.Value)
                    row.Value.text = current
                        ? (_bindingScheme == InputBindingScheme.Gamepad ? "按下手柄输入…" : "按下新键…")
                        : (_input ? _input.GetBindingLabel(row.ActionName, _bindingScheme) : "未接入");
                if (row.Button)
                    row.Button.interactable = !waiting;
            }
        }

        private Text AddSliderRow(Transform parent, int row, string label, string description, string iconName,
            Color accent, float min, float max, float value, Action<float> onChanged)
        {
            float y = 176f - row * 102f;
            Image card = UiFactory.CardPanel(parent, label + "设置行", UiTheme.A(UiTheme.Card, 0.78f),
                UiTheme.A(UiTheme.Border, 0.34f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, y), new Vector2(800f, 86f));
            UiFactory.Panel(card.transform, "强调条", accent,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(4f, 58f));
            UiFactory.Icon(card.transform, "功能图标", iconName, accent,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(42f, 42f));
            UiFactory.Text(card.transform, label + "标签", label, 24, UiTheme.Text,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(86f, 14f), new Vector2(300f, 34f),
                TextAnchor.MiddleLeft, true);
            UiFactory.Text(card.transform, label + "说明", description, 16, UiTheme.TextMuted,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(86f, -16f), new Vector2(360f, 24f),
                TextAnchor.MiddleLeft);
            Slider slider = UiFactory.Slider(card.transform, label + "滑条", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(126f, 0f), new Vector2(286f, 34f), min, max, value, onChanged);
            EventTrigger trigger = slider.gameObject.AddComponent<EventTrigger>();
            AddSaveTrigger(trigger, EventTriggerType.PointerUp);
            AddSaveTrigger(trigger, EventTriggerType.EndDrag);
            return UiFactory.DisplayText(card.transform, label + "数值", "", 24, accent,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(98f, 38f),
                TextAnchor.MiddleRight);
        }

        private void AddSaveTrigger(EventTrigger trigger, EventTriggerType type)
        {
            EventTrigger.Entry entry = new EventTrigger.Entry { eventID = type };
            entry.callback.AddListener(_ => CommitSettings());
            trigger.triggers.Add(entry);
        }

        private void CommitSettings()
        {
            if (_settings == null || !_settingsDirty)
                return;
            _settings.Save();
            _settingsDirty = false;
        }

        private void UpdateLabels()
        {
            if (_sensitivityValue)
                _sensitivityValue.text = _settings.MouseSensitivity.ToString("0.00");
            if (_fovValue)
                _fovValue.text = Mathf.RoundToInt(_settings.HorizontalFov) + "°";
            if (_volumeValue)
                _volumeValue.text = Mathf.RoundToInt(_settings.MasterVolume * 100f) + "%";
            if (_sfxValue)
                _sfxValue.text = Mathf.RoundToInt(_settings.CombatSfxVolume * 100f) + "%";
            if (_musicValue)
                _musicValue.text = Mathf.RoundToInt(_settings.MusicVolume * 100f) + "%";
            if (_ambientValue)
                _ambientValue.text = Mathf.RoundToInt(_settings.AmbientVolume * 100f) + "%";
            if (_uiValue)
                _uiValue.text = Mathf.RoundToInt(_settings.UiVolume * 100f) + "%";
            if (_resolutionValue)
                _resolutionValue.text = _settings.ResolutionWidth + " × " + _settings.ResolutionHeight;
            if (_qualityValue)
                _qualityValue.text = GameSettings.GraphicsQualityLabel(_settings.GraphicsQuality);
            if (_qualitySummary)
                _qualitySummary.text = GameSettings.GraphicsQualitySummary(_settings.GraphicsQuality);
        }

        public void CycleResolution()
        {
            if (_settings == null)
                return;
            RefreshResolutionOptions();
            if (_resolutionOptions.Count == 0)
                return;
            _resolutionIndex = (_resolutionIndex + 1) % _resolutionOptions.Count;
            Vector2Int selected = _resolutionOptions[_resolutionIndex];
            _settings.ResolutionWidth = selected.x;
            _settings.ResolutionHeight = selected.y;
            _settings.Save();
            _settingsDirty = false;
            Notify();
            UpdateLabels();
        }

        public void CycleGraphicsQuality()
        {
            if (_settings == null)
                return;
            _settings.GraphicsQuality = GameSettings.NextGraphicsQuality(_settings.GraphicsQuality);
            _settings.Save();
            _settingsDirty = false;
            Notify();
            UpdateLabels();
        }

        private void RefreshResolutionOptions()
        {
            _resolutionOptions = GameSettings.GetResolutionOptions();
            Vector2Int current = new Vector2Int(_settings.ResolutionWidth, _settings.ResolutionHeight);
            _resolutionIndex = _resolutionOptions.IndexOf(current);
            if (_resolutionIndex >= 0)
                return;
            _resolutionIndex = 0;
            for (int i = 0; i < _resolutionOptions.Count; i++)
            {
                if (_resolutionOptions[i].x <= current.x && _resolutionOptions[i].y <= current.y)
                    _resolutionIndex = i;
            }
            Vector2Int fallback = _resolutionOptions[_resolutionIndex];
            _settings.ResolutionWidth = fallback.x;
            _settings.ResolutionHeight = fallback.y;
        }

        private void Notify()
        {
            _onChanged?.Invoke(_settings);
        }

        public void Open()
        {
            if (_root)
                _root.SetActive(true);
            if (_rebindRoot)
                _rebindRoot.SetActive(false);
            if (_audioRoot)
                _audioRoot.SetActive(false);
            _activeRebindAction = null;
            UpdateLabels();
        }

        public void Close()
        {
            CloseBindings();
            if (_audioRoot)
                _audioRoot.SetActive(false);
            CommitSettings();
            if (_root)
                _root.SetActive(false);
            _onClosed?.Invoke();
        }

        public void CloseSilently()
        {
            if (_root && _root.activeSelf)
                CommitSettings();
            CloseBindings();
            if (_audioRoot)
                _audioRoot.SetActive(false);
            if (_root)
                _root.SetActive(false);
        }
    }
}
