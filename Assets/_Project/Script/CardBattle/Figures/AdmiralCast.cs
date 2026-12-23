using UnityEngine;

// A cast or a gesture sampled from the admirals' skill mockup (Docs/ui-mockups/dragon-palm.js, exportCasts), played on
// an AdmiralFigure: his body cut where the move bends it (Admiral<who>CastSeat, Legs, Torso, and one Arm model for both
// arms) with his own head and held prop, every piece in his seat's frame. He is seated when it starts and when it ends.
public sealed class AdmiralCast
{
    [System.Serializable]
    public class Clip
    {
        public float[] time, seat, legs, shoulders, head, prop, left, right;
        public bool[] standing, shown;
        public float End => time[time.Length - 1];
    }

    readonly AdmiralFigure _actor;
    readonly Transform _pose, _seat, _legs, _shoulders, _torso, _left, _right;

    public AdmiralCast(AdmiralFigure actor, string who)
    {
        _actor = actor;
        string name = "Admiral" + who + "Cast";
        _pose = Pivot("Cast", actor.transform);
        _seat = Pivot("Seated", _pose, name + "Seat");
        _legs = Pivot("Legs", _pose, name + "Legs");
        _shoulders = Pivot("Shoulders", _pose);
        _torso = Pivot("Torso", _shoulders, name + "Torso");
        _left = Pivot("ArmL", _shoulders, name + "Arm");
        _right = Pivot("ArmR", _shoulders, name + "Arm");
        _pose.gameObject.SetActive(false);
    }

    public static T Load<T>(string file) => JsonUtility.FromJson<T>(AssetService.Get<TextAsset>(ModelKey.Of(file)).text);

    public bool Active => _pose.gameObject.activeSelf;
    public AdmiralFigure Actor => _actor;

    Transform Pivot(string label, Transform parent, string model = null)
    {
        var t = new GameObject(label) { layer = parent.gameObject.layer }.transform;
        t.SetParent(parent, false);
        if (model != null) AdmiralFigure.Model(model, t);
        return t;
    }

    public void Pose(Clip c, float seconds)
    {
        if (!Active)
        {
            _actor.ShowCast(true);
            _pose.gameObject.SetActive(true);
        }
        int i = 0;
        while (i < c.time.Length - 2 && c.time[i + 1] <= seconds) ++i;
        float u = Mathf.Clamp01(Mathf.InverseLerp(c.time[i], c.time[i + 1], seconds));
        // Never interpolate between the two bodies' frames.
        if (c.standing[i] != c.standing[i + 1]) u = 0;
        bool standing = c.standing[i];
        _seat.gameObject.SetActive(!standing);
        _legs.gameObject.SetActive(standing);
        _torso.gameObject.SetActive(standing);
        AdmiralFigure.Set(_seat, c.seat, i, u);
        AdmiralFigure.Set(_legs, c.legs, i, u);
        AdmiralFigure.Set(_shoulders, c.shoulders, i, u);
        AdmiralFigure.Set(_actor.HeadPiece, c.head, i, u);
        AdmiralFigure.Set(_left, c.left, i, u);
        AdmiralFigure.Set(_right, c.right, i, u);
        var prop = _actor.PropPiece;
        if (prop == null) return;
        AdmiralFigure.Set(prop, c.prop, i, u);
        bool shown = c.shown[u < .5f ? i : i + 1];
        if (prop.gameObject.activeSelf != shown) prop.gameObject.SetActive(shown);
    }

    // As Pose, for one already on his feet: his getting up and sitting down left out.
    public void PoseStanding(Clip c, float seconds)
    {
        Pose(c, seconds);
        Vector3 at = _legs.localPosition, feet = _actor.StandingOrigin;
        var upright = Quaternion.Inverse(_legs.localRotation);
        Plant(_shoulders);
        Plant(_actor.HeadPiece);
        if (_actor.PropPiece != null) Plant(_actor.PropPiece);
        Plant(_legs);

        void Plant(Transform piece)
        {
            piece.localPosition = feet + upright * (piece.localPosition - at);
            piece.localRotation = upright * piece.localRotation;
        }
    }

    // When he is on his feet, from and to.
    public static (float from, float to) Standing(Clip c) =>
        (c.time[System.Array.IndexOf(c.standing, true)], c.time[System.Array.LastIndexOf(c.standing, true)]);

    public static bool StandingAt(Clip c, float seconds)
    {
        int i = 0;
        while (i < c.time.Length - 2 && c.time[i + 1] <= seconds) ++i;
        return c.standing[i];
    }

    public void Rest()
    {
        if (!Active) return;
        _pose.gameObject.SetActive(false);
        _actor.ShowCast(false);
    }
}
