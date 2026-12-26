using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AmongPlus;

internal static class Theme
{
    private static readonly (string nm, Color col)[] ths =
    {
        ("DEFAULT", Color.white), ("DARK", new(0.5f, 0.5f, 0.54f)),
        ("MIDNIGHT", new(0.4f, 0.45f, 0.75f)), ("OLED", new(0.16f, 0.16f, 0.17f))
    };

    private static readonly (string nm, string hex)[] acs =
    {
        ("TEAL", ""), ("RED", "#FF4D4D"), ("ORANGE", "#FF8C32"), ("GOLD", "#FFC83D"), ("GREEN", "#4DDB5B"),
        ("BLUE", "#4D8DFF"), ("PURPLE", "#A25CFF"), ("PINK", "#FF5CB8"), ("WHITE", "#FFFFFF")
    };

    private static readonly HashSet<string> tls = new()
    {
        "CTAInactive", "CTAActive", "StandardInactive", "StandardActive", "IMAGE-ShipBG"
    };

    private static readonly string[] nos = { "Shine", "Button", "Podium", "Scrollbar", "Tooltip" };

    private static readonly Dictionary<string, Sprite> cch = new();
    private static readonly Dictionary<int, Sprite> sos = new();
    private static readonly Dictionary<int, Color> cos = new();
    private static readonly Dictionary<int, Color[]> tos = new();
    private static float ah, asat;
    private static bool dfl = true;

    internal static Color cta = new(0.17f, 0.93f, 0.80f);

    internal static string tnm => ths[Tid()].nm;

    internal static string anm
    {
        get
        {
            var i = Array.FindIndex(acs, a => a.nm.Equals(Settings.acc.Value, StringComparison.OrdinalIgnoreCase));
            return i >= 0 ? acs[i].nm : Settings.acc.Value.ToUpperInvariant();
        }
    }

    private static int Tid() =>
        Math.Max(0, Array.FindIndex(ths, a => a.nm.Equals(Settings.thm.Value, StringComparison.OrdinalIgnoreCase)));

    internal static void NextTheme() => Settings.thm.Value = ths[(Tid() + 1) % ths.Length].nm;

    internal static void NextAccent() =>
        Settings.acc.Value = acs[(Array.FindIndex(acs, a => a.nm == anm) + 1) % acs.Length].nm;

    internal static void Load()
    {
        var i = Array.FindIndex(acs, a => a.nm == anm);
        var hex = i >= 0 ? acs[i].hex : Settings.acc.Value;
        dfl = !ColorUtility.TryParseHtmlString(hex, out var col);
        if (dfl && i < 0) Plugin.lg.LogWarning($"Unknown accent color '{hex}', using teal");
        if (!dfl) (ah, asat, _) = Hsv(col.r, col.g, col.b);

        Menu.drk = Mul(new Color(0.13f, 0.14f, 0.15f), ths[Tid()].col);
        Menu.gry = Mul(new Color(0.50f, 0.52f, 0.55f), Color.Lerp(ths[Tid()].col, Color.white, 0.4f));
        Menu.tl = Shift(new Color(0.29f, 0.50f, 0.48f));
        Menu.hv = Shift(new Color(0.49f, 0.80f, 0.76f));
        Menu.mnt = Shift(new Color(0.67f, 0.89f, 0.84f));
        cta = Shift(new Color(0.17f, 0.93f, 0.80f));
    }

    private static Color Mul(Color a, Color b) => new(a.r * b.r, a.g * b.g, a.b * b.b, a.a);

    // Paints everything in the menu. Originals are remembered so themes can be switched without stacking.
    internal static void Paint()
    {
        var old = new List<Sprite>(cch.Values);
        cch.Clear();
        foreach (var sr in Object.FindObjectsOfType<SpriteRenderer>(true))
        {
            if (Tpl(sr)) continue;
            Skin(sr);
            if (!sr.sprite) continue;
            var nm = sr.sprite.name;
            if (!nm.StartsWith("IMAGE-") || Array.Exists(nos, nm.Contains)) continue;
            var id = sr.GetInstanceID();
            if (!cos.TryGetValue(id, out var oc)) cos[id] = oc = sr.color;
            sr.color = Mul(oc, ths[Tid()].col);
        }
        foreach (var pb in Object.FindObjectsOfType<PassiveButton>(true)) if (!Tpl(pb)) Text(pb);
        foreach (var sp in old)
        {
            if (!sp) continue;
            sos.Remove(sp.GetInstanceID());
            Object.Destroy(sp.texture);
            Object.Destroy(sp);
        }
    }

