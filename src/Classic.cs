using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.Data;
using HarmonyLib;
using InnerNet;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace AmongPlus;

// Redraws the 2018 and 2020 menus over the current one. Their buttons press the real ones underneath.
[HarmonyPatch]
internal static class Classic
{
    private static readonly string[] sts = { "CURRENT", "2018", "2020" };
    private static readonly Color grn = new(0.2f, 1f, 0.3f);

    private sealed class Flt { internal Transform tr; internal Vector2 vel; internal float rot; }

    private static readonly List<Flt> fls = new();
    private static MainMenuManager mm;
    private static readonly List<SpriteRenderer> crs = new();
    private static readonly List<GameObject> gms = new();
    private static GameObject rt, bk, hom, onl, kp;
    private static Transform gp;
    private static SpriteRenderer lgo;
    private static TMP_FontAsset fnt;
    private static TextMeshPro ctx, rtx, etx, ntx, vtx;
    private static VersionShower ver;
    private static GameDiscovery gd;
    private static Action pnd;
    private static string cod = "";
    private static float hw, pt, gt;
    private static bool sub;
    internal static bool typ;

    internal static bool on => snm != sts[0];
    internal static string snm => sts.FirstOrDefault(s => s.Equals(Settings.sty.Value, StringComparison.OrdinalIgnoreCase)) ?? sts[0];

    internal static void Next() => Settings.sty.Value = sts[(Array.IndexOf(sts, snm) + 1) % sts.Length];

    internal static void Build(MainMenuManager m)
    {
        mm = m;
        gd = null;
        Clear();
        if (!on) return;
        Keep();
        var cp = Camera.main.transform.position;
        // In front of the menu, but behind the game's popups, which start at z -9.
        Base(new Vector3(cp.x, cp.y, -8.5f));

        hom = Group("Home");
        Logo();
        if (snm == "2018") Old(); else Mid();
        if (snm == "2020")
        {
            onl = Group("Online");
            Online();
            onl.SetActive(false);
        }

        bk = new GameObject("AmongPlus_Back");
        bk.transform.position = Menu.At(0.5f, 0.942f, 3f);
        Menu.Tile("BACK TO " + snm, bk.transform, Vector2.zero, new Vector2(1.9f, 0.4f), Back);
        bk.SetActive(false);
    }

    internal static void Clear()
    {
        if (rt) Object.Destroy(rt);
        if (bk) Object.Destroy(bk);
        rt = bk = hom = onl = null;
        ctx = rtx = etx = ntx = vtx = null;
        fls.Clear();
        gms.Clear();
        pnd = null;
        sub = typ = false;
        cod = "";
    }

    // Copies of the crewmate art and logo that survive scene changes, because the Local screen is its own scene.
    private static void Keep()
    {
        if (kp) return;
        kp = new GameObject("AmongPlus_Template");
        kp.SetActive(false);
        Object.DontDestroyOnLoad(kp);
        crs.Clear();
        SpriteRenderer Copy(Sprite sp)
        {
            var sr = new GameObject("Art").AddComponent<SpriteRenderer>();
            sr.transform.SetParent(kp.transform, false);
            sr.sprite = sp;
            return sr;
        }

        var src = Object.FindObjectsOfType<SpriteRenderer>(true)
            .Where(s => s.sprite && s.sprite.name == "LOGO-AU")
            .OrderByDescending(s => s.bounds.size.x).FirstOrDefault();
        lgo = src ? Copy(src.sprite) : null;
        if (!lgo) Plugin.lg.LogWarning("Classic logo not found, using text");

        var ej = mm.ejectMenu;
        var pf = ej && ej.pool && ej.pool.Prefab ? ej.pool.Prefab.TryCast<PlayerParticle>() : null;
        if (!pf || ej.Sprites == null) return;
        foreach (var inf in ej.Sprites)
        {
            if (inf == null || !inf.image) continue;
            var sr = Copy(inf.image);
            sr.sharedMaterial = pf.myRend.sharedMaterial;
            crs.Add(sr);
        }
    }

