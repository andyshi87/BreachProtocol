using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BreachProtocol
{
    public enum InputBindingScheme
    {
        KeyboardMouse = 0,
        Gamepad = 1
    }

    public sealed class BreachInput : MonoBehaviour
    {
        private const string InputOverridesKey = "bp.inputOverrides";
        // 摇杆输入是每秒方向的模拟量，需要按帧时间放大到与鼠标像素位移相近的视角变化速度。
        private const float GamepadLookScale = 1200f;
        private InputActionAsset _runtimeAsset;
        private InputActionAsset _boundAsset;
        private InputActionMap _playerMap;
        private InputActionMap _uiMap;
        private InputAction _move;
        private InputAction _look;
        private InputAction _fire;
        private InputAction _aim;
        private InputAction _reload;
        private InputAction _melee;
        private InputAction _callAlly;
        private InputAction _allyFollow;
        private InputAction _allyHold;
        private InputAction _allyReturn;
        private InputAction _sprint;
        private InputAction _jump;
        private InputAction _crouch;
        private InputAction _weapon1;
        private InputAction _weapon2;
        private InputAction _weapon3;
        private InputAction _weapon4;
        private InputAction _weapon5;
        private InputAction _abilityQ;
        private InputAction _abilityE;
        private InputAction _throwGrenade;
        private InputAction _ultimate;
        private InputAction _scoreboard;
        private InputAction _pause;
        private InputAction _uiCancel;
        private InputActionRebindingExtensions.RebindingOperation _activeRebind;
        private bool _allyCommandMode;

        private bool InputFocused => Application.isEditor || Application.isBatchMode || Application.isFocused;
        private bool GameplayInputEnabled => InputFocused && GameplayEnabled;
        private bool UiInputEnabled => InputFocused && _uiMap != null && _uiMap.enabled;

        // 关闭 Player 映射或窗口失焦后一律返回空输入，避免菜单和后台窗口中的残留按键驱动角色。
        public Vector2 Move => GameplayInputEnabled && _move != null ? _move.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 Look
        {
            get
            {
                if (!GameplayInputEnabled || _look == null)
                    return Vector2.zero;
                Vector2 value = _look.ReadValue<Vector2>();
                if (_look.activeControl != null && _look.activeControl.device is Gamepad)
                    value *= GamepadLookScale * Time.deltaTime;
                return value;
            }
        }
        public bool FireHeld => GameplayInputEnabled && _fire != null && _fire.IsPressed();
        public bool FirePressedThisFrame => GameplayInputEnabled && _fire != null && _fire.WasPressedThisFrame();
        public bool AimHeld => GameplayInputEnabled && _aim != null && _aim.IsPressed();
        public bool ReloadPressedThisFrame => GameplayInputEnabled && _reload != null && _reload.WasPressedThisFrame();
        public bool MeleePressedThisFrame => GameplayInputEnabled && _melee != null && _melee.WasPressedThisFrame();
        public bool CallAllyPressedThisFrame =>
            GameplayInputEnabled && _callAlly != null && _callAlly.WasPressedThisFrame();
        public bool AllyFollowPressedThisFrame =>
            GameplayInputEnabled && _allyFollow != null && _allyFollow.WasPressedThisFrame();
        public bool AllyHoldPressedThisFrame =>
            GameplayInputEnabled && _allyHold != null && _allyHold.WasPressedThisFrame();
        public bool AllyReturnPressedThisFrame =>
            GameplayInputEnabled && _allyReturn != null && _allyReturn.WasPressedThisFrame();
        public bool AllyCommandMode => _allyCommandMode;
        public bool SprintHeld => GameplayInputEnabled && _sprint != null && _sprint.IsPressed();
        public bool JumpPressedThisFrame => GameplayInputEnabled && _jump != null && _jump.WasPressedThisFrame();
        public bool CrouchHeld => GameplayInputEnabled && _crouch != null && _crouch.IsPressed();
        public bool Weapon1PressedThisFrame => GameplayInputEnabled && _weapon1 != null && _weapon1.WasPressedThisFrame() &&
                                               !(AllyCommandMode && IsGamepadControl(_weapon1));
        public bool Weapon2PressedThisFrame => GameplayInputEnabled && _weapon2 != null && _weapon2.WasPressedThisFrame() &&
                                               !(AllyCommandMode && IsGamepadControl(_weapon2));
        public bool Weapon3PressedThisFrame => GameplayInputEnabled && _weapon3 != null && _weapon3.WasPressedThisFrame() &&
                                               !(AllyCommandMode && IsGamepadControl(_weapon3));
        public bool Weapon4PressedThisFrame => GameplayInputEnabled && _weapon4 != null && _weapon4.WasPressedThisFrame() &&
                                               !(AllyCommandMode && IsGamepadControl(_weapon4));
        public bool Weapon5PressedThisFrame => GameplayInputEnabled && _weapon5 != null && _weapon5.WasPressedThisFrame();
        public bool AbilityQPressedThisFrame => GameplayInputEnabled && _abilityQ != null && _abilityQ.WasPressedThisFrame();
        public bool AbilityEPressedThisFrame => GameplayInputEnabled && _abilityE != null && _abilityE.WasPressedThisFrame();
        public bool ThrowGrenadePressedThisFrame =>
            GameplayInputEnabled && _throwGrenade != null && _throwGrenade.WasPressedThisFrame();
        public bool UltimatePressedThisFrame => GameplayInputEnabled && _ultimate != null && _ultimate.WasPressedThisFrame();
        public bool ScoreboardHeld => GameplayInputEnabled && _scoreboard != null && _scoreboard.IsPressed();
        public bool PausePressedThisFrame => GameplayInputEnabled && _pause != null && _pause.WasPressedThisFrame();
        public bool UiCancelPressedThisFrame =>
            UiInputEnabled && _uiCancel != null && _uiCancel.WasPressedThisFrame();
        public bool GameplayEnabled => _playerMap != null && _playerMap.enabled;

        public void Initialize(InputActionAsset preferredAsset)
        {
            InputActionAsset asset = InputSystem.actions;
            if (!HasRequiredActions(asset))
                asset = preferredAsset;
            if (!HasRequiredActions(asset))
                asset = Resources.Load<InputActionAsset>("InputSystem_Actions");
            if (!HasRequiredActions(asset))
            {
                _runtimeAsset = CreateFallbackAsset();
                asset = _runtimeAsset;
            }
            else if (!HasGamepadBindings(asset))
            {
                // 旧版输入资产没有手柄绑定时复制一份再补绑定，避免改写项目共享的输入资产。
                asset = Instantiate(asset);
                _runtimeAsset = asset;
                EnsureGamepadBindings(asset);
            }
            _boundAsset = asset;
            string overridesJson = PlayerPrefs.GetString(InputOverridesKey, string.Empty);
            if (!string.IsNullOrEmpty(overridesJson))
                asset.LoadBindingOverridesFromJson(overridesJson);

            _playerMap = asset.FindActionMap("Player", true);
            _uiMap = asset.FindActionMap("UI", true);
            _move = _playerMap.FindAction("Move", true);
            _look = _playerMap.FindAction("Look", true);
            _fire = _playerMap.FindAction("Fire", true);
            _aim = _playerMap.FindAction("Aim", true);
            _reload = _playerMap.FindAction("Reload", true);
            _melee = _playerMap.FindAction("Melee", true);
            _callAlly = _playerMap.FindAction("CallAlly", true);
            _allyFollow = _playerMap.FindAction("AllyFollow", true);
            _allyHold = _playerMap.FindAction("AllyHold", true);
            _allyReturn = _playerMap.FindAction("AllyReturn", true);
            _sprint = _playerMap.FindAction("Sprint", true);
            _jump = _playerMap.FindAction("Jump", true);
            _crouch = _playerMap.FindAction("Crouch", true);
            _weapon1 = _playerMap.FindAction("Weapon1", true);
            _weapon2 = _playerMap.FindAction("Weapon2", true);
            _weapon3 = _playerMap.FindAction("Weapon3", true);
            _weapon4 = _playerMap.FindAction("Weapon4", true);
            _weapon5 = _playerMap.FindAction("Weapon5", true);
            _abilityQ = _playerMap.FindAction("AbilityQ", true);
            _abilityE = _playerMap.FindAction("AbilityE", true);
            _throwGrenade = _playerMap.FindAction("ThrowGrenade", true);
            _ultimate = _playerMap.FindAction("Ultimate", true);
            _scoreboard = _playerMap.FindAction("Scoreboard", true);
            _pause = _playerMap.FindAction("Pause", true);
            _uiCancel = _uiMap.FindAction("Cancel", true);
        }

        public void SaveBindingOverrides()
        {
            if (_boundAsset == null)
                return;
            PlayerPrefs.SetString(InputOverridesKey, _boundAsset.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }

        public void SetAllyCommandMode(bool active)
        {
            _allyCommandMode = active;
        }

        private static bool IsGamepadControl(InputAction action)
        {
            return action != null && action.activeControl != null && action.activeControl.device is Gamepad;
        }

        public void ResetBindingOverrides()
        {
            PlayerPrefs.DeleteKey(InputOverridesKey);
            PlayerPrefs.Save();
            if (_boundAsset != null)
                _boundAsset.RemoveAllBindingOverrides();
        }

        public void ResetBindingOverrides(InputBindingScheme scheme)
        {
            if (_boundAsset == null || _playerMap == null)
                return;
            foreach (InputAction action in _playerMap.actions)
            {
                int index = FindBindingIndex(action, scheme);
                if (index >= 0)
                    action.RemoveBindingOverride(index);
            }
            SaveBindingOverrides();
        }

        public string GetKeyBindingLabel(string actionName)
        {
            return GetBindingLabel(actionName, InputBindingScheme.KeyboardMouse);
        }

        public string GetBindingLabel(string actionName, InputBindingScheme scheme)
        {
            InputAction action = _playerMap != null ? _playerMap.FindAction(actionName, false) : null;
            int index = FindBindingIndex(action, scheme);
            if (action == null || index < 0)
                return "未绑定";
            return BindingDisplayLabel(action, index);
        }

        public bool BeginKeyRebind(string actionName, Action<bool> completed)
        {
            return BeginRebind(actionName, InputBindingScheme.KeyboardMouse, completed);
        }

        public bool BeginRebind(string actionName, InputBindingScheme scheme, Action<bool> completed)
        {
            InputAction action = _playerMap != null ? _playerMap.FindAction(actionName, false) : null;
            int index = FindBindingIndex(action, scheme);
            if (action == null || index < 0)
            {
                completed?.Invoke(false);
                return false;
            }

            CancelKeyRebind();
            bool restoreEnabled = action.enabled;
            bool restoreUiEnabled = _uiMap != null && _uiMap.enabled;
            if (restoreEnabled)
                action.Disable();
            // 改键期间暂时关闭 UI 映射，避免手柄确认键同时提交按钮或把捕获操作提前关闭。
            if (_uiMap != null)
                _uiMap.Disable();
            string previousPath = action.bindings[index].effectivePath;
            InputActionRebindingExtensions.RebindingOperation operation =
                action.PerformInteractiveRebinding(index);
            if (scheme == InputBindingScheme.Gamepad)
                operation.WithControlsHavingToMatchPath("<Gamepad>");
            else
                operation
                    .WithControlsExcluding("<Pointer>/position")
                    .WithControlsExcluding("<Pointer>/delta");
            operation
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.08f);
            operation.OnComplete(op =>
            {
                if (_boundAsset != null && _playerMap != null)
                {
                    string newPath = action.bindings[index].effectivePath;
                    if (!string.IsNullOrEmpty(previousPath) && !string.IsNullOrEmpty(newPath) &&
                        newPath != previousPath)
                    {
                        foreach (InputAction other in _playerMap.actions)
                        {
                            if (other == action)
                                continue;
                            int otherIndex = FindBindingIndex(other, scheme);
                            if (otherIndex >= 0 && other.bindings[otherIndex].effectivePath == newPath)
                                other.ApplyBindingOverride(otherIndex, previousPath);
                        }
                    }
                    SaveBindingOverrides();
                }
                FinishRebind(op, action, restoreEnabled, restoreUiEnabled);
                completed?.Invoke(true);
            });
            operation.OnCancel(op =>
            {
                FinishRebind(op, action, restoreEnabled, restoreUiEnabled);
                completed?.Invoke(false);
            });
            _activeRebind = operation;
            operation.Start();
            return true;
        }

        public void CancelKeyRebind()
        {
            if (_activeRebind == null)
                return;
            InputActionRebindingExtensions.RebindingOperation operation = _activeRebind;
            _activeRebind = null;
            operation.Cancel();
        }

        private void FinishRebind(InputActionRebindingExtensions.RebindingOperation operation, InputAction action,
            bool restoreActionEnabled, bool restoreUiEnabled)
        {
            operation.Dispose();
            if (ReferenceEquals(_activeRebind, operation))
                _activeRebind = null;
            if (restoreActionEnabled && _playerMap != null && _playerMap.enabled)
                action.Enable();
            if (restoreUiEnabled && _uiMap != null && !_uiMap.enabled)
                _uiMap.Enable();
        }

        public void EnterMenuMode()
        {
            if (_playerMap != null)
                _playerMap.Disable();
            if (_uiMap != null)
                _uiMap.Enable();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void EnterGameplayMode()
        {
            if (_uiMap != null)
                _uiMap.Disable();
            if (_playerMap != null)
                _playerMap.Enable();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        public void DisableAllMaps()
        {
            _playerMap?.Disable();
            _uiMap?.Disable();
        }

        private static int FindBindingIndex(InputAction action, InputBindingScheme scheme)
        {
            if (action == null)
                return -1;
            for (int i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                if (binding.isComposite || binding.isPartOfComposite)
                    continue;
                if (BindingMatchesScheme(binding, scheme))
                    return i;
            }
            // 组合键只把真正参与触发的那一段作为可改键入口，显示时再把修饰键一起拼回来。
            for (int i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                if (!binding.isPartOfComposite || binding.name != "binding")
                    continue;
                if (BindingMatchesScheme(binding, scheme))
                    return i;
            }
            return -1;
        }

        private static bool BindingMatchesScheme(InputBinding binding, InputBindingScheme scheme)
        {
            string groups = binding.groups ?? string.Empty;
            string path = !string.IsNullOrEmpty(binding.overridePath) ? binding.overridePath : binding.path;
            if (scheme == InputBindingScheme.Gamepad)
            {
                if (groups.IndexOf("Gamepad", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
                return groups.Length == 0 && path.StartsWith("<Gamepad>", StringComparison.OrdinalIgnoreCase);
            }
            if (groups.IndexOf("Keyboard&Mouse", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            return groups.Length == 0 &&
                   (path.StartsWith("<Keyboard>", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("<Mouse>", StringComparison.OrdinalIgnoreCase));
        }

        private static string BindingDisplayLabel(InputAction action, int index)
        {
            var binding = action.bindings[index];
            if (!binding.isPartOfComposite)
                return FriendlyBindingPath(binding.effectivePath);
            int compositeIndex = index;
            while (compositeIndex > 0 && action.bindings[compositeIndex].isPartOfComposite)
                compositeIndex--;
            if (compositeIndex < 0 || !action.bindings[compositeIndex].isComposite)
                return FriendlyBindingPath(binding.effectivePath);
            string label = string.Empty;
            for (int i = compositeIndex + 1;
                 i < action.bindings.Count && action.bindings[i].isPartOfComposite; i++)
            {
                if (label.Length > 0)
                    label += " + ";
                label += FriendlyBindingPath(action.bindings[i].effectivePath);
            }
            return label.Length > 0 ? label : FriendlyBindingPath(binding.effectivePath);
        }

        private static string FriendlyBindingPath(string path)
        {
            if (string.IsNullOrEmpty(path))
                return "未绑定";
            string value = path.ToLowerInvariant();
            switch (value)
            {
                case "<mouse>/leftbutton": return "鼠标左键";
                case "<mouse>/rightbutton": return "鼠标右键";
                case "<mouse>/middlebutton": return "鼠标中键";
            }
            const string gamepadPrefix = "<gamepad>/";
            if (value.StartsWith(gamepadPrefix, StringComparison.Ordinal))
            {
                string control = value.Substring(gamepadPrefix.Length);
                switch (control)
                {
                    case "leftstick": return "左摇杆";
                    case "rightstick": return "右摇杆";
                    case "leftstickpress": return "L3";
                    case "rightstickpress": return "R3";
                    case "lefttrigger": return "LT";
                    case "righttrigger": return "RT";
                    case "leftshoulder": return "LB";
                    case "rightshoulder": return "RB";
                    case "buttonsouth": return "A";
                    case "buttoneast": return "B";
                    case "buttonwest": return "X";
                    case "buttonnorth": return "Y";
                    case "start": return "菜单键";
                    case "select": return "视图键";
                    case "dpad/up": return "方向键上";
                    case "dpad/down": return "方向键下";
                    case "dpad/left": return "方向键左";
                    case "dpad/right": return "方向键右";
                }
                return control;
            }
            const string prefix = "<keyboard>/";
            if (!value.StartsWith(prefix, StringComparison.Ordinal))
                return path;
            string key = value.Substring(prefix.Length);
            switch (key)
            {
                case "space": return "空格";
                case "escape": return "Esc";
                case "leftctrl": return "左 Ctrl";
                case "rightctrl": return "右 Ctrl";
                case "leftshift": return "左 Shift";
                case "rightshift": return "右 Shift";
                case "leftalt": return "左 Alt";
                case "rightalt": return "右 Alt";
                case "tab": return "Tab";
                case "enter": return "回车";
                case "backspace": return "退格";
                case "uparrow": return "方向键上";
                case "downarrow": return "方向键下";
                case "leftarrow": return "方向键左";
                case "rightarrow": return "方向键右";
            }
            return key.Length == 1 ? key.ToUpperInvariant() : key;
        }

        private static bool HasRequiredActions(InputActionAsset asset)
        {
            if (asset == null)
                return false;
            string[] required =
            {
                "Player/Move", "Player/Look", "Player/Fire", "Player/Aim", "Player/Reload", "Player/Sprint",
                "Player/Melee", "Player/CallAlly", "Player/AllyFollow", "Player/AllyHold", "Player/AllyReturn",
                "Player/Jump", "Player/Crouch",
                "Player/Weapon1", "Player/Weapon2", "Player/Weapon3",
                "Player/Weapon4", "Player/Weapon5", "Player/AbilityQ",
                "Player/AbilityE", "Player/ThrowGrenade", "Player/Ultimate", "Player/Scoreboard", "Player/Pause",
                "UI/Cancel"
            };
            for (int i = 0; i < required.Length; i++)
                if (asset.FindAction(required[i], false) == null)
                    return false;
            return true;
        }

        private static bool HasGamepadBindings(InputActionAsset asset)
        {
            InputAction move = asset.FindAction("Player/Move", false);
            InputAction fire = asset.FindAction("Player/Fire", false);
            InputAction melee = asset.FindAction("Player/Melee", false);
            return HasBinding(move, "<Gamepad>/leftStick") && HasBinding(fire, "<Gamepad>/rightTrigger") &&
                   HasBinding(melee, "<Gamepad>/buttonEast");
        }

        private static bool HasBinding(InputAction action, string path)
        {
            if (action == null)
                return false;
            for (int i = 0; i < action.bindings.Count; i++)
                if (action.bindings[i].path == path)
                    return true;
            return false;
        }

        private static void EnsureGamepadBindings(InputActionAsset asset)
        {
            AddGamepadBinding(asset, "Player/Move", "<Gamepad>/leftStick");
            AddGamepadBinding(asset, "Player/Look", "<Gamepad>/rightStick");
            AddGamepadBinding(asset, "Player/Fire", "<Gamepad>/rightTrigger");
            AddGamepadBinding(asset, "Player/Aim", "<Gamepad>/leftTrigger");
            AddGamepadBinding(asset, "Player/Reload", "<Gamepad>/buttonWest");
            AddGamepadBinding(asset, "Player/Sprint", "<Gamepad>/leftStickPress");
            AddGamepadBinding(asset, "Player/Jump", "<Gamepad>/buttonSouth");
            AddGamepadBinding(asset, "Player/Crouch", "<Gamepad>/buttonEast");
            AddGamepadBinding(asset, "Player/Weapon1", "<Gamepad>/dpad/left");
            AddGamepadBinding(asset, "Player/Weapon2", "<Gamepad>/dpad/right");
            AddGamepadBinding(asset, "Player/Weapon3", "<Gamepad>/dpad/up");
            AddGamepadBinding(asset, "Player/Weapon4", "<Gamepad>/dpad/down");
            AddGamepadBinding(asset, "Player/Weapon5", "<Gamepad>/rightStickPress");
            AddGamepadBinding(asset, "Player/AbilityQ", "<Gamepad>/leftShoulder");
            AddGamepadBinding(asset, "Player/AbilityE", "<Gamepad>/rightShoulder");
            AddGamepadBinding(asset, "Player/ThrowGrenade", "<Gamepad>/select");
            AddGamepadBinding(asset, "Player/Ultimate", "<Gamepad>/buttonNorth");
            AddGamepadBinding(asset, "Player/Scoreboard", "<Gamepad>/select");
            AddGamepadBinding(asset, "Player/Pause", "<Gamepad>/start");
            AddGamepadBinding(asset, "Player/AllyFollow", "<Gamepad>/dpad/left");
            AddGamepadBinding(asset, "Player/AllyHold", "<Gamepad>/dpad/down");
            AddGamepadBinding(asset, "Player/AllyReturn", "<Gamepad>/dpad/right");
            EnsureMeleeGamepadBinding(asset);
            EnsureCallAllyGamepadBinding(asset);
            AddGamepadBinding(asset, "UI/Navigate", "<Gamepad>/leftStick");
            AddGamepadBinding(asset, "UI/Submit", "<Gamepad>/buttonSouth");
            AddGamepadBinding(asset, "UI/Cancel", "<Gamepad>/buttonEast");
        }

        private static void AddGamepadBinding(InputActionAsset asset, string actionPath, string bindingPath)
        {
            InputAction action = asset.FindAction(actionPath, false);
            if (action == null || HasBinding(action, bindingPath))
                return;
            action.AddBinding(bindingPath, "Gamepad");
        }

        private static void EnsureMeleeGamepadBinding(InputActionAsset asset)
        {
            InputAction action = asset.FindAction("Player/Melee", false);
            if (action == null || HasBinding(action, "<Gamepad>/buttonEast"))
                return;
            action.AddCompositeBinding("OneModifier")
                .With("Modifier", "<Gamepad>/leftShoulder")
                .With("Binding", "<Gamepad>/buttonEast");
        }

        private static void EnsureCallAllyGamepadBinding(InputActionAsset asset)
        {
            InputAction action = asset.FindAction("Player/CallAlly", false);
            if (action == null)
                return;
            for (int i = 0; i < action.bindings.Count; i++)
            {
                if (action.bindings[i].path == "<Gamepad>/buttonNorth" &&
                    action.bindings[i].isPartOfComposite)
                    return;
            }
            action.AddCompositeBinding("OneModifier")
                .With("Modifier", "<Gamepad>/leftShoulder")
                .With("Binding", "<Gamepad>/buttonNorth");
        }

        private static InputActionAsset CreateFallbackAsset()
        {
            InputActionAsset asset = ScriptableObject.CreateInstance<InputActionAsset>();
            asset.name = "RuntimeFallbackInput";
            InputActionMap player = asset.AddActionMap("Player");
            InputAction move = player.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            player.AddAction("Look", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2");
            move.AddBinding("<Gamepad>/leftStick", "Gamepad");
            player.FindAction("Look", true).AddBinding("<Gamepad>/rightStick", "Gamepad");
            AddButton(player, "Fire", "<Mouse>/leftButton");
            AddButton(player, "Aim", "<Mouse>/rightButton");
            AddButton(player, "Reload", "<Keyboard>/r");
            AddButton(player, "Melee", "<Keyboard>/v");
            AddButton(player, "CallAlly", "<Keyboard>/h");
            AddButton(player, "AllyFollow", "<Keyboard>/j");
            AddButton(player, "AllyHold", "<Keyboard>/k");
            AddButton(player, "AllyReturn", "<Keyboard>/l");
            AddButton(player, "Sprint", "<Keyboard>/leftCtrl");
            AddButton(player, "Jump", "<Keyboard>/space");
            AddButton(player, "Crouch", "<Keyboard>/leftShift");
            AddButton(player, "Weapon1", "<Keyboard>/1");
            AddButton(player, "Weapon2", "<Keyboard>/2");
            AddButton(player, "Weapon3", "<Keyboard>/3");
            AddButton(player, "Weapon4", "<Keyboard>/4");
            AddButton(player, "Weapon5", "<Keyboard>/5");
            AddButton(player, "AbilityQ", "<Keyboard>/q");
            AddButton(player, "AbilityE", "<Keyboard>/e");
            AddButton(player, "ThrowGrenade", "<Keyboard>/g");
            AddButton(player, "Ultimate", "<Keyboard>/x");
            AddButton(player, "Scoreboard", "<Keyboard>/tab");
            AddButton(player, "Pause", "<Keyboard>/escape");
            EnsureGamepadBindings(asset);

            InputActionMap ui = asset.AddActionMap("UI");
            InputAction navigate = ui.AddAction("Navigate", InputActionType.Value, expectedControlLayout: "Vector2");
            navigate.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            AddButton(ui, "Submit", "<Keyboard>/enter");
            AddButton(ui, "Cancel", "<Keyboard>/escape");
            EnsureGamepadBindings(asset);
            ui.AddAction("Point", InputActionType.PassThrough, "<Mouse>/position", expectedControlLayout: "Vector2");
            ui.AddAction("Click", InputActionType.PassThrough, "<Mouse>/leftButton", expectedControlLayout: "Button");
            ui.AddAction("ScrollWheel", InputActionType.PassThrough, "<Mouse>/scroll", expectedControlLayout: "Vector2");
            return asset;
        }

        private static void AddButton(InputActionMap map, string name, string binding)
        {
            map.AddAction(name, InputActionType.Button, binding, expectedControlLayout: "Button");
        }

        private void OnDestroy()
        {
            if (_runtimeAsset)
                Destroy(_runtimeAsset);
        }
    }
}
