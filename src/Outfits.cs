using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using AmongUs.Data;
using BepInEx;
using UnityEngine;

namespace AmongPlus;

internal static class Outfits
{
    private const int max = 6;
    private static readonly string fil = Path.Combine(Paths.BepInExRootPath, "AmongPlus", "outfits.json");

    public sealed class Fit
    {
        public byte col { get; set; }
        public string hat { get; set; }
        public string skn { get; set; }
        public string vsr { get; set; }
        public string pet { get; set; }
        public string npl { get; set; }
    }

    private static Dictionary<int, Fit> fts;

    private static void Load()
    {
        if (fts != null) return;
        fts = new Dictionary<int, Fit>();
        if (!File.Exists(fil)) return;
        try { fts = JsonSerializer.Deserialize<Dictionary<int, Fit>>(File.ReadAllText(fil)) ?? fts; }
        catch (JsonException ex)
        {
            File.Copy(fil, fil + ".broken", true);
            Plugin.lg.LogWarning($"outfits.json is damaged, a copy was kept: {ex.Message}");
        }
    }

    internal static void Fill(MainMenuManager mm, Transform par)
    {
        Load();
        for (var i = 0; i < max; i++) Card(mm, par, i, new Vector2((i % 3 - 1) * 2.28f, i < 3 ? 0.45f : -1.2f));
    }

    private static void Card(MainMenuManager mm, Transform par, int i, Vector2 pos)
    {
        var col = Color.Lerp(Menu.drk, Menu.gry, 0.25f);
        var go = Menu.Box("Card", Vector3.zero, new Vector2(2.16f, 1.52f), col, col, 200f);
        go.transform.SetParent(par, false);
        go.transform.localPosition = new Vector3(pos.x, pos.y, -0.1f);
        Menu.Label($"OUTFIT {i + 1}", go.transform, new Vector2(0, 0.56f), new Vector2(1.9f, 0.24f));

        PoolablePlayer pp = null;
        void Show()
        {
            if (!fts.TryGetValue(i, out var ft)) return;
            try
            {
                if (!pp) pp = Bean.Icon(go.transform, new Vector2(-0.52f, -0.12f), 0.75f, mm.playerCustomizationPrefab.PreviewArea);
                Bean.Dress(pp, new Demo.Player(0, "", ft.col, ft.hat, ft.skn, ft.vsr));
            }
            catch (Exception ex) { Plugin.lg.LogWarning($"No preview for outfit {i + 1}: {ex}"); }
        }

        var sz = new Vector2(0.95f, 0.36f);
        TMPro.TextMeshPro wt = null, st = null;
        var ask = false;
        wt = Menu.Tile("WEAR", go.transform, new Vector2(0.5f, 0.12f), sz, () =>
        {
            if (!fts.TryGetValue(i, out var ft)) { wt.text = "EMPTY"; return; }
            var ms = Wear(ft);
            wt.text = ms == 0 ? "WORN!" : $"{ms} MISSING";
        });
        st = Menu.Tile("SAVE", go.transform, new Vector2(0.5f, -0.38f), sz, () =>
        {
            if (fts.ContainsKey(i) && !ask) { ask = true; st.text = "REPLACE?"; return; }
            ask = false;
            Save(i);
            st.text = "SAVED!";
            wt.text = "WEAR";
            Show();
        });
        Show();
    }

    private static void Save(int i)
    {
        var cs = DataManager.Player.Customization;
        fts[i] = new Fit { col = cs.Color, hat = cs.Hat, skn = cs.Skin, vsr = cs.Visor, pet = cs.Pet, npl = cs.NamePlate };
        Directory.CreateDirectory(Path.GetDirectoryName(fil));
        File.WriteAllText(fil, JsonSerializer.Serialize(fts, new JsonSerializerOptions { WriteIndented = true }));
    }

    // Only equips what the account owns and returns how many items were skipped.
    private static int Wear(Fit ft)
    {
        var cs = DataManager.Player.Customization;
        var hm = HatManager.Instance;
        var ms = 0;
        void Put(string id, IEnumerable<string> own, Action<string> set)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (own.Contains(id)) set(id); else ms++;
        }
        cs.Color = ft.col;
        Put(ft.hat, hm.GetUnlockedHats().Select(c => c.ProdId), v => cs.Hat = v);
        Put(ft.skn, hm.GetUnlockedSkins().Select(c => c.ProdId), v => cs.Skin = v);
        Put(ft.vsr, hm.GetUnlockedVisors().Select(c => c.ProdId), v => cs.Visor = v);
        Put(ft.pet, hm.GetUnlockedPets().Select(c => c.ProdId), v => cs.Pet = v);
        Put(ft.npl, hm.GetUnlockedNamePlates().Select(c => c.ProdId), v => cs.NamePlate = v);
        DataManager.Player.Save();
        return ms;
    }
}
