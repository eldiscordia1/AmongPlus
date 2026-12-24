using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.Data;
using HarmonyLib;
using TMPro;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AmongPlus;

[HarmonyPatch]
internal static class BuyAll
{
    private static CosmicubeMenu cm;
    private static CosmicubeData cd;
    private static GameObject btn, dlg;
    private static TextMeshPro btx;
    private static Queue<CosmicubeCell> que;
    private static CosmicubeCell cur;
    private static int tot, dn, spt, str, bns;
    private static float dl, nx, er;
    private static bool wt;
    private static int stl;
    private static Vector3 lst;

    [HarmonyPatch(typeof(CosmicubeMenu), nameof(CosmicubeMenu.Show)), HarmonyPostfix]
    private static void Shown(CosmicubeMenu __instance, bool __1)
    {
        try
        {
            Clear();
            cm = __instance;
            // Preview mode is the shop looking at a cube that isn't owned yet.
            wt = !__1;
        }
        catch (Exception ex) { Plugin.lg.LogError(ex); }
    }

    [HarmonyPatch(typeof(CosmicubeMenu), nameof(CosmicubeMenu.OnDisable)), HarmonyPostfix]
    private static void Hidden() => Clear();

    private static void Clear()
    {
        if (btn) Object.Destroy(btn);
        CloseBox();
        btn = null;
        wt = false;
        stl = 0;
        que = null;
        cur = null;
    }

    // The screen opens from zero size, so wait until it has held still for a few frames.
    private static void Wait()
    {
        if (!cm) { wt = false; return; }
        if (!cm.gameObject.activeInHierarchy || cm.transform.lossyScale.x < 0.01f) { stl = 0; return; }
        var bd = cm.percentCompletedText.GetComponent<MeshRenderer>().bounds;
        var ok = bd.size.x > 0.1f && (bd.center - lst).sqrMagnitude < 0.0001f;
        stl = ok ? stl + 1 : 0;
        lst = bd.center;
        if (stl < 8) return;
        wt = false;
        Build(bd);
    }

    private static void Build(Bounds bd)
    {
        var sz = new Vector2(1.35f, 0.38f);
        btn = new GameObject("AmongPlus_BuyAll");
        btn.transform.position = new Vector3(bd.max.x - sz.x / 2f, bd.min.y - 0.08f - sz.y / 2f, bd.center.z - 1f);
        btx = Menu.Tile("BUY ALL", btn.transform, Vector2.zero, sz, Click);
        btn.transform.SetParent(cm.transform, true);
        Layer(btn);
        Plugin.lg.LogInfo($"Buy All at {btn.transform.position}, scale {btn.transform.lossyScale}, screen scale {cm.transform.lossyScale}");
    }

