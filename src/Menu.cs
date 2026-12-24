using System;
using System.IO;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using ClickEvent = UnityEngine.UI.Button.ButtonClickedEvent;
using Object = UnityEngine.Object;

namespace AmongPlus;

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
internal static class Menu
{
    internal static Color drk, gry, tl, hv, mnt;

    private static MainMenuManager mm;
    private static GameObject pnl, rws, ico;
    private static string err;
    private static PassiveButton tpl;
    private static Vector3 tsc;

    private static void Postfix(MainMenuManager __instance)
    {
        mm = __instance;
        if (!tpl) Keep();
        Theme.Forget();
        Theme.Load();
        try { BuildIcon(); }
        catch (Exception ex) { Plugin.lg.LogError(ex); }
        try { BuildMain(); }
        catch (Exception ex) { Plugin.lg.LogError(ex); }
        Dress();
    }

    // A hidden copy of the real button, because playback runs after the main menu is unloaded.
    private static void Keep()
    {
        var src = mm.settingsButton;
        var hld = new GameObject("AmongPlus_Template");
        hld.SetActive(false);
        Object.DontDestroyOnLoad(hld);
        var sw = src.Colliders.Length > 0 ? src.Colliders[0].bounds.size.x : 0f;
        tsc = src.transform.lossyScale / (sw > 0.1f ? sw : 3f);
        tpl = Object.Instantiate(src, hld.transform);
        foreach (var ap in tpl.GetComponentsInChildren<AspectPosition>(true)) Object.DestroyImmediate(ap);
        foreach (var tt in tpl.GetComponentsInChildren<TextTranslatorTMP>(true)) Object.DestroyImmediate(tt);
        foreach (var tr in tpl.GetComponentsInChildren<Transform>(true)) if (tr.name == "Icon") tr.gameObject.SetActive(false);
    }

    private static Vector3 At(float x, float y, float dp)
    {
        var cam = Camera.main;
        return cam.ViewportToWorldPoint(new Vector3(x, y, cam.nearClipPlane + dp));
    }

    private static void Dress()
    {
        try { Theme.Paint(); }
        catch (Exception ex) { Plugin.lg.LogError(ex); }
        HtmlMenu.Refresh(mm);
    }

    // The icon and HTML page aren't part of the game's menu object, so they have to be hidden along with it.
    internal static void Tick()
    {
        if (!mm || !mm.mainMenuUI) return;
        var on = mm.mainMenuUI.activeInHierarchy;
        if (ico && ico.activeSelf != on) ico.SetActive(on);
        HtmlMenu.Show(on);
    }

    private static void Retheme()
    {
        Theme.Load();
        if (ico) Object.Destroy(ico);
        BuildIcon();
        Dress();
        Open(true);
    }

    private static void BuildIcon()
    {
        var sz = new Vector2(0.58f, 0.44f);
        var go = Box("AmongPlus_Matches", At(0.3f, 0.942f, 3f), sz, Color.white, Color.white, 200f);
        ico = go;
        var bg = go.GetComponent<SpriteRenderer>();
        bg.color = tl;
        var gl = new GameObject("Glyph") { layer = go.layer };
        gl.transform.SetParent(go.transform, false);
        gl.transform.localPosition = new Vector3(0, 0, -0.1f);
        var gs = gl.AddComponent<SpriteRenderer>();
        gs.sprite = Screen();
        gs.color = mnt;
        gl.transform.localScale = Vector3.one * (0.34f / gs.sprite.bounds.size.y);

        var pb = Clickable(go, sz, () => { if (pnl) Close(); else Open(false); });
        pb.OnMouseOver.AddListener((Action)(() => { bg.color = hv; gs.color = Color.white; }));
        pb.OnMouseOut.AddListener((Action)(() => { bg.color = tl; gs.color = mnt; }));
    }

    // The left panel is full, so every row gets a bit shorter to make room for one more.
    private static void BuildMain()
    {
        var par = mm.settingsButton.transform.parent;
        var pb = Object.Instantiate(mm.settingsButton, par);
        pb.transform.localPosition = mm.settingsButton.transform.localPosition;
        Setup(pb, "AMONG PLUS", () => { if (!pnl) Open(true); });
        foreach (var sr in pb.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.name != "Icon" || !sr.sprite) continue;
            var h = sr.sprite.bounds.size.y;
            sr.sprite = Screen();
            sr.transform.localScale *= h / sr.sprite.bounds.size.y;
        }

