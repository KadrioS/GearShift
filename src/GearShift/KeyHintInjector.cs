using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GearShift;

internal static class KeyHintInjector
{
    private const string SetsEntryName = "GearShiftSets";
    private const string NextSetEntryName = "GearShiftNextSet";
    private const float FitIntervalSeconds = 0.5f;
    private const float MinFitScale = 0.6f;
    private const float ScaleEpsilon = 0.001f;

    private static readonly Dictionary<KeyCode, string> KeyTokens = new Dictionary<KeyCode, string>
    {
        { KeyCode.Mouse0, "$button_mouse0" },
        { KeyCode.Mouse1, "$button_mouse1" },
        { KeyCode.Mouse2, "$button_mouse2" },
        { KeyCode.Space, "$button_space" },
        { KeyCode.Return, "$button_return" },
        { KeyCode.LeftShift, "$button_lshift" },
        { KeyCode.RightShift, "$button_rshift" },
        { KeyCode.LeftAlt, "$button_lalt" },
        { KeyCode.RightAlt, "$button_ralt" },
        { KeyCode.LeftControl, "$button_lctrl" },
        { KeyCode.RightControl, "$button_rctrl" },
    };

    private static readonly List<Bar> Bars = new List<Bar>();

    private static KeyHints? _injectedInto;
    private static bool _broken;
    private static bool _textsWritten;
    private static string? _lastLanguage;
    private static KeyCode _lastWindowKey;
    private static KeyCode _lastCycleKey;
    private static float _nextFitTime;

    public static void Tick()
    {
        try
        {
            if (_broken)
            {
                return;
            }

            KeyHints? hints = KeyHints.instance;
            if (hints == null)
            {
                if (Bars.Count > 0)
                {
                    Reset();
                }

                _injectedInto = null;
                return;
            }

            if (hints != _injectedInto)
            {
                Reset();
                _injectedInto = hints;
                Inject(hints);
            }

            Refresh();
        }
        catch (Exception ex)
        {
            Log.Error("Key hint injection failed: " + ex);
            _broken = true;
        }
    }

    private static void Reset()
    {
        Bars.Clear();
        _textsWritten = false;
        _lastLanguage = null;
        _lastWindowKey = KeyCode.None;
        _lastCycleKey = KeyCode.None;
        _nextFitTime = 0f;
    }

    private static void Inject(KeyHints hints)
    {
        InjectBar(hints.m_inventoryHints, includeSets: true);
        InjectBar(hints.m_inventoryWithContainerHints, includeSets: true);
        InjectBar(hints.m_combatHints, includeSets: false);
    }

    private static void InjectBar(GameObject? bar, bool includeSets)
    {
        if (bar == null)
        {
            return;
        }

        Transform? modeTransform = bar.transform.Find("Keyboard");
        RectTransform? mode = modeTransform as RectTransform;
        if (mode == null)
        {
            return;
        }

        Transform? template = FindTemplate(mode);
        if (template == null)
        {
            Log.Debug("Key hint bar " + bar.name + " skipped: no single-key entry");
            return;
        }

        Entry? sets = null;
        if (includeSets)
        {
            sets = CloneEntry(template, mode, SetsEntryName);
            if (sets == null)
            {
                return;
            }
        }

        Entry? nextSet = CloneEntry(template, mode, NextSetEntryName);
        if (nextSet == null)
        {
            if (sets != null)
            {
                UnityEngine.Object.Destroy(sets.Root.gameObject);
            }

            return;
        }

        Bars.Add(new Bar(bar, mode, sets, nextSet));
        Log.Debug("Added key hints to " + bar.name);
    }

    private static Transform? FindTemplate(RectTransform mode)
    {
        for (int i = 0; i < mode.childCount; i++)
        {
            Transform child = mode.GetChild(i);
            string childName = child.name;
            if (childName == SetsEntryName || childName == NextSetEntryName)
            {
                continue;
            }

            TMP_Text[] texts = child.GetComponentsInChildren<TMP_Text>(true);
            int keyCount = 0;
            int textCount = 0;
            for (int j = 0; j < texts.Length; j++)
            {
                string name = texts[j].gameObject.name;
                if (name == "Key")
                {
                    keyCount++;
                }
                else if (name == "Text")
                {
                    textCount++;
                }
            }

            if (keyCount == 1 && textCount >= 1)
            {
                return child;
            }
        }

        return null;
    }

