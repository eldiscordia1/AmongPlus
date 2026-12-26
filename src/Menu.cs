using System;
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

    internal static MainMenuManager mm;
    internal static bool vis => mm && mm.mainMenuUI && mm.mainMenuUI.activeInHierarchy;
    private static GameObject ico;
    private static PassiveButton tpl;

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
        tpl = Object.Instantiate(src, hld.transform);
        foreach (var ap in tpl.GetComponentsInChildren<AspectPosition>(true)) Object.DestroyImmediate(ap);
        foreach (var tt in tpl.GetComponentsInChildren<TextTranslatorTMP>(true)) Object.DestroyImmediate(tt);
        foreach (var tr in tpl.GetComponentsInChildren<Transform>(true)) if (tr.name == "Icon") tr.gameObject.SetActive(false);
    }

    internal static Vector3 At(float x, float y, float dp)
    {
        var cam = Camera.main;
        return cam.ViewportToWorldPoint(new Vector3(x, y, cam.nearClipPlane + dp));
    }

    private static void Dress()
    {
        try { Theme.Paint(); }
        catch (Exception ex) { Plugin.lg.LogError(ex); }
        HtmlMenu.Refresh(mm);
        try { Classic.Build(mm); }
        catch (Exception ex) { Plugin.lg.LogError(ex); Classic.Clear(); }
    }

    // The icon and HTML page aren't part of the game's menu object, so they have to be hidden along with it.
    internal static void Tick()
    {
        if (!mm || !mm.mainMenuUI) return;
        var on = mm.mainMenuUI.activeInHierarchy;
        if (ico && ico.activeSelf != on) ico.SetActive(on);
        if (!on && Hub.open) Hub.Close();
        HtmlMenu.Show(on);
        Classic.Tick(on);
    }

    internal static void Retheme()
    {
        Theme.Load();
        if (ico) Object.Destroy(ico);
        BuildIcon();
        Dress();
        Hub.Open("LOOK");
    }

    private static void BuildIcon()
    {
        var sz = new Vector2(0.58f, 0.44f);
        var go = Box("AmongPlus_Matches", At(Classic.on ? 0.88f : 0.3f, 0.942f, 3f), sz, Color.white, Color.white, 200f);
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

        var pb = Clickable(go, sz, Hub.Toggle);
        pb.OnMouseOver.AddListener((Action)(() => { bg.color = hv; gs.color = Color.white; }));
        pb.OnMouseOut.AddListener((Action)(() => { bg.color = tl; gs.color = mnt; }));
    }

    // The left panel is full, so every row gets a bit shorter to make room for one more.
    private static void BuildMain()
    {
        var par = mm.settingsButton.transform.parent;
        var pb = Object.Instantiate(mm.settingsButton, par);
        pb.transform.localPosition = mm.settingsButton.transform.localPosition;
        Setup(pb, "AMONG PLUS", () => { if (!Hub.open) Hub.Toggle(); });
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

    internal static Sprite Draw(int s, int bd, float ppu, Func<int, int, Color> px)
    {
        var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (var y = 0; y < s; y++) for (var x = 0; x < s; x++) tex.SetPixel(x, y, px(x, y));
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), ppu, 0,
            SpriteMeshType.FullRect, new Vector4(bd, bd, bd, bd));
    }
}
