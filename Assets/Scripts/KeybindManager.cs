using System;
using System.Collections.Generic;
using UnityEngine;

public class KeybindManager : MonoBehaviour
{
    public static KeybindManager Instance;

    public enum GameAction
    {
        MoveUp,
        MoveDown,
        MoveLeft,
        MoveRight,
        Interact,
        UseTimeSeed,
        SelectNormalSeed,
        SelectChronosSeed,
        ToggleSeed,
        Pause
    }

    public static event Action OnKeybindsChanged;

    private static readonly Dictionary<GameAction, KeyCode> DefaultKeys = new Dictionary<GameAction, KeyCode>
    {
        { GameAction.MoveUp, KeyCode.W },
        { GameAction.MoveDown, KeyCode.S },
        { GameAction.MoveLeft, KeyCode.A },
        { GameAction.MoveRight, KeyCode.D },
        { GameAction.Interact, KeyCode.E },
        { GameAction.UseTimeSeed, KeyCode.Q },
        { GameAction.SelectNormalSeed, KeyCode.Alpha1 },
        { GameAction.SelectChronosSeed, KeyCode.Alpha2 },
        { GameAction.ToggleSeed, KeyCode.Tab },
        { GameAction.Pause, KeyCode.Escape }
    };

    private static readonly Dictionary<GameAction, string> ActionLabels = new Dictionary<GameAction, string>
    {
        { GameAction.MoveUp, "Move Up" },
        { GameAction.MoveDown, "Move Down" },
        { GameAction.MoveLeft, "Move Left" },
        { GameAction.MoveRight, "Move Right" },
        { GameAction.Interact, "Interact / Plant / Trap" },
        { GameAction.UseTimeSeed, "Use Time Seed (Pause 15s)" },
        { GameAction.SelectNormalSeed, "Select Trap Plant Seed" },
        { GameAction.SelectChronosSeed, "Select Chronos Root Seed" },
        { GameAction.ToggleSeed, "Switch Seed Type" },
        { GameAction.Pause, "Pause Menu" }
    };

    private static Dictionary<GameAction, KeyCode> currentKeys = new Dictionary<GameAction, KeyCode>();
    private static bool isInitialized = false;

