using System.Collections.Generic;
using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BreachProtocol
{
    public sealed partial class HudController
    {
        private int[] _markerModes;
        private Image[] _markerHealthTracks;
        private Image[] _markerHealthFills;

        private void BuildMarkers()
        {
            _markerTexts = new Text[MarkerPoolSize];
            _markerIcons = new Image[MarkerPoolSize];
            _markerRects = new RectTransform[MarkerPoolSize];
            _markerEnemyIds = new int[MarkerPoolSize];
            _markerDistances = new int[MarkerPoolSize];
            _markerRevealed = new bool[MarkerPoolSize];
            _markerBounty = new bool[MarkerPoolSize];
            _markerElite = new bool[MarkerPoolSize];
            _markerModes = new int[MarkerPoolSize];
            _markerHealthTracks = new Image[MarkerPoolSize];
            _markerHealthFills = new Image[MarkerPoolSize];
            for (int i = 0; i < MarkerPoolSize; i++)
            {
                _markerEnemyIds[i] = -1;
                _markerDistances[i] = -1;
                Image root = UiFactory.Sliced(_canvas.transform, "战术标记" + i, "pill_fill",
                    UiTheme.A(UiTheme.PanelSolid, 0.94f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    Vector2.zero, new Vector2(168f, 32f));
                root.raycastTarget = false;
                Image rim = UiFactory.Sliced(root.transform, "标记描边", "pill_outline",
                    UiTheme.A(UiTheme.BorderStrong, 0.42f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                UiFactory.Stretch(rim.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                _markerIcons[i] = UiFactory.Icon(root.transform, "标记菱形", "diamond", UiTheme.Cyan,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(16f, 16f), false);
                _markerTexts[i] = UiFactory.Text(root.transform, "标记文字", "", 14, UiTheme.Cyan,
                    new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(126f, 24f),
                    TextAnchor.MiddleLeft, true);
                Image track = UiFactory.Sliced(root.transform, "敌人生命条底", "bar_track",
                    new Color(0.03f, 0.035f, 0.032f, 1f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(12f, 3f), new Vector2(144f, 4f));
                Image fill = UiFactory.Sliced(track.transform, "敌人生命条", "bar_fill", UiTheme.Red,
                    Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                UiFactory.Stretch(fill.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillOrigin = (int)Image.OriginHorizontal.Left;
                _markerHealthTracks[i] = track;
                _markerHealthFills[i] = fill;
                track.gameObject.SetActive(false);
                _markerRects[i] = root.rectTransform;
                _markers.Add(root.gameObject);
                root.gameObject.SetActive(false);
            }
        }

        private void BuildTerminalMarker()
        {
            Image root = UiFactory.Sliced(_canvas.transform, "战术终端标记", "pill_fill",
                UiTheme.A(UiTheme.PanelSolid, 0.94f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(264f, 32f));
            root.raycastTarget = false;
            Image rim = UiFactory.Sliced(root.transform, "终端标记描边", "pill_outline",
                UiTheme.A(UiTheme.Green, 0.52f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            UiFactory.Stretch(rim.gameObject, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _terminalMarkerIcon = UiFactory.Icon(root.transform, "终端标记图标", "diamond", UiTheme.Green,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(16f, 16f), false);
            _terminalMarkerText = UiFactory.Text(root.transform, "终端标记文字", "", 13, UiTheme.Green,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(222f, 24f),
                TextAnchor.MiddleLeft, true);
            _terminalMarkerRect = root.rectTransform;
            _terminalMarker = root.gameObject;
            _terminalMarker.SetActive(false);
        }

        private void RefreshMarkers()
        {
            _visibleMarkers.Clear();
            PlayerController player = _arena.Player;
            float hunterRadius = player && player.Abilities && player.Abilities.XAbility != null
                ? player.Abilities.XAbility.Radius : 0f;
            for (int i = 0; i < RuntimeRegistry.Enemies.Count && _visibleMarkers.Count < MarkerPoolSize; i++)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive)
                    continue;
                bool dynamicReveal = player && player.HunterVisionActive &&
                                     (enemy.transform.position - player.transform.position).sqrMagnitude <= hunterRadius * hunterRadius;
                if (enemy.IsMarked || enemy.IsRevealed || dynamicReveal || enemy.IsBounty || enemy.IsElite ||
                    enemy.IsTelegraphing || enemy.AttackRevealRemaining > 0f || enemy.HitFlashRemaining > 0f)
                    _visibleMarkers.Add(enemy);
            }
            Camera camera = player ? player.PlayerCamera : null;
            RectTransform canvasRect = (RectTransform)_canvas.transform;
            for (int i = 0; i < MarkerPoolSize; i++)
            {
                bool active = i < _visibleMarkers.Count && camera;
                if (_markers[i].activeSelf != active)
                    _markers[i].SetActive(active);
                if (!active)
                    continue;
                EnemyController enemy = _visibleMarkers[i];
                Vector3 screen = camera.WorldToScreenPoint(enemy.MarkerPosition);
                Vector3 local;
                if (screen.z > 0f)
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 point);
                    local = new Vector3(point.x, point.y, 0f);
                }
                else
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, new Vector2(screen.x, screen.y), null, out Vector2 point);
                    local = new Vector3(-point.x, -point.y, 0f);
                }
                local.x = Mathf.Clamp(local.x, -canvasRect.rect.width * 0.5f + 96f, canvasRect.rect.width * 0.5f - 96f);
                local.y = Mathf.Clamp(local.y, -canvasRect.rect.height * 0.5f + 68f, canvasRect.rect.height * 0.5f - 150f);
                _markerRects[i].anchoredPosition = local;
                bool revealed = enemy.IsRevealed || (player && player.HunterVisionActive);
                bool bounty = enemy.IsBounty;
                bool elite = enemy.IsElite;
                bool boss = enemy.Spec != null && enemy.Spec.IsBoss;
                bool danger = enemy.IsTelegraphing;
                bool attackSource = !danger && enemy.AttackRevealRemaining > 0f;
                int mode = danger ? 5 : attackSource ? 4 : elite ? 3 : bounty ? 2 : revealed ? 1 : 0;
                int enemyId = enemy.GetInstanceID();
                int distanceMeters = Mathf.RoundToInt(
                    Vector3.Distance(enemy.transform.position, player.transform.position));
                if (_markerEnemyIds[i] != enemyId || _markerDistances[i] != distanceMeters ||
                    _markerModes[i] != mode)
                {
                    _markerEnemyIds[i] = enemyId;
                    _markerDistances[i] = distanceMeters;
                    _markerModes[i] = mode;
                    _markerTexts[i].text = danger
                        ? "危险 · " + DangerLabel(enemy)
                        : attackSource
                            ? "开火来源  " + distanceMeters + "m"
                            : elite
                                ? "精英目标  " + distanceMeters + "m"
                                : bounty
                                    ? "悬赏目标  " + distanceMeters + "m"
                                    : (revealed ? "视界标记  " : "命中目标  ") + distanceMeters + "m";
                    Color markerColor = danger ? UiTheme.Red :
                        attackSource ? UiTheme.OrangeBright :
                        elite ? UiTheme.OrangeBright : bounty || revealed ? UiTheme.Gold : UiTheme.Cyan;
                    _markerTexts[i].color = markerColor;
                    _markerIcons[i].color = markerColor;
                    string iconName = danger ? DangerIconName(enemy) :
                        attackSource ? "arrow_damage" :
                        elite ? "diamond" : bounty ? "ring_ticks" : revealed ? "diamond" : "dot";
                    Sprite sprite = Resources.Load<Sprite>("UI/" + iconName);
                    if (sprite)
                        _markerIcons[i].sprite = sprite;
                }
                bool showHealth = elite || boss || enemy.HitFlashRemaining > 0f;
                if (_markerHealthTracks[i].gameObject.activeSelf != showHealth)
                    _markerHealthTracks[i].gameObject.SetActive(showHealth);
                if (showHealth)
                {
                    _markerHealthFills[i].fillAmount = enemy.HealthNormalized;
                    _markerHealthFills[i].color = danger ? UiTheme.Red :
                        elite || boss ? UiTheme.OrangeBright : UiTheme.Red;
                }
            }
            RefreshTerminalMarker(camera, canvasRect);
        }

        private static string DangerLabel(EnemyController enemy)
        {
            if (enemy == null || enemy.Spec == null)
                return "蓄力";
            if (enemy.Spec.IsMelee)
            {
                switch (enemy.Spec.Kind)
                {
                    case EnemyKind.FlameRaider: return "火焰扇形";
                    case EnemyKind.FrostBruiser: return "寒霜扇形";
                    case EnemyKind.ShockStalker: return "电弧扇形";
                    default: return "近战蓄力";
                }
            }
            return enemy.Spec.IsBoss ? "首领技能" : "开火前摇";
        }

        private static string DangerIconName(EnemyController enemy)
        {
            if (enemy == null || enemy.Spec == null)
                return "arrow_damage";
            switch (enemy.Spec.Kind)
            {
                case EnemyKind.FlameRaider: return "icon_flame";
                case EnemyKind.FrostBruiser: return "icon_shield";
                case EnemyKind.ShockStalker: return "icon_shock";
                default: return "arrow_damage";
            }
        }

        private void RefreshTerminalMarker(Camera camera, RectTransform canvasRect)
        {
            StageInteractable terminal = _arena ? _arena.StageDevice : null;
            bool active = terminal && terminal.IsAlive && !_arena.StageDeviceActivated && camera && _arena.Player;
            if (_terminalMarker.activeSelf != active)
                _terminalMarker.SetActive(active);
            if (!active)
                return;
            Vector3 screen = camera.WorldToScreenPoint(terminal.AimTransform.position + Vector3.up * 0.75f);
            Vector3 local;
            if (screen.z > 0f)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out Vector2 point);
                local = new Vector3(point.x, point.y, 0f);
            }
            else
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, new Vector2(screen.x, screen.y), null, out Vector2 point);
                local = new Vector3(-point.x, -point.y, 0f);
            }
            local.x = Mathf.Clamp(local.x, -canvasRect.rect.width * 0.5f + 142f, canvasRect.rect.width * 0.5f - 142f);
            local.y = Mathf.Clamp(local.y, -canvasRect.rect.height * 0.5f + 68f, canvasRect.rect.height * 0.5f - 150f);
            _terminalMarkerRect.anchoredPosition = local;
            int distanceMeters = Mathf.RoundToInt(Vector3.Distance(terminal.transform.position, _arena.Player.transform.position));
            string label = terminal.DisplayLabel ?? string.Empty;
            if (_terminalMarkerDistance != distanceMeters || _terminalMarkerLabel != label)
            {
                _terminalMarkerDistance = distanceMeters;
                _terminalMarkerLabel = label;
                _terminalMarkerText.text = "终端 · " + label + "  " + distanceMeters + "m";
                _terminalMarkerText.color = UiTheme.Green;
                _terminalMarkerIcon.color = UiTheme.Green;
            }
        }
    }
}