    private static void Base(Vector3 pos)
    {
        var cam = Camera.main;
        hw = cam.orthographicSize * cam.aspect;
        fnt = TMP_Settings.defaultFontAsset;
        rt = new GameObject("AmongPlus_Classic");
        rt.transform.position = pos;
        gp = rt.transform;
        var cov = Put(Menu.Box("Cover", Vector3.zero, new Vector2(40f, 20f), Color.black, Color.black, 100f), 0, 0, 0);
        Menu.Clickable(cov, new Vector2(40f, 20f), () => { });
        Space();
        ver = Object.FindObjectOfType<VersionShower>(true);
        vtx = Plain("v" + Application.version, -hw + 1.6f, 2.8f, 3f, 1.6f, TextAlignmentOptions.Left);
    }

    private static GameObject Group(string nm)
    {
        var go = new GameObject(nm);
        go.transform.SetParent(rt.transform, false);
        gp = go.transform;
        return go;
    }

    internal static void Tick(bool vis)
    {
        if (!rt || !mm) return;
        if (rt.activeSelf != (vis && !sub)) rt.SetActive(vis && !sub);
        if (bk && bk.activeSelf != (vis && sub)) bk.SetActive(vis && sub);
        if (pnd != null)
        {
            var now = Time.realtimeSinceStartup;
            if (now > pt + 20f) pnd = null;
            else if (now > pt + 0.3f && !mm.animating && mm.onlineButtons.activeInHierarchy)
            {
                var act = pnd;
                pnd = null;
                act();
            }
        }
        if (!rt.activeSelf) return;
        Tidy();
        Drift();
        Type();
    }

    // The game animates its submenus away and can leave them on, so keep them off while the old menu is showing.
    private static void Tidy()
    {
        foreach (var go in new[] { mm.gameModeButtons, mm.accountButtons, mm.onlineButtons, mm.enterCodeButtons, mm.creditsScreen })
            if (go && go.activeSelf) go.SetActive(false);
        if (mm.screenTint && mm.screenTint.enabled) mm.screenTint.enabled = false;
    }

    private static void Drift()
    {
        // The game's label says "VERSION" until it has loaded, so only copy it once it has a number.
        if (vtx && ver && ver.text && ver.text.text.Any(char.IsDigit) && vtx.text != ver.text.text) vtx.text = ver.text.text;
        foreach (var fl in fls)
        {
            var pos = fl.tr.localPosition;
            pos.x += fl.vel.x * Time.deltaTime;
            pos.y += fl.vel.y * Time.deltaTime;
            if (pos.x < -hw - 1f) { pos.x = hw + 1f; pos.y = Random.Range(-3f, 3f); }
            fl.tr.localPosition = pos;
            if (fl.rot != 0f) fl.tr.Rotate(0, 0, fl.rot * Time.deltaTime);
        }
    }

    private static GameObject Put(GameObject go, float x, float y, float z)
    {
        go.transform.SetParent(gp, false);
        go.transform.localPosition = new Vector3(x, y, z);
        return go;
    }

    private static void Space()
    {
        var sr = new GameObject("Star").AddComponent<SpriteRenderer>();
        sr.sprite = Disc(16, Color.white, Color.white);
        for (var i = 0; i < 70; i++)
        {
            var st = i == 0 ? sr.gameObject : Object.Instantiate(sr.gameObject);
            var sz = Random.Range(0.12f, 0.4f);
            st.transform.localScale = new Vector3(sz, sz, 1);
            Put(st, Random.Range(-hw, hw), Random.Range(-3f, 3f), -0.01f);
            fls.Add(new Flt { tr = st.transform, vel = new Vector2(-sz * 0.6f, 0) });
        }

        for (var i = 0; i < 9 && crs.Count > 0; i++)
        {
            var go = Crew(i, Random.Range(0.45f, 1.5f), Random.Range(0f, 360f));
            Put(go, Random.Range(-hw, hw), Random.Range(-3f, 3f), -0.02f - i * 0.005f);
            fls.Add(new Flt { tr = go.transform, vel = new Vector2(Random.Range(-0.9f, -0.25f), Random.Range(-0.08f, 0.08f)), rot = Random.Range(-25f, 25f) });
        }
    }

    private static GameObject Crew(int col, float h, float rot)
    {
        var src = crs[Random.Range(0, crs.Count)];
        var go = new GameObject("Crewmate");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = src.sprite;
        sr.material = new Material(src.sharedMaterial);
        sr.material.SetInt("_MaskLayer", 0);
        PlayerMaterial.SetColors(col, sr);
        go.transform.localScale = Vector3.one * (h / src.sprite.bounds.size.y);
        go.transform.Rotate(0, 0, rot);
        return go;
    }

