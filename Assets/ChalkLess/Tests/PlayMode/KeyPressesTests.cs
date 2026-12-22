using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace ChalkLess.Tests
{
    /// <summary>
    /// Sends several key taps inside one frame, as a slow emulator does, and checks that none is lost or merged.
    /// </summary>
    public class KeyPressesTests
    {
        // Assembly-CSharp cannot be referenced from this test asmdef.
        private static readonly Type Presses = Type.GetType("ChalkLess.UI.KeyPresses, Assembly-CSharp", true);
        private static readonly MethodInfo Down = Presses.GetMethod("Down");
        private static readonly PropertyInfo Shift = Presses.GetProperty("Shift");

        private Keyboard keyboard;
        private InputSettings.BackgroundBehavior background;
        private InputSettings.EditorInputBehaviorInPlayMode editorInput;

        [SetUp]
        public void AddKeyboard()
        {
            // Batch mode has no focused window, and input is normally ignored without one.
            background = InputSystem.settings.backgroundBehavior;
            editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [TearDown]
        public void RemoveKeyboard()
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
        }

        private void Tap(Key key, bool shift = false)
        {
            InputSystem.QueueStateEvent(keyboard, shift ? new KeyboardState(Key.LeftShift, key) : new KeyboardState(key));
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        }

        [UnityTest]
        public IEnumerator TapsInOneFrameAreHandledOnePerFrameInOrder()
        {
            yield return null;
            Tap(Key.Tab);
            Tap(Key.Tab);
            Tap(Key.Tab, true);
            Tap(Key.Enter);
            var seen = new List<string>();
            for (int frame = 0; frame < 10; frame++)
            {
                yield return null;
                foreach (var key in new[] { Key.Tab, Key.Enter })
                    if ((bool)Down.Invoke(null, new object[] { key }))
                        seen.Add(((bool)Shift.GetValue(null) ? "Shift+" : "") + key);
            }
            CollectionAssert.AreEqual(new[] { "Tab", "Tab", "Shift+Tab", "Enter" }, seen);
        }
    }
}
