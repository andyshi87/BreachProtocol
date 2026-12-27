#if UNITY_EDITOR || BP_ENABLE_DIAGNOSTICS
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using BreachProtocol.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BreachProtocol
{
    // 仅在带 -bpUiCapture 参数启动构建时启用：自动浏览主要界面并保存截图，用于检查布局与字体。
    public sealed class BuildUiCaptureRunner : MonoBehaviour
    {
        private enum Step
        {
            WaitMenu,
            OpenTerminal,
            ShotTerminal,
            SelectTerminalLandmark,
            ShotTerminalLandmark,
            CloseTerminal,
            SelectHero,
            ShotHero,
            OpenMenuSettings,
            ShotMenuSettings,
            ShotMenuAudio,
            CloseMenuAudio,
            ShotMenuBindings,
            SwitchMenuGamepadBindings,
            ShotMenuGamepadBindings,
            CloseMenuSettings,
            PrepareAmmoModeMenu,
            ShotAmmoModeMenu,
            RestoreAmmoModeMenu,
            OpenLan,
            ShotLan,
            CloseLan,
            StartBattle,
            WaitArena,
            ShotArena,
            ShotArenaAds,
            SelectPistol,
            ShotPistol,
            ShotPistolAds,
            SelectShotgun,
            ShotShotgun,
            ShotShotgunAds,
            SelectRailgun,
            ShotRailgun,
            ShotRailgunAds,
            SelectSniper,
            ShotSniper,
            ShotSniperAds,
            ThrowGrenadeCapture,
            ShotGrenadeFlight,
            ShotGrenadeExplosion,
            WaitEnemySpawn,
            ShotCover,
            ShotDoor,
            ShotArtDetails,
            ShotArtCorner,
            ShotLocker,
            ShotWallScreen,
            ShotDrops,
            ShotWeaponPickups,
            OpenPause,
            ShotPause,
            OpenArenaSettings,
            ShotArenaSettings,
            CloseArenaSettings,
            ResumeFromPause,
            ShowVictory,
            ShotVictory,
            ShowDefeat,
            ShotDefeat,
            StartCampaignFailure,
            WaitCampaignFailure,
            ShotCampaignFailure,
            StartLandmarkStage,
            WaitLandmarkArena,
            ShotLandmarkStage,
            ShotBounty,
            StartBossStage,
            WaitBossArena,
            AdvanceBossStage,
            ShotBoss,
            StartFinalBossStage,
            WaitFinalBossArena,
            AdvanceFinalBossStage,
            StartBossRush,
            WaitBossRushArena,
            AdvanceBossRush,
            StartTrainingCapture,
            WaitTrainingCapture,
            ShotTrainingCapture,
            OpenTrainingPause,
            ShotTrainingPause,
            FinishTrainingCapture,
            ShotTrainingReport,
            StartEndlessCapture,
            WaitEndlessCapture,
            ShotEndlessCapture,
            PrepareEndlessUpgrade,
            ShotEndlessUpgrade,
            AdvanceToElite,
            ShotElite,
            PrepareEliteFeedback,
            PrepareMeleeShowcase,
            ShotMeleeShowcase,
            PreparePlayerPanShowcase,
            ShotPlayerPanShowcase,
            Done
        }

        private Step _step = Step.WaitMenu;
        private string _outputDir;
        private string _reportPath;
        private float _nextAt;
        private float _deadline;
        private bool _finished;
        private int _landmarkIndex;
        private int _terminalLandmarkStage = 16;
        private readonly List<string> _shots = new List<string>(64);
        private static readonly int[] LandmarkStages = { 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 2, 3, 4, 5, 8 };

        public static bool IsRequested()
        {
            return HasArg(Environment.GetCommandLineArgs(), "-bpUiCapture");
        }

        private void Awake()
        {
            string[] args = Environment.GetCommandLineArgs();
            _outputDir = ReadArg(args, "-bpUiCaptureDir",
                Path.Combine(Application.persistentDataPath, "bp_ui_capture"));
            Directory.CreateDirectory(_outputDir);
            _reportPath = Path.Combine(_outputDir, "ui_capture_report.txt");
            _deadline = Time.realtimeSinceStartup + 165f;
            _nextAt = Time.realtimeSinceStartup + 0.9f;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (_finished)
                return;
            try
            {
                float now = Time.realtimeSinceStartup;
                if (now > _deadline)
                    throw new TimeoutException("界面巡检总超时，当前步骤：" + _step);
                if (now < _nextAt)
                    return;

                BreachGame game = BreachGame.Instance;
                switch (_step)
                {
                    case Step.WaitMenu:
                        if (!game || SceneManager.GetActiveScene().name != "MainMenu" ||
                            !FindObjectOfType<MainMenuController>())
                        {
                            return;
                        }
                        game.SetCampaignSavePath(Path.Combine(_outputDir, "campaign-ui-capture.json"), true);
                        game.Progress.HighestUnlockedStage = 20;
                        game.Progress.StageCleared = new bool[20];
                        Capture("01_main_menu.png");
                        Schedule(Step.OpenTerminal, 0.35f);
                        break;

                    case Step.OpenTerminal:
                    {
                        Button terminal = FindButton("作战终端按钮");
                        if (!terminal)
                            throw new InvalidOperationException("主菜单找不到作战终端按钮");
                        terminal.onClick.Invoke();
                        Schedule(Step.ShotTerminal, 0.4f);
                        break;
                    }

                    case Step.ShotTerminal:
                        Capture("02b_campaign_terminal.png");
                        _terminalLandmarkStage = 16;
                        Schedule(Step.SelectTerminalLandmark, 0.25f);
                        break;

                    case Step.SelectTerminalLandmark:
                    {
                        CampaignTerminalPanel terminal = FindObjectOfType<CampaignTerminalPanel>();
                        if (!terminal || !terminal.IsOpen)
                            throw new InvalidOperationException("关卡终端未打开，无法切换场景展示");
                        MethodInfo method = typeof(CampaignTerminalPanel).GetMethod("SelectStage",
                            BindingFlags.Instance | BindingFlags.NonPublic);
                        if (method == null)
                            throw new MissingMethodException(nameof(CampaignTerminalPanel), "SelectStage");
                        method.Invoke(terminal, new object[] { _terminalLandmarkStage });
                        Schedule(Step.ShotTerminalLandmark, 0.3f);
                        break;
                    }

                    case Step.ShotTerminalLandmark:
                        Capture("02c_campaign_terminal_stage" + _terminalLandmarkStage + ".png");
                        if (_terminalLandmarkStage < 20)
                        {
                            _terminalLandmarkStage++;
                            Schedule(Step.SelectTerminalLandmark, 0.22f);
                        }
                        else
                        {
                            BreachGame.Instance.SelectedStageIndex = 1;
                            Schedule(Step.CloseTerminal, 0.3f);
                        }
                        break;

                    case Step.CloseTerminal:
                    {
                        CampaignTerminalPanel terminal = FindObjectOfType<CampaignTerminalPanel>();
                        if (terminal)
                            terminal.Close();
                        Schedule(Step.SelectHero, 0.35f);
                        break;
                    }

                    case Step.SelectHero:
                        Button hero = FindButton("角色卡1");
                        if (!hero)
                            throw new InvalidOperationException("主菜单找不到角色卡1按钮");
                        hero.onClick.Invoke();
                        Schedule(Step.ShotHero, 0.35f);
                        break;

                    case Step.ShotHero:
                        Capture("02_menu_hunter.png");
                        Schedule(Step.OpenMenuSettings, 0.35f);
                        break;

                    case Step.OpenMenuSettings:
                    {
                        SettingsPanel panel = FindObjectOfType<SettingsPanel>();
                        if (!panel)
                            throw new InvalidOperationException("主菜单找不到设置面板");
                        panel.Open();
                        Schedule(Step.ShotMenuSettings, 0.35f);
                        break;
                    }

                    case Step.ShotMenuSettings:
                    {
                        Capture("03_menu_settings.png");
                        SettingsPanel panel = FindObjectOfType<SettingsPanel>();
                        if (!panel)
                            throw new InvalidOperationException("主菜单找不到设置面板");
                        panel.OpenAudio();
                        Schedule(Step.ShotMenuAudio, 0.3f);
                        break;
                    }

                    case Step.ShotMenuAudio:
                        Capture("03d_menu_audio_mix.png");
                        Schedule(Step.CloseMenuAudio, 0.3f);
                        break;

                    case Step.CloseMenuAudio:
                    {
                        SettingsPanel panel = FindObjectOfType<SettingsPanel>();
                        if (!panel)
                            throw new InvalidOperationException("主菜单分类音频页找不到设置面板");
                        panel.CloseAudio();
                        panel.OpenBindings();
                        Schedule(Step.ShotMenuBindings, 0.3f);
                        break;
                    }

                    case Step.ShotMenuBindings:
                    {
                        Capture("03b_menu_key_bindings.png");
                        Schedule(Step.SwitchMenuGamepadBindings, 0.2f);
                        break;
                    }

                    case Step.SwitchMenuGamepadBindings:
                    {
                        Button gamepadTab = FindButton("手柄方案页签按钮");
                        if (!gamepadTab)
                            throw new InvalidOperationException("设置面板找不到手柄方案页签");
                        gamepadTab.onClick.Invoke();
                        Schedule(Step.ShotMenuGamepadBindings, 0.3f);
                        break;
                    }

                    case Step.ShotMenuGamepadBindings:
                        Capture("03c_menu_gamepad_bindings.png");
                        Schedule(Step.CloseMenuSettings, 0.3f);
                        break;

                    case Step.CloseMenuSettings:
                    {
                        SettingsPanel panel = FindObjectOfType<SettingsPanel>();
                        if (panel)
                            panel.CloseSilently();
                        Schedule(Step.PrepareAmmoModeMenu, 0.25f);
                        break;
                    }

                    case Step.PrepareAmmoModeMenu:
                        game.SetAmmoMode(AmmoMode.InfiniteMagazine);
                        MainMenuController menuForAmmo = FindObjectOfType<MainMenuController>();
                        if (menuForAmmo)
                            menuForAmmo.RefreshAmmoMode();
                        Schedule(Step.ShotAmmoModeMenu, 0.35f);
                        break;

                    case Step.ShotAmmoModeMenu:
                    {
                        MainMenuController menuCheck = FindObjectOfType<MainMenuController>();
                        Text ammoLabel = menuCheck != null && GameObject.Find("弹药模式切换按钮") != null
                            ? GameObject.Find("弹药模式切换按钮").GetComponentInChildren<Text>()
                            : null;
                        if (ammoLabel == null || ammoLabel.text != "弹药：无限弹匣")
                            throw new InvalidOperationException("弹药按钮未切到无限弹匣，当前文本=" + (ammoLabel ? ammoLabel.text : "null"));
                        Capture("01b_menu_ammo_infinite_mag.png");
                        // ScreenCapture 在帧末异步抓屏，不能在同一帧把按钮文字改回去；延后一步恢复。
                        Schedule(Step.RestoreAmmoModeMenu, 0.6f);
                        break;
                    }

                    case Step.RestoreAmmoModeMenu:
                    {
                        game.SetAmmoMode(AmmoMode.Standard);
                        MainMenuController menuAfterAmmo = FindObjectOfType<MainMenuController>();
                        if (menuAfterAmmo)
                            menuAfterAmmo.RefreshAmmoMode();
                        Schedule(Step.OpenLan, 0.35f);
                        break;
                    }

                    case Step.OpenLan:
                    {
                        Button lan = FindButton("局域网联机按钮");
                        if (!lan)
                            throw new InvalidOperationException("主菜单找不到局域网联机按钮");
                        lan.onClick.Invoke();
                        Schedule(Step.ShotLan, 0.4f);
                        break;
                    }

                    case Step.ShotLan:
                        Capture("04_lan_panel.png");
                        Schedule(Step.CloseLan, 0.35f);
                        break;

                    case Step.CloseLan:
                    {
                        Button close = FindButton("关闭联机面板按钮");
                        if (close)
                            close.onClick.Invoke();
                        Schedule(Step.StartBattle, 0.3f);
                        break;
                    }

                    case Step.StartBattle:
                        if (!BreachGame.Instance)
                            throw new InvalidOperationException("找不到 BreachGame 实例");
                        Time.timeScale = 1f;
                        BreachGame.Instance.StartArena(1);
                        Schedule(Step.WaitArena, 0.2f);
                        break;

                    case Step.WaitArena:
                        if (SceneManager.GetActiveScene().name != "Arena" || !game || !game.Arena || !game.Arena.Player)
                            return;
                        Schedule(Step.ShotArena, 1.5f);
                        break;

                    case Step.ShotArena:
                    {
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        Capture("05_arena_hunter.png");
                        Schedule(Step.ShotArenaAds, 0.35f);
                        break;
                    }

                    case Step.ShotArenaAds:
                    {
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        SetAimForCapture(game.Arena.Player, true);
                        Capture("05_arena_hunter_ads.png");
                        Time.timeScale = 1f;
                        Schedule(Step.SelectPistol, 0.35f);
                        break;
                    }

                    case Step.SelectPistol:
                        KeepPlayerAlive();
                        Time.timeScale = 1f;
                        if (!game.Arena.Player.Weapons.IsWeaponUnlocked(1))
                            game.Arena.Player.Weapons.TryUnlockWeapon(1);
                        if (game.Arena.Player.Weapons.CurrentWeaponIndex != 1)
                            game.Arena.Player.Weapons.ServerTrySwitch(1);
                        Schedule(Step.ShotPistol, 0.3f);
                        break;

                    case Step.ShotPistol:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        Capture("05ab_arena_pistol.png");
                        Schedule(Step.ShotPistolAds, 0.35f);
                        break;

                    case Step.ShotPistolAds:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        SetAimForCapture(game.Arena.Player, true);
                        Capture("05ab_arena_pistol_ads.png");
                        Time.timeScale = 1f;
                        Schedule(Step.SelectShotgun, 0.35f);
                        break;

                    case Step.SelectShotgun:
                        KeepPlayerAlive();
                        Time.timeScale = 1f;
                        if (!game.Arena.Player.Weapons.IsWeaponUnlocked(2))
                            game.Arena.Player.Weapons.TryUnlockWeapon(2);
                        if (game.Arena.Player.Weapons.CurrentWeaponIndex != 2)
                            game.Arena.Player.Weapons.ServerTrySwitch(2);
                        Schedule(Step.ShotShotgun, 0.3f);
                        break;

                    case Step.ShotShotgun:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        Capture("05a_arena_shotgun.png");
                        Schedule(Step.ShotShotgunAds, 0.35f);
                        break;

                    case Step.ShotShotgunAds:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        SetAimForCapture(game.Arena.Player, true);
                        Capture("05a_arena_shotgun_ads.png");
                        Time.timeScale = 1f;
                        Schedule(Step.SelectRailgun, 0.35f);
                        break;

                    case Step.SelectRailgun:
                        KeepPlayerAlive();
                        Time.timeScale = 1f;
                        if (!game.Arena.Player.Weapons.IsWeaponUnlocked(3))
                            game.Arena.Player.Weapons.TryUnlockWeapon(3);
                        if (game.Arena.Player.Weapons.CurrentWeaponIndex != 3)
                            game.Arena.Player.Weapons.ServerTrySwitch(3);
                        Schedule(Step.ShotRailgun, 0.3f);
                        break;

                    case Step.ShotRailgun:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        Capture("05aa_arena_railgun.png");
                        Schedule(Step.ShotRailgunAds, 0.35f);
                        break;

                    case Step.ShotRailgunAds:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        SetAimForCapture(game.Arena.Player, true);
                        Capture("05aa_arena_railgun_ads.png");
                        Time.timeScale = 1f;
                        Schedule(Step.SelectSniper, 0.35f);
                        break;

                    case Step.SelectSniper:
                        KeepPlayerAlive();
                        Time.timeScale = 1f;
                        if (!game.Arena.Player.Weapons.IsWeaponUnlocked(4))
                            game.Arena.Player.Weapons.TryUnlockWeapon(4);
                        if (game.Arena.Player.Weapons.CurrentWeaponIndex != 4)
                            game.Arena.Player.Weapons.ServerTrySwitch(4);
                        Schedule(Step.ShotSniper, 0.3f);
                        break;

                    case Step.ShotSniper:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        SetAimForCapture(game.Arena.Player, false);
                        Capture("05an_arena_awm.png");
                        Schedule(Step.ShotSniperAds, 0.35f);
                        break;

                    case Step.ShotSniperAds:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        SetAimForCapture(game.Arena.Player, true);
                        Capture("05an_arena_awm_ads.png");
                        Time.timeScale = 1f;
                        Schedule(Step.ThrowGrenadeCapture, 0.35f);
                        break;

                    case Step.ThrowGrenadeCapture:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        SetAimForCapture(game.Arena.Player, false);
                        game.Arena.Player.Grenades.DiagnosticSetRecharge(
                            GrenadeController.MaxCharges, 0f);
                        if (!game.Arena.Player.Grenades.TryThrow(game.Arena.Player.AimRotation * Vector3.forward))
                            throw new InvalidOperationException("界面巡检无法投掷破片手榴弹");
                        Time.timeScale = 1f;
                        Schedule(Step.ShotGrenadeFlight, 0.35f);
                        break;

                    case Step.ShotGrenadeFlight:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        Capture("05ao_arena_grenade_flight.png");
                        Time.timeScale = 1f;
                        Schedule(Step.ShotGrenadeExplosion, 1.02f);
                        break;

                    case Step.ShotGrenadeExplosion:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        Capture("05ao_arena_grenade_explosion.png");
                        Time.timeScale = 1f;
                        Schedule(Step.WaitEnemySpawn, 4.2f);
                        break;

                    case Step.WaitEnemySpawn:
                    {
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        if (PoseFeaturedEnemy(game.Arena))
                        {
                            Capture("05b_arena_enemies.png");
                            Schedule(Step.ShotCover, 0.35f);
                        }
                        else
                        {
                            Time.timeScale = 1f;
                            Schedule(Step.WaitEnemySpawn, 0.25f);
                        }
                        break;
                    }

                    case Step.ShotCover:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCoverView(game.Arena);
                        Capture("05c_cover_blender.png");
                        Schedule(Step.ShotDoor, 0.35f);
                        break;

                    case Step.ShotDoor:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareDoorView(game.Arena);
                        Capture("05d_door_blender.png");
                        Schedule(Step.ShotArtDetails, 0.35f);
                        break;

                    case Step.ShotArtDetails:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareArtDetailsView(game.Arena);
                        Capture("05e_art_details.png");
                        Schedule(Step.ShotArtCorner, 0.35f);
                        break;

                    case Step.ShotArtCorner:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareArtCornerView(game.Arena);
                        Capture("05f_art_corner.png");
                        Schedule(Step.ShotLocker, 0.35f);
                        break;

                    case Step.ShotLocker:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareLockerView(game.Arena);
                        Capture("05g_supply_locker.png");
                        Schedule(Step.ShotWallScreen, 0.35f);
                        break;

                    case Step.ShotWallScreen:
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareWallScreenView(game.Arena);
                        Capture("05i_wall_screen.png");
                        Schedule(Step.ShotDrops, 0.35f);
                        break;

                    case Step.ShotDrops:
                    {
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        PlayerController player = game.Arena.Player;
                        Vector3 forward = player.transform.forward;
                        forward.y = 0f;
                        forward = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
                        Vector3 right = new Vector3(forward.z, 0f, -forward.x);
                        Vector3 center = player.transform.position + forward * 5f;
                        PickupKind[] kinds =
                        {
                            PickupKind.MiniMedical, PickupKind.MiniAmmo, PickupKind.CreditChip
                        };
                        for (int i = 0; i < kinds.Length; i++)
                        {
                            Vector3 position = center + right * ((i - 1) * 1.35f);
                            position.y = 0.47f;
                            game.Arena.RegisterPickup(Pickup.Create(game.Arena, kinds[i], position, true));
                        }
                        Capture("05h_enemy_drops.png");
                        Schedule(Step.ShotWeaponPickups, 0.35f);
                        break;
                    }

                    case Step.ShotWeaponPickups:
                    {
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        ArenaController arena = game.Arena;
                        PlayerController player = arena.Player;
                        // 相机贴近地面看一排掉落武器与补给箱，清楚核对模型轮廓与材质。
                        // 正值俯角朝下看，三把枪摆在 1.85～2.95 米处才能完整入镜。
                        PrepareCapturePose(arena, 0f, 22f);
                        // 清掉镜头附近的原生拾取物，避免与摆拍的枪模叠在一起。
                        foreach (Pickup existing in arena.ActivePickups.ToArray())
                        {
                            if (existing)
                                existing.gameObject.SetActive(false);
                        }
                        Vector3 playerPos = player.transform.position;
                        Vector3 camRight = Vector3.right;
                        float[] offsetsX = { -1.55f, 0f, 1.65f, -1.15f, 1.15f };
                        float[] dists = { 2.95f, 2.95f, 2.95f, 1.85f, 1.85f };
                        PickupKind[] kinds =
                        {
                            PickupKind.WeaponShotgun, PickupKind.WeaponRailgun, PickupKind.WeaponSniper,
                            PickupKind.Medical, PickupKind.Ammo
                        };
                        for (int i = 0; i < kinds.Length; i++)
                        {
                            Vector3 pos = new Vector3(playerPos.x + camRight.x * offsetsX[i],
                                playerPos.y + 0.30f,
                                playerPos.z + dists[i]);
                            Pickup pickup = Pickup.Create(arena, kinds[i], pos, false);
                            pickup.transform.rotation = Quaternion.identity;
                            arena.RegisterPickup(pickup);
                        }
                        Transform heldRoot = player.PlayerCamera
                            ? player.PlayerCamera.transform.Find("第一人称武器模型")
                            : null;
                        if (heldRoot)
                            heldRoot.gameObject.SetActive(false);
                        Capture("05h2_weapon_pickups.png");
                        Schedule(Step.OpenPause, 0.35f);
                        break;
                    }

                    case Step.OpenPause:
                        KeepPlayerAlive();
                        if (game.Arena.Player.PlayerCamera)
                        {
                            Transform hiddenRoot = game.Arena.Player.PlayerCamera.transform.Find("第一人称武器模型");
                            if (hiddenRoot)
                                hiddenRoot.gameObject.SetActive(true);
                        }
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        game.Arena.Player.Weapons.ServerTrySwitch(0);
                        InvokePrivate(game.Arena, "PauseGame");
                        Schedule(Step.ShotPause, 0.35f);
                        break;

                    case Step.ShotPause:
                        Capture("06_pause.png");
                        Schedule(Step.OpenArenaSettings, 0.35f);
                        break;

                    case Step.OpenArenaSettings:
                    {
                        SettingsPanel panel = FindObjectOfType<SettingsPanel>();
                        if (!panel)
                            throw new InvalidOperationException("训练场找不到设置面板");
                        panel.Open();
                        Schedule(Step.ShotArenaSettings, 0.35f);
                        break;
                    }

                    case Step.ShotArenaSettings:
                        Capture("07_arena_settings.png");
                        Schedule(Step.CloseArenaSettings, 0.35f);
                        break;

                    case Step.CloseArenaSettings:
                    {
                        SettingsPanel panel = FindObjectOfType<SettingsPanel>();
                        if (panel)
                            panel.CloseSilently();
                        Schedule(Step.ResumeFromPause, 0.25f);
                        break;
                    }

                    case Step.ResumeFromPause:
                        InvokePrivate(game.Arena, "ResumeGame");
                        Schedule(Step.ShowVictory, 0.2f);
                        break;

                    case Step.ShowVictory:
                    {
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        HudController hud = FindObjectOfType<HudController>();
                        if (!hud)
                            throw new InvalidOperationException("训练场找不到 HUD");
                        hud.ShowResult(true, game.Arena != null && game.Arena.IsCampaignMode);
                        Schedule(Step.ShotVictory, 0.35f);
                        break;
                    }

                    case Step.ShotVictory:
                        Capture("08_result_victory.png");
                        Schedule(Step.ShowDefeat, 0.35f);
                        break;

                    case Step.ShowDefeat:
                    {
                        HudController hud = FindObjectOfType<HudController>();
                        if (!hud)
                            throw new InvalidOperationException("训练场找不到 HUD");
                        hud.ShowResult(false, game.Arena != null && game.Arena.IsCampaignMode);
                        Schedule(Step.ShotDefeat, 0.35f);
                        break;
                    }

                    case Step.ShotDefeat:
                        Capture("09_result_defeat.png");
                        Schedule(Step.StartCampaignFailure, 0.4f);
                        break;

                    case Step.StartCampaignFailure:
                    {
                        if (!game)
                            throw new InvalidOperationException("找不到 BreachGame 实例");
                        game.Progress.HighestUnlockedStage = Mathf.Max(game.Progress.HighestUnlockedStage, 20);
                        Time.timeScale = 1f;
                        if (!game.StartCampaign(0, 3))
                            throw new InvalidOperationException("无法启动第 3 关战役失败巡检");
                        Schedule(Step.WaitCampaignFailure, 0.45f);
                        break;
                    }

                    case Step.WaitCampaignFailure:
                    {
                        if (SceneManager.GetActiveScene().name != "Arena" || !game || !game.Arena ||
                            !game.Arena.Player || game.Arena.CurrentStage == null ||
                            game.Arena.CurrentStage.Index != 3)
                            return;
                        Time.timeScale = 0f;
                        KeepPlayerAlive();
                        HudController hud = FindObjectOfType<HudController>();
                        if (!hud)
                            throw new InvalidOperationException("战役失败巡检找不到 HUD");
                        hud.ShowResult(false, true, 0, false);
                        if (hud.ResultSecondaryLabel != "调整配置并重试")
                            throw new InvalidOperationException("战役失败页没有显示调整配置入口，当前文本=" +
                                                                hud.ResultSecondaryLabel);
                        Schedule(Step.ShotCampaignFailure, 0.35f);
                        break;
                    }

                    case Step.ShotCampaignFailure:
                        Capture("09b_campaign_defeat_adjust.png");
                        _landmarkIndex = 0;
                        Schedule(Step.StartLandmarkStage, 0.4f);
                        break;

                    case Step.StartLandmarkStage:
                    {
                        if (!BreachGame.Instance)
                            throw new InvalidOperationException("找不到 BreachGame 实例");
                        int stageIndex = LandmarkStages[Mathf.Clamp(_landmarkIndex, 0, LandmarkStages.Length - 1)];
                        BreachGame.Instance.Progress.HighestUnlockedStage = Mathf.Max(
                            BreachGame.Instance.Progress.HighestUnlockedStage, 20);
                        Time.timeScale = 1f;
                        if (!BreachGame.Instance.StartCampaign(0, stageIndex))
                            throw new InvalidOperationException("无法启动第 " + stageIndex + " 关场景展示");
                        Schedule(Step.WaitLandmarkArena, 0.45f);
                        break;
                    }

                    case Step.WaitLandmarkArena:
                    {
                        int stageIndex = LandmarkStages[Mathf.Clamp(_landmarkIndex, 0, LandmarkStages.Length - 1)];
                        if (SceneManager.GetActiveScene().name != "Arena" || !game || !game.Arena ||
                            !game.Arena.Player || game.Arena.CurrentStage == null ||
                            game.Arena.CurrentStage.Index != stageIndex)
                            return;
                        Time.timeScale = 0f;
                        KeepPlayerAlive();
                        PrepareLandmarkView(game.Arena, stageIndex);
                        Schedule(Step.ShotLandmarkStage, 0.45f);
                        break;
                    }

                    case Step.ShotLandmarkStage:
                    {
                        KeepPlayerAlive();
                        string[] fileNames =
                        {
                            "12a_stage_11_broken_rail_hub.png",
                            "12b_stage_12_cryo_pump_ring.png",
                            "12c_stage_13_radar_well.png",
                            "12d_stage_14_outer_command_gallery.png",
                            "12e_stage_15_storm_corridor.png",
                            "12_stage_16_split_bridge.png",
                            "13_stage_17_corner_foundry.png",
                            "14_stage_18_service_trench.png",
                            "15_stage_19_aegis_ring.png",
                            "16_stage_20_eclipse_gate.png",
                            "12f_stage_02_coolant_pump.png",
                            "12g_stage_03_freight_aisles.png",
                            "12h_stage_04_reactor_ring.png",
                            "12i_stage_05_breacher_gate.png",
                            "12j_stage_08_magnetic_dock.png"
                        };
                        int currentIndex = Mathf.Clamp(_landmarkIndex, 0, fileNames.Length - 1);
                        Capture(fileNames[currentIndex]);
                        if (LandmarkStages[currentIndex] == 16)
                        {
                            Schedule(Step.ShotBounty, 0.35f);
                        }
                        else if (_landmarkIndex < LandmarkStages.Length - 1)
                        {
                            _landmarkIndex++;
                            Schedule(Step.StartLandmarkStage, 0.35f);
                        }
                        else
                        {
                            Schedule(Step.StartBossStage, 0.4f);
                        }
                        break;
                    }

                    case Step.ShotBounty:
                    {
                        ArenaController arena = game.Arena;
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareCapturePose(arena, 0f, -2f);
                        Vector3 forward = arena.Player.transform.forward;
                        forward.y = 0f;
                        forward = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
                        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
                        Vector3 position = arena.Player.transform.position + forward * 7.2f + right * 2.2f;
                        position.y = 0.05f;
                        arena.PrepareWaveBounty(0, 4);
                        EnemyController bounty = arena.SpawnEnemy(EnemyKind.Assault, position);
                        arena.NotifyWaveEnemySpawned(bounty);
                        Capture("12b_bounty_target.png");
                        _landmarkIndex++;
                        Schedule(Step.StartLandmarkStage, 0.35f);
                        break;
                    }

                    case Step.StartBossStage:
                    {
                        if (!BreachGame.Instance)
                            throw new InvalidOperationException("找不到 BreachGame 实例");
                        BreachGame.Instance.Progress.HighestUnlockedStage = Mathf.Max(
                            BreachGame.Instance.Progress.HighestUnlockedStage, 5);
                        Time.timeScale = 1f;
                        if (!BreachGame.Instance.StartCampaign(0, 5))
                            throw new InvalidOperationException("无法启动第 5 关首领展示");
                        Schedule(Step.WaitBossArena, 0.4f);
                        break;
                    }

                    case Step.WaitBossArena:
                        if (SceneManager.GetActiveScene().name != "Arena" || !game || !game.Arena ||
                            !game.Arena.Player || game.Arena.CurrentStage == null ||
                            game.Arena.CurrentStage.Index != 5)
                            return;
                        Time.timeScale = 4f;
                        Schedule(Step.AdvanceBossStage, 0.08f);
                        break;

                    case Step.AdvanceBossStage:
                    {
                        ArenaController arena = game.Arena;
                        if (!arena || !arena.Player || arena.Wave == null)
                            return;
                        KeepPlayerAlive();
                        EnemyController boss = null;
                        for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
                        {
                            EnemyController enemy = RuntimeRegistry.Enemies[i];
                            if (enemy && enemy.IsAlive && enemy.Spec != null && enemy.Spec.IsBoss)
                            {
                                boss = enemy;
                                break;
                            }
                        }
                        if (boss)
                        {
                            Time.timeScale = 0f;
                            PrepareCapturePose(arena, 0f, -3f);
                            Vector3 forward = arena.Player.transform.forward;
                            forward.y = 0f;
                            forward = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
                            Vector3 position = arena.Player.transform.position + forward * 8f;
                            position.y = boss.transform.position.y;
                            boss.transform.position = position;
                            Vector3 look = arena.Player.transform.position - boss.transform.position;
                            look.y = 0f;
                            boss.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
                            Capture("10_boss_arena.png");
                            Schedule(Step.ShotBoss, 0.5f);
                            break;
                        }
                        if (arena.Wave.CurrentWaveNumber == 1)
                            KillAliveEnemies(arena);
                        Schedule(Step.AdvanceBossStage, 0.08f);
                        break;
                    }

                    case Step.ShotBoss:
                        Schedule(Step.StartFinalBossStage, 0.4f);
                        break;

                    case Step.StartFinalBossStage:
                    {
                        if (!BreachGame.Instance)
                            throw new InvalidOperationException("找不到 BreachGame 实例");
                        BreachGame.Instance.Progress.HighestUnlockedStage = Mathf.Max(
                            BreachGame.Instance.Progress.HighestUnlockedStage, 20);
                        Time.timeScale = 1f;
                        if (!BreachGame.Instance.StartCampaign(0, 20))
                            throw new InvalidOperationException("无法启动第 20 关终局首领展示");
                        Schedule(Step.WaitFinalBossArena, 0.4f);
                        break;
                    }

                    case Step.WaitFinalBossArena:
                        if (SceneManager.GetActiveScene().name != "Arena" || !game || !game.Arena ||
                            !game.Arena.Player || game.Arena.CurrentStage == null ||
                            game.Arena.CurrentStage.Index != 20)
                            return;
                        Time.timeScale = 4f;
                        Schedule(Step.AdvanceFinalBossStage, 0.08f);
                        break;

                    case Step.AdvanceFinalBossStage:
                    {
                        ArenaController arena = game.Arena;
                        if (!arena || !arena.Player || arena.Wave == null)
                            return;
                        KeepPlayerAlive();
                        EnemyController boss = null;
                        for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
                        {
                            EnemyController enemy = RuntimeRegistry.Enemies[i];
                            if (enemy && enemy.IsAlive && enemy.Spec != null && enemy.Spec.IsBoss)
                            {
                                boss = enemy;
                                break;
                            }
                        }
                        if (boss)
                        {
                            Time.timeScale = 0f;
                            PrepareCapturePose(arena, 0f, -3f);
                            Vector3 forward = arena.Player.transform.forward;
                            forward.y = 0f;
                            forward = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
                            Vector3 position = arena.Player.transform.position + forward * 8f;
                            position.y = boss.transform.position.y;
                            boss.transform.position = position;
                            Vector3 look = arena.Player.transform.position - boss.transform.position;
                            look.y = 0f;
                            boss.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
                            Capture("11_final_boss_arena.png");
                            Schedule(Step.StartBossRush, 0.5f);
                            break;
                        }
                        if (arena.Wave.CurrentWaveNumber == 1)
                            KillAliveEnemies(arena);
                        Schedule(Step.AdvanceFinalBossStage, 0.08f);
                        break;
                    }

                    case Step.StartBossRush:
                        if (!game)
                            throw new InvalidOperationException("找不到 BreachGame 实例");
                        Time.timeScale = 1f;
                        if (!game.StartBossRush(0))
                            throw new InvalidOperationException("无法启动首领连战展示");
                        Schedule(Step.WaitBossRushArena, 0.4f);
                        break;

                    case Step.WaitBossRushArena:
                        if (SceneManager.GetActiveScene().name != "Arena" || !game || !game.Arena ||
                            !game.Arena.Player || !game.Arena.IsBossRushMode)
                        {
                            KeepPlayerAlive();
                            return;
                        }
                        KeepPlayerAlive();
                        Time.timeScale = 4f;
                        Schedule(Step.AdvanceBossRush, 0.08f);
                        break;

                    case Step.AdvanceBossRush:
                    {
                        ArenaController arena = game != null ? game.Arena : null;
                        if (!arena || !arena.Player || arena.Wave == null)
                            return;
                        KeepPlayerAlive();
                        EnemyController boss = null;
                        for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
                        {
                            EnemyController candidate = RuntimeRegistry.Enemies[i];
                            if (candidate && candidate.IsAlive && !candidate.IsRemoteView &&
                                candidate.Spec != null && candidate.Spec.IsBoss)
                            {
                                boss = candidate;
                                break;
                            }
                        }
                        if (boss)
                        {
                            Time.timeScale = 0f;
                            PrepareCapturePose(arena, 0f, -3f);
                            Vector3 forward = arena.Player.transform.forward;
                            forward.y = 0f;
                            forward = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
                            Vector3 position = arena.Player.transform.position + forward * 8f;
                            position.y = boss.transform.position.y;
                            boss.transform.position = position;
                            Vector3 look = arena.Player.transform.position - boss.transform.position;
                            look.y = 0f;
                            boss.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
                            Capture("17_boss_rush_arena.png");
                            Schedule(Step.StartTrainingCapture, 0.5f);
                            break;
                        }
                        Schedule(Step.AdvanceBossRush, 0.08f);
                        break;
                    }

                    case Step.StartTrainingCapture:
                        if (!game)
                            throw new InvalidOperationException("找不到 BreachGame 实例");
                        Time.timeScale = 1f;
                        if (!game.StartTrainingRange(0))
                            throw new InvalidOperationException("无法启动训练靶场巡检");
                        Schedule(Step.WaitTrainingCapture, 0.4f);
                        break;

                    case Step.WaitTrainingCapture:
                    {
                        ArenaController arena = game != null ? game.Arena : null;
                        if (SceneManager.GetActiveScene().name != "Arena" || !arena || !arena.Player ||
                            !arena.IsTrainingMode)
                        {
                            KeepPlayerAlive();
                            return;
                        }
                        KeepPlayerAlive();
                        PrepareTrainingRangeView(arena);
                        FireTrainingRangeShot(arena);
                        Schedule(Step.ShotTrainingCapture, 1.2f);
                        break;
                    }

                    case Step.ShotTrainingCapture:
                    {
                        ArenaController arena = game != null ? game.Arena : null;
                        if (!arena || !arena.Player)
                            return;
                        KeepPlayerAlive();
                        Time.timeScale = 0f;
                        PrepareTrainingRangeView(arena);
                        Capture("18_training_range.png");
                        Schedule(Step.OpenTrainingPause, 0.4f);
                        break;
                    }

                    case Step.OpenTrainingPause:
                    {
                        ArenaController arena = game != null ? game.Arena : null;
                        if (!arena || !arena.Player)
                            return;
                        InvokePrivate(arena, "PauseGame");
                        Schedule(Step.ShotTrainingPause, 0.35f);
                        break;
                    }

                    case Step.ShotTrainingPause:
                    {
                        HudController hud = UnityEngine.Object.FindObjectOfType<HudController>();
                        if (!hud || !hud.PauseVisible)
                            throw new InvalidOperationException("训练暂停界面没有保持可见");
                        Capture("18b_training_pause.png");
                        Schedule(Step.FinishTrainingCapture, 0.25f);
                        break;
                    }

                    case Step.FinishTrainingCapture:
                    {
                        ArenaController arena = game != null ? game.Arena : null;
                        if (!arena || !arena.IsTrainingMode)
                            throw new InvalidOperationException("训练报告巡检找不到训练场");
                        arena.FinishTrainingSession();
                        Schedule(Step.ShotTrainingReport, 0.4f);
                        break;
                    }

                    case Step.ShotTrainingReport:
                        Capture("18c_training_report.png");
                        Schedule(Step.StartEndlessCapture, 0.4f);
                        break;

                    case Step.StartEndlessCapture:
                        if (!game)
                            throw new InvalidOperationException("找不到 BreachGame 实例");
                        Time.timeScale = 1f;
                        if (!game.StartEndless(0))
                            throw new InvalidOperationException("无法启动无尽生存巡检");
                        Schedule(Step.WaitEndlessCapture, 0.4f);
                        break;

                    case Step.WaitEndlessCapture:
                    {
                        ArenaController arena = game != null ? game.Arena : null;
                        if (SceneManager.GetActiveScene().name != "Arena" || !arena || !arena.Player ||
                            !arena.IsEndlessMode)
                        {
                            KeepPlayerAlive();
                            return;
                        }
                        KeepPlayerAlive();
                        if (arena.AliveEnemyCount <= 0)
                            return;
                        Time.timeScale = 0f;
                        PrepareCapturePose(arena, 0f, -2f);
                        PoseFeaturedEnemy(arena);
                        Capture("19_endless_wave.png");
                        Schedule(Step.PrepareEndlessUpgrade, 0.45f);
                        break;
                    }

                    case Step.PrepareEndlessUpgrade:
                    {
                        ArenaController arena = game != null ? game.Arena : null;
                        if (!arena || !arena.Player || arena.Wave == null)
                            throw new InvalidOperationException("无尽强化巡检找不到竞技场");
                        Time.timeScale = 1f;
                        KeepPlayerAlive();
                        int safety = 0;
                        while (!arena.Wave.AwaitingUpgrade && safety++ < 600)
                        {
                            arena.Wave.Tick(0.6f);
                            KillAliveEnemies(arena);
                        }
                        if (!arena.Wave.AwaitingUpgrade || !arena.IsEndlessChoiceOpen)
                            throw new InvalidOperationException("无尽清波后没有打开三选一强化");
                        Time.timeScale = 0f;
                        Schedule(Step.ShotEndlessUpgrade, 0.25f);
                        break;
                    }

                    case Step.ShotEndlessUpgrade:
                        Time.timeScale = 0f;
                        PrepareCapturePose(game.Arena, 0f, -2f);
                        Capture("20_endless_upgrade.png");
                        Schedule(Step.AdvanceToElite, 0.05f);
                        break;

                    case Step.AdvanceToElite:
                    {
                        ArenaController arena = game != null ? game.Arena : null;
                        if (!arena || !arena.Player || arena.Wave == null || !arena.IsEndlessChoiceOpen)
                            throw new InvalidOperationException("无尽精英巡检缺少强化选择状态");
                        arena.ChooseEndlessUpgrade(0);
                        int safety = 0;
                        while (arena.Wave.CurrentWaveNumber < 3 && safety++ < 700)
                        {
                            arena.Wave.Tick(0.65f);
                            KillAliveEnemies(arena);
                            while (arena.Wave.AwaitingUpgrade)
                                arena.ChooseEndlessUpgrade(0);
                        }
                        if (arena.Wave.CurrentWaveNumber != 3)
                            throw new InvalidOperationException("无法推进到第三波精英事件");

                        Time.timeScale = 0f;
                        EnemyController elite = null;
                        safety = 0;
                        while (!elite && safety++ < 240)
                        {
                            arena.Wave.Tick(0.35f);
                            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
                            {
                                EnemyController candidate = RuntimeRegistry.Enemies[i];
                                if (candidate && candidate.IsAlive && candidate.IsElite)
                                {
                                    elite = candidate;
                                    break;
                                }
                            }
                        }
                        if (!elite)
                            throw new InvalidOperationException("第三波没有生成精英敌人");
                        KeepPlayerAlive();
                        PrepareCapturePose(arena, 0f, -2f);
                        PoseFeaturedEnemy(arena);
                        Schedule(Step.ShotElite, 0.25f);
                        break;
                    }

                    case Step.ShotElite:
                        Time.timeScale = 0f;
                        Capture("20b_endless_elite.png");
                        Schedule(Step.PrepareEliteFeedback, 0.1f);
                        break;

                    case Step.PrepareEliteFeedback:
                    {
                        ArenaController arena = game != null ? game.Arena : null;
                        if (!arena || !arena.Player)
                            throw new InvalidOperationException("精英命中反馈巡检缺少竞技场");
                        EnemyController elite = null;
                        for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
                        {
                            EnemyController candidate = RuntimeRegistry.Enemies[i];
                            if (candidate && candidate.IsAlive && candidate.IsElite)
                            {
                                elite = candidate;
                                break;
                            }
                        }
                        if (!elite)
                            throw new InvalidOperationException("精英命中反馈巡检找不到存活精英");
                        HudController hud = FindObjectOfType<HudController>();
                        if (!hud)
                            throw new InvalidOperationException("精英命中反馈巡检找不到 HUD");
                        Time.timeScale = 0f;
                        elite.NotifyAttackReveal(1f);
                        hud.NotifyHit(false, false, 42f, true, elite.TargetPoint);
                        hud.Refresh(0.1f, false);
                        if (hud.ActiveDamageNumberCount <= 0)
                            throw new InvalidOperationException("精英命中反馈巡检没有生成浮动伤害数字");
                        Capture("20c_endless_elite_feedback.png");
                        Schedule(Step.PrepareMeleeShowcase, 0.25f);
                        break;
                    }

                    case Step.PrepareMeleeShowcase:
                    {
                        ArenaController arena = game != null ? game.Arena : null;
                        if (!arena || !arena.Player)
                            throw new InvalidOperationException("元素近战巡检缺少竞技场");
                        Time.timeScale = 1f;
                        KeepPlayerAlive();
                        if (arena.Wave != null)
                            arena.Wave.Stop();
                        KillAliveEnemies(arena);
                        for (int p = 0; p < arena.ActivePickups.Count; p++)
                            if (arena.ActivePickups[p])
                                arena.ActivePickups[p].gameObject.SetActive(false);

                        Vector3 leftPos, midPos, rightPos;
                        // 直接用前一张无尽巡检的走廊正面机位，保证正前方笔直无遮挡。
                        PrepareCapturePose(arena, 0f, -1f);
                        Transform playerTransform = arena.Player.transform;
                        Vector3 fwd = Vector3.ProjectOnPlane(playerTransform.forward, Vector3.up).normalized;
                        Vector3 rightDir = Vector3.Cross(Vector3.up, fwd).normalized;
                        Vector3 basePos = playerTransform.position;
                        midPos = GroundOnFloor(basePos + fwd * 7.2f);
                        leftPos = GroundOnFloor(basePos + fwd * 7.2f - rightDir * 3.4f);
                        rightPos = GroundOnFloor(basePos + fwd * 7.2f + rightDir * 3.4f);

                        EnemyKind[] showcaseKinds =
                        {
                            EnemyKind.FlameRaider, EnemyKind.FrostBruiser, EnemyKind.ShockStalker
                        };
                        Vector3[] showcasePositions = { leftPos, midPos, rightPos };
                        for (int i = 0; i < showcaseKinds.Length; i++)
                        {
                            EnemyController melee = arena.SpawnEnemy(showcaseKinds[i], showcasePositions[i]);
                            Vector3 look = arena.Player.transform.position - melee.transform.position;
                            look.y = 0f;
                            if (look.sqrMagnitude > 0.01f)
                                melee.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
                            melee.SetTelegraph(true);
                        }
                        arena.Player.ClearElementStatuses();
                        arena.Player.ApplyElementStatus(ElementEffectKind.Burn, 4f, 6f, 0f);
                        KeepPlayerAlive();
                        Physics.SyncTransforms();
                        Time.timeScale = 0f;
                        Schedule(Step.ShotMeleeShowcase, 0.4f);
                        break;
                    }

                    case Step.ShotMeleeShowcase:
                        Time.timeScale = 0f;
                        Capture("21_element_melee.png");
                        if (game && game.Arena && game.Arena.Player)
                            game.Arena.Player.ClearElementStatuses();
                        Time.timeScale = 1f;
                        Schedule(Step.PreparePlayerPanShowcase, 0.1f);
                        break;

                    case Step.PreparePlayerPanShowcase:
                    {
                        ArenaController arena = game != null ? game.Arena : null;
                        if (!arena || !arena.Player || !arena.Player.Melee)
                            throw new InvalidOperationException("平底锅巡检缺少竞技场或近战组件");
                        Time.timeScale = 1f;
                        if (arena.Wave != null)
                            arena.Wave.Stop();
                        KillAliveEnemies(arena);
                        PrepareCapturePose(arena, 0f, -1f);
                        arena.Player.ClearElementStatuses();
                        KeepPlayerAlive();
                        arena.Player.Melee.ResetForCleanup();
                        if (!arena.Player.Melee.TryAttack())
                            throw new InvalidOperationException("平底锅巡检无法触发近战挥击");
                        Time.timeScale = 0f;
                        Schedule(Step.ShotPlayerPanShowcase, 0.08f);
                        break;
                    }

                    case Step.ShotPlayerPanShowcase:
                        Time.timeScale = 0f;
                        Capture("22_player_frying_pan.png");
                        Time.timeScale = 1f;
                        Schedule(Step.Done, 0.1f);
                        break;

                    case Step.Done:
                        Time.timeScale = 1f;
                        WriteReport("PASSED", null);
                        _finished = true;
                        Application.Quit(0);
                        break;
                }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private void Schedule(Step next, float delaySeconds)
        {
            _step = next;
            _nextAt = Time.realtimeSinceStartup + delaySeconds;
        }

        private void KeepPlayerAlive()
        {
            BreachGame game = BreachGame.Instance;
            if (game && game.Arena && game.Arena.Player && game.Arena.Player.IsAlive)
                game.Arena.Player.Health.Heal(999f);
        }

        private static void KillAliveEnemies(ArenaController arena)
        {
            if (!arena || !arena.Player)
                return;
            for (int i = RuntimeRegistry.Enemies.Count - 1; i >= 0; i--)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive)
                    continue;
                DamageInfo kill = new DamageInfo
                {
                    SourceTeam = Team.PlayerTeam,
                    PlayerSource = arena.Player,
                    Amount = 9999f,
                    Point = enemy.AimTransform.position,
                    Direction = Vector3.forward,
                    HitZone = HitZoneType.Torso,
                    SourceName = "界面巡检推进波次"
                };
                DamageSystem.Apply(enemy, in kill);
            }
        }

        private static bool PoseFeaturedEnemy(ArenaController arena)
        {
            if (!arena || !arena.Player)
                return false;
            EnemyController featured = null;
            for (int i = 0; i < RuntimeRegistry.Enemies.Count; i++)
            {
                EnemyController enemy = RuntimeRegistry.Enemies[i];
                if (!enemy || !enemy.IsAlive || enemy.Spec == null || enemy.Spec.IsBoss)
                    continue;
                if (featured == null || enemy.Spec.MaxHealth > featured.Spec.MaxHealth)
                    featured = enemy;
            }
            if (!featured)
                return false;

            Transform player = arena.Player.transform;
            Vector3 forward = player.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 position = player.position + forward * 6.4f + right * 1.85f;
            position.y = featured.transform.position.y;
            featured.transform.position = position;
            Vector3 look = player.position - position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
                featured.transform.rotation = Quaternion.LookRotation(look.normalized, Vector3.up);
            return true;
        }

        private static void PrepareCapturePose(ArenaController arena, float yaw, float pitch)
        {
            if (!arena || !arena.Player)
                return;
            PlayerController player = arena.Player;
            CharacterController controller = player.Controller;
            if (controller)
                controller.enabled = false;
            player.transform.position = new Vector3(0f, 0.05f, -15.2f * GameRules.ArenaScaleZ);
            player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (controller)
                controller.enabled = true;
            SetPrivateField(player, "_yaw", yaw);
            SetPrivateField(player, "_pitch", pitch);
            SetPrivateField(player, "_shake", 0f);
            SetPrivateField(player, "_lastMoveWorld", Vector3.zero);
            SetPrivateField(player, "_dashIntent", Vector3.zero);
            Physics.SyncTransforms();
        }

        private static Vector3 GroundOnFloor(Vector3 position)
        {
            if (Physics.Raycast(new Vector3(position.x, 28f, position.z), Vector3.down, out RaycastHit hit, 60f,
                    Layers.GroundMask, QueryTriggerInteraction.Ignore))
                return hit.point + Vector3.up * 0.03f;
            position.y = 0.05f;
            return position;
        }

        private static void PrepareLandmarkView(ArenaController arena, int stageIndex)
        {
            Vector3 position;
            Vector3 target;
            switch (stageIndex)
            {
                case 2:
                    position = new Vector3(0f, 0.05f, -15.2f * GameRules.ArenaScaleZ);
                    target = new Vector3(0f, 1.5f, 0.5f * GameRules.ArenaScaleZ);
                    break;
                case 3:
                    position = new Vector3(0f, 0.05f, -15.8f * GameRules.ArenaScaleZ);
                    target = new Vector3(0f, 1.9f, 1.2f * GameRules.ArenaScaleZ);
                    break;
                case 4:
                    position = new Vector3(0f, 0.05f, -15.8f * GameRules.ArenaScaleZ);
                    target = new Vector3(0f, 1.8f, 2.4f * GameRules.ArenaScaleZ);
                    break;
                case 5:
                    position = new Vector3(0f, 0.05f, -15.6f * GameRules.ArenaScaleZ);
                    target = new Vector3(0f, 3.2f, 1.4f * GameRules.ArenaScaleZ);
                    break;
                case 8:
                    position = new Vector3(4.2f * GameRules.ArenaScaleX, 0.05f, -15.0f * GameRules.ArenaScaleZ);
                    target = new Vector3(-1.5f, 1.8f, 2.0f * GameRules.ArenaScaleZ);
                    break;
                case 11:
                    position = new Vector3(0f, 0.05f, -15.8f * GameRules.ArenaScaleZ);
                    target = new Vector3(0f, 1.8f, 1.0f * GameRules.ArenaScaleZ);
                    break;
                case 12:
                    position = new Vector3(0f, 0.05f, -15.8f * GameRules.ArenaScaleZ);
                    target = new Vector3(0f, 1.5f, 1.2f * GameRules.ArenaScaleZ);
                    break;
                case 13:
                    position = new Vector3(0f, 0.05f, -15.8f * GameRules.ArenaScaleZ);
                    target = new Vector3(0f, 2.2f, 0.8f * GameRules.ArenaScaleZ);
                    break;
                case 14:
                    position = new Vector3(0f, 0.05f, -15.8f * GameRules.ArenaScaleZ);
                    target = new Vector3(0f, 2.0f, 0f);
                    break;
                case 15:
                    position = new Vector3(0f, 0.05f, -15.8f * GameRules.ArenaScaleZ);
                    target = new Vector3(0f, 2.8f, 2.0f * GameRules.ArenaScaleZ);
                    break;
                case 16:
                    position = new Vector3(0f, 0.05f, -15.8f * GameRules.ArenaScaleZ);
                    target = new Vector3(0f, 4.7f, 0.8f * GameRules.ArenaScaleZ);
                    break;
                case 17:
                    position = new Vector3(-12.2f * GameRules.ArenaScaleX, 0.05f,
                        -15.0f * GameRules.ArenaScaleZ);
                    target = new Vector3(0f, 2.8f, 2.0f * GameRules.ArenaScaleZ);
                    break;
                case 18:
                    position = new Vector3(0f, 0.05f, -15.8f * GameRules.ArenaScaleZ);
                    target = new Vector3(0f, 3.0f, 0.2f * GameRules.ArenaScaleZ);
                    break;
                case 19:
                    position = new Vector3(0f, 0.05f, -16.0f * GameRules.ArenaScaleZ);
                    target = new Vector3(0f, 3.1f, 2.0f * GameRules.ArenaScaleZ);
                    break;
                default:
                    position = new Vector3(-3.8f * GameRules.ArenaScaleX, 0.05f,
                        -15.5f * GameRules.ArenaScaleZ);
                    target = new Vector3(0f, 3.1f, 3.0f * GameRules.ArenaScaleZ);
                    break;
            }
            PrepareViewAt(arena, position, target, 0);
            SetAimForCapture(arena.Player, false);
        }

        private static void SetAimForCapture(PlayerController player, bool aiming)
        {
            if (!player || !player.Weapons)
                return;
            player.Weapons.DiagnosticSetAiming(aiming);
            player.Weapons.TickViewModel(0.5f, false);
            player.Weapons.TickViewModel(0.5f, false);
        }

        private static void PrepareCoverView(ArenaController arena)
        {
            GameObject cover = GameObject.Find("西侧掩体A Blender 外观");
            if (!cover)
                throw new InvalidOperationException("场景中找不到西侧掩体 Blender 外观");
            Renderer renderer = cover.GetComponentInChildren<Renderer>();
            if (!renderer)
                throw new InvalidOperationException("西侧掩体缺少渲染器");
            Vector3 target = renderer.bounds.center;
            PrepareViewAt(arena, new Vector3(target.x, 0.05f, target.z - 5.2f), target, 0);
        }

        private static void PrepareDoorView(ArenaController arena)
        {
            GameObject door = GameObject.Find("东通道 Blender 门框");
            if (!door)
                throw new InvalidOperationException("场景中找不到东通道 Blender 门框");
            Renderer renderer = door.GetComponentInChildren<Renderer>();
            if (!renderer)
                throw new InvalidOperationException("东通道门框缺少渲染器");
            Vector3 target = renderer.bounds.center;
            PrepareViewAt(arena, new Vector3(target.x - 6f, 0.05f, target.z), target, 0);
        }

        private static void PrepareArtDetailsView(ArenaController arena)
        {
            // 朝向西北角，同框检查墙面贴片、吊装灯与远处景观件的整体关系。
            Vector3 position = new Vector3(1.5f * GameRules.ArenaScaleX, 0.05f, 4.5f * GameRules.ArenaScaleZ);
            Vector3 target = new Vector3(-10.5f * GameRules.ArenaScaleX, 2.25f, 13.0f * GameRules.ArenaScaleZ);
            PrepareViewAt(arena, position, target, 0);
        }

        private static void PrepareTrainingRangeView(ArenaController arena)
        {
            // 从场地后侧正视中央靶位，同时带出两侧远程靶与 HUD 训练统计。
            Vector3 position = new Vector3(0f, 0.05f, -11.5f * GameRules.ArenaScaleZ);
            Vector3 target = new Vector3(0f, 2.65f, 1.2f * GameRules.ArenaScaleZ);
            PrepareViewAt(arena, position, target, 0);
        }

        private static void FireTrainingRangeShot(ArenaController arena)
        {
            PlayerController player = arena != null ? arena.Player : null;
            if (!player || !player.Weapons || arena.TrainingTargets.Count == 0)
                return;

            TrainingTarget target = arena.TrainingTargets[0];
            Vector3 point = target.AimTransform.position;
            Vector3 origin = point + Vector3.back * 3f;
            Physics.SyncTransforms();
            bool fired = player.Weapons.ServerTryFire(0, origin, point - origin, true,
                out ShotOutcome outcome);
            if (!fired || !outcome.HitEnemy)
                throw new InvalidOperationException("训练巡检的真实射击没有命中一号靶");
        }

        private static void PrepareArtCornerView(ArenaController arena)
        {
            // 靠近西北角，检查壁挂排风机、北墙补给柜和墙边贴片的实际比例与朝向。
            Vector3 position = new Vector3(-14.0f * GameRules.ArenaScaleX, 0.05f, 5.0f * GameRules.ArenaScaleZ);
            Vector3 target = new Vector3(-18.0f * GameRules.ArenaScaleX, 1.75f, 13.5f * GameRules.ArenaScaleZ);
            PrepareViewAt(arena, position, target, 0);
        }

        private static void PrepareLockerView(ArenaController arena)
        {
            // 从场地内斜看北墙西侧补给柜，确认正面柜门、顶部箱体和墙面贴片朝向。
            Vector3 position = new Vector3(-11.5f * GameRules.ArenaScaleX, 0.05f, 11.5f * GameRules.ArenaScaleZ);
            Vector3 target = new Vector3(-16.2f * GameRules.ArenaScaleX, 1.35f, 17.78f * GameRules.ArenaScaleZ);
            PrepareViewAt(arena, position, target, 0);
        }

        private static void PrepareWallScreenView(ArenaController arena)
        {
            // 从场地东南侧斜看北墙高位战术屏，检查屏幕内容、外框和上层厂房比例。
            Vector3 position = new Vector3(-4.5f * GameRules.ArenaScaleX, 0.05f, -12.5f * GameRules.ArenaScaleZ);
            Vector3 target = new Vector3(0f, 6.15f, 17.9f * GameRules.ArenaScaleZ);
            PrepareViewAt(arena, position, target, 0);
        }

        private static void PrepareViewAt(ArenaController arena, Vector3 position, Vector3 target, int weaponIndex)
        {
            PlayerController player = arena.Player;
            if (weaponIndex >= 0 && weaponIndex < player.Weapons.WeaponCount)
                player.Weapons.ServerTrySwitch((byte)weaponIndex);
            CharacterController controller = player.Controller;
            if (controller)
                controller.enabled = false;
            player.transform.position = position;
            Vector3 eye = position + Vector3.up * 1.62f;
            Vector3 direction = (target - eye).normalized;
            float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            float pitch = -Mathf.Asin(Mathf.Clamp(direction.y, -1f, 1f)) * Mathf.Rad2Deg;
            player.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (controller)
                controller.enabled = true;
            SetPrivateField(player, "_yaw", yaw);
            SetPrivateField(player, "_pitch", pitch);
            SetPrivateField(player, "_shake", 0f);
            SetPrivateField(player, "_lastMoveWorld", Vector3.zero);
            SetPrivateField(player, "_dashIntent", Vector3.zero);
            Physics.SyncTransforms();
        }

        private void Capture(string fileName)
        {
            string path = Path.Combine(_outputDir, fileName);
            _shots.Add(path);
            Type captureType = Type.GetType("UnityEngine.ScreenCapture, UnityEngine.ScreenCaptureModule");
            MethodInfo method = captureType != null
                ? captureType.GetMethod("CaptureScreenshot", new[] { typeof(string), typeof(int) })
                : null;
            if (method == null)
                throw new InvalidOperationException("当前构建无法调用 ScreenCapture.CaptureScreenshot");
            method.Invoke(null, new object[] { path, 1 });
        }

        private static Button FindButton(string objectName)
        {
            GameObject go = GameObject.Find(objectName);
            return go ? go.GetComponent<Button>() : null;
        }

        private static void InvokePrivate(object target, string methodName)
        {
            if (target == null)
                throw new InvalidOperationException("调用 " + methodName + " 时目标对象为空");
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (method == null)
                throw new MissingMethodException(target.GetType().Name, methodName);
            method.Invoke(target, null);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            if (target == null)
                throw new InvalidOperationException("写入 " + fieldName + " 时目标对象为空");
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null)
                throw new MissingFieldException(target.GetType().Name, fieldName);
            field.SetValue(target, value);
        }

        private void Fail(Exception exception)
        {
            if (_finished)
                return;
            _finished = true;
            Time.timeScale = 1f;
            WriteReport("FAILED", exception);
            Debug.LogException(exception);
            Application.Quit(1);
        }

        private void WriteReport(string status, Exception exception)
        {
            try
            {
                StringBuilder builder = new StringBuilder(512);
                builder.AppendLine(status);
                builder.AppendLine("STEP=" + _step);
                builder.AppendLine("OUTPUT_DIR=" + _outputDir);
                for (int i = 0; i < _shots.Count; i++)
                    builder.AppendLine("SHOT=" + _shots[i]);
                if (exception != null)
                    builder.AppendLine(exception.ToString());
                File.WriteAllText(_reportPath, builder.ToString(), new UTF8Encoding(false));
            }
            catch (Exception writeException)
            {
                Debug.LogException(writeException);
            }
        }

        private static bool HasArg(string[] args, string key)
        {
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        private static string ReadArg(string[] args, string key, string fallback)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], key, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            return fallback;
        }
    }
}
#endif