    // The hidden template must keep its original colors, or new buttons would start from painted ones.
    private static bool Tpl(Component cp) => cp.transform.root.name == "AmongPlus_Template";

    internal static void Forget()
    {
        sos.Clear();
        cos.Clear();
        tos.Clear();
    }

    internal static void Paint(PassiveButton pb)
    {
        foreach (var sr in pb.GetComponentsInChildren<SpriteRenderer>(true)) Skin(sr);
        Text(pb);
    }

    private static void Skin(SpriteRenderer sr)
    {
        var sp = sr.sprite;
        if (!sp) return;
        if (sos.TryGetValue(sp.GetInstanceID(), out var og)) sp = og;
        if (!sp) return;
        if (!tls.Contains(sp.name)) return;
        sr.sprite = dfl ? sp : Recolor(sp);
    }

    private static void Text(PassiveButton pb)
    {
        var tb = pb.buttonText;
        if (!tb) return;
        var id = pb.GetInstanceID();
        if (!tos.TryGetValue(id, out var oc))
            tos[id] = oc = new[] { pb.selectedTextColor, pb.activeTextColor, pb.inactiveTextColor, pb.disabledTextColor, pb.selectedInactiveTextColor, tb.color };
        pb.selectedTextColor = Shift(oc[0]);
        pb.activeTextColor = Shift(oc[1]);
        pb.inactiveTextColor = Shift(oc[2]);
        pb.disabledTextColor = Shift(oc[3]);
        pb.selectedInactiveTextColor = Shift(oc[4]);
        tb.color = Shift(oc[5]);
    }

    // Game textures can't be read directly, so the sprite is copied through the GPU first.
    private static Sprite Recolor(Sprite sp)
    {
        if (cch.TryGetValue(sp.name, out var res)) return res;
        try
        {
            var src = sp.texture;
            var tr = sp.textureRect;
            int w = (int)tr.width, h = (int)tr.height;
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0);
            Graphics.Blit(src, rt);
            var prv = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = src.filterMode };
            tex.ReadPixels(new Rect(tr.x, tr.y, w, h), 0, 0);
            RenderTexture.active = prv;
            RenderTexture.ReleaseTemporary(rt);

            Color32[] px = tex.GetPixels32();
            for (var i = 0; i < px.Length; i++)
            {
                if (px[i].a == 0) continue;
                Color32 col = Shift(new Color(px[i].r / 255f, px[i].g / 255f, px[i].b / 255f, 1f));
                col.a = px[i].a;
                px[i] = col;
            }
            tex.SetPixels32(px);
            tex.Apply();

            var off = sp.textureRectOffset;
            var pv = new Vector2((sp.pivot.x - off.x) / w, (sp.pivot.y - off.y) / h);
            res = Sprite.Create(tex, new Rect(0, 0, w, h), pv, sp.pixelsPerUnit, 0, SpriteMeshType.FullRect, sp.border);
            res.name = sp.name;
            tex.hideFlags = res.hideFlags = HideFlags.DontUnloadUnusedAsset;
            sos[res.GetInstanceID()] = sp;
        }
        catch (Exception ex)
        {
            Plugin.lg.LogWarning($"Could not recolor {sp.name}: {ex.Message}");
            return sp;
        }
        return cch[sp.name] = res;
    }

    // Only teal shades move to the accent color, so greys, whites and icons stay as they are.
    private static Color Shift(Color col)
    {
        if (dfl) return col;
        var (h, s, v) = Hsv(col.r, col.g, col.b);
        if (s < 0.08f || h < 0.38f || h > 0.58f) return col;
        s *= asat;
        var i = (int)(ah * 6f);
        var f = ah * 6f - i;
        float p = v * (1 - s), q = v * (1 - f * s), t = v * (1 - (1 - f) * s);
        return (i % 6) switch
        {
            0 => new Color(v, t, p, col.a),
            1 => new Color(q, v, p, col.a),
            2 => new Color(p, v, t, col.a),
            3 => new Color(p, q, v, col.a),
            4 => new Color(t, p, v, col.a),
            _ => new Color(v, p, q, col.a)
        };
    }

    private static (float h, float s, float v) Hsv(float r, float g, float b)
    {
        float mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)), d = mx - mn;
        if (d <= 0f) return (0f, 0f, mx);
        var h = mx == r ? (g - b) / d : mx == g ? 2f + (b - r) / d : 4f + (r - g) / d;
        h /= 6f;
        return (h < 0 ? h + 1 : h, d / mx, mx);
    }
}
