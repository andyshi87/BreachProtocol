using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace BreachProtocol.Tests.PlayMode
{
    public sealed class InputSystemPlayModeTests : InputTestFixture
    {
        private Keyboard _keyboard;
        private Mouse _mouse;
        private Gamepad _gamepad;
        private GameObject _inputObject;
        private BreachInput _input;
        private InputActionAsset _asset;

        public override void Setup()
        {
            base.Setup();
            _keyboard = InputSystem.AddDevice<Keyboard>();
            _mouse = InputSystem.AddDevice<Mouse>();
            _gamepad = InputSystem.AddDevice<Gamepad>();
            string json = File.ReadAllText("Assets/InputSystem_Actions.inputactions");
            _asset = InputActionAsset.FromJson(json);
            _asset.name = "InputSystemTestAsset";
            _inputObject = new GameObject("输入测试");
            _input = _inputObject.AddComponent<BreachInput>();
            _input.Initialize(_asset);
            _input.EnterGameplayMode();
        }

        public override void TearDown()
        {
            if (_inputObject)
                Object.Destroy(_inputObject);
            if (_asset)
                Object.Destroy(_asset);
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator WASD开火换弹和技能按键映射正确()
        {
            Press(_keyboard.wKey);
            yield return null;
            Assert.That(_input.Move.y, Is.GreaterThan(0.5f));
            Release(_keyboard.wKey);

            Press(_keyboard.aKey);
            yield return null;
            Assert.That(_input.Move.x, Is.LessThan(-0.5f));
            Release(_keyboard.aKey);
            yield return null;

            Press(_mouse.leftButton);
            yield return null;
            Assert.That(_input.FireHeld, Is.True);
            Release(_mouse.leftButton);
            yield return null;

            Press(_keyboard.rKey);
            yield return null;
            Assert.That(_input.ReloadPressedThisFrame, Is.True);
            Release(_keyboard.rKey);
            yield return null;

            Press(_keyboard.digit1Key);
            yield return null;
            Assert.That(_input.Weapon1PressedThisFrame, Is.True, "数字 1 应切换到第一把武器");
            Release(_keyboard.digit1Key);
            yield return null;

            Press(_keyboard.digit2Key);
            yield return null;
            Assert.That(_input.Weapon2PressedThisFrame, Is.True, "数字 2 应切换到第二把武器");
            Release(_keyboard.digit2Key);
            yield return null;

            Press(_keyboard.digit3Key);
            yield return null;
            Assert.That(_input.Weapon3PressedThisFrame, Is.True, "数字 3 应切换到霰弹枪");
            Release(_keyboard.digit3Key);
            yield return null;

            Press(_keyboard.digit4Key);
            yield return null;
            Assert.That(_input.Weapon4PressedThisFrame, Is.True, "数字 4 应切换到轨道步枪");
            Release(_keyboard.digit4Key);
            yield return null;

            Press(_keyboard.qKey);
            yield return null;
            Assert.That(_input.AbilityQPressedThisFrame, Is.True);
            Release(_keyboard.qKey);
            yield return null;

            Press(_keyboard.eKey);
            yield return null;
            Assert.That(_input.AbilityEPressedThisFrame, Is.True);
            Release(_keyboard.eKey);
            yield return null;

            Press(_keyboard.xKey);
            yield return null;
            Assert.That(_input.UltimatePressedThisFrame, Is.True);
            Release(_keyboard.xKey);
            yield return null;

            Press(_keyboard.leftShiftKey);
            yield return null;
            Assert.That(_input.CrouchHeld, Is.True, "左 Shift 应触发下蹲");
            Assert.That(_input.SprintHeld, Is.False);
            Release(_keyboard.leftShiftKey);
            yield return null;

            Press(_keyboard.leftCtrlKey);
            yield return null;
            Assert.That(_input.SprintHeld, Is.True, "左 Ctrl 应触发冲刺");
            Assert.That(_input.CrouchHeld, Is.False);
            Release(_keyboard.leftCtrlKey);
            yield return null;
        }

        [UnityTest]
        public IEnumerator 菜单模式禁用Player映射后无法触发开火()
        {
            Press(_mouse.leftButton);
            yield return null;
            Assert.That(_input.FireHeld, Is.True);

            _input.EnterMenuMode();
            yield return null;
            Assert.That(_input.GameplayEnabled, Is.False);
            Assert.That(_input.FireHeld, Is.False);
            Assert.That(_input.FirePressedThisFrame, Is.False);

            Release(_mouse.leftButton);
            yield return null;
            _input.EnterGameplayMode();
            Press(_mouse.leftButton);
            yield return null;
            Assert.That(_input.FireHeld, Is.True);
            Release(_mouse.leftButton);
            yield return null;
        }

        [UnityTest]
        public IEnumerator 改键可以把换弹从R改为F并保存覆盖()
        {
            const string overridesKey = "bp.inputOverrides";
            string originalOverrides = PlayerPrefs.GetString(overridesKey, "");
            try
            {
                _input.ResetBindingOverrides();
                Assert.That(_input.GetKeyBindingLabel("Reload"), Is.EqualTo("R"));
                bool completed = false;
                bool success = false;
                Assert.That(_input.BeginKeyRebind("Reload", ok =>
                {
                    completed = true;
                    success = ok;
                }), Is.True, "换弹动作应支持交互式改键");
                yield return null;
                Press(_keyboard.fKey);
                yield return null;
                Release(_keyboard.fKey);
                for (int i = 0; i < 40 && !completed; i++)
                    yield return new WaitForSecondsRealtime(0.02f);
                Assert.That(completed, Is.True, "按下新按键后应完成改键");
                Assert.That(success, Is.True, "有效按键应被接受");
                Assert.That(_input.GetKeyBindingLabel("Reload"), Is.EqualTo("F"));
                Assert.That(PlayerPrefs.GetString(overridesKey, ""), Is.Not.Empty,
                    "改键完成后应写入覆盖配置");

                _input.EnterGameplayMode();
                Press(_keyboard.fKey);
                yield return null;
                Assert.That(_input.ReloadPressedThisFrame, Is.True, "改键后新按键应触发换弹");
                Release(_keyboard.fKey);
                yield return null;
            }
            finally
            {
                _input.ResetBindingOverrides();
                if (string.IsNullOrEmpty(originalOverrides))
                    PlayerPrefs.DeleteKey(overridesKey);
                else
                    PlayerPrefs.SetString(overridesKey, originalOverrides);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator 手柄改键可独立保存且不会覆盖键鼠方案()
        {
            const string overridesKey = "bp.inputOverrides";
            string originalOverrides = PlayerPrefs.GetString(overridesKey, "");
            try
            {
                _input.ResetBindingOverrides();
                Assert.That(_input.GetBindingLabel("Reload", InputBindingScheme.KeyboardMouse),
                    Is.EqualTo("R"));
                Assert.That(_input.GetBindingLabel("Reload", InputBindingScheme.Gamepad),
                    Is.EqualTo("X"));
                bool completed = false;
                bool success = false;
                Assert.That(_input.BeginRebind("Reload", InputBindingScheme.Gamepad, ok =>
                {
                    completed = true;
                    success = ok;
                }), Is.True, "换弹动作应支持手柄交互式改键");
                yield return null;
                Press(_gamepad.buttonNorth);
                yield return null;
                Release(_gamepad.buttonNorth);
                for (int i = 0; i < 40 && !completed; i++)
                    yield return new WaitForSecondsRealtime(0.02f);
                Assert.That(completed, Is.True, "按下手柄按键后应完成改键");
                Assert.That(success, Is.True, "有效手柄输入应被接受");
                Assert.That(_input.GetBindingLabel("Reload", InputBindingScheme.Gamepad),
                    Is.EqualTo("Y"));
                Assert.That(_input.GetBindingLabel("Reload", InputBindingScheme.KeyboardMouse),
                    Is.EqualTo("R"), "手柄改键不能覆盖键鼠绑定");
                Assert.That(PlayerPrefs.GetString(overridesKey, ""), Is.Not.Empty);

                _input.EnterGameplayMode();
                Press(_gamepad.buttonNorth);
                yield return null;
                Assert.That(_input.ReloadPressedThisFrame, Is.True,
                    "改键后的新手柄按键应能触发动作");
                Release(_gamepad.buttonNorth);
                yield return null;
            }
            finally
            {
                _input.ResetBindingOverrides();
                if (string.IsNullOrEmpty(originalOverrides))
                    PlayerPrefs.DeleteKey(overridesKey);
                else
                    PlayerPrefs.SetString(overridesKey, originalOverrides);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator 呼叫救援支持键盘H与手柄LB加Y()
        {
            _input.ResetBindingOverrides();
            Assert.That(_input.GetBindingLabel("CallAlly", InputBindingScheme.KeyboardMouse),
                Is.EqualTo("H"), "键鼠默认应使用 H 呼叫救援");
            Assert.That(_input.GetBindingLabel("CallAlly", InputBindingScheme.Gamepad),
                Is.EqualTo("LB + Y"), "手柄默认应显示 LB + Y");

            Press(_keyboard.hKey);
            yield return null;
            Assert.That(_input.CallAllyPressedThisFrame, Is.True, "按下 H 应触发呼叫救援");
            Release(_keyboard.hKey);
            yield return null;

            Press(_gamepad.leftShoulder);
            yield return null;
            Press(_gamepad.buttonNorth);
            yield return null;
            Assert.That(_input.CallAllyPressedThisFrame, Is.True, "同时按住 LB 与 Y 应触发呼叫救援");
            Release(_gamepad.buttonNorth);
            Release(_gamepad.leftShoulder);
            yield return null;
        }

        [UnityTest]
        public IEnumerator 救援队友指令支持键盘JKL与手柄方向键()
        {
            _input.ResetBindingOverrides();
            Assert.That(_input.GetBindingLabel("AllyFollow", InputBindingScheme.KeyboardMouse), Is.EqualTo("J"));
            Assert.That(_input.GetBindingLabel("AllyHold", InputBindingScheme.KeyboardMouse), Is.EqualTo("K"));
            Assert.That(_input.GetBindingLabel("AllyReturn", InputBindingScheme.KeyboardMouse), Is.EqualTo("L"));

            Press(_keyboard.jKey);
            yield return null;
            Assert.That(_input.AllyFollowPressedThisFrame, Is.True, "J 应发出跟随指令");
            Release(_keyboard.jKey);
            yield return null;
            Press(_keyboard.kKey);
            yield return null;
            Assert.That(_input.AllyHoldPressedThisFrame, Is.True, "K 应发出驻守指令");
            Release(_keyboard.kKey);
            yield return null;
            Press(_keyboard.lKey);
            yield return null;
            Assert.That(_input.AllyReturnPressedThisFrame, Is.True, "L 应发撤回指令");
            Release(_keyboard.lKey);
            yield return null;

            _input.SetAllyCommandMode(true);
            Press(_gamepad.dpad.left);
            yield return null;
            Assert.That(_input.AllyFollowPressedThisFrame, Is.True, "手柄方向键左应发出跟随指令");
            Assert.That(_input.Weapon1PressedThisFrame, Is.False, "队友助阵时方向键不再误切一号武器");
            Release(_gamepad.dpad.left);
            _input.SetAllyCommandMode(false);
            yield return null;
        }
    }
}