    private const string PrefPrefix = "Keybind_";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        EnsureInitialized();
    }

    public static void EnsureInitialized()
    {
        if (isInitialized) return;
        isInitialized = true;

        currentKeys.Clear();
        foreach (KeyValuePair<GameAction, KeyCode> pair in DefaultKeys)
        {
            string prefKey = PrefPrefix + pair.Key;
            if (PlayerPrefs.HasKey(prefKey))
            {
                currentKeys[pair.Key] = (KeyCode)PlayerPrefs.GetInt(prefKey, (int)pair.Value);
            }
            else
            {
                currentKeys[pair.Key] = pair.Value;
            }
        }
    }

    public static KeyCode GetKey(GameAction action)
    {
        EnsureInitialized();
        return currentKeys.TryGetValue(action, out KeyCode key) ? key : DefaultKeys[action];
    }

    public static void SetKey(GameAction action, KeyCode newKey)
    {
        EnsureInitialized();
        currentKeys[action] = newKey;
        PlayerPrefs.SetInt(PrefPrefix + action, (int)newKey);
        PlayerPrefs.Save();
        OnKeybindsChanged?.Invoke();
    }

    public static void ResetToDefaults()
    {
        EnsureInitialized();
        foreach (KeyValuePair<GameAction, KeyCode> pair in DefaultKeys)
        {
            currentKeys[pair.Key] = pair.Value;
            PlayerPrefs.SetInt(PrefPrefix + pair.Key, (int)pair.Value);
        }
        PlayerPrefs.Save();
        OnKeybindsChanged?.Invoke();
    }

    public static bool GetKeyDown(GameAction action)
    {
        return Input.GetKeyDown(GetKey(action));
    }

    public static bool GetKeyHeld(GameAction action)
    {
        return Input.GetKey(GetKey(action));
    }

    public static string GetActionLabel(GameAction action)
    {
        return ActionLabels.TryGetValue(action, out string label) ? label : action.ToString();
    }

    public static string GetDisplayName(KeyCode key)
    {
        switch (key)
        {
            // Digits
            case KeyCode.Alpha0: return "0";
            case KeyCode.Alpha1: return "1";
            case KeyCode.Alpha2: return "2";
            case KeyCode.Alpha3: return "3";
            case KeyCode.Alpha4: return "4";
            case KeyCode.Alpha5: return "5";
            case KeyCode.Alpha6: return "6";
            case KeyCode.Alpha7: return "7";
            case KeyCode.Alpha8: return "8";
            case KeyCode.Alpha9: return "9";

            // Punctuation & Symbols (show symbol instead of name)
            case KeyCode.Backslash: return "\\";
            case KeyCode.Slash: return "/";
            case KeyCode.Comma: return ",";
            case KeyCode.Period: return ".";
            case KeyCode.Semicolon: return ";";
            case KeyCode.Quote: return "'";
            case KeyCode.BackQuote: return "`";
            case KeyCode.Minus: return "-";
            case KeyCode.Equals: return "=";
            case KeyCode.LeftBracket: return "[";
            case KeyCode.RightBracket: return "]";
            case KeyCode.Plus: return "+";
            case KeyCode.Asterisk: return "*";
            case KeyCode.Colon: return ":";
            case KeyCode.Question: return "?";
            case KeyCode.Exclaim: return "!";
            case KeyCode.At: return "@";
            case KeyCode.Hash: return "#";
            case KeyCode.Dollar: return "$";
            case KeyCode.Percent: return "%";
            case KeyCode.Caret: return "^";
            case KeyCode.Ampersand: return "&";
            case KeyCode.LeftParen: return "(";
            case KeyCode.RightParen: return ")";
            case KeyCode.Underscore: return "_";
            case KeyCode.Less: return "<";
            case KeyCode.Greater: return ">";
            case KeyCode.Tilde: return "~";
            case KeyCode.Pipe: return "|";
            case KeyCode.DoubleQuote: return "\"";
            case KeyCode.LeftCurlyBracket: return "{";
            case KeyCode.RightCurlyBracket: return "}";

            // Numpad
            case KeyCode.Keypad0: return "N0";
            case KeyCode.Keypad1: return "N1";
            case KeyCode.Keypad2: return "N2";
            case KeyCode.Keypad3: return "N3";
            case KeyCode.Keypad4: return "N4";
            case KeyCode.Keypad5: return "N5";
            case KeyCode.Keypad6: return "N6";
            case KeyCode.Keypad7: return "N7";
            case KeyCode.Keypad8: return "N8";
            case KeyCode.Keypad9: return "N9";
            case KeyCode.KeypadPlus: return "+";
            case KeyCode.KeypadMinus: return "-";
            case KeyCode.KeypadMultiply: return "*";
            case KeyCode.KeypadDivide: return "/";
            case KeyCode.KeypadPeriod: return ".";
            case KeyCode.KeypadEquals: return "=";
            case KeyCode.KeypadEnter: return "ENT";

            // Special & Modifiers
            case KeyCode.Escape: return "ESC";
            case KeyCode.Space: return "SPACE";
            case KeyCode.Return: return "ENTER";
            case KeyCode.Backspace: return "BKSP";
            case KeyCode.Tab: return "TAB";
            case KeyCode.CapsLock: return "CAPS";
            case KeyCode.Delete: return "DEL";
            case KeyCode.Insert: return "INS";
            case KeyCode.Home: return "HOME";
            case KeyCode.End: return "END";
            case KeyCode.PageUp: return "PGUP";
            case KeyCode.PageDown: return "PGDN";
            case KeyCode.LeftShift: return "L-SHFT";
            case KeyCode.RightShift: return "R-SHFT";
            case KeyCode.LeftControl: return "L-CTRL";
            case KeyCode.RightControl: return "R-CTRL";
            case KeyCode.LeftAlt: return "L-ALT";
            case KeyCode.RightAlt: return "R-ALT";
            case KeyCode.UpArrow: return "UP";
            case KeyCode.DownArrow: return "DOWN";
            case KeyCode.LeftArrow: return "LEFT";
            case KeyCode.RightArrow: return "RIGHT";

            default: return key.ToString().ToUpperInvariant();
        }
    }
}
