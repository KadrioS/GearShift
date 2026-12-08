using System.Collections.Generic;
using System.Globalization;
using GearShift.Core;
using UnityEngine;

namespace GearShift;

internal static class Notifier
{
    public static void Show(string text, MessageHud.MessageType type = MessageHud.MessageType.TopLeft)
    {
        Player? player = Player.m_localPlayer;
        if (player == null)
        {
            return;
        }

        // The top-left messages are drawn under the open inventory's panels.
        if (type == MessageHud.MessageType.TopLeft && InventoryGui.IsVisible())
        {
            type = MessageHud.MessageType.Center;
        }

        player.Message(type, text);
    }

    public static string Localize(string token, params string[] words)
    {
        if (Localization.instance == null)
        {
            return token;
        }

        return Localization.instance.Localize(token, words);
    }

    public static string DisplayName(LoadoutSet set, int index)
    {
        if (set.Name.Length > 0)
        {
            return set.Name;
        }

        return Localize(Tokens.SetN, (index + 1).ToString(CultureInfo.InvariantCulture));
    }

    public static string ItemName(ItemRef item)
    {
        if (ObjectDB.instance == null)
        {
            return item.PrefabName;
        }

        GameObject? prefab = ObjectDB.instance.GetItemPrefab(item.PrefabName);
        if (prefab == null)
        {
            return item.PrefabName;
        }

        ItemDrop? drop = prefab.GetComponent<ItemDrop>();
        if (drop == null || drop.m_itemData == null || drop.m_itemData.m_shared == null || string.IsNullOrEmpty(drop.m_itemData.m_shared.m_name))
        {
            return item.PrefabName;
        }

        return Localize(drop.m_itemData.m_shared.m_name);
    }

    // Vanilla's own word, so no translation; an upgraded piece no longer matches its sets (ItemRef).
    public static string Quality(ItemRef item)
    {
        if (item.Quality < 2)
        {
            return string.Empty;
        }

        return Localize("$item_quality") + ": " + item.Quality.ToString(CultureInfo.InvariantCulture);
    }

    public static void ShowProblems(SwitchSummary summary, IReadOnlyList<ItemRef>? extraRefused)
    {
        if (summary.Missing.Count > 0)
        {
            List<string?> names = new List<string?>(summary.Missing.Count);
            for (int i = 0; i < summary.Missing.Count; i++)
            {
                names.Add(ItemName(summary.Missing[i]));
            }

            Show(Localize(Tokens.MsgMissing, NameList.Format(names, NameList.DefaultMax)));
        }

        if (summary.Broken.Count > 0)
        {
            List<string?> names = new List<string?>(summary.Broken.Count);
            for (int i = 0; i < summary.Broken.Count; i++)
            {
                names.Add(ItemName(summary.Broken[i]));
            }

            Show(Localize(Tokens.MsgBroken, NameList.Format(names, NameList.DefaultMax)));
        }

        int refusedCount = summary.Refused.Count + (extraRefused != null ? extraRefused.Count : 0);
        if (refusedCount > 0)
        {
            List<string?> names = new List<string?>(refusedCount);
            for (int i = 0; i < summary.Refused.Count; i++)
            {
                names.Add(ItemName(summary.Refused[i]));
            }

            if (extraRefused != null)
            {
                for (int i = 0; i < extraRefused.Count; i++)
                {
                    names.Add(ItemName(extraRefused[i]));
                }
            }

            Show(Localize(Tokens.MsgRefused, NameList.Format(names, NameList.DefaultMax)));
        }
    }
}
