using ChalkLess.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChalkLess.UI
{
    /// <summary>
    /// The keyboard and foot pedal, one press per frame. Asking a key "were you pressed this frame?" merges two quick
    /// taps into one when frames are slow, as they are in the PICO Emulator. Here each press arrives as an event, waits
    /// in a <see cref="PressQueue{T}"/>, and is shown to the app for exactly one frame, so a screen can also rebuild
    /// before the next press acts on it.
    /// </summary>
    [DefaultExecutionOrder(-1000)] // before anything reads the current press
    public sealed class KeyPresses : MonoBehaviour
    {
        private const int Capacity = 8;
        private const double MaxAgeSeconds = 1;

        private static readonly Key[] Watched =
        {
            Key.Tab, Key.Enter, Key.NumpadEnter, Key.Escape, Key.Space, Key.Backspace,
            Key.LeftArrow, Key.RightArrow, Key.UpArrow, Key.DownArrow,
            Key.C, Key.H, Key.L, Key.M, Key.P, Key.R, Key.T, Key.V
        };

        private readonly PressQueue<(Key Key, bool Shift)> queue = new PressQueue<(Key, bool)>(Capacity, MaxAgeSeconds);
        private InputAction[] actions;
        private static (Key Key, bool Shift) current;

        /// <summary>Whether this key's press is the one being handled this frame.</summary>
        public static bool Down(Key key) => current.Key == key;

        /// <summary>Enter on the main keys or the number pad.</summary>
        public static bool EnterDown => Down(Key.Enter) || Down(Key.NumpadEnter);

        /// <summary>Whether Shift was held when the current press arrived.</summary>
        public static bool Shift => current.Shift;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            current = default;
            DontDestroyOnLoad(new GameObject("Key presses", typeof(KeyPresses)));
        }

        private void OnEnable()
        {
            actions = new InputAction[Watched.Length];
            for (int index = 0; index < Watched.Length; index++)
            {
                var key = Watched[index];
                actions[index] = new InputAction(key.ToString(), InputActionType.Button);
                actions[index].AddBinding("<Keyboard>/" + ControlName(key));
                actions[index].performed += context =>
                {
                    var keyboard = context.control.device as Keyboard;
                    queue.Add((key, keyboard != null && keyboard.shiftKey.isPressed), Time.realtimeSinceStartupAsDouble);
                };
                actions[index].Enable();
            }
        }

        private void OnDisable()
        {
            foreach (var action in actions) action.Dispose();
            Forget();
        }

        // Presses typed into another window must not act when ChalkLess comes back.
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) Forget();
        }

        private void Forget()
        {
            queue.Clear();
            current = default;
        }

        private void Update() => current = queue.TryTake(Time.realtimeSinceStartupAsDouble, out var press) ? press : default;

        // Key names match control names once the first letter is lower case (LeftArrow -> leftArrow).
        private static string ControlName(Key key)
        {
            string name = key.ToString();
            return char.ToLowerInvariant(name[0]) + name.Substring(1);
        }
    }
}