    private static void Logo()
    {
        if (!lgo)
        {
            Plain("AMONG US", 0, 2f, 4.4f, 12f, TextAlignmentOptions.Center, false);
            return;
        }
        var sr = new GameObject("Logo").AddComponent<SpriteRenderer>();
        sr.sprite = lgo.sprite;
        sr.transform.localScale = Vector3.one * (4.38f / lgo.sprite.bounds.size.x);
        Put(sr.gameObject, 0, 2f, -0.1f);
    }

    private static TextMeshPro Plain(string txt, float x, float y, float w, float fs, TextAlignmentOptions al, bool ari = true)
    {
        var tb = Menu.Label(txt, gp, new Vector2(x, y), new Vector2(w, fs * 0.16f));
        tb.fontSizeMax = fs;
        tb.alignment = al;
        tb.color = Color.white;
        if (ari && fnt) tb.font = fnt;
        tb.transform.localPosition = new Vector3(x, y, -0.2f);
        return tb;
    }

    private static void Inner(SpriteRenderer sr, float w, float h)
    {
        var go = Menu.Box("Inner", Vector3.zero, new Vector2(w - 0.14f, h - 0.14f), Color.clear, Color.white, 200f);
        go.transform.SetParent(sr.transform, false);
        go.transform.localPosition = new Vector3(0, 0, -0.02f);
    }

    private static void Named()
    {
        var sr = Outline(DataManager.Player.Customization.Name, 0, 2.3f, 4.48f, 0.66f, 3.2f, () => { }, true);
        Inner(sr, 4.48f, 0.66f);
        ntx = sr.GetComponentInChildren<TextMeshPro>();
    }

    private static void Head(string txt, float y, Color bg, int n)
    {
        var sr = new GameObject("Badge").AddComponent<SpriteRenderer>();
        sr.sprite = Disc(128, bg, Color.white, n == 2);
        Put(sr.gameObject, -1.97f, y, -0.12f);
        for (var i = 0; i < n && crs.Count > 0; i++)
        {
            var go = Crew(7, n == 1 ? 0.8f : 0.5f, n == 1 ? 0f : Random.Range(-40f, 40f));
            var an = i * Mathf.PI * 2f / n + 0.6f;
            Put(go, -1.97f + (n == 1 ? 0f : Mathf.Cos(an) * 0.3f), y + (n == 1 ? 0f : Mathf.Sin(an) * 0.3f), -0.14f - i * 0.005f);
        }
        Plain(txt, 0.6f, y + 0.25f, 3.7f, 4.4f, TextAlignmentOptions.Left, false);
        Put(Menu.Box("Line", Vector3.zero, new Vector2(3.79f, 0.045f), Color.white, Color.white, 800f), 0.61f, y, -0.13f);
    }

    private static void Corner(Action back)
    {
        Outline("Back", -hw + 0.6f, -2.65f, 0.98f, 0.48f, 2.6f, back, true);
    }

    private static void Online()
    {
        Named();
        Head("HOST", 1.12f, new Color(0.13f, 0.17f, 0.3f), 1);
        Outline("Create Game", 0, 0.79f, 1.9f, 0.46f, 2.4f, () => Later(mm.OpenCreateGame), true);
        Head("PUBLIC", -0.5f, new Color(0.16f, 0.35f, 0.75f), 2);
        Outline("Find Game", 0, -0.89f, 1.9f, 0.46f, 2.4f, () => Later(mm.findGameButton.OnClick), true);
        Head("PRIVATE", -2.13f, new Color(0.1f, 0.12f, 0.22f), 3);
        var sr = Outline("Enter Code", 0, -2.46f, 1.9f, 0.46f, 2.4f, () => { typ = true; Code(); }, true);
        ctx = sr.GetComponentInChildren<TextMeshPro>();

        var ar = new GameObject("Arrow").AddComponent<SpriteRenderer>();
        ar.sprite = Menu.Draw(48, 0, 100f, (x, y) =>
            Mathf.Abs(y - 23.5f) < (46 - x) * 0.5f && !(x < 14 && Mathf.Abs(y - 23.5f) < (14 - x)) ? Color.white : Color.clear);
        Put(ar.gameObject, 1.4f, -2.46f, -0.15f);
        Hover(Menu.Clickable(ar.gameObject, new Vector2(0.5f, 0.5f), Join), ar);

        Round(hw - 0.43f, Mark(), () => Sub(() => Tap(mm.howToPlayButton)), 2.58f);
        Round(hw - 0.55f, Globe(), Region, -2.3f);
        rtx = Plain("", hw - 0.75f, -2.78f, 1.4f, 1.3f, TextAlignmentOptions.Center);
        Corner(() => Page(false));
    }

