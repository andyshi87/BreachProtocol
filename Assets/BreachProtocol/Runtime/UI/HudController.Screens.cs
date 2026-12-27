using System;
using System.Collections.Generic;
using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BreachProtocol
{
    public sealed partial class HudController
    {
        private void BuildScoreboard()
        {
            Image board = UiFactory.FramePanel(_canvas.transform, "战绩面板", UiTheme.A(UiTheme.PanelSolid, 0.97f),
                UiTheme.A(UiTheme.BorderStrong, 0.72f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(880f, 590f));
            _scoreboardRoot = board.gameObject;
            UiFactory.BracketFrame(board.transform, "战绩角标", UiTheme.A(UiTheme.BorderStrong, 0.45f));
            UiFactory.Panel(board.transform, "战绩顶条", UiTheme.Cyan,
                new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(880f, 3f));
            UiFactory.DisplayText(board.transform, "战绩英文", "AFTER ACTION REPORT", 14, UiTheme.Cyan,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -28f), new Vector2(360f, 22f),
                TextAnchor.MiddleLeft);
            UiFactory.Text(board.transform, "战绩标题", "本局战绩", 34, UiTheme.Text,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -52f), new Vector2(520f, 46f),
                TextAnchor.MiddleLeft, true, true);
            UiFactory.Panel(board.transform, "战绩分隔线", UiTheme.A(UiTheme.Border, 0.48f),
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -112f), new Vector2(800f, 1.5f));
            _scoreboardText = UiFactory.Text(board.transform, "战绩正文", "", 25, UiTheme.Text,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -22f), new Vector2(700f, 310f),
                TextAnchor.MiddleLeft);
            _scoreboardText.lineSpacing = 1.35f;
            UiFactory.Text(board.transform, "战绩提示", "松开 Tab 收起", 14, UiTheme.TextMuted,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(300f, 24f));
            _scoreboardRoot.SetActive(false);
        }

        private void BuildPause()
        {
            Image dim = UiFactory.Panel(_canvas.transform, "暂停遮罩", new Color(0.006f, 0.008f, 0.006f, 0.98f),
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            _pauseRoot = dim.gameObject;
            UiFactory.Stretch(_pauseRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UiFactory.GridOverlay(dim.transform, "暂停网格", new Color(0.60f, 0.70f, 0.62f, 0.06f), 152f);
            UiFactory.Scanlines(dim.transform, new Color(1f, 1f, 1f, 0.16f));
            UiFactory.Glow(dim.transform, "暂停环境光", UiTheme.A(UiTheme.Cyan, 0.10f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 840f));
            Image panel = UiFactory.ModalPanel(dim.transform, "暂停面板", UiTheme.PanelSolid, UiTheme.BorderStrong,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 680f));
            UiFactory.BracketFrame(panel.transform, "暂停角标", UiTheme.A(UiTheme.BorderStrong, 0.5f));
            UiFactory.Panel(panel.transform, "暂停顶条", UiTheme.Cyan,
                new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(760f, 3f));
            _pauseTag = UiFactory.DisplayText(panel.transform, "暂停英文", "TACTICAL PAUSE // STANDBY", 14, UiTheme.Cyan,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(600f, 24f));
            _pauseTitle = UiFactory.Text(panel.transform, "暂停标题", "行动暂停", 44, UiTheme.Text,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(640f, 60f),
                TextAnchor.MiddleCenter, true, true);
            UiFactory.Panel(panel.transform, "暂停分隔线", UiTheme.A(UiTheme.Border, 0.48f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -134f), new Vector2(660f, 1.5f));
            Image summaryCard = UiFactory.CardPanel(panel.transform, "暂停摘要卡", UiTheme.A(UiTheme.Card, 0.74f),
                UiTheme.A(UiTheme.Border, 0.32f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 132f), new Vector2(620f, 96f));
            _pauseSummary = UiFactory.Text(summaryCard.transform, "暂停摘要", "", 18, UiTheme.TextSecondary,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 72f),
                TextAnchor.MiddleCenter);
            _pauseSummary.lineSpacing = 1.25f;

            Button resume = UiFactory.Button(panel.transform, "继续战斗", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 40f), new Vector2(440f, 58f), () => _onResume?.Invoke(),
                new Color(0.10f, 0.42f, 0.34f, 0.98f), 24);
            _pauseResumeButton = resume;
            UiFactory.Icon(resume.transform, "继续图标", "icon_play", Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(20f, 20f));
            Button settings = UiFactory.Button(panel.transform, "设置", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -32f), new Vector2(440f, 54f), () => _settingsPanel.Open(),
                new Color(0.08f, 0.10f, 0.085f, 0.96f), 22);
            UiFactory.Icon(settings.transform, "设置图标", "icon_settings", UiTheme.TextSecondary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(20f, 20f));
            _pauseRecoverButton = UiFactory.Button(panel.transform, "脱离卡点", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -104f), new Vector2(440f, 54f), RecoverFromStuck,
                new Color(0.08f, 0.10f, 0.085f, 0.96f), 22);
            UiFactory.Icon(_pauseRecoverButton.transform, "脱离图标", "ring_ticks", UiTheme.TextSecondary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(20f, 20f));
            _pauseFinishTrainingButton = UiFactory.Button(panel.transform, "结束训练并查看报告",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -104f), new Vector2(440f, 54f), FinishTrainingFromPause,
                new Color(0.10f, 0.18f, 0.24f, 0.96f), 21);
            UiFactory.Icon(_pauseFinishTrainingButton.transform, "训练报告图标", "icon_accuracy", UiTheme.Cyan,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(20f, 20f));
            _pauseFinishTrainingButton.gameObject.SetActive(false);
            _pauseRestartButton = UiFactory.Button(panel.transform, "重新开始", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -176f), new Vector2(440f, 54f), () => _onRestart?.Invoke(),
                new Color(0.08f, 0.10f, 0.085f, 0.96f), 22);
            UiFactory.Icon(_pauseRestartButton.transform, "重开图标", "icon_restart", UiTheme.TextSecondary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(20f, 20f));
            _pauseResetTrainingButton = UiFactory.Button(panel.transform, "重置训练成绩",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -176f), new Vector2(440f, 54f), ResetTrainingFromPause,
                new Color(0.10f, 0.16f, 0.13f, 0.96f), 22);
            UiFactory.Icon(_pauseResetTrainingButton.transform, "重置图标", "icon_restart", UiTheme.Green,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(20f, 20f));
            _pauseResetTrainingButton.gameObject.SetActive(false);
            Button menu = UiFactory.Button(panel.transform, "返回主菜单", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -248f), new Vector2(440f, 54f), () => _onMenu?.Invoke(),
                new Color(0.08f, 0.10f, 0.085f, 0.96f), 22);
            UiFactory.Icon(menu.transform, "菜单图标", "icon_home", UiTheme.TextSecondary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(20f, 20f));
            _pauseHint = UiFactory.Text(panel.transform, "暂停提示",
                "按 Esc 继续战斗 · 射击发光终端触发装置 · 打开设置时游戏保持暂停", 14, UiTheme.TextMuted,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(600f, 24f));
            _pauseRoot.SetActive(false);
        }

        private void RecoverFromStuck()
        {
            if (!_arena || !_arena.Player)
                return;
            _arena.Player.RecoverToSpawn();
            _onResume?.Invoke();
        }

        private void ResetTrainingFromPause()
        {
            if (!_arena || !_arena.IsTrainingMode)
                return;
            _arena.ResetTrainingStats();
            ShowToast("训练成绩已清零", 2f);
            _onResume?.Invoke();
        }

        private void FinishTrainingFromPause()
        {
            if (!_arena || !_arena.IsTrainingMode)
                return;
            _arena.FinishTrainingSession();
        }

        private void BuildResult()
        {
            Image dim = UiFactory.Panel(_canvas.transform, "结算遮罩", new Color(0.006f, 0.008f, 0.006f, 0.985f),
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            _resultRoot = dim.gameObject;
            UiFactory.Stretch(_resultRoot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            UiFactory.GridOverlay(dim.transform, "结算网格", new Color(0.60f, 0.70f, 0.62f, 0.06f), 152f);
            UiFactory.Scanlines(dim.transform, new Color(1f, 1f, 1f, 0.16f));
            _resultGlow = UiFactory.Glow(dim.transform, "结算环境光", UiTheme.A(UiTheme.Green, 0.20f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(1300f, 760f));
            Image panel = UiFactory.ModalPanel(dim.transform, "结算面板", UiTheme.PanelSolid, UiTheme.BorderStrong,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 660f));
            UiFactory.BracketFrame(panel.transform, "结算角标", UiTheme.A(UiTheme.BorderStrong, 0.5f));
            _resultAccent = UiFactory.Panel(panel.transform, "结算顶条", UiTheme.Green,
                new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(1080f, 4f));
            _resultTag = UiFactory.DisplayText(panel.transform, "结算英文", "MISSION COMPLETE // AFTER ACTION", 14, UiTheme.Cyan,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(720f, 24f));
            _resultTitle = UiFactory.Text(panel.transform, "结算标题", "训练完成", 50, UiTheme.Green,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -58f), new Vector2(900f, 66f),
                TextAnchor.MiddleCenter, true, true);
            _resultSubtitle = UiFactory.Text(panel.transform, "结算副标题", "", 17, UiTheme.TextSecondary,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(800f, 28f));
            UiFactory.Panel(panel.transform, "结算分隔线", UiTheme.A(UiTheme.Border, 0.48f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(980f, 1.5f));

            _resultTime = BuildResultTile(panel.transform, -404f, "icon_clock", UiTheme.Cyan, "用时", "ELAPSED",
                out _, out _);
            _resultKills = BuildResultTile(panel.transform, -202f, "icon_kills", UiTheme.Orange, "击杀", "KILLS",
                out _resultKillsLabel, out _resultKillsCode);
            _resultAccuracy = BuildResultTile(panel.transform, 0f, "icon_accuracy", UiTheme.Green, "命中率", "ACCURACY",
                out _resultAccuracyLabel, out _resultAccuracyCode);
            _resultDamage = BuildResultTile(panel.transform, 202f, "icon_damage", UiTheme.Red, "造成伤害", "DAMAGE",
                out _resultDamageLabel, out _resultDamageCode);
            _resultWave = BuildResultTile(panel.transform, 404f, "icon_wave", UiTheme.Gold, "当前关卡", "PROGRESS",
                out _resultWaveLabel, out _resultWaveCode);

            Image summary = UiFactory.CardPanel(panel.transform, "结算评语卡", UiTheme.A(UiTheme.Card, 0.72f),
                UiTheme.A(UiTheme.Border, 0.32f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -108f), new Vector2(960f, 112f));
            UiFactory.Icon(summary.transform, "评语图标", "icon_diamond", UiTheme.Cyan,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 0f), new Vector2(20f, 20f));
            _resultSummaryText = UiFactory.Text(summary.transform, "结算评语", "", 16, UiTheme.TextSecondary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(56f, 0f), new Vector2(882f, 86f),
                TextAnchor.MiddleLeft);
            _resultSummaryText.lineSpacing = 1.05f;

            _resultPrimaryButton = UiFactory.Button(panel.transform, "重新开始", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-282f, 46f), new Vector2(260f, 62f), () => _resultPrimaryAction?.Invoke(),
                new Color(0.92f, 0.32f, 0.08f, 1f), 24);
            UiFactory.Icon(_resultPrimaryButton.transform, "重开图标", "icon_restart", Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(20f, 20f));
            _resultSecondaryButton = UiFactory.Button(panel.transform, "更换角色", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 46f), new Vector2(260f, 62f), () => _resultSecondaryAction?.Invoke(),
                new Color(0.10f, 0.23f, 0.18f, 0.98f), 24);
            UiFactory.Icon(_resultSecondaryButton.transform, "换人图标", "icon_support", Color.white,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(20f, 20f));
            _resultMenuButton = UiFactory.Button(panel.transform, "主菜单", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(282f, 46f), new Vector2(260f, 62f), () => _onMenu?.Invoke(),
                new Color(0.08f, 0.10f, 0.085f, 0.96f), 24);
            UiFactory.Icon(_resultMenuButton.transform, "主菜单图标", "icon_home", UiTheme.TextSecondary,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(20f, 20f));
            _resultRoot.SetActive(false);
        }

        private static Text BuildResultTile(Transform parent, float x, string iconName, Color accent, string label, string code,
            out Text labelText, out Text codeText)
        {
            Image tile = UiFactory.CardPanel(parent, label + "数据格", UiTheme.A(UiTheme.Card, 0.86f),
                UiTheme.A(UiTheme.Border, 0.38f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(x, 62f), new Vector2(188f, 150f));
            UiFactory.Icon(tile.transform, "指标图标", iconName, accent,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -14f), new Vector2(28f, 28f));
            codeText = UiFactory.DisplayText(tile.transform, "指标英文", code, 12, UiTheme.TextMuted,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -16f), new Vector2(110f, 18f),
                TextAnchor.MiddleRight);
            Text value = UiFactory.DisplayText(tile.transform, label + "数值", "", 38, UiTheme.Text,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 8f), new Vector2(164f, 54f),
                TextAnchor.MiddleCenter, true);
            labelText = UiFactory.Text(tile.transform, "指标标签", label, 16, UiTheme.TextSecondary,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(160f, 26f),
                TextAnchor.MiddleCenter);
            return value;
        }

        public void ShowPause(int wave, int totalWaves)
        {
            _settingsPanel.CloseSilently();
            bool training = _arena && _arena.IsTrainingMode;
            bool endless = _arena && _arena.IsEndlessMode;
            if (_pauseTitle)
                _pauseTitle.text = training ? "训练暂停" : endless ? "生存暂停" : "行动暂停";
            if (_pauseTag)
                _pauseTag.text = training
                    ? "TRAINING RANGE // STANDBY"
                    : endless ? "ENDLESS SURVIVAL // STANDBY" : "TACTICAL PAUSE // STANDBY";
            if (_pauseRecoverButton)
                _pauseRecoverButton.gameObject.SetActive(!training);
            if (_pauseFinishTrainingButton)
                _pauseFinishTrainingButton.gameObject.SetActive(training);
            if (_pauseRestartButton)
                _pauseRestartButton.gameObject.SetActive(!training);
            if (_pauseResetTrainingButton)
                _pauseResetTrainingButton.gameObject.SetActive(training);
            if (_pauseResumeButton)
                SetButtonLabel(_pauseResumeButton, training ? "继续训练" : endless ? "继续生存" : "继续战斗");

            string heroLine = "";
            if (_arena && _arena.Player && _arena.Player.Hero.Q != null)
                heroLine = "干员  " + _arena.Player.Hero.DisplayName + " · " + _arena.Player.Hero.Role + "\n";
            if (training)
            {
                _pauseSummary.text = heroLine + "训练靶场  ·  自由练习\n命中  " + _arena.TrainingHits +
                                     "   ·   爆头  " + _arena.TrainingHeadshots +
                                     "   ·   得分  " + _arena.TrainingScore +
                                     "   ·   用时  " + FormatTime(_game.Stats.ElapsedSeconds);
                if (_pauseHint)
                    _pauseHint.text = "按 Esc 继续训练 · 重置只清空本局成绩 · 结束训练可查看报告";
                _pauseRoot.SetActive(true);
                return;
            }

            int onField = _arena.Wave.OnFieldEnemies;
            int pending = _arena.Wave.PendingReinforcements;
            string waveLine = _arena.IsEndlessMode
                    ? "当前波次  " + Mathf.Max(1, wave) + "  ·  无尽生存"
                    : "当前波次  " + wave + " / " + totalWaves;
            _pauseSummary.text = heroLine + waveLine +
                                 "   ·   场上 " + onField +
                                 (pending > 0 ? "   ·   增援 " + pending : "") +
                                 "   ·   用时  " + FormatTime(_game.Stats.ElapsedSeconds);
            if (_pauseHint)
                _pauseHint.text = _arena.IsEndlessMode
                    ? "按 Esc 继续生存 · 每 5 波迎战首领 · 打开设置时游戏保持暂停"
                    : "按 Esc 继续战斗 · 射击发光终端触发装置 · 打开设置时游戏保持暂停";
            _pauseRoot.SetActive(true);
        }

        public void HidePause()
        {
            _settingsPanel.CloseSilently();
            _pauseRoot.SetActive(false);
        }

        public void CloseSettings()
        {
            if (_settingsPanel && _settingsPanel.IsOpen)
                _settingsPanel.HandleBack();
        }

        public void ShowResult(bool victory, bool campaign = false, int failureSalvageCredits = 0,
            bool bossRush = false)
        {
            _pauseRoot.SetActive(false);
            _settingsPanel.CloseSilently();
            bool training = _arena.IsTrainingMode;
            Color accent = training ? UiTheme.Cyan : victory ? (bossRush ? UiTheme.Gold : UiTheme.Green) : UiTheme.Red;
            _resultPrimaryAction = _onRestart;
            _resultSecondaryAction = _onMenu;
            bool adjustAfterFailure = !victory && campaign && _arena.CurrentStage != null &&
                                      _onAdjustLoadout != null;
            if (adjustAfterFailure)
                _resultSecondaryAction = _onAdjustLoadout;
            if (_resultKillsCode)
                _resultKillsCode.text = "KILLS";
            if (_resultAccuracyCode)
                _resultAccuracyCode.text = "ACCURACY";
            if (_resultDamageCode)
                _resultDamageCode.text = "DAMAGE";
            if (_resultWaveCode)
                _resultWaveCode.text = "PROGRESS";
            SetButtonLabel(_resultPrimaryButton, training ? "再次训练" : "重新开始");
            SetButtonLabel(_resultSecondaryButton, adjustAfterFailure ? "调整配置并重试" : "更换角色");
            SetButtonLabel(_resultMenuButton, "主菜单");
            _resultTitle.text = victory ? (campaign ? "战役完成" : "训练完成") : "行动失败";
            _resultTitle.color = accent;
            _resultAccent.color = accent;
            _resultGlow.color = UiTheme.A(accent, 0.22f);
            _resultTag.text = victory ? "MISSION COMPLETE // AFTER ACTION" : "MISSION FAILED // AFTER ACTION";
            _resultTag.color = accent;
            StageSpec currentStage = _arena.CurrentStage;
            bool endless = _arena.IsEndlessMode;
            _resultSubtitle.text = victory
                ? (campaign ? "外环破阵行动全部目标已清除，最终结算完成。" : "五波敌方单位已全部清空，训练场恢复安全状态。")
                : currentStage != null
                    ? "第 " + currentStage.Index + " 关「" + currentStage.DisplayName + "」行动失败，可调整配置后重新挑战。"
                    : "作战人员在训练场失去战斗能力，可立即调整战术重新挑战。";
            if (victory)
            {
                _resultSummaryText.text = campaign
                    ? "奖励已写入战役档案，可返回作战终端调整补给后再次出发。"
                    : "评估结论：部署、技能衔接与火力压制达成标准。";
            }
            else
            {
                string assessment = BuildFailureAssessment(_game.Stats, currentStage);
                string salvage = failureSalvageCredits > 0
                    ? "\n行动补给：信用点 +" + failureSalvageCredits + "，已存入档案。"
                    : "\n未获得行动补给：至少命中敌人或造成 50 点伤害。";
                _resultSummaryText.text = assessment + salvage;
            }
            SessionStats stats = _game.Stats;
            _resultTime.text = FormatTime(stats.ElapsedSeconds);
            _resultKills.text = stats.Kills.ToString();
            _resultAccuracy.text = (stats.Accuracy * 100f).ToString("0.0") + "%";
            _resultDamage.text = Mathf.RoundToInt(stats.DamageDealt).ToString();
            if (campaign && _arena.CurrentStage != null)
            {
                if (_resultWaveLabel)
                    _resultWaveLabel.text = victory ? "已通关" : "当前关卡";
                _resultWave.text = _arena.CurrentStage.Index + " / " + _arena.CampaignTotalStages;
            }
            else
            {
                if (_resultWaveLabel)
                    _resultWaveLabel.text = "到达波次";
                _resultWave.text = stats.WaveReached + " / " + Mathf.Max(1, _arena.Wave != null ? _arena.Wave.TotalWaves : 5);
            }
            if (endless)
            {
                int currentScore = EndlessRules.CalculateScore(stats.WaveReached, stats.Kills);
                _resultTitle.text = "无尽中止";
                _resultTag.text = "ENDLESS SURVIVAL // RUN ENDED";
                _resultSubtitle.text = "本次坚持到第 " + Mathf.Max(1, stats.WaveReached) +
                                       " 波，共击倒 " + stats.Kills + " 名敌人。";
                _resultSummaryText.text = "本局得分 " + currentScore +
                                          " · 历史最佳 第 " + Mathf.Max(1, _game.EndlessBestWave) +
                                          " 波 / " + _game.EndlessBestKills + " 击倒 / " +
                                          _game.EndlessBestScore + " 分\n" +
                                          "无尽记录独立保存，不写入战役进度、关卡奖励与补给强化。" +
                                          (AmmoEligibilityRules.AllowsEndlessRecord(_game.ActiveRunAmmoMode)
                                              ? ""
                                              : "\n本次弹药档位不计入最佳纪录。");
                if (_resultWaveLabel)
                    _resultWaveLabel.text = "到达波次";
                _resultWave.text = Mathf.Max(1, stats.WaveReached).ToString();
            }
            if (bossRush)
            {
                bool recordAllowed = AmmoEligibilityRules.AllowsBossRushRecord(_game.ActiveRunAmmoMode);
                _resultTitle.text = victory ? "首领连战完成" : "连战中止";
                _resultTag.text = victory ? "首领连战 // 全部击破" : "首领连战 // 行动中止";
                _resultSubtitle.text = victory
                    ? (recordAllowed
                        ? "四名首领已全部击破，连战记录已单独保存。"
                        : "四名首领已全部击破，本次使用非标准弹药，不写入连战纪录。")
                    : "本次击破 " + _game.BossRushClearedRounds + " / " + _game.BossRushTotalRounds +
                      " 名首领，未影响战役存档。";
                if (victory)
                {
                    _resultSummaryText.text = recordAllowed
                        ? "最佳用时 " + FormatTime(_game.BossRushBestTimeSeconds) +
                          " · 累计完成 " + _game.BossRushCompletions + " 次 · 可再次挑战刷新记录。"
                        : "本次完成 " + _game.BossRushClearedRounds + " / " + _game.BossRushTotalRounds +
                          " · 不写入最佳轮数、最佳用时和累计完成次数。";
                }
                else
                {
                    _resultSummaryText.text = "最远进度 " + _game.BossRushBestRounds + " / " +
                                              _game.BossRushTotalRounds +
                                              " · 连战不结算战役奖励与补给强化。" +
                                              (recordAllowed
                                                  ? ""
                                                  : "\n本次弹药档位不计入最佳纪录。");
                }
                if (_resultWaveLabel)
                    _resultWaveLabel.text = "击破首领";
                _resultWave.text = _game.BossRushClearedRounds + " / " + _game.BossRushTotalRounds;
            }
            if (training)
            {
                int hits = Mathf.Max(0, _arena.TrainingHits);
                int headshots = Mathf.Max(0, _arena.TrainingHeadshots);
                int score = Mathf.Max(0, _arena.TrainingScore);
                float headshotShare = hits > 0 ? headshots * 100f / hits : 0f;
                _resultTitle.text = "训练报告";
                _resultTitle.color = UiTheme.Cyan;
                _resultAccent.color = UiTheme.Cyan;
                _resultGlow.color = UiTheme.A(UiTheme.Cyan, 0.20f);
                _resultTag.text = "TRAINING RANGE // SESSION REPORT";
                _resultTag.color = UiTheme.Cyan;
                _resultSubtitle.text = "本局射击数据已汇总，成绩只在当前会话保留，不写入战役档案。";
                _resultSummaryText.text = "靶面命中 " + hits + " 次 · 爆头 " + headshots +
                                          " 次 · 头部占比 " + headshotShare.ToString("0.0") + "%\n" +
                                          "训练得分 " + score + " · 可再次训练或更换角色开始新一轮练习。";
                if (_resultKillsLabel)
                    _resultKillsLabel.text = "靶面命中";
                if (_resultAccuracyLabel)
                    _resultAccuracyLabel.text = "射击命中率";
                if (_resultDamageLabel)
                    _resultDamageLabel.text = "靶面伤害";
                if (_resultKillsCode)
                    _resultKillsCode.text = "HITS";
                if (_resultWaveCode)
                    _resultWaveCode.text = "SCORE";
                _resultKills.text = hits.ToString();
                if (_resultWaveLabel)
                    _resultWaveLabel.text = "训练得分";
                _resultWave.text = score.ToString();
            }
            else
            {
                AppendDebrief(_game.Stats);
            }
            _resultRoot.SetActive(true);
        }

        public void ShowBossRushRoundClear(int clearedRound, int totalRounds, StageSpec nextStage)
        {
            _pauseRoot.SetActive(false);
            _settingsPanel.CloseSilently();
            Color accent = UiTheme.Gold;
            _resultPrimaryAction = _onNextStage;
            _resultSecondaryAction = _onMenu;
            SetButtonLabel(_resultPrimaryButton, "迎战下一位");
            SetButtonLabel(_resultSecondaryButton, "更换角色");
            SetButtonLabel(_resultMenuButton, "主菜单");
            _resultTitle.text = "连战突破 " + clearedRound + " / " + totalRounds;
            _resultTitle.color = accent;
            _resultAccent.color = accent;
            _resultGlow.color = UiTheme.A(accent, 0.22f);
            _resultTag.text = "首领连战 // 本轮完成";
            _resultTag.color = accent;
            _resultSubtitle.text = nextStage != null
                ? "下一位首领：" + nextStage.BossName
                : "下一轮准备开始";
            _resultSummaryText.text = "当前用时 " + FormatTime(_game.Stats.ElapsedSeconds) +
                                      " · 连战不结算战役奖励与补给强化。";
            AppendDebrief(_game.Stats);
            _resultTime.text = FormatTime(_game.Stats.ElapsedSeconds);
            _resultKills.text = _game.Stats.Kills.ToString();
            _resultAccuracy.text = (_game.Stats.Accuracy * 100f).ToString("0.0") + "%";
            _resultDamage.text = Mathf.RoundToInt(_game.Stats.DamageDealt).ToString();
            if (_resultWaveLabel)
                _resultWaveLabel.text = "连战进度";
            _resultWave.text = clearedRound + " / " + totalRounds;
            _resultRoot.SetActive(true);
        }

        public void ShowStageClear(StageSpec stage, int totalStages, LootRewardSpec reward, bool firstClear,
            bool formalClear = true)
        {
            if (stage == null)
                return;
            _pauseRoot.SetActive(false);
            _settingsPanel.CloseSilently();
            Color accent = stage.IsBossStage ? UiTheme.Gold : UiTheme.Green;
            _resultPrimaryAction = formalClear ? _onNextStage : _onMenu;
            _resultSecondaryAction = formalClear ? _onMenu : _onRestart;
            SetButtonLabel(_resultPrimaryButton, formalClear ? "进入下一关" : "返回终端");
            SetButtonLabel(_resultSecondaryButton, formalClear ? "返回终端" : "再次挑战");
            SetButtonLabel(_resultMenuButton, "主菜单");
            _resultTitle.text = formalClear
                ? "第 " + stage.Index + " 关完成"
                : "第 " + stage.Index + " 关辅助通关";
            _resultTitle.color = accent;
            _resultAccent.color = accent;
            _resultGlow.color = UiTheme.A(accent, 0.22f);
            _resultTag.text = formalClear
                ? (stage.IsBossStage
                    ? "BOSS DEFEATED // SALVAGE REPORT"
                    : "SECTOR CLEARED // SALVAGE REPORT")
                : "ASSISTED CLEAR // REPEAT SALVAGE";
            _resultTag.color = accent;
            _resultSubtitle.text = stage.SectorCode + " · " + stage.DisplayName +
                                   (stage.IsBossStage ? " · 首领已击破" : "");
            if (formalClear)
            {
                _resultSummaryText.text = (firstClear ? "首次通关奖励  " : "重复通关回收  ") +
                                          "信用点 +" + reward.Credits + "   合金 +" + reward.Alloy +
                                          "   数据核心 +" + reward.DataCores +
                                          (stage.Index < totalStages
                                              ? "   已解锁第 " + (stage.Index + 1) + " 关"
                                              : "");
            }
            else
            {
                _resultSummaryText.text = "无限弹匣辅助通关，按重复通关档发放补给  " +
                                          "信用点 +" + reward.Credits + "   合金 +" + reward.Alloy +
                                          "   数据核心 +" + reward.DataCores +
                                          "\n不记录首通，不写正式通关标记，不推进最高关卡解锁。";
            }
            AppendDebrief(_game.Stats);
            SessionStats stats = _game.Stats;
            _resultTime.text = FormatTime(stats.ElapsedSeconds);
            _resultKills.text = stats.Kills.ToString();
            _resultAccuracy.text = (stats.Accuracy * 100f).ToString("0.0") + "%";
            _resultDamage.text = Mathf.RoundToInt(stats.DamageDealt).ToString();
            if (_resultWaveLabel)
                _resultWaveLabel.text = "已通关";
            _resultWave.text = stage.Index + " / " + totalStages;
            _resultRoot.SetActive(true);
        }

        private static string BuildFailureAssessment(SessionStats stats, StageSpec stage)
        {
            if (stats.Accuracy <= 0.001f)
                return "评估：本局未命中敌方单位，先按住右键开镜，等目标进入准星后再点射。";
            if (stats.Kills <= 0)
                return "评估：已有命中但未击倒目标，尽量躲进掩体后集火同一名敌人。";
            if (stage != null && stats.WaveReached <= 1)
                return "评估：首波交火时间偏短，留意敌人开火前的预警光柱，先清侧翼再推进。";
            return "评估：保持掩体轮换，低血量时先拿医疗包，再处理下一波增援。";
        }

        private static void SetButtonLabel(Button button, string label)
        {
            if (!button)
                return;
            Text text = button.GetComponentInChildren<Text>();
            if (text)
                text.text = label;
        }

        private static string BuildStatsText(SessionStats stats, bool includeWaveLabel)
        {
            string waveLabel = includeWaveLabel ? "到达波次：" : "当前波次：";
            return "用时：" + FormatTime(stats.ElapsedSeconds) + "\n" +
                   "击杀：" + stats.Kills + "\n" +
                   "枪械命中率：" + (stats.Accuracy * 100f).ToString("0.0") + "%\n" +
                   "造成伤害：" + Mathf.RoundToInt(stats.DamageDealt) + "\n" +
                   "最高连杀：" + stats.BestKillChain + "\n" +
                   waveLabel + stats.WaveReached;
        }

        private void AppendDebrief(SessionStats stats)
        {
            if (!_resultSummaryText || stats == null)
                return;
            _resultSummaryText.text = _resultSummaryText.text + "\n" + BuildDebriefLine(stats);
        }

        private static string BuildDebriefLine(SessionStats stats)
        {
            int bestWeapon = -1;
            float bestDamage = 0f;
            if (stats.WeaponDamage != null)
            {
                for (int i = 0; i < stats.WeaponDamage.Length; i++)
                {
                    if (stats.WeaponDamage[i] > bestDamage)
                    {
                        bestDamage = stats.WeaponDamage[i];
                        bestWeapon = i;
                    }
                }
            }
            string dominant = "";
            if (bestWeapon >= 0 && stats.DamageDealt > 0.01f)
            {
                int share = Mathf.Clamp(
                    Mathf.RoundToInt(bestDamage / stats.DamageDealt * 100f), 0, 100);
                dominant = " · 主力 " + WeaponShortName(bestWeapon) + " " + share + "%";
            }
            return "复盘：连杀 " + stats.BestKillChain + " · 弱点击中 " + stats.HeadshotHits +
                   " · 技能击杀 " + stats.AbilityKills + " · 悬赏 " + stats.BountyRewards + dominant;
        }

        private static string WeaponShortName(int index)
        {
            switch (index)
            {
                case 0: return "R-7";
                case 1: return "P-9";
                case 2: return "S-12";
                case 3: return "V-4";
                default: return "未知武器";
            }
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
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
    }
}
