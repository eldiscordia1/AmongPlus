using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

namespace AmongPlus;

[BepInPlugin("amongplus.mod", "AmongPlus", "1.3.0")]
public class Plugin : BasePlugin
{
    internal static ManualLogSource lg;

    public override void Load()
    {
        lg = Log;
        Settings.Bind(Config);
        AddComponent<Ticker>();
        new Harmony("amongplus.mod").PatchAll(typeof(Plugin).Assembly);
    }
}

internal static class Settings
{
    internal static ConfigEntry<bool> dc, ts, hs, rec, off, rch, rnm;
    internal static ConfigEntry<bool> htm;
    internal static ConfigEntry<string> thm, acc, sty;

    internal static void Bind(ConfigFile cf)
    {
        dc = cf.Bind("Chat", "DarkTheme", true, "Dark chat window and bubbles");
        ts = cf.Bind("Chat", "Timestamps", true, "Show local time next to names");
        hs = cf.Bind("Chat", "MessageHistory", true, "Up/down arrows recall sent messages");
        Keys.Bind(cf);
        sty = cf.Bind("Look", "MenuStyle", "CURRENT", "CURRENT, 2018 or 2020");
        thm = cf.Bind("Look", "Theme", "DEFAULT", "DEFAULT, DARK, MIDNIGHT or OLED");
        acc = cf.Bind("Look", "Accent", "TEAL", "TEAL, RED, ORANGE, GOLD, GREEN, BLUE, PURPLE, PINK, WHITE or a hex color like #FF8800");
        htm = cf.Bind("Look", "HtmlMenu", false, "Experimental: build the left menu from BepInEx/AmongPlus/menu.html");
        rec = cf.Bind("Demos", "Record", true, "Record matches");
        off = cf.Bind("Demos", "RecordOnOfficialServers", false, "Also record on Innersloth servers");
        rch = cf.Bind("Demos", "IncludeChat", false, "Save chat in demos");
        rnm = cf.Bind("Demos", "IncludeNames", true, "Save player names in demos");
    }
}

public class Ticker : MonoBehaviour
{
    public Ticker(IntPtr ptr) : base(ptr) { }

    private void Update()
    {
        try { Recorder.Tick(); }
        catch (Exception ex) { Plugin.lg.LogError(ex); Recorder.Abort(); }
        try { Playback.Tick(); }
        catch (Exception ex) { Plugin.lg.LogError(ex); Playback.Stop(); }
        try { Keys.Tick(); }
        catch (Exception ex) { Plugin.lg.LogError(ex); }
        try { Menu.Tick(); Classic.LocalTick(); }
        catch (Exception ex) { Plugin.lg.LogError(ex); }
        try { BuyAll.Tick(); }
        catch (Exception ex) { Plugin.lg.LogError(ex); BuyAll.Fail(); }
    }

    private void OnApplicationQuit() => Recorder.Finish();
}

[HarmonyPatch(typeof(ModManager), nameof(ModManager.LateUpdate))]
internal static class StampPatch
{
    private static void Prefix(ModManager __instance) => __instance.ShowModStamp();
}