    private static Entry? CloneEntry(Transform template, RectTransform mode, string entryName)
    {
        GameObject clone = UnityEngine.Object.Instantiate(template.gameObject, mode);
        clone.name = entryName;
        clone.SetActive(true);

        TMP_Text? labelText = null;
        TMP_Text? keyText = null;
        TMP_Text[] texts = clone.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            TMP_Text text = texts[i];
            string objName = text.gameObject.name;
            if (objName == "Key")
            {
                keyText = text;
            }
            else if (objName == "Text" && labelText == null)
            {
                labelText = text;
            }
        }

        if (labelText == null || keyText == null)
        {
            UnityEngine.Object.Destroy(clone);
            return null;
        }

        // The cloned template's preferred width fits its own label, not ours.
        LayoutElement? layout = labelText.GetComponent<LayoutElement>();
        if (layout == null)
        {
            Transform? textChild = clone.transform.Find("Text");
            if (textChild != null)
            {
                layout = textChild.GetComponent<LayoutElement>();
            }
        }

        if (layout != null)
        {
            layout.preferredWidth = -1f;
        }

        return new Entry(clone.transform, labelText, keyText);
    }

    private static void Refresh()
    {
        if (Bars.Count == 0)
        {
            return;
        }

        GearShiftConfig cfg = GearShiftRuntime.Config;
        KeyCode windowKey = cfg.WindowKey.Value;
        KeyCode cycleKey = cfg.CycleKey.Value;
        bool showSets = windowKey != KeyCode.None;
        bool showNextSet = cycleKey != KeyCode.None && cfg.AllowSwitching.Value;

        for (int i = Bars.Count - 1; i >= 0; i--)
        {
            Bar bar = Bars[i];
            if (bar.Object == null || bar.Mode == null || !IsAlive(bar.NextSet))
            {
                Bars.RemoveAt(i);
                continue;
            }

            if (bar.Sets != null)
            {
                if (!IsAlive(bar.Sets))
                {
                    bar.Sets = null;
                }
                else
                {
                    SetActiveIfChanged(bar.Sets, showSets);
                }
            }

            SetActiveIfChanged(bar.NextSet, showNextSet);
        }

        if (Bars.Count == 0)
        {
            return;
        }

        RefreshTexts(windowKey, cycleKey);
        FitBars();
    }

    private static bool IsAlive(Entry entry)
    {
        return entry.Root != null && entry.Label != null && entry.Key != null;
    }

    private static void SetActiveIfChanged(Entry entry, bool active)
    {
        GameObject go = entry.Root.gameObject;
        if (go.activeSelf != active)
        {
            go.SetActive(active);
        }
    }

    private static void RefreshTexts(KeyCode windowKey, KeyCode cycleKey)
    {
        if (Localization.instance == null)
        {
            return;
        }

        string language = Localization.instance.GetSelectedLanguage();
        bool languageChanged = !_textsWritten || !string.Equals(language, _lastLanguage, StringComparison.Ordinal);
        bool windowKeyChanged = languageChanged || windowKey != _lastWindowKey;
        bool cycleKeyChanged = languageChanged || cycleKey != _lastCycleKey;

        if (!windowKeyChanged && !cycleKeyChanged)
        {
            return;
        }

        if (windowKeyChanged)
        {
            string setsLabel = Notifier.Localize(Tokens.HintSets);
            string setsKey = DescribeKey(windowKey);
            for (int i = 0; i < Bars.Count; i++)
            {
                Entry? sets = Bars[i].Sets;
                if (sets != null)
                {
                    sets.Label.text = setsLabel;
                    sets.Key.text = setsKey;
                }
            }
        }

        if (cycleKeyChanged)
        {
            string nextSetLabel = Notifier.Localize(Tokens.HintNextSet);
            string nextSetKey = DescribeKey(cycleKey);
            for (int i = 0; i < Bars.Count; i++)
            {
                Entry nextSet = Bars[i].NextSet;
                nextSet.Label.text = nextSetLabel;
                nextSet.Key.text = nextSetKey;
            }
        }

        _lastLanguage = language;
        _lastWindowKey = windowKey;
        _lastCycleKey = cycleKey;
        _textsWritten = true;
    }

    internal static string DescribeKey(KeyCode code)
    {
        if (code == KeyCode.None)
        {
            return string.Empty;
        }

        if (KeyTokens.TryGetValue(code, out string token) && Localization.instance != null)
        {
            string? localized = Localization.instance.Localize(token);
            if (localized != null && localized.Length > 0 && !localized.Contains("MISSING KEY"))
            {
                return localized;
            }
        }

        string? name = ZInput.KeyCodeToDisplayName(code);
        if (name == null || name.Length == 0 || name.Contains("did not have corresponding"))
        {
            return code.ToString();
        }

        return name;
    }

    private static void FitBars()
    {
        float now = Time.unscaledTime;
        if (now < _nextFitTime)
        {
            return;
        }

        _nextFitTime = now + FitIntervalSeconds;

        for (int i = 0; i < Bars.Count; i++)
        {
            FitBar(Bars[i]);
        }
    }

    private static void FitBar(Bar bar)
    {
        if (!bar.Object.activeInHierarchy)
        {
            return;
        }

        RectTransform? parent = bar.Mode.parent as RectTransform;
        if (parent == null)
        {
            return;
        }

        float available = parent.rect.width;
        float preferred = LayoutUtility.GetPreferredWidth(bar.Mode);
        float scale = available > 0f && preferred > available
            ? Mathf.Max(MinFitScale, available / preferred)
            : 1f;

        // At MinFitScale the scale stays put while the width changes; sizeDelta depends on both.
        if (Mathf.Abs(scale - bar.AppliedScale) <= ScaleEpsilon && Mathf.Abs(available - bar.AppliedAvailable) <= 0.5f)
        {
            return;
        }

        if (scale < 1f)
        {
            if (!bar.HasSavedLayout)
            {
                if (bar.Mode.anchorMin != Vector2.zero
                    || bar.Mode.anchorMax != Vector2.one
                    || bar.Mode.sizeDelta != Vector2.zero
                    || bar.Mode.anchoredPosition != Vector2.zero)
                {
                    return;
                }

                bar.SavedPivot = bar.Mode.pivot;
                bar.SavedSizeDelta = bar.Mode.sizeDelta;
                bar.SavedLocalScale = bar.Mode.localScale;
                bar.HasSavedLayout = true;
            }

            bar.Mode.pivot = new Vector2(1f, 0.5f);
            bar.Mode.sizeDelta = new Vector2(available / scale - available, bar.SavedSizeDelta.y);
            bar.Mode.localScale = new Vector3(
                bar.SavedLocalScale.x * scale,
                bar.SavedLocalScale.y * scale,
                bar.SavedLocalScale.z);
        }
        else if (bar.HasSavedLayout)
        {
            bar.Mode.pivot = bar.SavedPivot;
            bar.Mode.sizeDelta = bar.SavedSizeDelta;
            bar.Mode.localScale = bar.SavedLocalScale;
        }

        bar.AppliedScale = scale;
        bar.AppliedAvailable = available;
    }

    private sealed class Entry
    {
        public readonly Transform Root;
        public readonly TMP_Text Label;
        public readonly TMP_Text Key;

        public Entry(Transform root, TMP_Text label, TMP_Text key)
        {
            Root = root;
            Label = label;
            Key = key;
        }
    }

    private sealed class Bar
    {
        public readonly GameObject Object;
        public readonly RectTransform Mode;
        public Entry? Sets;
        public readonly Entry NextSet;

        public bool HasSavedLayout;
        public Vector2 SavedPivot;
        public Vector2 SavedSizeDelta;
        public Vector3 SavedLocalScale;
        public float AppliedScale = 1f;
        public float AppliedAvailable = -1f;

        public Bar(GameObject obj, RectTransform mode, Entry? sets, Entry nextSet)
        {
            Object = obj;
            Mode = mode;
            Sets = sets;
            NextSet = nextSet;
        }
    }
}
