using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BreachProtocol
{
    public sealed class MainMenuController : MonoBehaviour
    {
        private sealed class AbilityCardView
        {
            public Image Root;
            public Image KeyPlate;
            public Image Icon;
            public Image Accent;
            public Text KeyLabel;
            public Text Title;
            public Text Meta;
            public Text Description;
        }

        private BreachGame _game;
        private HeroSpec[] _heroes;
        private Button[] _heroButtons;
        private Image[] _heroCardImages;
        private Image[] _heroCardOutlines;
        private GameObject[] _heroSelectedIndicators;
        private Sprite[] _heroPortraits;
        private Text _detailsTitle;
        private Image _detailsAccent;
        private Image _portraitFrame;
        private Image _portraitFrameBorder;
        private Image _portraitBrackets;
        private Image _portraitImage;
        private Image _portraitAccent;
        private Image _portraitRoleIcon;
        private Text _portraitRoleName;
        private Text _portraitRoleCode;
        private Text[] _statValues;
        private AbilityCardView _passiveCard;
        private AbilityCardView _qCard;
        private AbilityCardView _eCard;
        private AbilityCardView _xCard;
        private SettingsPanel _settingsPanel;
        private CampaignTerminalPanel _campaignTerminal;
        private Canvas _canvas;
        private Button _startButton;
        private Text _startButtonLabel;
        private Text _difficultyButtonLabel;
        private Text _difficultySummaryText;
        private Text _ammoButtonLabel;
        private Text _ammoSummaryText;
        private Text _heavySummaryText;
        private Text _endlessButtonLabel;
        private GameObject _lanPanel;
        private Text _lanStatusText;
        private Text _lanNoticeText;
        private Text _lanIpValue;
        private Text _lanPortValue;
        private Text _lanRoleText;
        private Image _lanIpBox;
        private Image _lanPortBox;
        private Image _hostPortBox;
        private Text _hostPortValue;
        private string _lanIp = "127.0.0.1";
        private string _lanPortText = "7777";
        private bool _editingPort;
        private Keyboard _hookedKeyboard;
        private string _lanStatusOverride = string.Empty;
        private float _lanStatusOverrideUntil;

        public void Initialize(BreachGame game)
        {
            _game = game;
            game.Input.EnterMenuMode();
            Time.timeScale = 0f;
            _heroes = game.Config.GetHeroSpecs();
            _canvas = UiFactory.CreateCanvas("主菜单界面", transform);
            UiFactory.EnsureEventSystem(transform, game.ResolveInputActions());
            Build();
            if (game.ConsumeOpenTerminalOnMenu())
                OpenTerminal();
            SelectHero(Mathf.Clamp(game.SelectedHeroIndex, 0, _heroes.Length - 1));
            RefreshDifficulty();
            RefreshAmmoMode();
            HookKeyboard();
        }

        private void Build()
        {
            MainMenuBackdrop.Create(transform);

            // 背景层：Agnes 场景主视觉 + 冷色压暗与扫描线，避免直接暴露高亮底图。
            Image background = UiFactory.Panel(_canvas.transform, "背景", new Color(0.022f, 0.027f, 0.024f, 0.58f),
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            UiFactory.Stretch(background.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image keyArt = UiFactory.Picture(_canvas.transform, "训练场主视觉", "Art/Scenes/ArenaKeyart",
                new Color(0.90f, 0.88f, 0.80f, 0.48f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1920f, 1080f), false);
            UiFactory.FitAspect(keyArt.gameObject, 16f / 9f, AspectRatioFitter.AspectMode.EnvelopeParent);
            Image leftFade = UiFactory.Icon(_canvas.transform, "左侧压暗", "gradient_left",
                new Color(0.022f, 0.027f, 0.024f, 0.96f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, false);
            UiFactory.Stretch(leftFade.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image bottomFade = UiFactory.Icon(_canvas.transform, "底部压暗", "gradient_bottom", Color.white,
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, false);
            UiFactory.Stretch(bottomFade.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Image vignette = UiFactory.Icon(_canvas.transform, "四角暗角", "vignette", Color.white,
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, false);
            UiFactory.Stretch(vignette.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UiFactory.GridOverlay(_canvas.transform, "主菜单网格", new Color(0.62f, 0.72f, 0.64f, 0.05f), 160f);
            UiFactory.Scanlines(_canvas.transform, new Color(1f, 1f, 1f, 0.22f));

            BuildTopBar();
            BuildHeroColumn();
            BuildDossier();
            BuildFooterActions();

            _settingsPanel = gameObject.AddComponent<SettingsPanel>();
            _settingsPanel.Build(_canvas.transform, _game.Settings,
                settings => _game.ApplySettings(),
                () => _game.Input.EnterMenuMode(), _game.Input);
            BuildLanPanel();
            _campaignTerminal = gameObject.AddComponent<CampaignTerminalPanel>();
            _campaignTerminal.Build(_canvas.transform, _game, CloseTerminal);
            RefreshStartButton();
        }

        private void BuildTopBar()
        {
            Image bar = UiFactory.Panel(_canvas.transform, "顶部导航", new Color(0.026f, 0.031f, 0.027f, 0.94f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(1920f, 92f));
            UiFactory.Panel(bar.transform, "顶部底线", UiTheme.A(UiTheme.Border, 0.55f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), Vector2.zero, new Vector2(1920f, 1.5f));
            UiFactory.Glow(bar.transform, "品牌辉光", UiTheme.A(UiTheme.Orange, 0.16f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(60f, 0f), new Vector2(260f, 120f));
            UiFactory.Icon(bar.transform, "品牌徽标", "logo_mark", UiTheme.Orange,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(38f, 0f), new Vector2(54f, 54f));
            UiFactory.Text(bar.transform, "标题", "破阵协议", 32, UiTheme.Text,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(108f, 12f), new Vector2(300f, 42f),
                TextAnchor.MiddleLeft, true, true);
            UiFactory.DisplayText(bar.transform, "英文副标题", "BREACH PROTOCOL // TACTICAL DIVISION", 13,
                UiTheme.TextMuted, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(110f, -18f),
                new Vector2(500f, 20f), TextAnchor.MiddleLeft);

            UiFactory.DisplayText(bar.transform, "系统状态", "CAMPAIGN NET // ONLINE", 14, UiTheme.Cyan,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-38f, 12f), new Vector2(260f, 20f),
                TextAnchor.MiddleRight);
            UiFactory.DisplayText(bar.transform, "版本号", "RELEASE BUILD  //  v" + Application.version, 14, UiTheme.TextMuted,
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-38f, -14f), new Vector2(260f, 20f),
                TextAnchor.MiddleRight);

            int totalStages = _game.Campaign != null ? _game.Campaign.TotalStages : 0;
            int bossCount = 0;
            if (_game.Campaign != null && _game.Campaign.Stages != null)
                for (int i = 0; i < _game.Campaign.Stages.Length; i++)
                    if (_game.Campaign.Stages[i] != null && _game.Campaign.Stages[i].IsBossStage)
                        bossCount++;
            BuildStatusPill(bar.transform, "单机战役标签", "战役 · " + totalStages + " 关 · " + bossCount + " 首领",
                new Vector2(-282f, 0f), UiTheme.Cyan);
            BuildStatusPill(bar.transform, "局域网标签", "局域网合作 · 2 人", new Vector2(-484f, 0f), UiTheme.OrangeBright);
        }

        private static void BuildStatusPill(Transform parent, string name, string label, Vector2 position, Color accent)
        {
            Image pill = UiFactory.Sliced(parent, name, "pill_outline", UiTheme.A(accent, 0.45f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), position, new Vector2(184f, 34f));
            Image dot = UiFactory.Icon(pill.transform, "状态点", "dot", accent,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(15f, 0f), new Vector2(9f, 9f));
            dot.color = accent;
            UiFactory.Text(pill.transform, "文字", label, 15, UiTheme.TextSecondary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(31f, 0f), new Vector2(146f, 28f),
                TextAnchor.MiddleLeft);
        }

        private void BuildHeroColumn()
        {
            UiFactory.DisplayText(_canvas.transform, "角色区编号", "01 / OPERATOR ROSTER", 15, UiTheme.Cyan,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -122f), new Vector2(360f, 22f),
                TextAnchor.MiddleLeft);
            UiFactory.Text(_canvas.transform, "角色列表标题", "选择出战角色", 29, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -144f), new Vector2(420f, 42f),
                TextAnchor.MiddleLeft, true);
            UiFactory.Panel(_canvas.transform, "角色区强调条", UiTheme.Orange,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -194f), new Vector2(46f, 3f));
            UiFactory.Panel(_canvas.transform, "角色区分隔线", UiTheme.A(UiTheme.Border, 0.45f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -196f), new Vector2(480f, 1.5f));

            _heroButtons = new Button[_heroes.Length];
            _heroCardImages = new Image[_heroes.Length];
            _heroCardOutlines = new Image[_heroes.Length];
            _heroSelectedIndicators = new GameObject[_heroes.Length];
            _heroPortraits = new Sprite[_heroes.Length];
            for (int i = 0; i < _heroes.Length; i++)
            {
                int captured = i;
                Color accent = _game.Config.GetAccentColor(i);
                _heroPortraits[i] = UiFactory.LoadSprite("Art/Heroes/" + _heroes[i].Id);
                Image card = UiFactory.Sliced(_canvas.transform, "角色卡" + i, "card_fill", UiTheme.Card,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(58f, -212f - i * 132f),
                    new Vector2(480f, 118f), true);
                Image outline = UiFactory.SlicedStretch(card.transform, "选中描边", "card_outline", UiTheme.Border);
                _heroCardImages[i] = card;
                _heroCardOutlines[i] = outline;
                UiFactory.Panel(card.transform, "角色色条", accent,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0f), new Vector2(5f, 84f));
                UiFactory.Icon(card.transform, "角色环", "ring_ticks", UiTheme.A(accent, 0.40f),
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(56f, 56f));
                UiFactory.Icon(card.transform, "定位图标", RoleIconName(i), accent,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(29f, 0f), new Vector2(30f, 30f));
                UiFactory.Text(card.transform, "姓名", _heroes[i].DisplayName, 27, UiTheme.Text,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(86f, 20f), new Vector2(270f, 38f),
                    TextAnchor.MiddleLeft, true);
                UiFactory.Text(card.transform, "定位", _heroes[i].Role + "  ·  " + HealthSummary(_heroes[i]), 16,
                    UiTheme.TextSecondary, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(86f, -20f), new Vector2(320f, 28f), TextAnchor.MiddleLeft);
                UiFactory.DisplayText(card.transform, "编号", "0" + (i + 1), 18, UiTheme.TextMuted,
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -12f), new Vector2(52f, 26f),
                    TextAnchor.MiddleRight);
                Image selectedPill = UiFactory.Sliced(card.transform, "选中标识", "pill_fill", UiTheme.A(accent, 0.18f),
                    new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-14f, 13f), new Vector2(82f, 28f));
                UiFactory.Icon(selectedPill.transform, "选中菱形", "diamond", accent,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(12f, 12f));
                UiFactory.Text(selectedPill.transform, "选中文字", "已选择", 13, accent,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(52f, 24f),
                    TextAnchor.MiddleLeft, true);
                _heroSelectedIndicators[i] = selectedPill.gameObject;
                Button button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card;
                ColorBlock colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
                colors.pressedColor = new Color(0.86f, 0.90f, 0.95f, 1f);
                colors.selectedColor = Color.white;
                colors.fadeDuration = 0.06f;
                button.colors = colors;
                button.onClick.AddListener(() => SelectHero(captured));
                _heroButtons[i] = button;
            }

            Image tip = UiFactory.CardPanel(_canvas.transform, "部署提示卡", UiTheme.A(UiTheme.Card, 0.74f),
                UiTheme.A(UiTheme.Border, 0.30f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(58f, -748f), new Vector2(480f, 68f));
            UiFactory.Icon(tip.transform, "提示图标", "icon_clock", UiTheme.Cyan,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(28f, 28f));
            UiFactory.Text(tip.transform, "提示正文", "推进二十关战役，每五关迎战首领；留意蓄力预警与掩体走位。", 16,
                UiTheme.TextSecondary, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(58f, 0f),
                new Vector2(404f, 44f), TextAnchor.MiddleLeft);
        }

        private void BuildDossier()
        {
            Image details = UiFactory.FramePanel(_canvas.transform, "角色详情", UiTheme.Panel, UiTheme.Border,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-56f, -124f), new Vector2(1296f, 780f));

            GameObject sceneMask = new GameObject("详情场景图裁切区", typeof(RectTransform), typeof(RectMask2D));
            sceneMask.transform.SetParent(details.transform, false);
            UiFactory.Stretch(sceneMask, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            Image detailScene = UiFactory.Picture(sceneMask.transform, "详情场景图", "Art/Scenes/ArenaCombatLanes",
                new Color(1f, 1f, 1f, 0.11f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(1296f, 780f), false);
            UiFactory.FitAspect(detailScene.gameObject, 16f / 9f, AspectRatioFitter.AspectMode.EnvelopeParent);
            Image detailWash = UiFactory.Panel(sceneMask.transform, "详情场景压暗", new Color(0.025f, 0.031f, 0.027f, 0.56f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1296f, 780f));
            UiFactory.Stretch(detailWash.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UiFactory.GridOverlay(details.transform, "档案网格", new Color(0.62f, 0.72f, 0.64f, 0.04f), 144f);
            UiFactory.BracketFrame(details.transform, "档案角标", UiTheme.A(UiTheme.BorderStrong, 0.35f));

            _detailsAccent = UiFactory.Panel(details.transform, "详情顶部强调条", UiTheme.Orange,
                new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(1296f, 4f));
            UiFactory.DisplayText(details.transform, "档案标签", "02 / OPERATOR DOSSIER", 15, UiTheme.Cyan,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -18f), new Vector2(360f, 22f),
                TextAnchor.MiddleLeft);
            _detailsTitle = UiFactory.Text(details.transform, "详情标题", "", 32, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -42f), new Vector2(820f, 48f),
                TextAnchor.MiddleLeft, true, true);
            Image readyPill = UiFactory.Sliced(details.transform, "部署状态", "pill_outline", UiTheme.A(UiTheme.Green, 0.55f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-38f, -20f), new Vector2(224f, 34f));
            UiFactory.Icon(readyPill.transform, "状态点", "dot", UiTheme.Green,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(8f, 8f));
            UiFactory.DisplayText(readyPill.transform, "状态文字", "READY FOR DEPLOYMENT", 13, UiTheme.Green,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(184f, 26f),
                TextAnchor.MiddleLeft);
            UiFactory.Panel(details.transform, "顶部分隔线", UiTheme.A(UiTheme.Border, 0.45f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -104f), new Vector2(1216f, 1.5f));

            _statValues = new Text[4];
            string[] statLabels = { "生命", "护盾", "移动", "终极" };
            for (int i = 0; i < 4; i++)
            {
                Image pill = UiFactory.Sliced(details.transform, "属性胶囊" + i, "pill_fill",
                    UiTheme.A(UiTheme.CardRaised, 0.92f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(40f + i * 204f, -118f), new Vector2(190f, 44f));
                UiFactory.Text(pill.transform, "标签", statLabels[i], 14, UiTheme.TextMuted,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(66f, 28f),
                    TextAnchor.MiddleLeft);
                _statValues[i] = UiFactory.DisplayText(pill.transform, "数值", "", 20, UiTheme.Text,
                    new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(112f, 32f),
                    TextAnchor.MiddleRight);
            }

            _passiveCard = BuildAbilityCard(details.transform, "被动技能卡", new Vector2(40f, -182f),
                new Vector2(398f, 236f), UiTheme.Cyan, "被动", "icon_passive");
            _qCard = BuildAbilityCard(details.transform, "Q技能卡", new Vector2(454f, -182f),
                new Vector2(398f, 236f), UiTheme.Orange, "Q", "icon_flame");
            _eCard = BuildAbilityCard(details.transform, "E技能卡", new Vector2(40f, -434f),
                new Vector2(398f, 236f), UiTheme.Cyan, "E", "icon_dash");
            _xCard = BuildAbilityCard(details.transform, "X技能卡", new Vector2(454f, -434f),
                new Vector2(398f, 236f), UiTheme.Gold, "X", "icon_overload");

            Image hint = UiFactory.CardPanel(details.transform, "操作提示条", UiTheme.A(UiTheme.Card, 0.70f),
                UiTheme.A(UiTheme.Border, 0.28f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -684f), new Vector2(812f, 56f));
            UiFactory.Icon(hint.transform, "操作图标", "icon_settings", UiTheme.Cyan,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(24f, 24f));
            UiFactory.Text(hint.transform, "操作提示", "Ctrl 冲刺 · Space 跳跃 · Shift 下蹲 · 右键开镜 · Tab 查看战绩", 16,
                UiTheme.TextSecondary, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(56f, 0f),
                new Vector2(730f, 32f), TextAnchor.MiddleLeft);

            Color accent = _game.Config.GetAccentColor(0);
            _portraitFrame = UiFactory.CardPanel(details.transform, "角色定妆照边框", new Color(0.035f, 0.040f, 0.035f, 0.98f),
                accent, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -116f), new Vector2(392f, 512f));
            _portraitFrameBorder = _portraitFrame.transform.Find("卡片描边").GetComponent<Image>();
            GameObject portraitMask = new GameObject("定妆照裁切区", typeof(RectTransform), typeof(RectMask2D));
            portraitMask.transform.SetParent(_portraitFrame.transform, false);
            UiFactory.Rect(portraitMask, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -10f), new Vector2(372f, 492f));
            _portraitImage = UiFactory.Picture(portraitMask.transform, "角色定妆照", "", Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(372f, 492f));
            _portraitBrackets = UiFactory.BracketFrame(_portraitFrame.transform, "定妆照角标", UiTheme.A(accent, 0.75f));
            Image feedPill = UiFactory.Sliced(_portraitFrame.transform, "档案标记", "pill_fill",
                new Color(0.020f, 0.025f, 0.022f, 0.82f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(16f, -16f), new Vector2(92f, 26f));
            UiFactory.DisplayText(feedPill.transform, "标记文字", "PERSONNEL", 12, UiTheme.TextSecondary,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(86f, 22f));
            _portraitAccent = UiFactory.Panel(details.transform, "定妆照底部色条", accent,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -636f), new Vector2(392f, 3f));

            Image roleCard = UiFactory.CardPanel(details.transform, "角色定位卡", UiTheme.A(UiTheme.Card, 0.86f),
                UiTheme.A(UiTheme.Border, 0.36f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-36f, -650f), new Vector2(392f, 82f));
            UiFactory.Icon(roleCard.transform, "定位环", "ring_ticks", UiTheme.A(accent, 0.42f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(54f, 54f));
            _portraitRoleIcon = UiFactory.Icon(roleCard.transform, "定位图标", "icon_assault", accent,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(28f, 28f));
            _portraitRoleName = UiFactory.Text(roleCard.transform, "定位名称", "", 20, UiTheme.Text,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(82f, 15f), new Vector2(290f, 28f),
                TextAnchor.MiddleLeft, true);
            _portraitRoleCode = UiFactory.DisplayText(roleCard.transform, "部署编号", "", 14, UiTheme.TextMuted,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(82f, -17f), new Vector2(290f, 22f),
                TextAnchor.MiddleLeft);
        }

        private AbilityCardView BuildAbilityCard(Transform parent, string name, Vector2 position, Vector2 size,
            Color accent, string keyLabel, string iconName)
        {
            AbilityCardView view = new AbilityCardView();
            view.Root = UiFactory.CardPanel(parent, name, UiTheme.A(UiTheme.Card, 0.88f), UiTheme.A(UiTheme.Border, 0.38f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), position, size);
            view.Accent = UiFactory.Panel(view.Root.transform, "技能强调条", accent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -1f), new Vector2(size.x - 40f, 3f));
            view.KeyPlate = UiFactory.Icon(view.Root.transform, "按键徽章", "key_badge", accent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -18f), new Vector2(54f, 54f), false);
            view.KeyLabel = UiFactory.Text(view.KeyPlate.transform, "按键文字", keyLabel, keyLabel.Length > 1 ? 16 : 22,
                Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(52f, 48f),
                TextAnchor.MiddleCenter, true, true);
            view.Icon = UiFactory.Icon(view.Root.transform, "技能图标", iconName, accent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(88f, -26f), new Vector2(38f, 38f));
            view.Title = UiFactory.Text(view.Root.transform, "技能名称", "", 23, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(138f, -20f), new Vector2(size.x - 156f, 32f),
                TextAnchor.MiddleLeft, true);
            view.Meta = UiFactory.Text(view.Root.transform, "技能参数", "", 15, accent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(138f, -54f), new Vector2(size.x - 156f, 22f),
                TextAnchor.MiddleLeft, true);
            view.Description = UiFactory.Text(view.Root.transform, "技能说明", "", 19, UiTheme.TextSecondary,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -92f), new Vector2(size.x - 44f, size.y - 110f),
                TextAnchor.UpperLeft);
            view.Description.lineSpacing = 1.12f;
            return view;
        }

        private void BuildFooterActions()
        {
            _lanNoticeText = UiFactory.Text(_canvas.transform, "联机状态提示", "", 15,
                UiTheme.OrangeBright, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(58f, 126f), new Vector2(480f, 26f), TextAnchor.MiddleLeft);

            Button settings = UiFactory.Button(_canvas.transform, "设置", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(58f, 52f), new Vector2(224f, 58f), OpenSettings,
                new Color(0.080f, 0.100f, 0.085f, 0.96f), 22);
            UiFactory.Icon(settings.transform, "设置图标", "icon_settings", UiTheme.TextSecondary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(22f, 22f));
            Button exit = UiFactory.Button(_canvas.transform, "退出游戏", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(296f, 52f), new Vector2(224f, 58f), () => _game.QuitGame(),
                new Color(0.080f, 0.100f, 0.085f, 0.96f), 22);
            UiFactory.Icon(exit.transform, "退出图标", "icon_exit", UiTheme.TextSecondary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(22f, 22f));
            Button difficulty = UiFactory.Button(_canvas.transform, "难度切换", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(544f, 52f), new Vector2(270f, 58f), CycleDifficulty,
                new Color(0.12f, 0.16f, 0.12f, 0.98f), 20);
            _difficultyButtonLabel = difficulty.GetComponentInChildren<Text>();
            _difficultySummaryText = UiFactory.Text(_canvas.transform, "难度说明", "", 14, UiTheme.TextMuted,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(544f, 126f), new Vector2(420f, 44f),
                TextAnchor.LowerLeft);
            Button ammo = UiFactory.Button(_canvas.transform, "弹药模式切换", new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(58f, 158f), new Vector2(480f, 50f), CycleAmmoMode,
                new Color(0.13f, 0.15f, 0.19f, 0.98f), 20);
            _ammoButtonLabel = ammo.GetComponentInChildren<Text>();
            _ammoSummaryText = UiFactory.Text(_canvas.transform, "弹药模式说明", "", 14, UiTheme.TextMuted,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(58f, 114f), new Vector2(480f, 38f),
                TextAnchor.MiddleLeft);
            _heavySummaryText = UiFactory.Text(_canvas.transform, "初始重武器说明", "", 14, UiTheme.Cyan,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(58f, 220f), new Vector2(480f, 28f),
                TextAnchor.MiddleLeft, true);

            UiFactory.Glow(_canvas.transform, "开始训练辉光", UiTheme.A(UiTheme.Orange, 0.22f),
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 22f), new Vector2(540f, 224f));
            Button bossRush = UiFactory.Button(_canvas.transform, "首领连战", new Vector2(1f, 0f),
                new Vector2(1f, 0f), new Vector2(-712f, 132f), new Vector2(240f, 54f), StartBossRush,
                new Color(0.38f, 0.18f, 0.05f, 0.98f), 20);
            UiFactory.Icon(bossRush.transform, "连战图标", "icon_wave", UiTheme.Gold,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(22f, 22f));
            Button training = UiFactory.Button(_canvas.transform, "训练靶场", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-456f, 132f), new Vector2(244f, 54f), StartTrainingRange,
                new Color(0.08f, 0.23f, 0.24f, 0.98f), 20);
            UiFactory.Icon(training.transform, "靶场图标", "icon_accuracy", UiTheme.Cyan,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(22f, 22f));
            Button endless = UiFactory.Button(_canvas.transform, "无尽生存", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-56f, 132f), new Vector2(384f, 54f), StartEndless,
                new Color(0.25f, 0.12f, 0.29f, 0.98f), 20);
            _endlessButtonLabel = endless.GetComponentInChildren<Text>();
            UiFactory.Icon(endless.transform, "无尽图标", "icon_wave", UiTheme.Violet,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(22f, 22f));
            Button lan = UiFactory.Button(_canvas.transform, "局域网联机", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-712f, 46f), new Vector2(240f, 74f), OpenLanPanel,
                new Color(0.120f, 0.270f, 0.230f, 0.98f), 21);
            UiFactory.Icon(lan.transform, "联机图标", "icon_lan", UiTheme.Cyan,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(26f, 26f));
            Button terminal = UiFactory.Button(_canvas.transform, "作战终端", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-456f, 46f), new Vector2(244f, 74f), OpenTerminal,
                new Color(0.110f, 0.150f, 0.120f, 0.98f), 22);
            UiFactory.Icon(terminal.transform, "终端图标", "icon_wave", UiTheme.Gold,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(24f, 24f));
            _startButton = UiFactory.Button(_canvas.transform, "开始作战", new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-56f, 46f), new Vector2(386f, 74f),
                () => _game.StartCampaign(_game.SelectedHeroIndex, _game.SelectedStageIndex),
                new Color(0.93f, 0.32f, 0.08f, 1f), 28);
            UiFactory.Icon(_startButton.transform, "开始图标", "icon_play", Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(34f, 0f), new Vector2(24f, 24f));
            UiFactory.Panel(_startButton.transform, "行动条", new Color(1f, 0.82f, 0.58f, 0.85f),
                new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-18f, 0f), new Vector2(3f, 38f));
            _startButtonLabel = _startButton.GetComponentInChildren<Text>();

            UiFactory.Text(_canvas.transform, "操作提示", "WASD 移动  ·  Ctrl 冲刺  ·  Space 跳跃  ·  Shift 下蹲  ·  左键开火  ·  右键开镜  ·  Q / E / X 技能  ·  Tab 战绩  ·  Esc 暂停",
                16, UiTheme.TextMuted, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(1180f, 26f));
        }

        private static string HealthSummary(HeroSpec hero)
        {
            return hero.MaxShield > 0f
                ? hero.MaxHealth.ToString("0") + " 生命 + " + hero.MaxShield.ToString("0") + " 护盾"
                : hero.MaxHealth.ToString("0") + " 生命";
        }

        private static string RoleIconName(int index)
        {
            switch ((HeroId)index)
            {
                case HeroId.Pozhen: return "icon_assault";
                case HeroId.Hunter: return "icon_recon";
                case HeroId.Fortress: return "icon_tank";
                default: return "icon_support";
            }
        }

        private static string RoleCode(int index)
        {
            switch ((HeroId)index)
            {
                case HeroId.Pozhen: return "ASSAULT";
                case HeroId.Hunter: return "RECON";
                case HeroId.Fortress: return "HEAVY";
                default: return "SUPPORT";
            }
        }

        private static string AbilityIconName(AbilityKind kind)
        {
            switch (kind)
            {
                case AbilityKind.FlameGrenade: return "icon_flame";
                case AbilityKind.TacticalDash: return "icon_dash";
                case AbilityKind.Overload: return "icon_overload";
                case AbilityKind.PulseScan: return "icon_scan";
                case AbilityKind.ShockGrenade: return "icon_shock";
                case AbilityKind.HuntVision: return "icon_vision";
                case AbilityKind.DeployShield: return "icon_shield";
                case AbilityKind.GroundSlam: return "icon_slam";
                case AbilityKind.FortressForm: return "icon_fortress";
                case AbilityKind.RegenPulse: return "icon_heal";
                case AbilityKind.HealingBeacon: return "icon_beacon";
                default: return "icon_life";
            }
        }

        private static void SetAbilityCard(AbilityCardView card, string title, string meta, string description,
            string iconName, Color accent)
        {
            if (card == null)
                return;
            card.Title.text = title;
            card.Meta.text = meta;
            card.Meta.color = accent;
            card.Description.text = description;
            card.Accent.color = accent;
            card.KeyPlate.color = accent;
            card.Icon.sprite = UiFactory.LoadSprite("UI/" + iconName);
            card.Icon.color = accent;
        }

        private void SelectHero(int index)
        {
            if (_heroes == null || index < 0 || index >= _heroes.Length)
                return;
            _game.SelectedHeroIndex = index;
            HeroSpec hero = _heroes[index];
            Color accent = _game.Config.GetAccentColor(index);
            _detailsTitle.text = hero.DisplayName + "  ·  " + hero.Role + "  ·  " + HealthSummary(hero);
            _detailsTitle.color = accent;
            _detailsAccent.color = accent;
            _portraitFrameBorder.color = accent;
            _portraitAccent.color = accent;
            _portraitBrackets.color = UiTheme.A(accent, 0.80f);
            Sprite portrait = _heroPortraits != null ? _heroPortraits[index] : null;
            _portraitImage.sprite = portrait;
            _portraitImage.enabled = portrait != null;
            _portraitImage.color = Color.white;
            _portraitRoleIcon.sprite = UiFactory.LoadSprite("UI/" + RoleIconName(index));
            _portraitRoleIcon.color = accent;
            _portraitRoleName.text = hero.Role + "  ·  " + hero.DisplayName;
            _portraitRoleCode.text = "OPERATOR ID  //  OP-0" + (index + 1) + "  ·  " + RoleCode(index);

            _statValues[0].text = hero.MaxHealth.ToString("0");
            _statValues[1].text = hero.MaxShield > 0f ? "+" + hero.MaxShield.ToString("0") : "0";
            _statValues[2].text = "×" + hero.MoveSpeedMultiplier.ToString("0.00");
            _statValues[3].text = "30 → 100";

            SetAbilityCard(_passiveCard, hero.PassiveName, "常驻生效", hero.PassiveDescription, "icon_passive", accent);
            SetAbilityCard(_qCard, hero.Q.DisplayName, "冷却 " + hero.Q.Cooldown.ToString("0.#") + " 秒",
                hero.Q.Description, AbilityIconName(hero.Q.Kind), accent);
            SetAbilityCard(_eCard, hero.E.DisplayName, "冷却 " + hero.E.Cooldown.ToString("0.#") + " 秒",
                hero.E.Description, AbilityIconName(hero.E.Kind), accent);
            SetAbilityCard(_xCard, hero.X.DisplayName, "开局 30% · 伤害 / 击杀 / 存活充能",
                hero.X.Description, AbilityIconName(hero.X.Kind), UiTheme.Gold);

            for (int i = 0; i < _heroCardImages.Length; i++)
            {
                bool selected = i == index;
                Color cardAccent = _game.Config.GetAccentColor(i);
                _heroCardImages[i].color = selected
                    ? Color.Lerp(UiTheme.CardRaised, cardAccent, 0.18f)
                    : UiTheme.Card;
                _heroCardOutlines[i].color = selected ? UiTheme.A(cardAccent, 0.95f) : UiTheme.Border;
                if (_heroSelectedIndicators[i])
                    _heroSelectedIndicators[i].SetActive(selected);
            }
            if (_lanRoleText)
                _lanRoleText.text = "本机角色：" + hero.DisplayName + " · " + hero.Role;
        }

        private void OpenTerminal()
        {
            if (_campaignTerminal == null)
                return;
            _settingsPanel.CloseSilently();
            if (_lanPanel)
                _lanPanel.SetActive(false);
            _campaignTerminal.Open();
        }

        private void StartBossRush()
        {
            if (_game.StartBossRush(_game.SelectedHeroIndex))
                return;
            if (_lanNoticeText)
                _lanNoticeText.text = "首领连战内容不完整，暂时无法开始。";
        }

        private void StartTrainingRange()
        {
            _settingsPanel.CloseSilently();
            _game.StartTrainingRange(_game.SelectedHeroIndex);
        }

        private void StartEndless()
        {
            _settingsPanel.CloseSilently();
            _game.StartEndless(_game.SelectedHeroIndex);
        }

        private void CycleDifficulty()
        {
            _game.CycleDifficulty();
            RefreshDifficulty();
        }

        public void CycleAmmoMode()
        {
            _game.CycleAmmoMode();
            RefreshAmmoMode();
        }

        public void RefreshAmmoMode()
        {
            if (!_game)
                return;
            if (_ammoButtonLabel)
                _ammoButtonLabel.text = "弹药：" + AmmoModeRules.Label(_game.AmmoMode);
            if (_ammoSummaryText)
            {
                switch (AmmoModeRules.Normalize(_game.AmmoMode))
                {
                    case AmmoMode.InfiniteReserve:
                        _ammoSummaryText.text = "备弹无限，仍需换弹；战役可解锁，不计无尽与连战纪录";
                        break;
                    case AmmoMode.InfiniteMagazine:
                        _ammoSummaryText.text = "免换弹；辅助通关不发首通、不推进解锁，不计最佳纪录";
                        break;
                    default:
                        _ammoSummaryText.text = "常规弹匣与备弹补给；可推进战役并刷新最佳纪录";
                        break;
                }
            }
            if (_heavySummaryText)
            {
                InitialHeavyWeapon weapon = CampaignRules.ResolveInitialHeavy(_game.Progress);
                HeavyResearchSpec spec = _game.Campaign != null
                    ? _game.Campaign.GetHeavyResearch(weapon)
                    : null;
                _heavySummaryText.text = weapon == InitialHeavyWeapon.None
                    ? "初始重武器：未携带 · 可在作战终端研发"
                    : "初始重武器：" + (spec != null ? spec.DisplayName : weapon.ToString()) + " · 第 3 槽";
                _heavySummaryText.color = weapon == InitialHeavyWeapon.None ? UiTheme.TextMuted : UiTheme.Cyan;
            }
        }

        private void RefreshDifficulty()
        {
            if (_difficultyButtonLabel && _game)
                _difficultyButtonLabel.text = "难度：" + DifficultyRules.Label(_game.Difficulty);
            if (_difficultySummaryText && _game)
                _difficultySummaryText.text = DifficultyRules.Summary(_game.Difficulty);
            RefreshAmmoMode();
            RefreshEndlessRecord();
        }

        private void RefreshEndlessRecord()
        {
            if (!_endlessButtonLabel || !_game)
                return;
            int bestWave = Mathf.Max(0, _game.EndlessBestWave);
            _endlessButtonLabel.text = bestWave > 0
                ? "无尽生存 · 最佳第 " + bestWave + " 波"
                : "无尽生存";
        }

        private void CloseTerminal()
        {
            RefreshStartButton();
            RefreshAmmoMode();
            if (_game && _game.Input)
                _game.Input.EnterMenuMode();
        }

        private void RefreshStartButton()
        {
            if (!_startButtonLabel || !_game || _game.Campaign == null)
                return;
            StageSpec stage = _game.Campaign.GetStage(_game.SelectedStageIndex);
            _startButtonLabel.fontSize = 24;
            _startButtonLabel.text = stage != null
                ? "开始第 " + stage.Index + " 关 · " + stage.DisplayName
                : "开始作战";
        }

        private void BuildLanPanel()
        {
            Image dim = UiFactory.Panel(_canvas.transform, "联机面板遮罩", new Color(0.006f, 0.008f, 0.006f, 0.985f),
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            _lanPanel = dim.gameObject;
            UiFactory.Stretch(_lanPanel, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UiFactory.GridOverlay(dim.transform, "联机网格", new Color(0.60f, 0.70f, 0.62f, 0.06f), 148f);
            UiFactory.Scanlines(dim.transform, new Color(1f, 1f, 1f, 0.18f));
            UiFactory.Glow(dim.transform, "联机环境光", UiTheme.A(UiTheme.Cyan, 0.14f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(1300f, 900f));
            Image panel = UiFactory.ModalPanel(dim.transform, "联机面板", UiTheme.PanelSolid, UiTheme.BorderStrong,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1128f, 764f));
            UiFactory.BracketFrame(panel.transform, "联机面板角标", UiTheme.A(UiTheme.BorderStrong, 0.55f));

            UiFactory.Panel(panel.transform, "标题强调条", UiTheme.Cyan,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -38f), new Vector2(5f, 46f));
            UiFactory.Text(panel.transform, "联机标题", "局域网联机 · 双人合作", 36, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(70f, -30f), new Vector2(760f, 52f),
                TextAnchor.MiddleLeft, true);
            UiFactory.DisplayText(panel.transform, "联机英文", "LAN CO-OP  //  HOST OR JOIN", 15, UiTheme.Cyan,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(72f, -80f), new Vector2(520f, 22f),
                TextAnchor.MiddleLeft);
            UiFactory.Text(panel.transform, "联机说明",
                "双人局域网合作，当前仅开放竞技场地图，不含战役关卡与终端机制；敌人、波次和结算由主机统一处理，联机固定使用标准敌人强度。",
                17, UiTheme.TextSecondary, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -114f), new Vector2(1020f, 30f), TextAnchor.MiddleCenter);

            // 主机卡片
            Image hostCard = UiFactory.CardPanel(panel.transform, "主机区", UiTheme.A(UiTheme.Card, 0.88f),
                UiTheme.A(UiTheme.Border, 0.4f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-266f, 16f), new Vector2(500f, 408f));
            UiFactory.Panel(hostCard.transform, "主机卡顶条", UiTheme.Orange,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(500f, 3f));
            UiFactory.Icon(hostCard.transform, "主机图标", "icon_play", UiTheme.Orange,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -22f), new Vector2(28f, 28f));
            UiFactory.Text(hostCard.transform, "主机标题", "创建主机", 26, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(62f, -18f), new Vector2(280f, 38f),
                TextAnchor.MiddleLeft, true);
            UiFactory.Text(hostCard.transform, "主机提示", "本机运行完整战斗并监听指定 UDP 端口", 15, UiTheme.TextMuted,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -62f), new Vector2(448f, 24f),
                TextAnchor.MiddleLeft);
            CreateLanField(hostCard.transform, "主机端口", "监听端口（默认 7777）", new Vector2(0f, 26f),
                out _hostPortBox, out _hostPortValue, true);
            Button hostButton = UiFactory.Button(hostCard.transform, "创建主机并开始", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -94f), new Vector2(440f, 58f), TryStartLanHost,
                new Color(0.92f, 0.32f, 0.08f, 1f), 23);
            UiFactory.Icon(hostButton.transform, "启动图标", "icon_play", Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(20f, 20f));
            UiFactory.Text(hostCard.transform, "主机备注", "首次创建主机时，请允许 Windows 防火墙放行网络。", 14,
                UiTheme.TextMuted, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -168f),
                new Vector2(440f, 24f), TextAnchor.MiddleCenter);

            // 客户端卡片
            Image clientCard = UiFactory.CardPanel(panel.transform, "客户端区", UiTheme.A(UiTheme.Card, 0.88f),
                UiTheme.A(UiTheme.Border, 0.4f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(266f, 16f), new Vector2(500f, 408f));
            UiFactory.Panel(clientCard.transform, "客户端卡顶条", UiTheme.Cyan,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(500f, 3f));
            UiFactory.Icon(clientCard.transform, "客户端图标", "icon_lan", UiTheme.Cyan,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -22f), new Vector2(28f, 28f));
            UiFactory.Text(clientCard.transform, "客户端标题", "加入主机", 26, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(62f, -18f), new Vector2(260f, 38f),
                TextAnchor.MiddleLeft, true);
            _lanRoleText = UiFactory.Text(clientCard.transform, "本机角色", "", 15, UiTheme.TextMuted,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(240f, 26f),
                TextAnchor.MiddleRight);
            CreateLanField(clientCard.transform, "主机地址", "主机 IP（点击输入）", new Vector2(0f, 74f),
                out _lanIpBox, out _lanIpValue, false);
            CreateLanField(clientCard.transform, "加入端口", "主机端口", new Vector2(0f, -14f),
                out _lanPortBox, out _lanPortValue, true);
            Button joinButton = UiFactory.Button(clientCard.transform, "加入主机", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(0f, -102f), new Vector2(440f, 58f), TryJoinLanHost,
                new Color(0.10f, 0.23f, 0.18f, 0.98f), 23);
            UiFactory.Icon(joinButton.transform, "加入图标", "icon_lan", Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28f, 0f), new Vector2(22f, 22f));
            UiFactory.Text(clientCard.transform, "客户端备注", "点击输入框切换编辑目标，Backspace 删除，ESC 返回。", 14,
                UiTheme.TextMuted, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -172f),
                new Vector2(440f, 24f), TextAnchor.MiddleCenter);

            _lanStatusText = UiFactory.Text(panel.transform, "联机状态", "", 17, UiTheme.TextSecondary,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -222f), new Vector2(1000f, 50f),
                TextAnchor.MiddleCenter);
            _lanStatusText.lineSpacing = 1.1f;
            UiFactory.Button(panel.transform, "关闭联机面板", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 36f), new Vector2(260f, 52f), CloseLanPanel,
                new Color(0.08f, 0.10f, 0.085f, 0.96f), 20);
            _lanPanel.SetActive(false);
        }

        private void CreateLanField(Transform parent, string name, string label, Vector2 center,
            out Image box, out Text value, bool digitOnly)
        {
            UiFactory.Text(parent, name + "标签", label, 14, UiTheme.TextSecondary,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), center + new Vector2(0f, 42f),
                new Vector2(440f, 22f), TextAnchor.MiddleLeft);
            box = UiFactory.CardPanel(parent, name + "输入框", new Color(0.026f, 0.032f, 0.027f, 1f),
                UiTheme.A(UiTheme.BorderStrong, 0.55f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                center, new Vector2(440f, 52f), true);
            Button button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = box;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                _editingPort = digitOnly;
                RefreshLanFields();
            });
            value = UiFactory.DisplayText(box.transform, name + "文本", "", 21, UiTheme.Text,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(4f, 0f),
                new Vector2(404f, 44f), TextAnchor.MiddleLeft);
        }

        private void OpenLanPanel()
        {
            if (_lanPanel == null)
                return;
            _settingsPanel.CloseSilently();
            _lanPanel.SetActive(true);
            _editingPort = false;
            if (_lanStatusText && _game.Lan)
                _lanStatusText.text = _game.Lan.StatusMessage;
            RefreshLanFields();
        }

        private void CloseLanPanel()
        {
            if (_lanPanel)
                _lanPanel.SetActive(false);
            _game.Input.EnterMenuMode();
        }

        private void RefreshLanFields()
        {
            if (!_lanPanel || !_lanPanel.activeSelf)
                return;
            if (_lanIpValue)
                _lanIpValue.text = (string.IsNullOrEmpty(_lanIp) ? "127.0.0.1" : _lanIp) + (!_editingPort ? "▌" : "");
            string portText = _lanPortText + (_editingPort ? "▌" : "");
            if (_lanPortValue)
                _lanPortValue.text = portText;
            if (_hostPortValue)
                _hostPortValue.text = portText;
            if (_lanIpBox)
                _lanIpBox.color = _editingPort ? new Color(0.026f, 0.032f, 0.027f, 1f) : new Color(0.07f, 0.12f, 0.095f, 1f);
            if (_lanPortBox)
                _lanPortBox.color = _editingPort ? new Color(0.07f, 0.12f, 0.095f, 1f) : new Color(0.026f, 0.032f, 0.027f, 1f);
            if (_hostPortBox)
                _hostPortBox.color = _editingPort ? new Color(0.07f, 0.12f, 0.095f, 1f) : new Color(0.026f, 0.032f, 0.027f, 1f);
            if (_lanRoleText && _heroes != null)
            {
                HeroSpec hero = _heroes[Mathf.Clamp(_game.SelectedHeroIndex, 0, _heroes.Length - 1)];
                _lanRoleText.text = "本机角色：" + hero.DisplayName + " · " + hero.Role;
            }
        }

        private void TryStartLanHost()
        {
            if (!ushort.TryParse(_lanPortText, out ushort port) || port < 1)
            {
                ShowLanStatusLocal("端口需填写 1 到 65535 之间的数字。");
                return;
            }
            if (!_game.StartLanHost(_game.SelectedHeroIndex, port))
            {
                ShowLanStatusLocal(_game.Lan ? _game.Lan.StatusMessage : "主机创建失败。");
                return;
            }
            CloseLanPanel();
        }

        private void TryJoinLanHost()
        {
            if (_game.Lan && _game.Lan.IsClient)
                return;
            if (string.IsNullOrWhiteSpace(_lanIp))
            {
                ShowLanStatusLocal("请填写主机 IP 地址。");
                return;
            }
            if (!ushort.TryParse(_lanPortText, out ushort port) || port < 1)
            {
                ShowLanStatusLocal("端口需填写 1 到 65535 之间的数字。");
                return;
            }
            if (_game.StartLanClient(_game.SelectedHeroIndex, _lanIp, port))
            {
                _lanStatusOverrideUntil = 0f;
                return;
            }
            ShowLanStatusLocal(_game.Lan ? _game.Lan.StatusMessage : "连接主机失败。");
        }

        private void ShowLanStatusLocal(string message)
        {
            _lanStatusOverride = message ?? string.Empty;
            _lanStatusOverrideUntil = Time.unscaledTime + 4f;
            if (_lanStatusText)
                _lanStatusText.text = _lanStatusOverride;
            if (_lanNoticeText)
                _lanNoticeText.text = _lanStatusOverride;
        }

        private void Update()
        {
            HookKeyboard();
            if (_lanNoticeText && _game && _game.Lan)
            {
                bool panelOpen = _lanPanel && _lanPanel.activeSelf;
                _lanNoticeText.text = panelOpen ? string.Empty : _game.Lan.StatusMessage;
            }
            if (_settingsPanel && _settingsPanel.IsOpen)
            {
                if (_game.Input.UiCancelPressedThisFrame)
                    _settingsPanel.HandleBack();
                return;
            }
            if (_campaignTerminal && _campaignTerminal.IsOpen)
                return;
            if (_lanPanel == null || !_lanPanel.activeSelf)
                return;
            if (_lanStatusText && _game && _game.Lan)
            {
                _lanStatusText.text = Time.unscaledTime < _lanStatusOverrideUntil
                    ? _lanStatusOverride
                    : _game.Lan.StatusMessage;
            }
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.backspaceKey.wasPressedThisFrame)
                BackspaceLanField();
            if (_game.Input.UiCancelPressedThisFrame)
                CloseLanPanel();
            RefreshLanFields();
        }

        private void HookKeyboard()
        {
            Keyboard current = Keyboard.current;
            if (current == _hookedKeyboard)
                return;
            if (_hookedKeyboard != null)
                _hookedKeyboard.onTextInput -= OnLanTextInput;
            _hookedKeyboard = current;
            if (_hookedKeyboard != null)
                _hookedKeyboard.onTextInput += OnLanTextInput;
        }

        private void OnLanTextInput(char character)
        {
            if (_lanPanel == null || !_lanPanel.activeSelf)
                return;
            if (_editingPort)
            {
                if (char.IsDigit(character) && _lanPortText.Length < 5)
                    _lanPortText += character;
                return;
            }
            if ((char.IsDigit(character) || character == '.') && _lanIp.Length < 45)
                _lanIp += character;
        }

        private void BackspaceLanField()
        {
            if (_editingPort)
            {
                if (_lanPortText.Length > 0)
                    _lanPortText = _lanPortText.Substring(0, _lanPortText.Length - 1);
            }
            else if (_lanIp.Length > 0)
                _lanIp = _lanIp.Substring(0, _lanIp.Length - 1);
        }

        private void OnDestroy()
        {
            if (_hookedKeyboard != null)
            {
                _hookedKeyboard.onTextInput -= OnLanTextInput;
                _hookedKeyboard = null;
            }
        }

        private void OpenSettings()
        {
            _settingsPanel.Open();
        }
    }
}
