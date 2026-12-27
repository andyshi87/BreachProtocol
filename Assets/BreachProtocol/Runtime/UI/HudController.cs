using System;
using System.Collections.Generic;
using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BreachProtocol
{
    public sealed partial class HudController : MonoBehaviour
    {
        private const int MarkerPoolSize = 12;
        private const int WaveCount = 5;
        private const float PanelRefreshInterval = 0.05f;
        private const float DamageIndicatorRadius = 196f;
        private readonly List<GameObject> _markers = new List<GameObject>(MarkerPoolSize);
        private readonly List<EnemyController> _visibleMarkers = new List<EnemyController>(MarkerPoolSize);
        private readonly List<EnemyController> _markerSources = new List<EnemyController>(MarkerPoolSize);
        private ArenaController _arena;
        private BreachGame _game;
        private Action _onResume;
        private Action _onRestart;
        private Action _onMenu;
        private Action _onNextStage;
        private Action _onAdjustLoadout;
        private Action _resultPrimaryAction;
        private Action _resultSecondaryAction;
        private Canvas _canvas;

        private Image _operatorIcon;
        private Text _operatorName;
        private Text _operatorMeta;
        private Text _sectorText;
        private int _lastHeroIndex = -1;
        private int _lastSectorMode = -1;
        private StageSpec _lastSectorStage;
        private string _lastSectorZone = string.Empty;
        private int _lastOperatorSecond = -1;
        private int _lastOperatorKills = -1;
        private int _lastOperatorDifficulty = -1;

        private Text _waveText;
        private Text _waveSubText;
        private Text _remainingText;
        private Image[] _wavePips;
        private GameObject _comboRoot;
        private Text _comboText;
        private int _lastComboKey = int.MinValue;
        private GameObject _bountyRoot;
        private Text _bountyText;
        private int _lastBountyCredits = -1;

        private Text _healthText;
        private Text _healthMaxText;
        private Text _shieldText;
        private Text _elementStatusText;
        private Image _healthFill;
        private Image _shieldFill;
        private int _lastHealthValue = int.MinValue;
        private int _lastHealthMaximum = int.MinValue;
        private int _lastShieldValue = int.MinValue;
        private int _lastShieldMaximum = int.MinValue;
        private int _lastTemporaryShield = int.MinValue;
        private int _lastTemporaryHealth = int.MinValue;

        private Text _weaponText;
        private Text _ammoText;
        private Text _reloadText;
        private Image _weaponIcon;
        private Image _reloadFill;
        private int _lastWeaponIndex = -1;
        private int _lastAmmoWeapon = -1;
        private int _lastAmmoMagazine = int.MinValue;
        private int _lastAmmoReserve = int.MinValue;
        private int _lastAmmoMode = -1;
        private int _lastReloadHundredths = int.MinValue;
        private int _lastReloadHint = int.MinValue;
        private bool _lastReloading;
        private GameObject _grenadeBadge;
        private Text _grenadeText;
        private Image _grenadeFill;
        private int _lastGrenadeCharges = -1;
        private int _lastGrenadeTenths = -1;
        private GameObject _meleeBadge;
        private Text _meleeText;
        private Image _meleeFill;
        private int _lastMeleeKey = int.MinValue;
        private GameObject _rescueBadge;
        private Text _rescueText;
        private Text _rescueDetailText;
        private Image _rescueFill;
        private int _lastRescueKey = int.MinValue;

        private Image _qCard;
        private Image _eCard;
        private Image _xCard;
        private Image _qIcon;
        private Image _eIcon;
        private Image _xIcon;
        private Text _qNameText;
        private Text _eNameText;
        private Text _xNameText;
        private Text _qStateText;
        private Text _eStateText;
        private Text _xStateText;
        private Image _qFill;
        private Image _eFill;
        private Image _xFill;
        private AbilitySpec _lastQ;
        private AbilitySpec _lastE;
        private AbilitySpec _lastX;
        private int _lastQCooldownTenths = int.MinValue;
        private int _lastECooldownTenths = int.MinValue;
        private bool _lastQCooldownReady;
        private bool _lastECooldownReady;
        private int _lastUltimateKey = int.MinValue;

        private Image[] _crosshair;
        private Image _crosshairDot;
        private Image _hitRing;
        private Image _hitMarker;
        private Text _hitText;
        private Text _toastText;
        private CanvasGroup _toastGroup;
        private float _toastRemaining;
        private float _hitRemaining;
        private float _hitDuration = 0.34f;
        private float _hitMarkerScale = 1.24f;
        private Color _hitMarkerColor = Color.white;
        private RectTransform _damageIndicator;
        private Image _damageIndicatorImage;
        private float _damageRemaining;
        private const int DamageNumberPoolSize = 10;
        private Text[] _damageNumberTexts;
        private RectTransform[] _damageNumberRects;
        private float[] _damageNumberRemaining;
        private Vector2[] _damageNumberPositions;
        private float[] _damageNumberDrifts;
        private GameObject _briefingRoot;
        private Text _briefingTitle;
        private Text _briefingBody;
        private float _briefingRemaining;
        private GameObject _sniperScopeRoot;

        private GameObject _scoreboardRoot;
        private Text _scoreboardText;
        private GameObject _pauseRoot;
        private Text _pauseTitle;
        private Text _pauseTag;
        private Text _pauseSummary;
        private Text _pauseHint;
        private Button _pauseRecoverButton;
        private Button _pauseRestartButton;
        private Button _pauseResumeButton;
        private Button _pauseResetTrainingButton;
        private Button _pauseFinishTrainingButton;
        private GameObject _resultRoot;
        private Text _resultTitle;
        private Text _resultTag;
        private Text _resultSubtitle;
        private Text _resultSummaryText;
        private Image _resultAccent;
        private Image _resultGlow;
        private Text _resultTime;
        private Text _resultKills;
        private Text _resultKillsLabel;
        private Text _resultKillsCode;
        private Text _resultAccuracy;
        private Text _resultAccuracyLabel;
        private Text _resultAccuracyCode;
        private Text _resultDamage;
        private Text _resultDamageLabel;
        private Text _resultDamageCode;
        private Text _resultWave;
        private Text _resultWaveLabel;
        private Text _resultWaveCode;
        private Button _resultPrimaryButton;
        private Button _resultSecondaryButton;
        private Button _resultMenuButton;
        private SettingsPanel _settingsPanel;
        private Text[] _markerTexts;
        private Image[] _markerIcons;
        private RectTransform[] _markerRects;
        private int[] _markerEnemyIds;
        private int[] _markerDistances;
        private bool[] _markerRevealed;
        private bool[] _markerBounty;
        private bool[] _markerElite;
        private GameObject _terminalMarker;
        private RectTransform _terminalMarkerRect;
        private Text _terminalMarkerText;
        private Image _terminalMarkerIcon;
        private int _terminalMarkerDistance = -1;
        private string _terminalMarkerLabel = string.Empty;
        private float _panelRefreshRemaining;

        public bool SettingsOpen => _settingsPanel && _settingsPanel.IsOpen;
        public bool PauseVisible => _pauseRoot && _pauseRoot.activeSelf;
        public bool ResultVisible => _resultRoot && _resultRoot.activeSelf;

        public void Build(BreachGame game, ArenaController arena, Action onResume, Action onRestart, Action onMenu,
            Action onNextStage = null, Action onAdjustLoadout = null)
        {
            _game = game;
            _arena = arena;
            _onResume = onResume;
            _onRestart = onRestart;
            _onMenu = onMenu;
            _onNextStage = onNextStage;
            _onAdjustLoadout = onAdjustLoadout;
            _canvas = UiFactory.CreateCanvas("战斗界面", transform, 20);
            UiFactory.EnsureEventSystem(transform, game.ResolveInputActions());
            BuildHud();
            BuildScoreboard();
            BuildPause();
            BuildResult();
            _settingsPanel = gameObject.AddComponent<SettingsPanel>();
            _settingsPanel.Build(_canvas.transform, game.Settings, settings => game.ApplySettings(), null, game.Input);
        }

        private void BuildHud()
        {
            BuildSniperScope();
            BuildOperatorChip();
            BuildWavePanel();
            BuildComboBadge();
            BuildBountyBadge();
            BuildToast();
            BuildStageBriefing();
            BuildCrosshair();
            BuildHealthPanel();
            BuildAbilityDock();
            BuildRescueBadge();
            BuildMeleeBadge();
            BuildGrenadeBadge();
            BuildWeaponPanel();
            BuildMarkers();
            BuildTerminalMarker();
        }

        private void BuildSniperScope()
        {
            Image mask = UiFactory.Icon(_canvas.transform, "AWM 狙击镜遮罩", "scope_mask", Color.white,
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, false);
            UiFactory.Stretch(mask.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _sniperScopeRoot = mask.gameObject;
            Color line = new Color(0.015f, 0.025f, 0.025f, 0.94f);
            Vector2 center = new Vector2(0.5f, 0.5f);
            UiFactory.Panel(mask.transform, "狙击镜左线", line, center, new Vector2(1f, 0.5f),
                new Vector2(-24f, 0f), new Vector2(420f, 3f));
            UiFactory.Panel(mask.transform, "狙击镜右线", line, center, new Vector2(0f, 0.5f),
                new Vector2(24f, 0f), new Vector2(420f, 3f));
            UiFactory.Panel(mask.transform, "狙击镜上线", line, center, new Vector2(0.5f, 0f),
                new Vector2(0f, 24f), new Vector2(3f, 420f));
            UiFactory.Panel(mask.transform, "狙击镜下线", line, center, new Vector2(0.5f, 1f),
                new Vector2(0f, -24f), new Vector2(3f, 420f));
            UiFactory.Panel(mask.transform, "狙击镜中心点", UiTheme.OrangeBright, center, center,
                Vector2.zero, new Vector2(6f, 6f));
            for (int i = 1; i <= 3; i++)
            {
                float distance = 24f + i * 100f;
                for (int side = -1; side <= 1; side += 2)
                {
                    UiFactory.Panel(mask.transform, "狙击镜横向刻度" + i + side, line, center, center,
                        new Vector2(side * distance, 0f), new Vector2(2f, 14f));
                    UiFactory.Panel(mask.transform, "狙击镜纵向刻度" + i + side, line, center, center,
                        new Vector2(0f, side * distance), new Vector2(14f, 2f));
                }
            }
            Image[] scopeImages = mask.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < scopeImages.Length; i++)
                scopeImages[i].raycastTarget = false;
            _sniperScopeRoot.SetActive(false);
        }

        private void BuildOperatorChip()
        {
            Image chip = UiFactory.CardPanel(_canvas.transform, "干员状态", UiTheme.A(UiTheme.Panel, 0.78f),
                UiTheme.A(UiTheme.Border, 0.26f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(26f, -22f), new Vector2(310f, 56f));
            UiFactory.Panel(chip.transform, "干员色条", UiTheme.Orange,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(3f, 38f));
            UiFactory.Icon(chip.transform, "定位环", "ring_ticks", UiTheme.A(UiTheme.Cyan, 0.42f),
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(42f, 42f));
            _operatorIcon = UiFactory.Icon(chip.transform, "定位图标", "icon_assault", UiTheme.Cyan,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(21f, 0f), new Vector2(21f, 21f));
            _operatorName = UiFactory.Text(chip.transform, "干员名", "", 18, UiTheme.Text,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(64f, 10f), new Vector2(232f, 26f),
                TextAnchor.MiddleLeft, true);
            _operatorMeta = UiFactory.Text(chip.transform, "干员信息", "", 13, UiTheme.TextSecondary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(64f, -13f), new Vector2(232f, 20f),
                TextAnchor.MiddleLeft);

            Image sector = UiFactory.Sliced(_canvas.transform, "训练场标识", "pill_outline", UiTheme.A(UiTheme.Border, 0.42f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(252f, 36f));
            UiFactory.Icon(sector.transform, "状态点", "dot", UiTheme.Cyan,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(8f, 8f));
            _sectorText = UiFactory.DisplayText(sector.transform, "区域文字", "SECTOR 07  //  TRAINING YARD", 14, UiTheme.TextSecondary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(206f, 28f),
                TextAnchor.MiddleLeft);
        }

        private void BuildWavePanel()
        {
            Image panel = UiFactory.CardPanel(_canvas.transform, "波次面板", UiTheme.A(UiTheme.Panel, 0.84f),
                UiTheme.A(UiTheme.Border, 0.32f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(26f, -88f), new Vector2(440f, 102f));
            UiFactory.Panel(panel.transform, "波次强调条", UiTheme.Orange,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -12f), new Vector2(4f, 78f));
            UiFactory.DisplayText(panel.transform, "波次标签", "当前目标  //  OBJECTIVE", 12, UiTheme.Cyan,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(230f, 18f),
                TextAnchor.MiddleLeft);
            _waveText = UiFactory.Text(panel.transform, "波次", "", 22, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -27f), new Vector2(270f, 34f),
                TextAnchor.MiddleLeft, true);
            _waveSubText = UiFactory.Text(panel.transform, "波次阶段", "", 13, UiTheme.Cyan,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -62f), new Vector2(300f, 22f),
                TextAnchor.MiddleLeft);
            _remainingText = UiFactory.Text(panel.transform, "剩余敌人", "", 16, UiTheme.OrangeBright,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -29f), new Vector2(176f, 32f),
                TextAnchor.MiddleRight, true);
            UiFactory.Icon(panel.transform, "敌人数图标", "diamond", UiTheme.Orange,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-202f, -38f), new Vector2(12f, 12f));
            _wavePips = new Image[WaveCount];
            for (int i = 0; i < WaveCount; i++)
            {
                _wavePips[i] = UiFactory.Sliced(panel.transform, "波次进度" + i, "bar_track", UiTheme.Border,
                    new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(-146f + i * 26f, -80f), new Vector2(20f, 5f));
            }
        }

        private void BuildComboBadge()
        {
            Image combo = UiFactory.Sliced(_canvas.transform, "连杀状态", "pill_outline",
                UiTheme.A(UiTheme.Border, 0.42f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -72f), new Vector2(252f, 34f));
            combo.raycastTarget = false;
            _comboRoot = combo.gameObject;
            UiFactory.Icon(combo.transform, "连杀状态点", "dot", UiTheme.Orange,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(8f, 8f));
            _comboText = UiFactory.DisplayText(combo.transform, "连杀文字", "", 13, UiTheme.TextSecondary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(206f, 28f),
                TextAnchor.MiddleLeft);
            _comboRoot.SetActive(false);
        }

        private void BuildBountyBadge()
        {
            Image bounty = UiFactory.Sliced(_canvas.transform, "悬赏状态", "pill_outline",
                UiTheme.A(UiTheme.Border, 0.42f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-28f, -112f), new Vector2(252f, 30f));
            bounty.raycastTarget = false;
            _bountyRoot = bounty.gameObject;
            UiFactory.Icon(bounty.transform, "悬赏状态点", "diamond", UiTheme.Gold,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(10f, 10f));
            _bountyText = UiFactory.DisplayText(bounty.transform, "悬赏文字", "", 12, UiTheme.Gold,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(206f, 24f),
                TextAnchor.MiddleLeft);
            _bountyRoot.SetActive(false);
        }

        private void BuildToast()
        {
            Image toast = UiFactory.Sliced(_canvas.transform, "提示条", "pill_fill",
                UiTheme.A(UiTheme.PanelSolid, 0.92f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -24f), new Vector2(520f, 36f));
            toast.raycastTarget = false;
            _toastGroup = toast.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastGroup.blocksRaycasts = false;
            _toastText = UiFactory.Text(toast.transform, "提示", "", 17, UiTheme.Text,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(490f, 30f),
                TextAnchor.MiddleCenter, true, true);
        }

        private void BuildCrosshair()
        {
            _crosshair = new Image[4];
            Color crossColor = new Color(1f, 1f, 1f, 0.92f);
            for (int i = 0; i < 4; i++)
            {
                _crosshair[i] = UiFactory.Icon(_canvas.transform, "准星刻度" + i, "tick", crossColor,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(3f, 11f), false);
                _crosshair[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, i == 0 ? 0f : i == 1 ? 180f : i == 2 ? 90f : -90f);
            }
            _crosshairDot = UiFactory.Icon(_canvas.transform, "准星中心点", "dot", new Color(1f, 1f, 1f, 0.92f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f), false);
            _hitRing = UiFactory.Icon(_canvas.transform, "命中扩散环", "ring_ticks", new Color(1f, 1f, 1f, 0f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(72f, 72f), false);
            _hitMarker = UiFactory.Icon(_canvas.transform, "命中十字", "hitmarker", new Color(1f, 1f, 1f, 0f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58f, 58f), false);
            _hitText = UiFactory.Text(_canvas.transform, "命中反馈", "", 21, new Color(1f, 1f, 1f, 0f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(300f, 36f),
                TextAnchor.MiddleCenter, true, true);
            _damageIndicatorImage = UiFactory.Icon(_canvas.transform, "受击方向", "arrow_damage", UiTheme.Red,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(98f, 98f), false);
            _damageIndicator = _damageIndicatorImage.rectTransform;
            _damageIndicator.gameObject.SetActive(false);
            BuildDamageNumbers();
        }

        private void BuildDamageNumbers()
        {
            _damageNumberTexts = new Text[DamageNumberPoolSize];
            _damageNumberRects = new RectTransform[DamageNumberPoolSize];
            _damageNumberRemaining = new float[DamageNumberPoolSize];
            _damageNumberPositions = new Vector2[DamageNumberPoolSize];
            _damageNumberDrifts = new float[DamageNumberPoolSize];
            for (int i = 0; i < DamageNumberPoolSize; i++)
            {
                Text number = UiFactory.Text(_canvas.transform, "浮动伤害" + i, "", 22, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 34f),
                    TextAnchor.MiddleCenter, true, true);
                number.gameObject.SetActive(false);
                _damageNumberTexts[i] = number;
                _damageNumberRects[i] = number.rectTransform;
            }
        }

        private void BuildStageBriefing()
        {
            Image card = UiFactory.CardPanel(_canvas.transform, "关卡战术提示", UiTheme.A(UiTheme.PanelSolid, 0.94f),
                UiTheme.A(UiTheme.OrangeBright, 0.72f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -72f), new Vector2(760f, 98f));
            card.raycastTarget = false;
            _briefingRoot = card.gameObject;
            UiFactory.Panel(card.transform, "提示强调条", UiTheme.OrangeBright,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5f, 68f));
            _briefingTitle = UiFactory.Text(card.transform, "提示标题", "", 20, UiTheme.OrangeBright,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -12f), new Vector2(700f, 28f),
                TextAnchor.MiddleLeft, true, true);
            _briefingBody = UiFactory.Text(card.transform, "提示正文", "", 16, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -40f), new Vector2(704f, 48f),
                TextAnchor.UpperLeft);
            _briefingBody.lineSpacing = 1.08f;
            _briefingRoot.SetActive(false);
        }

        private void BuildHealthPanel()
        {
            Image panel = UiFactory.CardPanel(_canvas.transform, "生命面板", UiTheme.A(UiTheme.Panel, 0.78f),
                UiTheme.A(UiTheme.Border, 0.28f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(24f, 20f), new Vector2(430f, 118f));
            UiFactory.Panel(panel.transform, "生命强调条", UiTheme.Green,
                new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(430f, 3f));
            UiFactory.Text(panel.transform, "生命标签", "生命 / VITALS", 13, UiTheme.TextMuted,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -8f), new Vector2(220f, 18f),
                TextAnchor.MiddleLeft);
            _healthText = UiFactory.DisplayText(panel.transform, "生命数值", "150", 36, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -22f), new Vector2(150f, 44f),
                TextAnchor.MiddleLeft, true);
            _healthMaxText = UiFactory.DisplayText(panel.transform, "生命上限", "/ 150", 18, UiTheme.TextMuted,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(138f, -38f), new Vector2(90f, 24f),
                TextAnchor.MiddleLeft);
            _shieldText = UiFactory.Text(panel.transform, "护盾与临时池", "无护盾", 14, UiTheme.Cyan,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -12f), new Vector2(230f, 44f),
                TextAnchor.UpperRight, true);
            _shieldText.lineSpacing = 1.0f;
            _elementStatusText = UiFactory.Text(_canvas.transform, "元素异常提示", "", 22, new Color(1f, 0.55f, 0.2f, 1f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 172f), new Vector2(760f, 36f),
                TextAnchor.MiddleCenter, true);
            _elementStatusText.gameObject.SetActive(false);

            Image healthTrack = UiFactory.Sliced(panel.transform, "生命条轨道", "bar_track",
                new Color(0.035f, 0.043f, 0.038f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(20f, 18f), new Vector2(390f, 14f));
            _healthFill = CreateBarFill(healthTrack.transform, "生命条填充", UiTheme.Green);
            Image shieldTrack = UiFactory.Sliced(panel.transform, "护盾条轨道", "bar_track",
                new Color(0.035f, 0.043f, 0.038f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(20f, 38f), new Vector2(390f, 6f));
            _shieldFill = CreateBarFill(shieldTrack.transform, "护盾条填充", UiTheme.Cyan);
        }

        private void BuildAbilityDock()
        {
            _qCard = BuildAbilityCard("Q技能面板", "Q", "icon_flame", UiTheme.Orange,
                new Vector2(-230f, 20f), new Vector2(208f, 104f), out _qIcon, out _qNameText, out _qStateText, out _qFill);
            _eCard = BuildAbilityCard("E技能面板", "E", "icon_dash", UiTheme.Cyan,
                new Vector2(0f, 20f), new Vector2(208f, 104f), out _eIcon, out _eNameText, out _eStateText, out _eFill);
            _xCard = BuildAbilityCard("X技能面板", "X", "icon_overload", UiTheme.Gold,
                new Vector2(232f, 20f), new Vector2(236f, 104f), out _xIcon, out _xNameText, out _xStateText, out _xFill);
        }

        private Image BuildAbilityCard(string name, string key, string iconName, Color accent, Vector2 position,
            Vector2 size, out Image icon, out Text nameText, out Text stateText, out Image fill)
        {
            Image card = UiFactory.CardPanel(_canvas.transform, name, UiTheme.A(UiTheme.Panel, 0.76f),
                UiTheme.A(UiTheme.Border, 0.26f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), position, size);
            UiFactory.Panel(card.transform, "技能顶条", accent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(size.x, 3f));
            Image keyPlate = UiFactory.Icon(card.transform, "按键徽章", "key_badge", accent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(10f, -10f), new Vector2(38f, 38f), false);
            UiFactory.Text(keyPlate.transform, "按键文字", key, 18, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 36f),
                TextAnchor.MiddleCenter, true, true);
            icon = UiFactory.Icon(card.transform, "技能图标", iconName, accent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -17f), new Vector2(26f, 26f));
            nameText = UiFactory.Text(card.transform, "技能名称", "", 17, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(88f, -10f), new Vector2(size.x - 96f, 28f),
                TextAnchor.MiddleLeft, true);
            stateText = UiFactory.Text(card.transform, "技能状态", "", 14, accent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -50f), new Vector2(size.x - 24f, 24f),
                TextAnchor.MiddleLeft);
            Image track = UiFactory.Sliced(card.transform, "冷却进度轨道", "bar_track",
                new Color(0.035f, 0.043f, 0.038f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(12f, 12f), new Vector2(size.x - 24f, 7f));
            fill = CreateBarFill(track.transform, "冷却进度填充", accent);
            return card;
        }

        private void BuildWeaponPanel()
        {
            Image panel = UiFactory.CardPanel(_canvas.transform, "武器面板", UiTheme.A(UiTheme.Panel, 0.78f),
                UiTheme.A(UiTheme.Border, 0.28f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 20f), new Vector2(450f, 118f));
            UiFactory.Panel(panel.transform, "武器强调条", UiTheme.Orange,
                new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(450f, 3f));
            UiFactory.DisplayText(panel.transform, "武器标签", "PRIMARY // WEAPON", 13, UiTheme.TextMuted,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(240f, 18f),
                TextAnchor.MiddleLeft);
            _weaponText = UiFactory.Text(panel.transform, "武器名", "", 21, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -28f), new Vector2(300f, 30f),
                TextAnchor.MiddleLeft, true);
            _reloadText = UiFactory.Text(panel.transform, "换弹状态", "", 14, UiTheme.Cyan,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -16f), new Vector2(210f, 26f),
                TextAnchor.MiddleRight);
            _weaponIcon = UiFactory.Icon(panel.transform, "武器图标", "icon_rifle", UiTheme.A(UiTheme.Orange, 0.62f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -48f), new Vector2(42f, 42f));
            _ammoText = UiFactory.DisplayText(panel.transform, "弹药", "30 / 120", 42, UiTheme.Gold,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 18f), new Vector2(280f, 50f),
                TextAnchor.MiddleLeft, true);
            Image track = UiFactory.Sliced(panel.transform, "换弹进度轨道", "bar_track",
                new Color(0.035f, 0.043f, 0.038f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(20f, 8f), new Vector2(410f, 6f));
            _reloadFill = CreateBarFill(track.transform, "换弹进度填充", UiTheme.Cyan);
        }

        private void BuildGrenadeBadge()
        {
            Image badge = UiFactory.CardPanel(_canvas.transform, "手榴弹状态", UiTheme.A(UiTheme.Panel, 0.82f),
                UiTheme.A(UiTheme.Border, 0.32f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 144f), new Vector2(224f, 38f));
            _grenadeBadge = badge.gameObject;
            UiFactory.Icon(badge.transform, "手榴弹标记", "icon_frag", UiTheme.OrangeBright,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(13f, 0f), new Vector2(18f, 18f));
            _grenadeText = UiFactory.Text(badge.transform, "手榴弹文字", "手榴弹  2/2 · G", 14,
                UiTheme.Text, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(38f, 1f),
                new Vector2(172f, 22f), TextAnchor.MiddleLeft, true);
            Image track = UiFactory.Sliced(badge.transform, "充能轨道", "bar_track",
                new Color(0.035f, 0.043f, 0.038f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(38f, 5f), new Vector2(172f, 3f));
            _grenadeFill = CreateBarFill(track.transform, "充能填充", UiTheme.OrangeBright);
            _grenadeBadge.SetActive(false);
        }

        private void BuildMeleeBadge()
        {
            Image badge = UiFactory.CardPanel(_canvas.transform, "近战状态", UiTheme.A(UiTheme.Panel, 0.82f),
                UiTheme.A(UiTheme.Border, 0.32f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 186f), new Vector2(224f, 34f));
            _meleeBadge = badge.gameObject;
            UiFactory.Icon(badge.transform, "近战标记", "icon_damage", UiTheme.OrangeBright,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(13f, 0f), new Vector2(18f, 18f));
            _meleeText = UiFactory.Text(badge.transform, "近战文字", "近战 就绪 · V", 14,
                UiTheme.Text, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(38f, 1f),
                new Vector2(172f, 22f), TextAnchor.MiddleLeft, true);
            Image track = UiFactory.Sliced(badge.transform, "近战冷却轨道", "bar_track",
                new Color(0.035f, 0.043f, 0.038f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(38f, 4f), new Vector2(172f, 3f));
            _meleeFill = CreateBarFill(track.transform, "近战冷却填充", UiTheme.Cyan);
        }

        private void BuildRescueBadge()
        {
            Image badge = UiFactory.CardPanel(_canvas.transform, "救援状态", UiTheme.A(UiTheme.Panel, 0.84f),
                UiTheme.A(UiTheme.Border, 0.36f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f, 216f), new Vector2(340f, 58f));
            _rescueBadge = badge.gameObject;
            UiFactory.Icon(badge.transform, "救援标记", "icon_support", UiTheme.Cyan,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(13f, 0f), new Vector2(18f, 18f));
            _rescueText = UiFactory.Text(badge.transform, "救援文字", "呼叫救援 就绪 · H", 14,
                UiTheme.Text, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(38f, 11f),
                new Vector2(286f, 22f), TextAnchor.MiddleLeft, true);
            _rescueDetailText = UiFactory.Text(badge.transform, "救援队友状态", "跟随 / 驻守 / 撤回：J  K  L",
                13, UiTheme.TextSecondary, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(38f, -10f),
                new Vector2(286f, 20f), TextAnchor.MiddleLeft);
            Image track = UiFactory.Sliced(badge.transform, "救援冷却轨道", "bar_track",
                new Color(0.035f, 0.043f, 0.038f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(38f, 5f), new Vector2(286f, 3f));
            _rescueFill = CreateBarFill(track.transform, "救援冷却填充", UiTheme.Cyan);
        }

        private static Image CreateBarFill(Transform track, string name, Color color)
        {
            Image fill = UiFactory.Icon(track, name, "bar_fill", color, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, false);
            UiFactory.Stretch(fill.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 1f;
            return fill;
        }

        public void Refresh(float unscaledDeltaTime, bool scoreboardHeld)
        {
            PlayerController player = _arena.Player;
            if (!player)
                return;
            _panelRefreshRemaining -= unscaledDeltaTime;
            bool refreshPanels = _panelRefreshRemaining <= 0f;
            if (refreshPanels)
            {
                _panelRefreshRemaining = PanelRefreshInterval;
                RefreshOperator(player);
                RefreshHealth(player.Health);
                RefreshAbilities(player);
                RefreshGrenade(player);
                RefreshMelee(player);
                RefreshRescue(player);
                RefreshWave();
                RefreshCombo(player);
                RefreshBounty();
            }
            RefreshWeapons(player, refreshPanels);
            RefreshTransient(Mathf.Min(unscaledDeltaTime, 0.1f));
            RefreshMarkers();
            bool showBoard = scoreboardHeld && !PauseVisible && !ResultVisible && !SettingsOpen;
            if (_scoreboardRoot.activeSelf != showBoard)
                _scoreboardRoot.SetActive(showBoard);
            if (showBoard)
                _scoreboardText.text = BuildStatsText(_game.Stats, false);
        }

        private void RefreshOperator(PlayerController player)
        {
            HeroSpec hero = player.Hero;
            if (hero.Q == null)
                return;
            if (_sectorText)
            {
                StageSpec stage = _arena.CurrentStage;
                int sectorMode = _arena.IsTrainingMode ? 0 : _arena.IsEndlessMode ? 1 : 2;
                string zone = _arena.IsEndlessMode ? _arena.EndlessZoneLabel : string.Empty;
                if (_lastSectorMode != sectorMode || _lastSectorStage != stage || _lastSectorZone != zone)
                {
                    _lastSectorMode = sectorMode;
                    _lastSectorStage = stage;
                    _lastSectorZone = zone;
                    _sectorText.text = _arena.IsTrainingMode
                        ? "TRAINING  //  FREE PRACTICE"
                        : _arena.IsEndlessMode
                            ? "ENDLESS  //  " + zone
                            : stage != null
                                ? stage.SectorCode + "  //  " + stage.DisplayName
                                : "SECTOR 07  //  ARENA";
                }
            }
            int heroIndex = (int)hero.Id;
            if (heroIndex != _lastHeroIndex)
            {
                _lastHeroIndex = heroIndex;
                Color accent = _game && _game.Config ? _game.Config.GetAccentColor(heroIndex) : UiTheme.Orange;
                _operatorName.text = hero.DisplayName + "  ·  " + hero.Role;
                _operatorIcon.sprite = UiFactory.LoadSprite("UI/" + RoleIconName(heroIndex));
                _operatorIcon.color = accent;
            }
            int elapsedSecond = Mathf.FloorToInt(_game.Stats.ElapsedSeconds);
            int kills = _game.Stats.Kills;
            int difficulty = (int)_game.Difficulty;
            if (_lastOperatorSecond != elapsedSecond || _lastOperatorKills != kills ||
                _lastOperatorDifficulty != difficulty)
            {
                _lastOperatorSecond = elapsedSecond;
                _lastOperatorKills = kills;
                _lastOperatorDifficulty = difficulty;
                _operatorMeta.text = (_game != null ? DifficultyRules.Label(_game.Difficulty) + " · " : "") +
                                     "部署 " + FormatTime(_game.Stats.ElapsedSeconds) +
                                     " · 击杀 " + kills;
            }
        }

        private void RefreshHealth(HealthState health)
        {
            float ratio = Mathf.Clamp01(health.Health / Mathf.Max(1f, health.MaxHealth));
            int healthValue = Mathf.CeilToInt(Mathf.Max(0f, health.Health));
            int healthMaximum = Mathf.CeilToInt(health.MaxHealth);
            if (_lastHealthValue != healthValue)
            {
                _lastHealthValue = healthValue;
                _healthText.text = healthValue.ToString();
            }
            if (_lastHealthMaximum != healthMaximum)
            {
                _lastHealthMaximum = healthMaximum;
                _healthMaxText.text = "/ " + healthMaximum;
            }
            float pulse = Mathf.Clamp01(0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 7.5f));
            Color healthColor = ratio > 0.5f ? UiTheme.Green : ratio > 0.25f ? UiTheme.Gold : Color.Lerp(UiTheme.Red, UiTheme.OrangeBright, pulse);
            _healthFill.color = healthColor;
            _healthFill.fillAmount = ratio;
            _healthFill.enabled = ratio > 0.002f;

            int shieldValue = Mathf.CeilToInt(health.Shield);
            int shieldMaximum = Mathf.CeilToInt(health.MaxShield);
            int temporaryShield = Mathf.CeilToInt(health.TemporaryShield);
            int temporaryHealth = Mathf.CeilToInt(health.TemporaryHealth);
            if (_lastShieldValue != shieldValue || _lastShieldMaximum != shieldMaximum ||
                _lastTemporaryShield != temporaryShield || _lastTemporaryHealth != temporaryHealth)
            {
                _lastShieldValue = shieldValue;
                _lastShieldMaximum = shieldMaximum;
                _lastTemporaryShield = temporaryShield;
                _lastTemporaryHealth = temporaryHealth;
                string pools = "";
                if (health.MaxShield > 0f)
                    pools += "护盾  " + shieldValue + " / " + shieldMaximum;
                if (health.TemporaryShield > 0f)
                    pools += (pools.Length > 0 ? "\n" : "") + "临时护盾  " + temporaryShield;
                if (health.TemporaryHealth > 0f)
                    pools += (pools.Length > 0 ? "\n" : "") + "临时生命  " + temporaryHealth;
                _shieldText.text = pools.Length > 0 ? pools : "无护盾";
            }
            float shieldTotal = Mathf.Max(1f, health.MaxShield + health.TemporaryShield);
            float shieldRatio = Mathf.Clamp01((health.Shield + health.TemporaryShield) / shieldTotal);
            _shieldFill.color = health.TemporaryShield > 0f ? UiTheme.Gold : UiTheme.Cyan;
            _shieldFill.fillAmount = shieldRatio;
            _shieldFill.enabled = shieldRatio > 0.002f;

            PlayerController localPlayer = _arena ? _arena.Player : null;
            string elementText = localPlayer ? localPlayer.ActiveElementHudText : string.Empty;
            if (_elementStatusText)
            {
                bool showElement = !string.IsNullOrEmpty(elementText);
                if (_elementStatusText.gameObject.activeSelf != showElement)
                    _elementStatusText.gameObject.SetActive(showElement);
                if (showElement)
                {
                    bool burn = elementText.Contains("灼烧");
                    bool chill = elementText.Contains("寒霜");
                    _elementStatusText.text = elementText;
                    _elementStatusText.color = burn ? new Color(1f, 0.48f, 0.16f) :
                        chill ? new Color(0.36f, 0.90f, 1f) : new Color(0.74f, 0.56f, 1f);
                }
            }
        }

        private void RefreshWeapons(PlayerController player, bool refreshPanel)
        {
            WeaponController weapons = player.Weapons;
            if (!weapons)
                return;
            bool sniperScopeActive = weapons.CurrentWeaponIndex == 4 && weapons.IsAiming;
            if (_sniperScopeRoot && _sniperScopeRoot.activeSelf != sniperScopeActive)
                _sniperScopeRoot.SetActive(sniperScopeActive);
            if (_crosshair != null)
            {
                for (int i = 0; i < _crosshair.Length; i++)
                    if (_crosshair[i])
                        _crosshair[i].enabled = !sniperScopeActive;
            }
            if (_crosshairDot)
                _crosshairDot.enabled = !sniperScopeActive;
            if (refreshPanel && weapons.CurrentWeapon != null)
            {
                WeaponRuntime weapon = weapons.CurrentWeapon;
                int ammoMode = (weapons.InfiniteMagazine ? 1 : 0) | (weapons.InfiniteReserve ? 2 : 0);
                if (_lastAmmoWeapon != weapons.CurrentWeaponIndex ||
                    _lastAmmoMagazine != weapon.Magazine || _lastAmmoReserve != weapon.Reserve ||
                    _lastAmmoMode != ammoMode)
                {
                    _lastAmmoWeapon = weapons.CurrentWeaponIndex;
                    _lastAmmoMagazine = weapon.Magazine;
                    _lastAmmoReserve = weapon.Reserve;
                    _lastAmmoMode = ammoMode;
                    _ammoText.text = weapons.InfiniteMagazine
                        ? "∞ / ∞"
                        : weapon.Magazine + " / " + (weapons.InfiniteReserve ? "∞" : weapon.Reserve.ToString());
                }
                _ammoText.color = weapons.IsReloading ? UiTheme.Cyan : UiTheme.Gold;
                int reloadHundredths = weapons.IsReloading ? Mathf.RoundToInt(weapons.ReloadRemaining * 100f) : -1;
                int reloadHint = weapons.IsReloading
                    ? 0
                    : weapons.IsAiming
                        ? 1
                        : (_arena && _arena.IsTrainingMode ? 2 : 0) +
                          (weapons.InfiniteMagazine ? 4 : 0) + (weapons.InfiniteReserve ? 8 : 0) +
                          (weapons.UsesCampaignHeavyLoadout ? 16 : 0);
                if (_lastReloading != weapons.IsReloading || _lastReloadHundredths != reloadHundredths ||
                    _lastReloadHint != reloadHint)
                {
                    _lastReloading = weapons.IsReloading;
                    _lastReloadHundredths = reloadHundredths;
                    _lastReloadHint = reloadHint;
                    string switchHint = weapons.UsesCampaignHeavyLoadout
                        ? "1 / 2 / 3 / 4 / 5 切换 · 第 3 槽已携带研发重武器"
                        : "1 / 2 / 3 / 4 / 5 切换 · 重武器需拾取";
                    string ammoHint = _arena && _arena.IsTrainingMode
                        ? "训练备弹无限"
                        : weapons.InfiniteMagazine
                            ? "无限弹匣已开启"
                            : weapons.InfiniteReserve ? "无限备弹已开启" : "";
                    _reloadText.text = weapons.IsReloading
                        ? "换弹  " + weapons.ReloadRemaining.ToString("0.00") + " 秒"
                        : (weapons.IsAiming
                            ? "开镜 · 灵敏度同步"
                            : ammoHint.Length > 0 ? ammoHint + " · " + switchHint : switchHint);
                }
                _reloadText.color = weapons.IsReloading ? UiTheme.Cyan : UiTheme.TextSecondary;
                _reloadFill.fillAmount = weapons.IsReloading ? 1f - weapons.ReloadNormalized : 0f;
                _reloadFill.enabled = weapons.IsReloading;
                if (_lastWeaponIndex != weapons.CurrentWeaponIndex)
                {
                    _lastWeaponIndex = weapons.CurrentWeaponIndex;
                    _weaponText.text = (weapons.CurrentWeaponSlot + 1) + " 号武器  ·  " + weapon.Spec.DisplayName;
                    string icon = weapons.CurrentWeaponIndex == 0 ? "icon_rifle" :
                        weapons.CurrentWeaponIndex == 1 ? "icon_pistol" :
                        weapons.CurrentWeaponIndex == 2 ? "icon_shotgun" :
                        weapons.CurrentWeaponIndex == 3 ? "icon_rail" : "icon_sniper";
                    _weaponIcon.sprite = UiFactory.LoadSprite("UI/" + icon);
                    _weaponIcon.color = weapons.CurrentWeaponIndex == 4
                        ? UiTheme.A(UiTheme.Violet, 0.92f)
                        : UiTheme.A(UiTheme.Orange, 0.72f);
                }
            }
            float gap = 8f + weapons.CurrentSpreadDegrees * 13f;
            _crosshair[0].rectTransform.anchoredPosition = new Vector2(0f, gap + 6f);
            _crosshair[1].rectTransform.anchoredPosition = new Vector2(0f, -gap - 6f);
            _crosshair[2].rectTransform.anchoredPosition = new Vector2(-gap - 6f, 0f);
            _crosshair[3].rectTransform.anchoredPosition = new Vector2(gap + 6f, 0f);
            Color crossColor = weapons.IsAiming ? UiTheme.Cyan : new Color(1f, 1f, 1f, 0.92f);
            for (int i = 0; i < _crosshair.Length; i++)
            {
                _crosshair[i].enabled = !weapons.IsAiming;
                _crosshair[i].color = crossColor;
            }
            _crosshairDot.color = crossColor;
            _crosshairDot.rectTransform.sizeDelta = weapons.IsAiming ? new Vector2(8f, 8f) : new Vector2(10f, 10f);
        }

        private void RefreshAbilities(PlayerController player)
        {
            AbilityController abilities = player.Abilities;
            if (!abilities || abilities.QAbility == null)
                return;
            if (_lastQ != abilities.QAbility)
            {
                _lastQ = abilities.QAbility;
                _qNameText.text = _lastQ.DisplayName;
                _qIcon.sprite = UiFactory.LoadSprite("UI/" + AbilityIconName(_lastQ.Kind));
            }
            if (_lastE != abilities.EAbility)
            {
                _lastE = abilities.EAbility;
                _eNameText.text = _lastE.DisplayName;
                _eIcon.sprite = UiFactory.LoadSprite("UI/" + AbilityIconName(_lastE.Kind));
            }
            if (_lastX != abilities.XAbility)
            {
                _lastX = abilities.XAbility;
                _xNameText.text = _lastX.DisplayName;
                _xIcon.sprite = UiFactory.LoadSprite("UI/" + AbilityIconName(_lastX.Kind));
            }
            RefreshAbilityCooldown(_qCard, _qStateText, _qFill, abilities.QCooldownRemaining, abilities.QCooldownDuration,
                "就绪 · 按 Q", UiTheme.Orange, ref _lastQCooldownTenths, ref _lastQCooldownReady);
            RefreshAbilityCooldown(_eCard, _eStateText, _eFill, abilities.ECooldownRemaining, abilities.ECooldownDuration,
                "就绪 · 按 E", UiTheme.Cyan, ref _lastECooldownTenths, ref _lastECooldownReady);

            bool active = abilities.UltimateActive;
            float charge = Mathf.Clamp(abilities.UltimateCharge, 0f, 100f);
            float remaining = Mathf.Max(0f, abilities.UltimateRemaining);
            bool ready = !active && charge >= 99.5f;
            float duration = Mathf.Max(0.01f, _lastX.Duration);
            int ultimateKey = (active ? 1 : 0) | (ready ? 2 : 0) |
                              (active ? Mathf.RoundToInt(remaining * 10f) << 2 :
                                  !ready ? Mathf.FloorToInt(charge) << 2 : 0);
            if (_lastUltimateKey != ultimateKey)
            {
                _lastUltimateKey = ultimateKey;
                if (active)
                    _xStateText.text = "生效  " + remaining.ToString("0.0") + " 秒";
                else
                    _xStateText.text = ready ? "充能完成 · 按 X 释放" : "终极充能  " + Mathf.FloorToInt(charge) + "%";
            }
            _xFill.fillAmount = active ? Mathf.Clamp01(remaining / duration) : charge / 100f;
            _xFill.enabled = active || charge > 0.5f;
            _xStateText.color = active || ready ? UiTheme.Gold : UiTheme.TextSecondary;
            _xFill.color = active ? UiTheme.OrangeBright : UiTheme.Gold;
            _xCard.color = active || ready
                ? Color.Lerp(UiTheme.Panel, UiTheme.Gold, 0.14f)
                : UiTheme.A(UiTheme.Panel, 0.90f);
        }

        private void RefreshGrenade(PlayerController player)
        {
            GrenadeController grenades = player ? player.Grenades : null;
            if (!_grenadeBadge || !grenades)
                return;
            if (!_grenadeBadge.activeSelf)
                _grenadeBadge.SetActive(true);
            int rechargeTenths = grenades.Charges < GrenadeController.MaxCharges
                ? Mathf.RoundToInt(grenades.RechargeRemaining * 10f)
                : -1;
            if (_lastGrenadeCharges != grenades.Charges || _lastGrenadeTenths != rechargeTenths)
            {
                _lastGrenadeCharges = grenades.Charges;
                _lastGrenadeTenths = rechargeTenths;
                if (grenades.Charges >= GrenadeController.MaxCharges)
                    _grenadeText.text = "手榴弹  " + grenades.Charges + "/" + GrenadeController.MaxCharges + " · G 投掷";
                else
                    _grenadeText.text = "手榴弹  " + grenades.Charges + "/" + GrenadeController.MaxCharges +
                                        " · 充能 " + grenades.RechargeRemaining.ToString("0.0") + " 秒";
            }
            float partial = grenades.Charges < GrenadeController.MaxCharges && grenades.RechargeDuration > 0.01f
                ? grenades.RechargeNormalized
                : 0f;
            _grenadeFill.fillAmount = Mathf.Clamp01((grenades.Charges + partial) / GrenadeController.MaxCharges);
        }

        private void RefreshMelee(PlayerController player)
        {
            MeleeController melee = player ? player.Melee : null;
            if (!melee || !melee.IsAvailable)
            {
                if (_meleeBadge && _meleeBadge.activeSelf)
                    _meleeBadge.SetActive(false);
                return;
            }
            if (!_meleeBadge.activeSelf)
                _meleeBadge.SetActive(true);
            int tenths = Mathf.CeilToInt(melee.CooldownRemaining * 10f);
            int key = (melee.IsReady ? 1 : 0) | (tenths << 1);
            if (_lastMeleeKey != key)
            {
                _lastMeleeKey = key;
                _meleeText.text = melee.IsReady
                    ? "近战 就绪 · V"
                    : "近战 冷却  " + melee.CooldownRemaining.ToString("0.0") + " 秒";
                _meleeText.color = melee.IsReady ? UiTheme.Text : UiTheme.TextSecondary;
            }
            _meleeFill.fillAmount = melee.IsReady ? 1f : 1f - melee.CooldownNormalized;
            _meleeFill.color = melee.IsReady ? UiTheme.Cyan : UiTheme.OrangeBright;
        }

        private void RefreshRescue(PlayerController player)
        {
            RescueController rescue = player ? player.Rescue : null;
            if (!rescue || !rescue.IsAvailable)
            {
                if (_rescueBadge && _rescueBadge.activeSelf)
                    _rescueBadge.SetActive(false);
                return;
            }
            if (!_rescueBadge.activeSelf)
                _rescueBadge.SetActive(true);
            bool active = rescue.AllyActive;
            int state = active ? 2 : rescue.IsReady ? 1 : 0;
            float remaining = active ? rescue.ActiveRemaining : rescue.CooldownRemaining;
            int tenths = Mathf.CeilToInt(remaining * 10f);
            int key = state | (tenths << 2);
            if (_lastRescueKey != key)
            {
                _lastRescueKey = key;
                if (active)
                    _rescueText.text = "救援队友 助阵中 · 剩余 " + remaining.ToString("0.0") + " 秒";
                else if (rescue.IsReady)
                    _rescueText.text = "呼叫救援 就绪 · H";
                else
                    _rescueText.text = "呼叫救援 冷却  " + remaining.ToString("0.0") + " 秒";
                _rescueText.color = active ? UiTheme.Cyan : rescue.IsReady ? UiTheme.Text : UiTheme.TextSecondary;
            }
            if (_rescueDetailText)
            {
                _rescueDetailText.text = active && rescue.ActiveAlly
                    ? rescue.ActiveAlly.StatusText
                    : "跟随 J · 驻守 K · 撤回 L（手柄方向键）";
                _rescueDetailText.color = active ? UiTheme.TextSecondary : UiTheme.TextMuted;
            }
            _rescueFill.fillAmount = active ? rescue.ActiveNormalized :
                rescue.IsReady ? 1f : 1f - rescue.CooldownNormalized;
            _rescueFill.color = active || rescue.IsReady ? UiTheme.Cyan : UiTheme.OrangeBright;
        }

        private static void RefreshAbilityCooldown(Image card, Text state, Image fill, float remaining, float duration,
            string readyText, Color accent, ref int lastTenths, ref bool lastReady)
        {
            if (!card || !state || !fill)
                return;
            bool ready = remaining <= 0.001f;
            int tenths = ready ? -1 : Mathf.RoundToInt(remaining * 10f);
            if (lastReady != ready || (!ready && lastTenths != tenths))
            {
                lastReady = ready;
                lastTenths = tenths;
                state.text = ready ? readyText : "冷却  " + remaining.ToString("0.0") + " 秒";
            }
            state.color = ready ? accent : UiTheme.TextMuted;
            fill.color = ready ? accent : Color.Lerp(accent, UiTheme.TextMuted, 0.55f);
            fill.fillAmount = ready ? 1f : 1f - Mathf.Clamp01(remaining / Mathf.Max(0.01f, duration));
            fill.enabled = !ready;
            card.color = ready ? UiTheme.A(UiTheme.Panel, 0.84f) : new Color(0.040f, 0.048f, 0.043f, 0.84f);
        }

        private void RefreshWave()
        {
            WaveManager wave = _arena.Wave;
            if (_arena.IsTrainingMode)
            {
                _waveText.text = "训练靶场 · 自由练习";
                _waveText.color = UiTheme.Cyan;
                _waveSubText.text = "五把武器已解锁 · 备弹无限 · 头部双倍积分";
                _waveSubText.color = UiTheme.Cyan;
                _remainingText.text = "命中 " + _arena.TrainingHits + " · 得分 " + _arena.TrainingScore;
                _remainingText.color = UiTheme.Green;
                for (int i = 0; i < _wavePips.Length; i++)
                    _wavePips[i].gameObject.SetActive(false);
                return;
            }

            bool endless = _arena.IsEndlessMode;
            int rawWave = Mathf.Max(1, wave.CurrentWaveNumber);
            int total = endless ? WaveCount : Mathf.Clamp(wave.TotalWaves, 1, WaveCount);
            int current = endless ? ((rawWave - 1) % WaveCount) + 1 : Mathf.Clamp(rawWave, 1, total);
            StageSpec stage = _arena.CurrentStage;
            bool bossRush = _arena.IsBossRushMode && stage != null;
            bool bossWave = bossRush || (endless
                ? rawWave % EndlessRules.BossInterval == 0
                : stage != null && stage.IsBossStage && current == total);
            int nextBossWave = rawWave + Mathf.Max(1, EndlessRules.BossInterval - rawWave % EndlessRules.BossInterval);
            string endlessHint = bossWave
                ? "首领波"
                : "下一首领 第 " + nextBossWave + " 波";
            _waveText.text = endless
                ? "无尽生存 · " + _arena.EndlessZoneLabel + " · 第 " + rawWave + " 波"
                : bossRush
                    ? "首领连战 · " + _arena.BossRushRoundNumber + " / " + _arena.BossRushTotalRounds
                    : stage != null
                        ? "第 " + stage.Index + " 关 · " + current + " / " + total + " 波"
                        : "竞技场 · " + current + " / " + total + " 波";
            _waveText.color = bossWave ? UiTheme.Gold : UiTheme.Text;
            if (wave.Phase == WavePhase.Preparing)
            {
                _waveSubText.text = (endless ? endlessHint + " · " :
                                        stage != null ? stage.DisplayName + " · " : "") +
                                    "准备阶段  " + wave.PreparationRemaining.ToString("0.0") + " 秒";
                _waveSubText.color = UiTheme.Cyan;
            }
            else if (wave.WarningActive)
            {
                string warningLead = endless
                    ? (bossWave ? "首领波  ·  " : endlessHint + "  ·  ")
                    : "";
                _waveSubText.text = warningLead + (bossWave ? "首领增援  " : "增援抵达  ") +
                                    Mathf.Max(0.1f, wave.WarningRemaining).ToString("0.0") + " 秒";
                _waveSubText.color = UiTheme.OrangeBright;
            }
            else
            {
                _waveSubText.text = bossWave
                    ? (endless ? _arena.EndlessZoneLabel + " · " : "") + "击败首领并清理护卫"
                    : endless ? endlessHint + " · 清空本波自动推进" : "清剿全部敌人即可进入下一波";
                _waveSubText.color = bossWave ? UiTheme.Gold : UiTheme.TextSecondary;
            }
            int onField = wave.OnFieldEnemies;
            int pending = wave.PendingReinforcements;
            string remaining = "场上 " + onField + (pending > 0 ? " · 增援 " + pending : "");
            _remainingText.text = (bossWave ? "首领战 · " : "") + remaining;
            _remainingText.color = onField + pending <= 0 ? UiTheme.Green : UiTheme.OrangeBright;
            for (int i = 0; i < _wavePips.Length; i++)
            {
                _wavePips[i].gameObject.SetActive(endless || i < total);
                if (i + 1 < current)
                    _wavePips[i].color = UiTheme.A(UiTheme.Cyan, 0.80f);
                else if (i + 1 == current)
                    _wavePips[i].color = bossWave
                        ? UiTheme.Gold
                        : wave.Phase == WavePhase.Preparing ? UiTheme.A(UiTheme.OrangeBright, 0.76f) : UiTheme.OrangeBright;
                else
                    _wavePips[i].color = UiTheme.A(UiTheme.Border, 0.35f);
            }
        }

        private void RefreshCombo(PlayerController player)
        {
            if (!_comboRoot || !_comboText || !_arena)
                return;
            int chain = _arena.KillChainCount;
            float remaining = _arena.KillChainRemaining;
            float overdrive = player ? player.ComboOverdriveRemaining : 0f;
            bool visible = chain > 0 || overdrive > 0f;
            if (_comboRoot.activeSelf != visible)
                _comboRoot.SetActive(visible);
            if (!visible)
                return;
            int bursts = _game != null && _game.Stats != null ? _game.Stats.OverdriveBursts : 0;
            int tenths = Mathf.RoundToInt((overdrive > 0f ? overdrive : remaining) * 10f);
            int comboKey = chain ^ (tenths << 8) ^ (bursts << 20) ^ (overdrive > 0f ? 0x40000000 : 0);
            if (_lastComboKey != comboKey)
            {
                _lastComboKey = comboKey;
                if (overdrive > 0f)
                {
                    _comboText.text = "连杀 ×" + Mathf.Max(1, chain) + "  ·  超频 " + overdrive.ToString("0.0") +
                                      " 秒" + (bursts > 0 ? "  ·  爆裂 " + bursts : "");
                    _comboText.color = UiTheme.OrangeBright;
                }
                else
                {
                    _comboText.text = "连杀 ×" + chain + "  ·  窗口 " + remaining.ToString("0.0") + " 秒";
                    _comboText.color = UiTheme.TextSecondary;
                }
            }
        }

        private void RefreshBounty()
        {
            if (!_bountyRoot || !_bountyText || !_arena)
                return;
            bool active = _arena.BountyActive;
            if (_bountyRoot.activeSelf != active)
                _bountyRoot.SetActive(active);
            if (!active)
                return;
            if (_lastBountyCredits != _arena.BountyCredits)
            {
                _lastBountyCredits = _arena.BountyCredits;
                _bountyText.text = "悬赏目标  ·  击破 +" + _arena.BountyCredits + " 信用点";
            }
        }

        private void RefreshTransient(float deltaTime)
        {
            if (_hitRemaining > 0f)
            {
                _hitRemaining = Mathf.Max(0f, _hitRemaining - deltaTime);
                float t = Mathf.Clamp01(_hitRemaining / Mathf.Max(0.01f, _hitDuration));
                _hitMarker.color = UiTheme.A(_hitMarkerColor, t);
                _hitMarker.rectTransform.localScale = Vector3.one * (_hitMarkerScale + 0.18f * t);
                _hitText.color = UiTheme.A(_hitMarkerColor, Mathf.Clamp01(t * 1.4f));
                float age = 1f - t;
                _hitRing.color = UiTheme.A(_hitMarkerColor, Mathf.Clamp01(t * 1.2f) * 0.58f);
                _hitRing.rectTransform.localScale = Vector3.one * (0.72f + 0.64f * age);
            }
            else
            {
                _hitMarker.color = UiTheme.A(_hitMarkerColor, 0f);
                _hitText.color = UiTheme.A(_hitMarkerColor, 0f);
                _hitRing.color = UiTheme.A(_hitMarkerColor, 0f);
            }

            if (_toastRemaining > 0f)
            {
                _toastRemaining = Mathf.Max(0f, _toastRemaining - deltaTime);
                _toastGroup.alpha = Mathf.Clamp01(_toastRemaining / 0.45f);
            }
            else if (_toastGroup.alpha > 0f)
            {
                _toastGroup.alpha = 0f;
            }

            if (_damageRemaining > 0f)
            {
                _damageRemaining = Mathf.Max(0f, _damageRemaining - deltaTime);
                if (_damageRemaining <= 0f)
                {
                    _damageIndicator.gameObject.SetActive(false);
                    _damageIndicator.localScale = Vector3.one;
                }
                else
                {
                    float alpha = _damageRemaining <= 0.45f ? _damageRemaining / 0.45f : 1f;
                    float pulse = 1f + 0.07f * Mathf.Sin(Time.unscaledTime * 22f);
                    _damageIndicatorImage.color = UiTheme.A(UiTheme.Red, Mathf.Clamp01(alpha));
                    _damageIndicator.localScale = new Vector3(pulse, pulse, 1f);
                }
            }

            if (_briefingRemaining > 0f)
            {
                _briefingRemaining = Mathf.Max(0f, _briefingRemaining - deltaTime);
                if (_briefingRemaining <= 0f && _briefingRoot)
                    _briefingRoot.SetActive(false);
            }

            if (_damageNumberTexts != null)
            {
                for (int i = 0; i < _damageNumberTexts.Length; i++)
                {
                    if (_damageNumberRemaining[i] <= 0f)
                        continue;
                    _damageNumberRemaining[i] = Mathf.Max(0f, _damageNumberRemaining[i] - deltaTime);
                    Text number = _damageNumberTexts[i];
                    if (_damageNumberRemaining[i] <= 0f)
                    {
                        number.gameObject.SetActive(false);
                        continue;
                    }
                    float age = 0.72f - _damageNumberRemaining[i];
                    _damageNumberRects[i].anchoredPosition = _damageNumberPositions[i] +
                        new Vector2(_damageNumberDrifts[i] * age, 58f * age);
                    Color color = number.color;
                    color.a = Mathf.Clamp01(_damageNumberRemaining[i] / 0.24f);
                    number.color = color;
                }
            }
        }

        public void NotifyHit(bool headshot, bool killed, float damage, bool ability = false,
            Vector3? worldPoint = null)
        {
            _hitDuration = killed ? 0.46f : headshot ? 0.39f : ability ? 0.36f : 0.32f;
            _hitRemaining = _hitDuration;
            _hitMarkerScale = killed ? 1.52f : headshot ? 1.40f : ability ? 1.34f : 1.24f;
            _hitMarkerColor = killed ? UiTheme.Red : ability ? UiTheme.Cyan : headshot ? UiTheme.Gold : Color.white;
            _hitText.text = (killed ? "击杀" : ability ? "技能命中" : headshot ? "爆头" : "命中") +
                            "  -" + Mathf.RoundToInt(damage);
            _hitText.fontSize = killed ? 23 : headshot ? 22 : 20;
            string markerSprite = ability ? "ring_ticks" : headshot ? "diamond" : "hitmarker";
            Sprite sprite = Resources.Load<Sprite>("UI/" + markerSprite);
            if (sprite)
                _hitMarker.sprite = sprite;
            _hitMarker.color = UiTheme.A(_hitMarkerColor, 1f);
            _hitRing.color = UiTheme.A(_hitMarkerColor, 0.58f);
            _hitRing.rectTransform.localScale = Vector3.one * 0.72f;
            _hitText.color = _hitMarkerColor;
            _hitMarker.rectTransform.localScale = Vector3.one * _hitMarkerScale;
            SpawnDamageNumber(Mathf.RoundToInt(damage), _hitMarkerColor, worldPoint);
        }

        private void SpawnDamageNumber(int damage, Color color, Vector3? worldPoint)
        {
            if (_damageNumberTexts == null || damage <= 0)
                return;
            int slot = -1;
            float oldest = float.MaxValue;
            for (int i = 0; i < _damageNumberTexts.Length; i++)
            {
                if (_damageNumberRemaining[i] <= 0f)
                {
                    slot = i;
                    break;
                }
                if (_damageNumberRemaining[i] < oldest)
                {
                    oldest = _damageNumberRemaining[i];
                    slot = i;
                }
            }
            if (slot < 0)
                return;
            Vector2 local = Vector2.zero;
            Camera camera = _arena && _arena.Player ? _arena.Player.PlayerCamera : null;
            RectTransform canvasRect = (RectTransform)_canvas.transform;
            if (worldPoint.HasValue && camera)
            {
                Vector3 screen = camera.WorldToScreenPoint(worldPoint.Value);
                if (screen.z > 0f)
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out local);
                else
                    local = Vector2.zero;
            }
            local.x = Mathf.Clamp(local.x, -canvasRect.rect.width * 0.5f + 70f,
                canvasRect.rect.width * 0.5f - 70f);
            local.y = Mathf.Clamp(local.y, -canvasRect.rect.height * 0.5f + 80f,
                canvasRect.rect.height * 0.5f - 160f);
            _damageNumberPositions[slot] = local;
            _damageNumberRemaining[slot] = 0.72f;
            _damageNumberDrifts[slot] = ((slot % 3) - 1) * 16f;
            Text number = _damageNumberTexts[slot];
            number.text = damage.ToString();
            number.color = color;
            _damageNumberRects[slot].anchoredPosition = local;
            number.gameObject.SetActive(true);
        }

        public bool BriefingVisible => _briefingRoot && _briefingRoot.activeSelf;
        public string BriefingBody => _briefingBody ? _briefingBody.text : string.Empty;
        public string LastHitText => _hitText ? _hitText.text : string.Empty;
        public string HitMarkerSpriteName => _hitMarker && _hitMarker.sprite ? _hitMarker.sprite.name : string.Empty;
        public int ActiveDamageNumberCount
        {
            get
            {
                int count = 0;
                if (_damageNumberRemaining == null)
                    return 0;
                for (int i = 0; i < _damageNumberRemaining.Length; i++)
                    if (_damageNumberRemaining[i] > 0f)
                        count++;
                return count;
            }
        }
        public string ResultSecondaryLabel =>
            _resultSecondaryButton ? _resultSecondaryButton.GetComponentInChildren<Text>().text : string.Empty;
        public Button ResultSecondaryButton => _resultSecondaryButton;

        public void ShowStageBriefing(string title, string body, float duration = 7f)
        {
            if (!_briefingRoot || !_briefingBody || !_briefingTitle)
                return;
            _briefingTitle.text = title ?? string.Empty;
            _briefingBody.text = body ?? string.Empty;
            _briefingRemaining = Mathf.Max(1f, duration);
            _briefingRoot.SetActive(true);
        }

        public void NotifyMiss()
        {
        }

        public void NotifyDamageFrom(PlayerController player, Vector3 source)
        {
            if (!player)
                return;
            Vector3 local = player.transform.InverseTransformDirection((source - player.transform.position).normalized);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            float rad = angle * Mathf.Deg2Rad;
            _damageIndicator.anchoredPosition = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * DamageIndicatorRadius;
            _damageIndicator.localEulerAngles = new Vector3(0f, 0f, -angle);
            _damageIndicator.localScale = Vector3.one;
            _damageIndicatorImage.color = UiTheme.Red;
            _damageIndicator.gameObject.SetActive(true);
            _damageRemaining = 1.25f;
        }

        public void ShowToast(string message, float duration = 2.8f)
        {
            _toastText.text = message;
            _toastRemaining = Mathf.Max(0.5f, duration);
            _toastGroup.alpha = 1f;
        }

    }
}
