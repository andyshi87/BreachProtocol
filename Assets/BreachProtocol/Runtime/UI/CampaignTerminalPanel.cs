using System;
using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BreachProtocol
{
    public sealed class CampaignTerminalPanel : MonoBehaviour
    {
        private sealed class StageCardView
        {
            public Image Background;
            public Image Outline;
            public Image NumberPlate;
            public Text Index;
            public Text Title;
            public Text Status;
            public Text Reward;
            public GameObject BossBadge;
        }

        private sealed class UpgradeView
        {
            public Image Background;
            public Image Outline;
            public Text Title;
            public Text Level;
            public Text Description;
            public Text Cost;
            public Button BuyButton;
            public Text BuyLabel;
        }

        private sealed class HeavyResearchView
        {
            public InitialHeavyWeapon Weapon;
            public Image Background;
            public Image Outline;
            public Text Title;
            public Text Status;
            public Text Description;
            public Text Cost;
            public Button ActionButton;
            public Text ActionLabel;
        }

        private BreachGame _game;
        private Action _onClose;
        private GameObject _root;
        private Text _currencyText;
        private Text _progressText;
        private Text _detailTitle;
        private Text _detailDescription;
        private Text _detailReward;
        private Text _noticeText;
        private Image _bossPortrait;
        private GameObject _bossPortraitFrame;
        private Image _stageBackdrop;
        private Button _startButton;
        private Text _startLabel;
        private StageCardView[] _stageCards;
        private UpgradeView[] _upgrades;
        private HeavyResearchView[] _heavyResearch;
        private GameObject _supplyPage;
        private GameObject _heavyPage;
        private Button _supplyTabButton;
        private Button _heavyTabButton;
        private Text _supplyTabLabel;
        private Text _heavyTabLabel;
        private bool _showingHeavyResearch;

        public bool IsOpen => _root && _root.activeSelf;

        public void Build(Transform canvas, BreachGame game, Action onClose)
        {
            _game = game;
            _onClose = onClose;
            Image dim = UiFactory.Panel(canvas, "作战终端遮罩", new Color(0.006f, 0.008f, 0.006f, 0.995f),
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            _root = dim.gameObject;
            UiFactory.Stretch(_root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UiFactory.GridOverlay(dim.transform, "终端网格", new Color(0.60f, 0.70f, 0.62f, 0.06f), 148f);
            UiFactory.Scanlines(dim.transform, new Color(1f, 1f, 1f, 0.14f));
            UiFactory.Glow(dim.transform, "终端环境光", UiTheme.A(UiTheme.Cyan, 0.14f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1540f, 980f));

            Image panel = UiFactory.ModalPanel(dim.transform, "作战终端面板", UiTheme.PanelSolid, UiTheme.BorderStrong,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1700f, 940f));
            UiFactory.BracketFrame(panel.transform, "终端角标", UiTheme.A(UiTheme.BorderStrong, 0.55f));
            UiFactory.Panel(panel.transform, "终端顶条", UiTheme.Orange,
                new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(1700f, 4f));
            UiFactory.Text(panel.transform, "终端标题", "作战终端 · 补给站", 34, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(38f, -24f), new Vector2(560f, 46f),
                TextAnchor.MiddleLeft, true, true);
            UiFactory.DisplayText(panel.transform, "终端英文", "CAMPAIGN TERMINAL // ROUTE & SUPPLY", 14, UiTheme.Cyan,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -72f), new Vector2(620f, 22f),
                TextAnchor.MiddleLeft);
            _currencyText = UiFactory.Text(panel.transform, "终端资源", "", 18, UiTheme.Gold,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-224f, -30f), new Vector2(520f, 34f),
                TextAnchor.MiddleRight, true);
            UiFactory.Button(panel.transform, "关闭终端", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-34f, -24f), new Vector2(164f, 46f), Close,
                new Color(0.08f, 0.10f, 0.085f, 0.96f), 20);
            UiFactory.Panel(panel.transform, "终端分隔线", UiTheme.A(UiTheme.Border, 0.45f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(34f, -102f), new Vector2(1632f, 1.5f));

            BuildStageCards(panel.transform);
            BuildUpgradeArea(panel.transform);

            _progressText = UiFactory.Text(panel.transform, "战役进度", "", 16, UiTheme.TextSecondary,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(42f, 34f), new Vector2(920f, 28f),
                TextAnchor.MiddleLeft);
            _noticeText = UiFactory.Text(panel.transform, "终端提示", "", 15, UiTheme.OrangeBright,
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(42f, 70f), new Vector2(920f, 24f),
                TextAnchor.MiddleLeft);
            _root.SetActive(false);
        }

        private void BuildStageCards(Transform panel)
        {
            int count = _game.Campaign != null ? _game.Campaign.TotalStages : 0;
            _stageCards = new StageCardView[count];
            for (int i = 0; i < count; i++)
            {
                int column = i % 3;
                int row = i / 3;
                Vector2 position = new Vector2(42f + column * 314f, -118f - row * 98f);
                Image card = UiFactory.CardPanel(panel, "关卡卡片" + (i + 1), UiTheme.Card, UiTheme.Border,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), position, new Vector2(300f, 92f), true);
                Button button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card;
                ColorBlock colors = button.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = new Color(1.12f, 1.15f, 1.20f, 1f);
                colors.pressedColor = new Color(0.80f, 0.84f, 0.90f, 1f);
                colors.fadeDuration = 0.06f;
                button.colors = colors;
                int stageNumber = i + 1;
                button.onClick.AddListener(() => SelectStage(stageNumber));

                StageCardView view = new StageCardView
                {
                    Background = card,
                    Outline = card.transform.Find("卡片描边") ? card.transform.Find("卡片描边").GetComponent<Image>() : null,
                    NumberPlate = UiFactory.Panel(card.transform, "编号底板", new Color(0.07f, 0.095f, 0.075f, 0.96f),
                        new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -10f), new Vector2(58f, 30f)),
                    Index = UiFactory.DisplayText(card.transform, "关卡编号", "", 20, UiTheme.Cyan,
                        new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -10f), new Vector2(58f, 30f)),
                    Title = UiFactory.Text(card.transform, "关卡名称", "", 21, UiTheme.Text,
                        new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(80f, -8f), new Vector2(160f, 28f),
                        TextAnchor.MiddleLeft, true),
                    Status = UiFactory.Text(card.transform, "关卡状态", "", 12, UiTheme.TextSecondary,
                        new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -42f), new Vector2(268f, 18f),
                        TextAnchor.MiddleLeft),
                    Reward = UiFactory.Text(card.transform, "关卡奖励", "", 11, UiTheme.TextMuted,
                        new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -66f), new Vector2(270f, 18f),
                        TextAnchor.MiddleLeft)
                };
                Image badge = UiFactory.Sliced(card.transform, "首领徽章", "pill_outline", UiTheme.A(UiTheme.Gold, 0.75f),
                    new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -10f), new Vector2(60f, 22f));
                UiFactory.Text(badge.transform, "首领文字", "首领", 12, UiTheme.Gold,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58f, 18f));
                view.BossBadge = badge.gameObject;
                _stageCards[i] = view;
            }
        }

        private void BuildUpgradeArea(Transform panel)
        {
            Image detail = UiFactory.CardPanel(panel, "关卡详情与补给", new Color(0.038f, 0.045f, 0.038f, 0.98f),
                UiTheme.A(UiTheme.Border, 0.50f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(1020f, -118f), new Vector2(642f, 720f));
            _stageBackdrop = UiFactory.Picture(detail.transform, "关卡场景底图",
                "Art/Scenes/ArenaPass3Reference", new Color(1f, 1f, 1f, 0.10f),
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, false);
            UiFactory.Stretch(_stageBackdrop.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            _detailTitle = UiFactory.Text(detail.transform, "选中关卡标题", "", 24, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -18f), new Vector2(430f, 34f),
                TextAnchor.MiddleLeft, true);
            _detailDescription = UiFactory.Text(detail.transform, "选中关卡说明", "", 15, UiTheme.TextSecondary,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -54f), new Vector2(430f, 132f),
                TextAnchor.UpperLeft);
            _detailDescription.lineSpacing = 1.05f;
            _detailReward = UiFactory.Text(detail.transform, "选中关卡奖励", "", 15, UiTheme.Gold,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -190f), new Vector2(430f, 24f),
                TextAnchor.MiddleLeft);
            _supplyTabButton = UiFactory.Button(detail.transform, "补给强化", new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(20f, -216f), new Vector2(286f, 38f),
                () => ShowTerminalPage(false), new Color(0.82f, 0.30f, 0.08f, 1f), 17);
            _supplyTabLabel = _supplyTabButton.GetComponentInChildren<Text>();
            _heavyTabButton = UiFactory.Button(detail.transform, "重武器研发", new Vector2(0f, 1f),
                new Vector2(0f, 1f), new Vector2(316f, -216f), new Vector2(286f, 38f),
                () => ShowTerminalPage(true), new Color(0.08f, 0.10f, 0.085f, 0.96f), 17);
            _heavyTabLabel = _heavyTabButton.GetComponentInChildren<Text>();
            _supplyPage = new GameObject("补给强化页", typeof(RectTransform));
            _supplyPage.transform.SetParent(detail.transform, false);
            UiFactory.Stretch(_supplyPage, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _heavyPage = new GameObject("重武器研发页", typeof(RectTransform));
            _heavyPage.transform.SetParent(detail.transform, false);
            UiFactory.Stretch(_heavyPage, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            Image bossFrame = UiFactory.Panel(detail.transform, "首领档案框", new Color(0.028f, 0.034f, 0.028f, 0.98f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -22f), new Vector2(144f, 190f));
            UiFactory.SlicedStretch(bossFrame.transform, "首领档案描边", "card_outline",
                UiTheme.A(UiTheme.Gold, 0.72f));
            _bossPortrait = UiFactory.Picture(bossFrame.transform, "首领定妆照", "", Color.white,
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, true);
            UiFactory.Stretch(_bossPortrait.gameObject, Vector2.zero, Vector2.one,
                new Vector2(5f, 5f), new Vector2(-5f, -24f));
            UiFactory.Text(bossFrame.transform, "首领档案标签", "首领档案  //  BOSS FILE", 12, UiTheme.Gold,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(136f, 18f),
                TextAnchor.MiddleCenter, true);
            _bossPortraitFrame = bossFrame.gameObject;
            _bossPortraitFrame.SetActive(false);

            int count = _game.Campaign != null && _game.Campaign.SupplyUpgrades != null
                ? _game.Campaign.SupplyUpgrades.Length
                : 0;
            _upgrades = new UpgradeView[count];
            for (int i = 0; i < count; i++)
            {
                SupplyUpgradeSpec spec = _game.Campaign.SupplyUpgrades[i];
                Image card = UiFactory.CardPanel(_supplyPage.transform, "补给强化" + spec.DisplayName,
                    new Color(0.074f, 0.088f, 0.076f, 0.98f), UiTheme.A(UiTheme.Border, 0.36f),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -264f - i * 138f),
                    new Vector2(600f, 126f));
                UpgradeView view = new UpgradeView
                {
                    Background = card,
                    Outline = card.transform.Find("卡片描边") ? card.transform.Find("卡片描边").GetComponent<Image>() : null,
                    Title = UiFactory.Text(card.transform, "强化名称", spec.DisplayName, 19, UiTheme.Text,
                        new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -10f), new Vector2(330f, 28f),
                        TextAnchor.MiddleLeft, true),
                    Level = UiFactory.Text(card.transform, "强化等级", "", 15, UiTheme.Cyan,
                        new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -10f), new Vector2(170f, 28f),
                        TextAnchor.MiddleRight, true),
                    Description = UiFactory.Text(card.transform, "强化说明", spec.Description, 14, UiTheme.TextSecondary,
                        new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -40f), new Vector2(560f, 38f),
                        TextAnchor.UpperLeft),
                    Cost = UiFactory.Text(card.transform, "强化费用", "", 14, UiTheme.Gold,
                        new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 10f), new Vector2(360f, 28f),
                        TextAnchor.MiddleLeft)
                };
                SupplyUpgradeKind kind = spec.Kind;
                view.BuyButton = UiFactory.Button(card.transform, "强化", new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(-14f, 10f), new Vector2(142f, 38f), () => BuyUpgrade(kind),
                    new Color(0.82f, 0.30f, 0.08f, 1f), 18);
                view.BuyLabel = view.BuyButton.GetComponentInChildren<Text>();
                _upgrades[i] = view;
            }

            int researchCount = _game.Campaign != null && _game.Campaign.HeavyResearch != null
                ? _game.Campaign.HeavyResearch.Length
                : 0;
            _heavyResearch = new HeavyResearchView[researchCount];
            for (int i = 0; i < researchCount; i++)
            {
                HeavyResearchSpec spec = _game.Campaign.HeavyResearch[i];
                Image card = UiFactory.CardPanel(_heavyPage.transform, "重武器研发" + spec.DisplayName,
                    new Color(0.074f, 0.088f, 0.076f, 0.98f), UiTheme.A(UiTheme.Border, 0.36f),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -264f - i * 138f),
                    new Vector2(600f, 126f));
                HeavyResearchView view = new HeavyResearchView
                {
                    Weapon = spec.Weapon,
                    Background = card,
                    Outline = card.transform.Find("卡片描边") ? card.transform.Find("卡片描边").GetComponent<Image>() : null,
                    Title = UiFactory.Text(card.transform, "重武器名称", spec.DisplayName, 19, UiTheme.Text,
                        new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -10f), new Vector2(350f, 28f),
                        TextAnchor.MiddleLeft, true),
                    Status = UiFactory.Text(card.transform, "研发状态", "", 15, UiTheme.Cyan,
                        new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -10f), new Vector2(190f, 28f),
                        TextAnchor.MiddleRight, true),
                    Description = UiFactory.Text(card.transform, "研发说明", spec.Description, 14, UiTheme.TextSecondary,
                        new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -40f), new Vector2(560f, 38f),
                        TextAnchor.UpperLeft),
                    Cost = UiFactory.Text(card.transform, "研发条件与费用", "", 14, UiTheme.Gold,
                        new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(16f, 10f), new Vector2(408f, 28f),
                        TextAnchor.MiddleLeft)
                };
                InitialHeavyWeapon weapon = spec.Weapon;
                view.ActionButton = UiFactory.Button(card.transform, "研发", new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(-14f, 10f), new Vector2(142f, 38f), () => ToggleHeavyResearch(weapon),
                    new Color(0.82f, 0.30f, 0.08f, 1f), 18);
                view.ActionLabel = view.ActionButton.GetComponentInChildren<Text>();
                _heavyResearch[i] = view;
            }
            ShowTerminalPage(false);

            _startButton = UiFactory.Button(panel.transform, "开始作战", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(1020f, -852f), new Vector2(642f, 58f), StartSelected,
                new Color(0.93f, 0.32f, 0.08f, 1f), 25);
            _startLabel = _startButton.GetComponentInChildren<Text>();
        }

        public void Open()
        {
            if (_root == null)
                return;
            _root.SetActive(true);
            _noticeText.text = "";
            Refresh();
        }

        public void Close()
        {
            if (_root && _root.activeSelf)
                _root.SetActive(false);
            _onClose?.Invoke();
        }

        private void Update()
        {
            if (!IsOpen || _game == null)
                return;
            if (_game.Input.UiCancelPressedThisFrame)
                Close();
        }

        private void SelectStage(int stageNumber)
        {
            if (!CampaignRules.IsStageUnlocked(_game.Progress, stageNumber))
            {
                _noticeText.text = "该关卡尚未解锁，请先完成前置关卡。";
                return;
            }
            _game.SelectedStageIndex = stageNumber;
            _noticeText.text = "";
            Refresh();
        }

        private void BuyUpgrade(SupplyUpgradeKind kind)
        {
            if (_game.BuySupplyUpgrade(kind, out int credits, out int alloy, out int cores))
            {
                SupplyUpgradeSpec spec = _game.Campaign.GetUpgrade(kind);
                _noticeText.text = (spec != null ? spec.DisplayName : "补给强化") + " 已升级，下一次部署立即生效。";
            }
            else
            {
                _noticeText.text = "资源不足或已经达到最高等级。";
            }
            Refresh();
        }

        private void ShowTerminalPage(bool heavyResearch)
        {
            _showingHeavyResearch = heavyResearch;
            if (_supplyPage)
                _supplyPage.SetActive(!heavyResearch);
            if (_heavyPage)
                _heavyPage.SetActive(heavyResearch);
            Color active = new Color(0.82f, 0.30f, 0.08f, 1f);
            Color inactive = new Color(0.08f, 0.10f, 0.085f, 0.96f);
            if (_supplyTabButton && _supplyTabButton.targetGraphic)
                _supplyTabButton.targetGraphic.color = heavyResearch ? inactive : active;
            if (_heavyTabButton && _heavyTabButton.targetGraphic)
                _heavyTabButton.targetGraphic.color = heavyResearch ? active : inactive;
            if (_supplyTabLabel)
                _supplyTabLabel.color = heavyResearch ? UiTheme.TextSecondary : Color.white;
            if (_heavyTabLabel)
                _heavyTabLabel.color = heavyResearch ? Color.white : UiTheme.TextSecondary;
        }

        private void ToggleHeavyResearch(InitialHeavyWeapon weapon)
        {
            HeavyResearchSpec spec = _game.Campaign != null ? _game.Campaign.GetHeavyResearch(weapon) : null;
            string displayName = spec != null ? spec.DisplayName : "重武器";
            if (!CampaignRules.IsHeavyResearched(_game.Progress, weapon))
            {
                if (_game.ResearchHeavyWeapon(weapon, out _, out _, out _))
                {
                    _noticeText.text = displayName + " 研发完成，可设为初始第 3 槽。";
                }
                else
                {
                    CampaignRules.CanResearchHeavy(_game.Progress, _game.Campaign, weapon, out string reason);
                    _noticeText.text = string.IsNullOrEmpty(reason) ? "当前无法研发。" : reason + "。";
                }
            }
            else
            {
                bool selected = CampaignRules.ResolveInitialHeavy(_game.Progress) == weapon;
                InitialHeavyWeapon next = selected ? InitialHeavyWeapon.None : weapon;
                if (_game.SetInitialHeavyWeapon(next))
                {
                    _noticeText.text = selected
                        ? "已取消初始重武器，下一关仍从地面拾取。"
                        : displayName + " 已设为初始第 3 槽，下一关部署生效。";
                }
                else
                {
                    _noticeText.text = "初始重武器设置失败。";
                }
            }
            Refresh();
        }

        private void StartSelected()
        {
            if (!CampaignRules.IsStageUnlocked(_game.Progress, _game.SelectedStageIndex))
            {
                _noticeText.text = "所选关卡尚未解锁。";
                return;
            }
            Time.timeScale = 1f;
            _game.StartCampaign(_game.SelectedHeroIndex, _game.SelectedStageIndex);
        }

        private void Refresh()
        {
            if (_game == null || _game.Progress == null || _game.Campaign == null)
                return;
            CampaignProgress progress = _game.Progress;
            CampaignSpec campaign = _game.Campaign;
            CampaignRules.Normalize(progress, campaign);
            _currencyText.text = "信用点 " + progress.Credits + "   合金 " + progress.Alloy +
                                 "   数据核心 " + progress.DataCores;
            int cleared = 0;
            for (int i = 0; i < progress.StageCleared.Length; i++)
                if (progress.StageCleared[i])
                    cleared++;
            _progressText.text = "行动进度  " + cleared + " / " + campaign.TotalStages +
                                 " 关已通关   ·   已解锁至第 " + progress.HighestUnlockedStage +
                                 " 关   ·   Boss 击破 " + progress.BossKills;

            for (int i = 0; i < _stageCards.Length; i++)
            {
                int stageNumber = i + 1;
                StageSpec stage = campaign.GetStage(stageNumber);
                StageCardView view = _stageCards[i];
                if (stage == null)
                    continue;
                bool unlocked = CampaignRules.IsStageUnlocked(progress, stageNumber);
                bool isCleared = CampaignRules.IsStageCleared(progress, stageNumber);
                bool selected = stageNumber == _game.SelectedStageIndex;
                view.Index.text = stageNumber.ToString("00");
                view.Title.text = stage.DisplayName;
                view.Status.text = !unlocked ? "未解锁" : isCleared ? "已通关 · 可重复回收" : "可部署";
                view.Reward.text = stage.SectorCode + "   ·   奖励 " + stage.ClearReward.Credits + " 信用点 / " +
                                   stage.ClearReward.Alloy + " 合金" +
                                   (stage.ClearReward.DataCores > 0 ? " / " + stage.ClearReward.DataCores + " 核心" : "");
                view.BossBadge.SetActive(stage.IsBossStage);
                Color accent = stage.IsBossStage ? UiTheme.Gold : UiTheme.Cyan;
                view.NumberPlate.color = unlocked
                    ? UiTheme.A(accent, stage.IsBossStage ? 0.30f : 0.22f)
                    : new Color(0.06f, 0.08f, 0.11f, 0.75f);
                view.Index.color = unlocked ? accent : UiTheme.TextMuted;
                view.Background.color = selected
                    ? Color.Lerp(UiTheme.CardRaised, accent, 0.16f)
                    : unlocked ? UiTheme.Card : new Color(0.035f, 0.050f, 0.070f, 0.92f);
                if (view.Outline)
                    view.Outline.color = selected ? accent : unlocked ? UiTheme.Border : UiTheme.A(UiTheme.TextMuted, 0.22f);
                view.Title.color = unlocked ? UiTheme.Text : UiTheme.TextMuted;
                view.Status.color = isCleared ? UiTheme.Green : unlocked ? UiTheme.TextSecondary : UiTheme.TextMuted;
                view.Reward.color = unlocked ? UiTheme.TextMuted : UiTheme.A(UiTheme.TextMuted, 0.55f);
            }

            StageSpec selectedStage = campaign.GetStage(_game.SelectedStageIndex);
            if (selectedStage != null)
            {
                _detailTitle.text = (selectedStage.IsBossStage ? "首领关  " : "第 " + selectedStage.Index + " 关  ") +
                                    selectedStage.DisplayName + "  ·  " + selectedStage.SectorCode;
                _detailTitle.color = selectedStage.IsBossStage ? UiTheme.Gold : UiTheme.Text;
                _detailDescription.text = selectedStage.Description + "\n模式：" +
                                          CampaignRules.StageRuleLabel(selectedStage.Rule) + " · " +
                                          CampaignRules.StageRuleSummary(selectedStage.Rule) +
                                          "\n共 " + selectedStage.TotalWaves + " 波 · 敌人 ×" +
                                          selectedStage.EnemyHealthMultiplier.ToString("0.00") + " / ×" +
                                          selectedStage.EnemyDamageMultiplier.ToString("0.00") +
                                          (selectedStage.IsBossStage
                                              ? " · 首领 ×" + selectedStage.BossHealthMultiplier.ToString("0.00") + " / ×" +
                                                selectedStage.BossDamageMultiplier.ToString("0.00")
                                              : "") +
                                          "\n场地：" + LayoutDisplayLabel(selectedStage) +
                                          " · 终端：" + CampaignRules.DeviceEffectLabel(selectedStage.DeviceEffect) +
                                          (selectedStage.IsBossStage
                                              ? " · 首领：" + CampaignRules.BossPatternLabel(selectedStage.BossPattern)
                                              : "") +
                                          "\n终端效果：" + CampaignRules.DeviceEffectSummary(selectedStage.DeviceEffect);
                _detailReward.text = "首次通关奖励  " + selectedStage.ClearReward.Credits + " 信用点  ·  " +
                                     selectedStage.ClearReward.Alloy + " 合金  ·  " +
                                     selectedStage.ClearReward.DataCores + " 数据核心";
                _startLabel.text = "开始第 " + selectedStage.Index + " 关 · " + selectedStage.DisplayName;
                if (_stageBackdrop)
                {
                    string backdropPath = StageBackdropPath(selectedStage.Index);
                    _stageBackdrop.sprite = UiFactory.LoadSprite(backdropPath);
                    _stageBackdrop.color = new Color(1f, 1f, 1f,
                        selectedStage.Index >= 16 ? 0.14f : 0.10f);
                }
                string portraitPath = selectedStage.Index == 5
                    ? "Art/Bosses/Breacher"
                    : selectedStage.Index == 10
                        ? "Art/Bosses/MoltenOverlord"
                        : selectedStage.Index == 15
                            ? "Art/Bosses/BossStormMarshal"
                            : selectedStage.Index == 20
                                ? "Art/Bosses/EclipseWarden"
                            : "";
                Sprite portrait = selectedStage.IsBossStage && !string.IsNullOrEmpty(portraitPath)
                    ? UiFactory.LoadSprite(portraitPath)
                    : null;
                if (_bossPortraitFrame)
                {
                    _bossPortraitFrame.SetActive(portrait != null);
                    if (_bossPortrait)
                    {
                        _bossPortrait.sprite = portrait;
                        _bossPortrait.color = portrait != null
                            ? (selectedStage.BossPattern == BossPattern.EclipseWarden
                                ? new Color(0.72f, 0.58f, 1f, 1f)
                                : Color.white)
                            : Color.clear;
                    }
                }
            }

            for (int i = 0; i < _upgrades.Length; i++)
            {
                SupplyUpgradeSpec spec = campaign.SupplyUpgrades[i];
                UpgradeView view = _upgrades[i];
                int level = CampaignRules.GetUpgradeLevel(progress, spec.Kind);
                CampaignRules.GetUpgradeCost(progress, spec, out int credits, out int alloy, out int cores);
                bool max = level >= spec.MaxLevel;
                bool affordable = progress.Credits >= credits && progress.Alloy >= alloy && progress.DataCores >= cores;
                view.Title.text = spec.DisplayName;
                view.Level.text = "等级 " + level + " / " + spec.MaxLevel;
                view.Cost.text = max
                    ? "已完成全部强化"
                    : "费用  " + credits + " 信用点  ·  " + alloy + " 合金" + (cores > 0 ? "  ·  " + cores + " 核心" : "");
                view.BuyLabel.text = max ? "已满级" : "强化";
                view.BuyButton.interactable = !max;
                view.Cost.color = max ? UiTheme.Green : affordable ? UiTheme.Gold : UiTheme.TextMuted;
                if (view.Outline)
                    view.Outline.color = max ? UiTheme.A(UiTheme.Green, 0.55f) : UiTheme.A(UiTheme.Border, 0.36f);
            }

            InitialHeavyWeapon initialHeavy = CampaignRules.ResolveInitialHeavy(progress);
            for (int i = 0; i < _heavyResearch.Length; i++)
            {
                HeavyResearchView view = _heavyResearch[i];
                HeavyResearchSpec spec = campaign.GetHeavyResearch(view.Weapon);
                if (spec == null)
                    continue;
                bool researched = CampaignRules.IsHeavyResearched(progress, spec.Weapon);
                bool selected = initialHeavy == spec.Weapon;
                bool stageReady = spec.RequiredStage <= 0 || CampaignRules.IsStageCleared(progress, spec.RequiredStage);
                CampaignRules.GetHeavyResearchCost(campaign, spec.Weapon,
                    out int credits, out int alloy, out int cores);
                bool affordable = progress.Credits >= credits && progress.Alloy >= alloy &&
                                  progress.DataCores >= cores;
                view.Title.text = spec.DisplayName;
                view.Description.text = spec.Description;
                view.Status.text = selected ? "初始第 3 槽" : researched ? "已研发" : "未研发";
                view.Status.color = selected ? UiTheme.OrangeBright : researched ? UiTheme.Green : UiTheme.TextMuted;
                if (!researched)
                {
                    view.Cost.text = "需通关第 " + spec.RequiredStage + " 关  ·  费用 " + credits +
                                     " 信用点 · " + alloy + " 合金 · " + cores + " 核心";
                    view.ActionLabel.text = stageReady ? "研发" : "未解锁";
                    view.ActionButton.interactable = stageReady;
                    view.Cost.color = stageReady && affordable ? UiTheme.Gold : UiTheme.TextMuted;
                }
                else
                {
                    view.Cost.text = "研发完成  ·  可随时设置或取消初始槽";
                    view.ActionLabel.text = selected ? "取消初始" : "设为初始";
                    view.ActionButton.interactable = true;
                    view.Cost.color = UiTheme.Green;
                }
                view.Background.color = selected
                    ? Color.Lerp(UiTheme.CardRaised, UiTheme.Orange, 0.16f)
                    : UiTheme.A(UiTheme.Card, 0.96f);
                if (view.Outline)
                    view.Outline.color = selected
                        ? UiTheme.A(UiTheme.OrangeBright, 0.90f)
                        : researched ? UiTheme.A(UiTheme.Green, 0.55f) : UiTheme.A(UiTheme.Border, 0.36f);
            }
            ShowTerminalPage(_showingHeavyResearch);

            if (!string.IsNullOrEmpty(_noticeText.text))
                return;
        }

        private static string LayoutDisplayLabel(StageSpec stage)
        {
            if (stage == null)
                return CampaignRules.LayoutLabel(StageLayoutVariant.Standard);
            ArenaSkeletonKind skeleton = CampaignRules.ResolveSkeleton(stage.Skeleton, stage.LayoutVariant);
            return skeleton != ArenaSkeletonKind.LegacyCenter
                ? CampaignRules.SkeletonLabel(skeleton)
                : CampaignRules.LayoutLabel(stage.LayoutVariant);
        }

        private static string StageBackdropPath(int stageIndex)
        {
            switch (stageIndex)
            {
                case 1:
                    return "Art/Scenes/ArenaPass3Reference";
                case 2:
                    return "Art/Spare/Scenes/Stage02CoolantPump";
                case 3:
                    return "Art/Spare/Scenes/Stage03FreightAisles";
                case 4:
                    return "Art/Spare/Scenes/Stage04ReactorRing";
                case 5:
                    return "Art/Spare/Scenes/Stage05BreacherGate";
                case 6:
                    return "Art/Spare/Scenes/Stage06DeepPipeLanes";
                case 7:
                    return "Art/Spare/Scenes/Stage07ReactorOuterWall";
                case 8:
                    return "Art/Spare/Scenes/Stage08MagneticDock";
                case 9:
                    return "Art/Spare/Scenes/Stage09MoltenAntechamber";
                case 10:
                    return "Art/Spare/Scenes/Stage10MoltenCore";
                case 11:
                    return "Art/Spare/Scenes/Stage11BrokenRailHub";
                case 12:
                    return "Art/Spare/Scenes/Stage12CryoPumpRing";
                case 13:
                    return "Art/Spare/Scenes/Stage13RadarWell";
                case 14:
                    return "Art/Spare/Scenes/Stage14OuterCommandGallery";
                case 15:
                    return "Art/Spare/Scenes/Stage15StormCorridor";
                case 16:
                    return "Art/Spare/Scenes/Stage16SplitBridge";
                case 17:
                    return "Art/Spare/Scenes/Stage17CornerFoundry";
                case 18:
                    return "Art/Spare/Scenes/Stage18ServiceTrench";
                case 19:
                    return "Art/Spare/Scenes/Stage19AegisRing";
                case 20:
                    return "Art/Spare/Scenes/Stage20EclipseGate";
                default:
                    return "Art/Spare/Scenes/CryoPumpStation";
            }
        }

    }
}
