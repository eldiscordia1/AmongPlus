using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using BepInEx;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AmongPlus;

// A tiny HTML renderer: a few tags stacked top to bottom, simple CSS, no scripts and no network.
internal static class HtmlMenu
{
    private const float w = 3.1f, mh = 3.9f, px = 0.01f;
    private static readonly string dir = Path.Combine(Paths.BepInExRootPath, "AmongPlus");
    private static readonly string fil = Path.Combine(dir, "menu.html");

    private static readonly Dictionary<string, Dictionary<string, string>> css = new();
    private static GameObject rt;
    private static Transform mb;
    private static float y;

    private const string smp = """
<html>
  <head>
    <style>
      h1 { color: #ffffff; font-size: 34px; text-align: center; }
      p { color: #9aa5b1; font-size: 15px; text-align: center; }
      button { background: #2b3036; color: #ffffff; font-size: 20px; height: 38px; margin: 5px; }
      button:hover { background: accent; color: #000000; }
      .big { background: accent; color: #000000; font-size: 28px; height: 56px; }
      .big:hover { background: #ffffff; }
    </style>
  </head>
  <body>
    <h1>AMONG PLUS</h1>
    <p>Edit BepInEx/AmongPlus/menu.html</p>
    <button class="big" onclick="play">PLAY</button>
    <button onclick="inventory">INVENTORY</button>
    <button onclick="shop">SHOP</button>
    <button onclick="settings">SETTINGS</button>
    <button onclick="amongplus">AMONG PLUS</button>
    <button onclick="quit">QUIT</button>
  </body>
</html>
""";

    internal static void Show(bool on)
    {
        if (rt && rt.activeSelf != on) rt.SetActive(on);
    }

    internal static void Refresh(MainMenuManager mm)
    {
        if (rt) Object.Destroy(rt);
        rt = null;
        if (!mb) mb = mm.settingsButton.transform.parent;
        var pos = mb.localPosition;
        mb.localPosition = new Vector3(pos.x, 0f, pos.z);
        if (!Settings.htm.Value) return;
        try
        {
            Directory.CreateDirectory(dir);
            if (!File.Exists(fil)) File.WriteAllText(fil, smp);
            Render(mm, File.ReadAllText(fil));
            // The real buttons are only moved away, because the HTML buttons still press them.
            mb.localPosition = new Vector3(pos.x, 100f, pos.z);
        }
        catch (Exception ex)
        {
            Plugin.lg.LogError($"menu.html could not be shown, using the normal menu: {ex.Message}");
            if (rt) Object.Destroy(rt);
            rt = null;
        }
    }

    private static void Render(MainMenuManager mm, string txt)
    {
        var doc = XDocument.Parse(Regex.Replace(txt, "<!DOCTYPE[^>]*>", "", RegexOptions.IgnoreCase));
        css.Clear();
        foreach (var st in doc.Descendants("style"))
            foreach (Match m in Regex.Matches(Regex.Replace(st.Value, @"/\*.*?\*/", "", RegexOptions.Singleline), @"([^{}]+)\{([^}]*)\}"))
                foreach (var sl in m.Groups[1].Value.Split(','))
                    Merge(css.TryGetValue(sl.Trim(), out var ex) ? ex : css[sl.Trim()] = new(), m.Groups[2].Value);

        var bd = doc.Descendants("body").FirstOrDefault() ?? throw new InvalidDataException("no <body>");
        rt = new GameObject("AmongPlus_Html");
        y = 0f;
        var bs = Style(bd, "");
        Walk(mm, bd);
        var th = -y;
        if (th <= 0f) throw new InvalidDataException("the page is empty");

        var pnl = mb.parent.position;
        var k = Mathf.Min(1f, mh / th);
        rt.transform.position = new Vector3(pnl.x, pnl.y + th * k / 2f, pnl.z - 3f);
        rt.transform.localScale = new Vector3(k, k, 1f);
        if (bs.ContainsKey("background"))
        {
            var bg = Rect(new Vector2(w + 0.1f, th + 0.1f), Col(bs, "background", Color.clear));
            bg.transform.localPosition = new Vector3(0, -th / 2f, 0.2f);
        }
    }

    private static void Walk(MainMenuManager mm, XElement par)
    {
        foreach (var el in par.Elements())
        {
            var tg = el.Name.LocalName.ToLowerInvariant();
            if (tg is "div" or "center" or "section" or "nav") { Walk(mm, el); continue; }
            var st = Style(el, "");
            var mg = Num(st, "margin", 4f) * px;
            y -= mg;
            switch (tg)
            {
                case "h1": Words(el, st, 32f); break;
                case "h2": Words(el, st, 24f); break;
                case "p" or "span": Words(el, st, 16f); break;
                case "br": y -= 0.16f; break;
                case "hr": Place(Rect(new Vector2(w, 0.02f), Col(st, "color", Menu.gry)), 0.02f); break;
                case "img": Picture(el, st); break;
                case "button": Press(mm, el, st); break;
                default: Plugin.lg.LogWarning($"menu.html: <{tg}> is not supported"); break;
            }
            y -= mg;
        }
    }

    private static void Words(XElement el, Dictionary<string, string> st, float df)
    {
        var tb = Menu.Label(Clean(el), rt.transform, Vector2.zero, new Vector2(w, 1f));
        tb.enableAutoSizing = false;
        tb.fontSize = Num(st, "font-size", df) / 10f;
        tb.enableWordWrapping = true;
        tb.alignment = Side(st, TextAlignmentOptions.Left);
        tb.color = Col(st, "color", Color.white);
        var h = tb.GetPreferredValues(tb.text, w, 0f).y;
        tb.rectTransform.sizeDelta = new Vector2(w, h);
        Place(tb.gameObject, h);
    }