    private static void Page(bool o)
    {
        typ = false;
        hom.SetActive(!o);
        onl.SetActive(o);
        if (!o) return;
        ntx.text = DataManager.Player.Customization.Name;
        rtx.text = ServerManager.Instance.CurrentRegion?.Name ?? "";
    }

    // Create and Find need the game's online menu open first, so open it and continue once it has settled.
    private static void Later(Action act)
    {
        pnd = act;
        pt = Time.realtimeSinceStartup;
        Sub(() => Tap(mm.PlayOnlineButton));
    }

    private static void Region()
    {
        var sm = ServerManager.Instance;
        var rgs = sm.AvailableRegions;
        var i = 0;
        while (i < rgs.Length && rgs[i].Name != sm.CurrentRegion.Name) i++;
        sm.SetRegion(rgs[(i + 1) % rgs.Length]);
        rtx.text = sm.CurrentRegion.Name;
    }

    private static void Code()
    {
        if (ctx) ctx.text = cod.Length > 0 || typ ? cod + (typ ? "_" : "") : "Enter Code";
    }

    private static void Type()
    {
        if (!typ || !onl || !onl.activeSelf) return;
        var old = cod;
        var inp = Input.inputString;
        if (Input.GetKey(KeyCode.LeftControl) && Input.GetKeyDown(KeyCode.V)) inp = GUIUtility.systemCopyBuffer ?? "";
        foreach (var ch in inp)
        {
            if (ch == '\b') { if (cod.Length > 0) cod = cod[..^1]; }
            else if (ch is '\n' or '\r') { if (cod.Length is 4 or 6) { Join(); return; } }
            else if (cod.Length < 6 && char.ToUpperInvariant(ch) is >= 'A' and <= 'Z') cod += char.ToUpperInvariant(ch);
        }
        if (cod != old) Code();
    }

    private static void Join()
    {
        if (cod.Length is not (4 or 6)) { typ = true; Code(); return; }
        typ = false;
        Code();
        var cl = AmongUsClient.Instance;
        cl.StartCoroutine(cl.CoJoinOnlineGameFromCode(GameCode.GameNameToInt(cod), false));
    }

    [HarmonyPatch(typeof(GameDiscovery), nameof(GameDiscovery.Start)), HarmonyPostfix]
    private static void Local(GameDiscovery __instance)
    {
        if (snm != "2020" || !kp) return;
        try
        {
            mm = null;
            Clear();
            gd = __instance;
            gt = 0f;
            var cam = Camera.main;
            var lim = cam.transform.position.z + cam.nearClipPlane + 1f;
            var z = lim + 100f;
            // Just in front of what's on screen now, so popups the game opens later can still appear on top.
            // The mod stamp lives in DontDestroyOnLoad right at the camera, so it doesn't count.
            foreach (var rd in Object.FindObjectsOfType<Renderer>())
                if (rd.gameObject.scene.name != "DontDestroyOnLoad") z = Mathf.Min(z, rd.transform.position.z);
            Base(new Vector3(cam.transform.position.x, cam.transform.position.y, Mathf.Max(z - 1f, lim)));
            Named();
            Head("HOST", 1.12f, new Color(0.13f, 0.17f, 0.3f), 1);
            Outline("Create Game", 0, 0.79f, 2.2f, 0.46f, 2.4f, Host, true);
            Plain("Available Games", -1.1f, 0.05f, 3f, 2.1f, TextAlignmentOptions.Left);
            var sr = Put(Menu.Box("List", Vector3.zero, new Vector2(5.38f, 2.79f), Color.black, Color.white, 110f), 0, -1.48f, -0.12f).GetComponent<SpriteRenderer>();
            Inner(sr, 5.38f, 2.79f);
            etx = Plain("Looking for games...", 0, -1.48f, 4f, 1.8f, TextAlignmentOptions.Center);
            etx.color = Menu.gry;
            Corner(() => SceneManager.LoadScene("MainMenu"));
        }
        catch (Exception ex)
        {
            Plugin.lg.LogError(ex);
            Clear();
            gd = null;
        }
    }