    private static void Layer(GameObject go)
    {
        foreach (var tr in go.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = cm.purchaseButton.gameObject.layer;
    }

    private static int Pods() => InventoryManager.Instance.GetPodCount(cd.podId);

    private static bool Owned(CosmicubeCell ce) =>
        ce.unlocked || DataManager.Player.Purchases.GetPurchase(ce.cosmetic.GetProdId(), ce.cosmetic.GetBundleId());

    private static void Click()
    {
        if (que != null) { End("Stopped."); return; }
        if (dlg) return;
        cd = cm.currentCubeData;
        if (!cm.currentCube || !cd) { Box("The Cosmicube is still loading. Try again in a moment."); return; }

        var all = cm.currentCube.GetComponentsInChildren<CosmicubeCell>(true).Where(c => c.cosmetic).ToList();
        var lft = all.Where(c => !Owned(c)).ToList();
        if (lft.Count == 0) { Box("You already own everything in this Cosmicube."); return; }

        // Dry run: keep taking the cheapest item that is unlocked and affordable.
        var pds = Pods();
        var sum = lft.Sum(c => c.cosmetic.cost);
        var own = all.Where(Owned).Select(c => c.GetInstanceID()).ToHashSet();
        var pln = new List<CosmicubeCell>();
        var cst = 0;
        while (true)
        {
            var nxt = lft.Where(c => !own.Contains(c.GetInstanceID()) && (!c.parent || own.Contains(c.parent.GetInstanceID())))
                .OrderBy(c => c.cosmetic.cost).FirstOrDefault();
            if (!nxt || cst + nxt.cosmetic.cost > pds) break;
            cst += nxt.cosmetic.cost;
            own.Add(nxt.GetInstanceID());
            pln.Add(nxt);
        }

        var pn = cd.GetPodName();
        if (pln.Count == 0)
        {
            Box($"You need more {pn} to buy anything here.\nYou have {pds}. Everything left costs {sum}.");
            return;
        }
        var msg = pln.Count == lft.Count
            ? $"Buy all {pln.Count} items left for {cst} {pn}?\nYou have {pds}."
            : $"You can afford {pln.Count} of {lft.Count} items.\nBuy them for {cst} {pn}?\nYou need {sum - pds} more for everything.";
        Box(msg, () => Begin(pln));
    }

    private static void Begin(List<CosmicubeCell> pln)
    {
        CloseBox();
        que = new Queue<CosmicubeCell>(pln);
        cur = null;
        tot = pln.Count;
        dn = spt = 0;
        nx = 0f;
        str = InventoryManager.Instance.UnusedStars;
        bns = InventoryManager.Instance.UnusedBeans;
    }

    internal static void Tick()
    {
        if (wt) Wait();
        if (que == null) return;
        if (!cm || !cm.gameObject.activeInHierarchy || !cm.currentCube || cm.currentCubeData != cd) { Clear(); return; }
        var now = Time.realtimeSinceStartup;

        // Cube items only cost pods, so any drop here means something is wrong.
        if (InventoryManager.Instance.UnusedStars < str || InventoryManager.Instance.UnusedBeans < bns)
        {
            End("Stopped: your Stars or Beans changed.");
            return;
        }

        if (cur)
        {
            if (Owned(cur))
            {
                if (cm.animatingPurchase && now < dl) return;
                dn++;
                spt += cur.cosmetic.cost;
                cur = null;
                nx = now + 1f;
                return;
            }
            var wm = cm.plsWaitModal;
            var bad = wm && wm.gameObject.activeInHierarchy && wm.closeButton && wm.closeButton.activeInHierarchy;
            er = bad ? er + Time.unscaledDeltaTime : 0f;
            // Never retried: the server may still have accepted a purchase that looks stuck.
            if (er > 3f || now > dl) End("Stopped: the last purchase wasn't confirmed.");
            return;
        }

        if (now < nx) return;
        if (que.Count == 0) { End("Done!"); return; }
        var ce = que.Dequeue();
        if (!ce || Owned(ce)) return;
        if (ce.cosmetic.cost > Pods() || !ce.CanBePurchased()) { End("Stopped: the next item can't be bought right now."); return; }
        cm.SelectItem(ce);
        if (cm.currentCell != ce) { End("Stopped: the next item couldn't be selected."); return; }
        cur = ce;
        er = 0f;
        dl = now + 25f;
        btx.text = $"STOP ({dn + 1}/{tot})";
        cm.ClickPurchase();
    }

    internal static void Fail()
    {
        que = null;
        cur = null;
        wt = false;
        if (btx) btx.text = "BUY ALL";
    }

    private static void End(string msg)
    {
        Fail();
        Plugin.lg.LogInfo($"Buy All: {msg} {dn}/{tot} items, {spt} pods");
        Box($"{msg}\nBought {dn} of {tot} items for {spt} {cd.GetPodName()}.");
    }

    private static void CloseBox()
    {
        if (dlg) Object.Destroy(dlg);
        dlg = null;
    }

    private static void Box(string txt, Action yes = null)
    {
        CloseBox();
        var cp = Camera.main.transform.position;
        dlg = Menu.Box("AmongPlus_Dialog", new Vector3(cp.x, cp.y, cm.confirmWindow.transform.position.z - 5f),
            new Vector2(30f, 20f), Color.white, Color.white, 100f);
        dlg.GetComponent<SpriteRenderer>().color = new Color(0, 0, 0, 0.7f);
        dlg.transform.SetParent(cm.transform, true);
        // Covers the whole screen so nothing behind the question can be clicked.
        Menu.Clickable(dlg, new Vector2(30f, 20f), () => { });

        var pn = Menu.Box("Panel", Vector3.zero, new Vector2(5.4f, 2.6f), Menu.drk, Menu.gry, 100f);
        pn.transform.SetParent(dlg.transform, false);
        pn.transform.localPosition = new Vector3(0, 0, -0.5f);
        var tb = Menu.Label(txt, pn.transform, new Vector2(0, 0.35f), new Vector2(4.8f, 1.4f));
        tb.enableWordWrapping = true;
        tb.color = Color.white;
        var sz = new Vector2(1.7f, 0.46f);
        if (yes == null) Menu.Tile("OK", pn.transform, new Vector2(0, -0.85f), sz, CloseBox);
        else
        {
            Menu.Tile("CANCEL", pn.transform, new Vector2(-1.1f, -0.85f), sz, CloseBox);
            Menu.Tile("BUY", pn.transform, new Vector2(1.1f, -0.85f), sz, yes);
        }
        Layer(dlg);
    }
}
