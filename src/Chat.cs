using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AmongPlus;

[HarmonyPatch]
internal static class Chat
{
    private static readonly Color bg = new(0.11f, 0.12f, 0.14f, 1f);
    private static readonly Color bb = new(0.18f, 0.20f, 0.23f, 1f);
    private static readonly List<string> snt = new();
    private static int cur;

    [HarmonyPatch(typeof(ChatBubble), nameof(ChatBubble.SetName)), HarmonyPostfix]
    private static void SetName(ChatBubble __instance, bool __1)
    {
        if (Settings.dc.Value)
        {
            var col = bb;
            if (__1) col.a = 0.6f;
            __instance.Background.color = col;
            __instance.TextArea.color = Color.white;
        }
        if (Settings.ts.Value)
            __instance.NameText.text += $" <size=65%><color=#9AA5B1>{DateTime.Now:HH:mm}</color></size>";
    }

    [HarmonyPatch(typeof(ChatController), nameof(ChatController.SendFreeChat)), HarmonyPrefix]
    private static void Remember(ChatController __instance)
    {
        var txt = __instance.freeChatField.Text;
        if (string.IsNullOrWhiteSpace(txt)) return;
        if (snt.Count == 0 || snt[^1] != txt) snt.Add(txt);
        if (snt.Count > 50) snt.RemoveAt(0);
        cur = snt.Count;
    }

    [HarmonyPatch(typeof(ChatController), nameof(ChatController.Update)), HarmonyPostfix]
    private static void Update(ChatController __instance)
    {
        if (!__instance.IsOpenOrOpening) return;
        var fld = __instance.freeChatField;
        if (Settings.dc.Value)
        {
            __instance.backgroundImage.color = bg;
            fld.background.color = bb;
            fld.textArea.outputText.color = Color.white;
            __instance.quickChatField.background.color = bb;
        }
        if (!Settings.hs.Value || !fld.textArea.hasFocus || snt.Count == 0) return;
        var dir = Input.GetKeyDown(KeyCode.UpArrow) ? -1 : Input.GetKeyDown(KeyCode.DownArrow) ? 1 : 0;
        if (dir == 0) return;
        cur = Math.Clamp(cur + dir, 0, snt.Count);
        fld.textArea.SetText(cur == snt.Count ? "" : snt[cur], "");
    }
}