    private static void Host()
    {
        var hb = Object.FindObjectsOfType<HostLocalGameButton>(true).FirstOrDefault(b => b.NetworkMode == NetworkModes.LocalGame);
        Plugin.lg.LogInfo(hb ? $"Local host button: {hb.name}, active={hb.gameObject.activeInHierarchy}" : "Local host button not found");
        // From here the game shows its own screens, so get out of the way.
        rt.SetActive(false);
        if (!hb) return;
        var pb = hb.GetComponent<PassiveButton>();
        if (pb) pb.OnClick.Invoke(); else hb.OnClick();
    }

    internal static void LocalTick()
    {
        if (!gd || !rt || !rt.activeSelf) return;
        Drift();
        if (Time.realtimeSinceStartup < gt) return;
        gt = Time.realtimeSinceStartup + 0.5f;
        foreach (var go in gms) Object.Destroy(go);
        gms.Clear();
        foreach (var jb in gd.ItemLocation.GetComponentsInChildren<JoinGameButton>(true))
        {
            if (gms.Count >= 4) break;
            var nm = jb.gameNameText ? jb.gameNameText.text : "Game";
            var sr = Outline(nm, 0, -0.5f - gms.Count * 0.6f, 4.9f, 0.52f, 2.2f, () =>
            {
                rt.SetActive(false);
                if (jb) jb.OnClick();
            }, true);
            sr.transform.localPosition += new Vector3(0, 0, -0.05f);
            gms.Add(sr.gameObject);
        }
        etx.gameObject.SetActive(gms.Count == 0);
    }

    private static void Old()
    {
        var y = 1.07f;
        void Row(string txt, Action clk)
        {
            Inner(Outline(txt, 0, y, 3.02f, 0.6f, 2.6f, clk, true), 3.02f, 0.6f);
            y -= 0.7f;
        }
        Row("Play", () => Sub(mm.OpenGameModeMenu));
        Row("How To Play", () => Sub(() => Tap(mm.howToPlayButton)));
        Row("Free Play Mode", () => Sub(() => Tap(mm.freePlayButton)));
        Row("Options", () => mm.settingsButton.OnClick.Invoke());
        Row("Store", () => mm.shopButton.OnClick.Invoke());
        Row("Credits", () => Sub(mm.OpenCredits));
    }

    private static void Mid()
    {
        Outline("LOCAL", -1.03f, -0.93f, 1.88f, 0.79f, 5f, () => Sub(() => Tap(mm.playLocalButton)));
        Outline("ONLINE", 1.03f, -0.93f, 1.88f, 0.79f, 5f, () => Page(true));
        Outline("HOW TO PLAY", -1.03f, -1.72f, 1.88f, 0.48f, 3f, () => Sub(() => Tap(mm.howToPlayButton)));
        Outline("FREEPLAY", 1.03f, -1.72f, 1.88f, 0.48f, 3f, () => Sub(() => Tap(mm.freePlayButton)));
        Outline("QUIT", -hw + 0.6f, -2.65f, 0.95f, 0.45f, 2.6f, () => mm.quitButton.OnClick.Invoke());
        Round(-2f, Pic(mm.newsButton), () => mm.newsButton.OnClick.Invoke());
        Round(-1f, Pic(mm.settingsButton), () => mm.settingsButton.OnClick.Invoke());
        Round(0f, Pic(mm.inventoryButton), () => mm.inventoryButton.OnClick.Invoke());
        Round(1f, Bars(), () => mm.accountStatsButton.OnClick.Invoke());
        Round(2f, Pic(mm.shopButton), () => mm.shopButton.OnClick.Invoke());
    }

    private static SpriteRenderer Outline(string txt, float x, float y, float w, float h, float fs, Action clk, bool ari = false)
    {
        var sz = new Vector2(w, h);
        var go = Put(Menu.Box(txt, Vector3.zero, sz, Color.black, Color.white, 110f), x, y, -0.15f);
        var sr = go.GetComponent<SpriteRenderer>();
        var tb = Menu.Label(txt, go.transform, Vector2.zero, sz * 0.82f);
        tb.fontSizeMax = fs;
        tb.color = Color.white;
        if (ari && fnt) tb.font = fnt;
        Hover(Menu.Clickable(go, sz, clk), sr);
        return sr;
    }

