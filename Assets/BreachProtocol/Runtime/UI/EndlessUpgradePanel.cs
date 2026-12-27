using System;
using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BreachProtocol
{
    /// <summary>无尽模式波次间的三选一界面。选择动作交给 ArenaController，面板本身不推进波次。</summary>
    public sealed class EndlessUpgradePanel : MonoBehaviour
    {
        private Action<int> _onSelected;
        private GameObject _root;
        private Text _title;
        private Text _subtitle;
        private Text[] _categoryTexts;
        private Text[] _nameTexts;
        private Text[] _descriptionTexts;
        private Text[] _levelTexts;
        private Button[] _buttons;
        private EndlessUpgradeDefinition[] _choices;

        public bool IsOpen => _root && _root.activeSelf;
        public EndlessUpgradeDefinition[] CurrentChoices => _choices;

        public void Build(Transform parent, Action<int> onSelected)
        {
            _onSelected = onSelected;
            Canvas canvas = UiFactory.CreateCanvas("无尽强化选择", parent, 80);
            _root = canvas.gameObject;
            _root.name = "无尽强化选择";

            Image overlay = UiFactory.Panel(canvas.transform, "选择遮罩", new Color(0.008f, 0.011f, 0.016f, 0.94f),
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            UiFactory.Stretch(overlay.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            UiFactory.DisplayText(canvas.transform, "模式标识", "ENDLESS PROTOCOL  //  战术强化", 16, UiTheme.Cyan,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 365f), new Vector2(620f, 28f),
                TextAnchor.MiddleCenter);
            _title = UiFactory.DisplayText(canvas.transform, "强化标题", "", 42, UiTheme.Text,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 315f), new Vector2(900f, 58f),
                TextAnchor.MiddleCenter, true);
            _subtitle = UiFactory.Text(canvas.transform, "强化说明",
                "三选一效果会在本局持续叠加，不写入战役进度。", 18, UiTheme.TextSecondary,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 268f), new Vector2(860f, 30f),
                TextAnchor.MiddleCenter);

            _categoryTexts = new Text[3];
            _nameTexts = new Text[3];
            _descriptionTexts = new Text[3];
            _levelTexts = new Text[3];
            _buttons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                int choiceIndex = i;
                float x = -350f + i * 350f;
                Image card = UiFactory.CardPanel(canvas.transform, "强化卡片" + i, UiTheme.A(UiTheme.Card, 0.96f),
                    UiTheme.A(UiTheme.BorderStrong, 0.58f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x, -34f), new Vector2(318f, 410f));
                UiFactory.Panel(card.transform, "卡片顶条", UiTheme.Cyan,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(318f, 5f));
                _categoryTexts[i] = UiFactory.DisplayText(card.transform, "方向与稀有度", "", 14, UiTheme.Cyan,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -22f), new Vector2(270f, 24f),
                    TextAnchor.MiddleLeft);
                _nameTexts[i] = UiFactory.Text(card.transform, "强化名称", "", 27, UiTheme.Text,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -66f), new Vector2(270f, 42f),
                    TextAnchor.MiddleLeft, true);
                _descriptionTexts[i] = UiFactory.Text(card.transform, "强化描述", "", 19, UiTheme.TextSecondary,
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -136f), new Vector2(270f, 102f),
                    TextAnchor.UpperLeft);
                _descriptionTexts[i].lineSpacing = 1.16f;
                _levelTexts[i] = UiFactory.Text(card.transform, "当前叠加", "", 15, UiTheme.Gold,
                    new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 84f), new Vector2(270f, 24f),
                    TextAnchor.MiddleLeft);
                _buttons[i] = UiFactory.Button(card.transform, "选择强化" + i, new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(270f, 52f),
                    () => _onSelected?.Invoke(choiceIndex), new Color(0.10f, 0.23f, 0.26f, 0.98f), 19);
                _buttons[i].GetComponentInChildren<Text>().text = "选择此项";
            }
            UiFactory.Text(canvas.transform, "操作提示",
                "鼠标点击或手柄方向键选择 · 需要确认一项后才能继续下一波", 15, UiTheme.TextMuted,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -336f), new Vector2(760f, 26f),
                TextAnchor.MiddleCenter);
            _root.SetActive(false);
        }

        public void Show(int waveNumber, EndlessUpgradeDefinition[] choices, int[] stacks, int selectionsRemaining)
        {
            if (!_root || choices == null)
                return;
            _choices = choices;
            _title.text = "第 " + waveNumber + " 波清空 · 选择强化";
            _subtitle.text = selectionsRemaining > 1
                ? "还剩 " + selectionsRemaining + " 次选择，其中包含精英事件追加的强化机会。"
                : "三选一效果会在本局持续叠加，不写入战役进度。";
            for (int i = 0; i < 3; i++)
            {
                EndlessUpgradeDefinition choice = i < choices.Length ? choices[i] : null;
                if (choice == null)
                    continue;
                Color accent = RarityColor(choice.Rarity);
                _categoryTexts[i].text = choice.BuildLabel + "  //  " + choice.Rarity;
                _categoryTexts[i].color = accent;
                _nameTexts[i].text = choice.Title;
                _descriptionTexts[i].text = choice.Description;
                int level = stacks != null && (int)choice.Id < stacks.Length ? stacks[(int)choice.Id] : 0;
                string suffix = choice.MaxStacks > 0 ? " / 上限 " + choice.MaxStacks + " 层" : "";
                bool capped = choice.MaxStacks > 0 && level >= choice.MaxStacks;
                _levelTexts[i].text = capped
                    ? "已满层 · 选择转化为生命与冷却补给"
                    : (level > 0 ? "本局已叠加 " + level + " 层" : "本局尚未选择") + suffix;
            }
            _root.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(_buttons[0].gameObject);
        }

        public void Hide()
        {
            if (_root)
                _root.SetActive(false);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
        }

        private static Color RarityColor(string rarity)
        {
            if (rarity == "史诗")
                return UiTheme.OrangeBright;
            return rarity == "稀有" ? UiTheme.Violet : UiTheme.Cyan;
        }
    }
}