        Shrink(mm.playButton, 0.83f, 0.92f);
        Shrink(mm.inventoryButton, 0.22f, 0.92f);
        Shrink(mm.shopButton, -0.39f, 0.92f);
        var dv = par.Find("Divider");
        if (dv) dv.position = new Vector3(dv.position.x, -0.73f, dv.position.z);
        Shrink(mm.newsButton, -0.96f, 0.82f);
        Shrink(mm.myAccountButton, -1.33f, 0.82f);
        Shrink(mm.settingsButton, -1.70f, 0.82f);
        Shrink(pb, -2.07f, 0.82f);
    }

    private static void Shrink(PassiveButton pb, float y, float k)
    {
        var rf = pb.transform.Find("Inactive");
        if (!rf) return;
        pb.transform.position += new Vector3(0, y - rf.position.y, 0);
        foreach (var nm in new[] { "FontPlacer", "Highlight", "Inactive", "Disabled" })
        {
            var tr = pb.transform.Find(nm);
            var sr = tr ? tr.GetComponent<SpriteRenderer>() : null;
            if (!sr) continue;
            if (sr.drawMode != SpriteDrawMode.Simple) { sr.size = new Vector2(sr.size.x, sr.size.y * k); continue; }
            // Scale only the background: children get the inverse so icons and text keep their shape.
            tr.localScale = Vector3.Scale(tr.localScale, new Vector3(1, k, 1));
            for (var i = 0; i < tr.childCount; i++)
            {
                var ch = tr.GetChild(i);
                ch.localScale = Vector3.Scale(ch.localScale, new Vector3(1, 1 / k, 1));
            }
        }
        foreach (var cd in pb.Colliders)
        {
            var bc = cd.TryCast<BoxCollider2D>();
            if (bc) bc.size = new Vector2(bc.size.x, bc.size.y * k);
        }
    }

    internal static void Open(bool cfg)
    {
        Close();
        var sz = new Vector2(7.2f, 4.6f);
        pnl = Box("AmongPlus_Panel", At(0.5f, 0.5f, 2f), sz, drk, gry, 100f);
        // An empty click handler stops clicks from reaching the menu behind the panel.
        Clickable(pnl, sz, () => { });
        Button("MATCHES", pnl.transform, new Vector2(-2.2f, 1.85f), 2f, () => Fill(false));
        Button("SETTINGS", pnl.transform, new Vector2(0f, 1.85f), 2f, () => Fill(true));
        Button("CLOSE", pnl.transform, new Vector2(2.2f, 1.85f), 2f, Close);
        Fill(cfg);
    }

    private static void Close()
    {
        if (pnl) Object.Destroy(pnl);
        pnl = null;
    }

    private static void Fill(bool cfg)
    {
        if (rws) Object.Destroy(rws);
        rws = new GameObject("Rows");
        rws.transform.SetParent(pnl.transform, false);
        var n = 0;
        void Row(string txt, Action clk)
        {
            Button(txt, rws.transform, new Vector2(n % 2 == 0 ? -1.65f : 1.65f, 1.15f - n / 2 * 0.55f), 3f, clk);
            n++;
        }

        if (cfg)
        {
            void Toggle(string nm, ConfigEntry<bool> ce) =>
                Row($"{nm}: {(ce.Value ? "ON" : "OFF")}", () => { ce.Value = !ce.Value; Fill(true); });
            Toggle("DARK CHAT", Settings.dc);
            Toggle("TIMESTAMPS", Settings.ts);
            Toggle("CHAT HISTORY", Settings.hs);
            Toggle("RECORD DEMOS", Settings.rec);
            Toggle("RECORD ONLINE", Settings.off);
            Toggle("CHAT IN DEMOS", Settings.rch);
            Toggle("NAMES IN DEMOS", Settings.rnm);
            Row($"THEME: {Theme.tnm}", () => { Theme.NextTheme(); Retheme(); });
            Row($"ACCENT: {Theme.anm}", () => { Theme.NextAccent(); Retheme(); });
            Row($"HTML MENU: {(Settings.htm.Value ? "ON" : "OFF")}", () => { Settings.htm.Value = !Settings.htm.Value; HtmlMenu.Refresh(mm); Fill(true); });
            return;
        }

        if (err != null) { Row(err, () => { }); err = null; }
        if (Lobby.gid != 0) Row("REJOIN LAST LOBBY", () => { Close(); Lobby.Rejoin(); });
        var fls = Directory.Exists(Recorder.dir)
            ? new DirectoryInfo(Recorder.dir).GetFiles("*.audemo").OrderByDescending(fi => fi.Name).Take(10).ToArray()
            : Array.Empty<FileInfo>();
        foreach (var fi in fls) Row(Path.GetFileNameWithoutExtension(fi.Name).Replace('_', ' '), () => Play(fi.FullName));
        if (n == 0) Row("NO MATCHES YET", () => { });
    }

    private static void Play(string pth)
    {
        try { Playback.Start(pth); Close(); }
        catch (Exception ex)
        {
            Plugin.lg.LogError(ex);
            err = "COULD NOT OPEN DEMO";
            Fill(false);
        }
    }

    private static void Button(string txt, Transform par, Vector2 pos, float w, Action clk)
    {
        var pb = Object.Instantiate(tpl, par);
        var ls = tsc * w;
        // The label sits in front of its button; without a flat z it lands behind the camera's near plane.
        ls.z = 0.1f;
        pb.transform.localScale = ls;
        pb.transform.localPosition = new Vector3(pos.x, pos.y, -0.5f);
        Setup(pb, txt, clk);
    }

    private static void Setup(PassiveButton pb, string txt, Action clk)
    {
        pb.name = "AmongPlus_" + txt;
        foreach (var ap in pb.GetComponentsInChildren<AspectPosition>(true)) Object.DestroyImmediate(ap);
        foreach (var tt in pb.GetComponentsInChildren<TextTranslatorTMP>(true)) Object.DestroyImmediate(tt);
        pb.OnClick = new ClickEvent();
        pb.OnClick.AddListener(clk);
        pb.gameObject.SetActive(true);
        Theme.Paint(pb);

        var tb = pb.buttonText;
        if (!tb) { Plugin.lg.LogWarning($"No label on {txt}"); return; }
        tb.enableWordWrapping = false;
        tb.overflowMode = TextOverflowModes.Overflow;
        tb.enableAutoSizing = false;
        tb.text = txt;
        tb.ForceMeshUpdate();
    }

    internal static TextMeshPro Tile(string txt, Transform par, Vector2 pos, Vector2 sz, Action clk)
    {
        var go = Box("Tile_" + txt, Vector3.zero, sz, Color.white, Color.white, 200f);
        go.transform.SetParent(par, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, -0.5f);
        var bg = go.GetComponent<SpriteRenderer>();
        bg.color = tl;
        var tb = Label(txt, go.transform, Vector2.zero, sz * 0.85f);
        var pb = Clickable(go, sz, clk);
        pb.OnMouseOver.AddListener((Action)(() => { bg.color = hv; tb.color = Color.white; }));
        pb.OnMouseOut.AddListener((Action)(() => { bg.color = tl; tb.color = mnt; }));
        return tb;
    }

    internal static TextMeshPro Label(string txt, Transform par, Vector2 pos, Vector2 sz)
    {
        var tb = Object.Instantiate(tpl.buttonText, par);
        tb.name = "Label";
        var rc = tb.rectTransform;
        rc.anchorMin = rc.anchorMax = rc.pivot = new Vector2(0.5f, 0.5f);
        rc.sizeDelta = sz;
        rc.localScale = Vector3.one;
        rc.localPosition = new Vector3(pos.x, pos.y, -0.1f);
        tb.margin = Vector4.zero;
        tb.richText = false;
        tb.alignment = TextAlignmentOptions.Center;
        tb.enableWordWrapping = false;
        tb.overflowMode = TextOverflowModes.Overflow;
        tb.enableAutoSizing = true;
        tb.fontSizeMin = 0.5f;
        tb.fontSizeMax = 2.4f;
        tb.color = mnt;
        tb.text = txt;
        return tb;
    }

    internal static PassiveButton Clickable(GameObject go, Vector2 sz, Action clk)
    {
        var bc = go.AddComponent<BoxCollider2D>();
        bc.size = sz;
        var pb = go.AddComponent<PassiveButton>();
        pb.OnClick = new ClickEvent();
        pb.OnClick.AddListener(clk);
        pb.OnMouseOver = new UnityEvent();
        pb.OnMouseOut = new UnityEvent();
        pb.Colliders = new Collider2D[] { bc };
        return pb;
    }

    internal static GameObject Box(string nm, Vector3 pos, Vector2 sz, Color fc, Color ec, float ppu)
    {
        var go = new GameObject(nm);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Draw(64, 24, ppu, (x, y) =>
        {
            var d = Dist(x, y, 31.5f, 31.5f, 31f, 31f, 14f);
            var col = Color.Lerp(fc, ec, Mathf.Clamp01(d + 5f));
            col.a = Mathf.Clamp01(0.5f - d);
            return col;
        });
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = sz;
        return go;
    }

    // Distance in pixels to a rounded rectangle's edge (negative inside), used for smooth edges.
    private static float Dist(float x, float y, float cx, float cy, float hw, float hh, float r)
    {
        var dx = Mathf.Abs(x - cx) - hw + r;
        var dy = Mathf.Abs(y - cy) - hh + r;
        var ox = Mathf.Max(dx, 0f);
        var oy = Mathf.Max(dy, 0f);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
    }

    private static Sprite Screen() => Draw(128, 0, 100f, (x, y) =>
    {
        var frm = Mathf.Abs(Dist(x, y, 63.5f, 74f, 54f, 40f, 12f)) - 5f;
        var bas = Dist(x, y, 63.5f, 14f, 28f, 5f, 5f);
        var tri = Mathf.Max(48f - x, (Mathf.Abs(y - 74f) - (86f - x) * 0.6f) * 0.857f);
        return new Color(1, 1, 1, Mathf.Clamp01(0.5f - Mathf.Min(frm, Mathf.Min(bas, tri))));
    });

    private static Sprite Draw(int s, int bd, float ppu, Func<int, int, Color> px)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (var y = 0; y < s; y++) for (var x = 0; x < s; x++) tex.SetPixel(x, y, px(x, y));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), ppu, 0,
            SpriteMeshType.FullRect, new Vector4(bd, bd, bd, bd));
    }
}