    private static void Round(float x, Sprite ic, Action clk, float y = -2.43f)
    {
        var go = new GameObject("Round");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Disc(64, new Color(0.85f, 0.86f, 0.87f), new Color(0.45f, 0.47f, 0.5f));
        Put(go, x, y, -0.15f);
        if (ic)
        {
            var ir = new GameObject("Glyph").AddComponent<SpriteRenderer>();
            ir.sprite = ic;
            ir.transform.SetParent(go.transform, false);
            ir.transform.localPosition = new Vector3(0, 0, -0.05f);
            ir.transform.localScale = Vector3.one * (0.4f / Mathf.Max(ic.bounds.size.x, ic.bounds.size.y));
        }
        Hover(Menu.Clickable(go, new Vector2(0.64f, 0.64f), clk), sr);
    }

    private static void Hover(PassiveButton pb, SpriteRenderer sr)
    {
        pb.OnMouseOver.AddListener((Action)(() => sr.color = grn));
        pb.OnMouseOut.AddListener((Action)(() => sr.color = Color.white));
    }

    private static Sprite Pic(PassiveButton pb)
    {
        var sr = pb.GetComponentsInChildren<SpriteRenderer>(true).FirstOrDefault(s => s.name == "Icon" && s.sprite);
        return sr ? sr.sprite : null;
    }

    internal static Sprite Disc(int s, Color fc, Color ec, bool map = false) => Menu.Draw(s, 0, 100f, (x, y) =>
    {
        float dx = x - s / 2f + 0.5f, dy = y - s / 2f + 0.5f;
        var d = Mathf.Sqrt(dx * dx + dy * dy) - s / 2f + 1f;
        // Overlapping waves make blotches that read as continents.
        var bc = map && Mathf.Sin(dx * 0.11f + 1f) + Mathf.Sin(dy * 0.13f) + Mathf.Sin((dx + dy) * 0.07f) > 0.7f ? new Color(0.25f, 0.62f, 0.3f) : fc;
        var col = Color.Lerp(bc, ec, Mathf.Clamp01(d + 5f));
        col.a = Mathf.Clamp01(0.5f - d);
        return col;
    });

    private static Sprite Mark() => Menu.Draw(32, 0, 100f, (x, y) =>
    {
        float dx = x - 15.5f, dy = y - 21f, r = Mathf.Sqrt(dx * dx + dy * dy);
        var hk = r is > 4.5f and < 9f && !(dx < 0f && dy < 0f);
        var stm = Mathf.Abs(dx) < 2.3f && y is >= 9 and < 17;
        var dot = Mathf.Abs(dx) < 2.5f && y is >= 2 and < 7;
        return hk || stm || dot ? new Color(0.25f, 0.27f, 0.3f) : Color.clear;
    });

    private static Sprite Globe() => Menu.Draw(48, 0, 100f, (x, y) =>
    {
        float dx = x - 23.5f, dy = y - 23.5f, r = Mathf.Sqrt(dx * dx + dy * dy);
        if (r > 22f) return Color.clear;
        var ov = Mathf.Abs(Mathf.Sqrt(dx * dx * 4f + dy * dy) - 21f) < 2.2f;
        return r > 19.5f || Mathf.Abs(dx) < 1.3f || Mathf.Abs(dy) < 1.3f || Mathf.Abs(Mathf.Abs(dy) - 11f) < 1.2f || ov
            ? new Color(0.25f, 0.27f, 0.3f) : Color.clear;
    });

    private static Sprite Bars() => Menu.Draw(32, 0, 100f, (x, y) =>
        (x is >= 3 and < 10 && y is >= 4 and < 16) || (x is >= 12 and < 19 && y is >= 4 and < 27) || (x is >= 21 and < 28 && y is >= 4 and < 21)
            ? new Color(0.25f, 0.27f, 0.3f) : Color.clear);

    // The game's submenus live inside the current menu, so step aside while one is open.
    private static void Sub(Action act)
    {
        sub = true;
        Tick(true);
        act();
    }

    private static void Tap(PassiveButton pb)
    {
        mm.OpenGameModeMenu();
        pb.OnClick.Invoke();
    }

    private static void Back()
    {
        mm.ResetScreen();
        pnd = null;
        sub = false;
        Tick(true);
    }
}
