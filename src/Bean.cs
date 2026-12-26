using UnityEngine;
using Object = UnityEngine.Object;

namespace AmongPlus;

internal static class Bean
{
    internal static PoolablePlayer Make(string nm, PoolablePlayer src = null)
    {
        var pp = Object.Instantiate(src ? src : HudManager.Instance.IntroPrefab.PlayerPrefab);
        pp.name = nm;
        pp.transform.position = Vector3.zero;
        pp.gameObject.SetActive(true);
        pp.cosmetics.EnsureInitialized(src ? PlayerBodyTypes.Normal : PlayerControl.LocalPlayer.BodyType);
        return pp;
    }

    internal static void Dress(PoolablePlayer pp, Demo.Player pl)
    {
        pp.SetBodyColor(pl.col);
        pp.SetHat(pl.hat, pl.col);
        pp.SetSkin(pl.skn, pl.col);
        pp.SetVisor(pl.vsr, pl.col);
    }

    internal static void Resize(PoolablePlayer pp, float ht)
    {
        var ph = pp.cosmetics.currentBodySprite.BodySprite.bounds.size.y;
        if (ph > 0.01f && ht > 0.01f) pp.transform.localScale *= ht / ph;
    }

    internal static PoolablePlayer Icon(Transform par, Vector2 pos, float ht, PoolablePlayer src = null)
    {
        var pp = Make("Icon", src);
        Resize(pp, ht);
        pp.ToggleName(false);
        pp.transform.SetParent(par, false);
        pp.transform.localPosition = new Vector3(pos.x, pos.y, -0.5f);
        return pp;
    }
}