    private static void Press(MainMenuManager mm, XElement el, Dictionary<string, string> st)
    {
        var h = Num(st, "height", 38f) * px;
        var sz = new Vector2(Mathf.Min(Num(st, "width", 310f) * px, w), h);
        var hs = Style(el, ":hover");
        Color bc = Col(st, "background", Menu.tl), tc = Col(st, "color", Menu.mnt);
        Color bh = Col(hs, "background", Menu.hv), th = Col(hs, "color", Color.white);
        var go = Rect(sz, bc);
        Place(go, h);
        var sr = go.GetComponent<SpriteRenderer>();
        var tb = Menu.Label(Clean(el), go.transform, Vector2.zero, new Vector2(sz.x - 0.2f, h * 0.9f));
        tb.fontSizeMax = Num(st, "font-size", 20f) / 10f;
        tb.alignment = Side(st, TextAlignmentOptions.Center);
        tb.color = tc;
        var act = ((string)el.Attribute("onclick") ?? "").Trim().ToLowerInvariant();
        var pb = Menu.Clickable(go, sz, () => Run(mm, act));
        pb.OnMouseOver.AddListener((Action)(() => { sr.color = bh; tb.color = th; }));
        pb.OnMouseOut.AddListener((Action)(() => { sr.color = bc; tb.color = tc; }));
    }

    private static void Picture(XElement el, Dictionary<string, string> st)
    {
        // GetFileName drops any folders, so pages can only use images that sit next to menu.html.
        var pth = Path.Combine(dir, Path.GetFileName((string)el.Attribute("src") ?? ""));
        if (!File.Exists(pth)) { Plugin.lg.LogWarning($"menu.html: image not found: {Path.GetFileName(pth)}"); return; }
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(pth))) return;
        var iw = Mathf.Min(Num(st, "width", 200f) * px, w);
        var go = new GameObject("Img");
        go.AddComponent<SpriteRenderer>().sprite =
            Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width / iw);
        Place(go, iw * tex.height / tex.width);
    }

    private static void Run(MainMenuManager mm, string act)
    {
        var pb = act switch
        {
            "play" => mm.playButton, "inventory" => mm.inventoryButton, "shop" => mm.shopButton,
            "news" => mm.newsButton, "account" => mm.myAccountButton, "settings" => mm.settingsButton,
            "credits" => mm.creditsButton, "quit" => mm.quitButton, _ => null
        };
        if (pb) pb.OnClick.Invoke();
        else if (act == "amongplus") Hub.Open("LOOK");
        else if (act == "matches") Hub.Open("MATCHES");
        else if (act == "rejoin") Lobby.Rejoin();
        else Plugin.lg.LogWarning($"menu.html: unknown action '{act}'");
    }

    private static GameObject Rect(Vector2 sz, Color col)
    {
        var go = Menu.Box("Rect", Vector3.zero, sz, Color.white, Color.white, 300f);
        go.transform.SetParent(rt.transform, false);
        go.GetComponent<SpriteRenderer>().color = col;
        return go;
    }

    private static void Place(GameObject go, float h)
    {
        go.transform.SetParent(rt.transform, false);
        go.transform.localPosition = new Vector3(0, y - h / 2f, 0);
        y -= h;
    }

    private static string Clean(XElement el) => Regex.Replace(el.Value, @"\s+", " ").Trim();

    // Later rules win: tag, then class, then id, then the element's own style attribute.
    private static Dictionary<string, string> Style(XElement el, string sfx)
    {
        var res = new Dictionary<string, string>();
        void Add(string sl)
        {
            if (css.TryGetValue(sl + sfx, out var rl)) foreach (var (k, v) in rl) res[k] = v;
        }
        Add(el.Name.LocalName);
        foreach (var cl in ((string)el.Attribute("class") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)) Add("." + cl);
        if (el.Attribute("id") != null) Add("#" + (string)el.Attribute("id"));
        if (sfx == "") Merge(res, (string)el.Attribute("style") ?? "");
        return res;
    }

    private static void Merge(Dictionary<string, string> to, string txt)
    {
        foreach (var ln in txt.Split(';'))
        {
            var i = ln.IndexOf(':');
            if (i < 0) continue;
            var k = ln[..i].Trim().ToLowerInvariant();
            to[k == "background-color" ? "background" : k] = ln[(i + 1)..].Trim();
        }
    }

    private static float Num(Dictionary<string, string> st, string k, float df)
    {
        if (!st.TryGetValue(k, out var v)) return df;
        var m = Regex.Match(v, @"^\d+(\.\d+)?");
        if (!m.Success) return df;
        var n = float.Parse(m.Value, System.Globalization.CultureInfo.InvariantCulture);
        return v.EndsWith("%") ? n / 100f * w / px : n;
    }

    private static Color Col(Dictionary<string, string> st, string k, Color df)
    {
        if (!st.TryGetValue(k, out var v)) return df;
        if (v == "accent") return Theme.cta;
        return ColorUtility.TryParseHtmlString(v, out var col) ? col : df;
    }

    private static TextAlignmentOptions Side(Dictionary<string, string> st, TextAlignmentOptions df) =>
        !st.TryGetValue("text-align", out var v) ? df : v switch
        {
            "left" => TextAlignmentOptions.Left, "right" => TextAlignmentOptions.Right, "center" => TextAlignmentOptions.Center, _ => df
        };
}
