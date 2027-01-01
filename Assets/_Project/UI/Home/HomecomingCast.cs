using System.Collections.Generic;
using UnityEngine;

// Those the homecoming is about: the elder and a few others wait on the pier from the start; the navigator, the helmsman and
// the player's admiral come in on the ship's deck, jump ashore (Land) and walk up to them. All of them are then put above
// the flooded street (ToStreet), where the king's herald comes running from the castle (Call). They stay there for as long
// as the island does.
public sealed class HomecomingCast : MonoBehaviour
{
    // The home island's scale against the battle's, for everyone who comes to stand among its own dogs, 1.4 tall.
    public const float Ashore = 2.2f;
    const float Floor = .34f, Bank = 1.68f, Deck = .58f;                 // the pier, the grass beside it, the ship's deck
    const float JumpTime = .6f, JumpHeight = 1.25f, Pace = 1.7f, Turn = 420f;
    public const float LandTime = 3.2f;                                   // all of them ashore and in their places

    // The pier's boards run from 2.8 to 5.2 in z: whoever stands on it keeps clear of its edges and piles.
    static readonly Vector3 Elder = new(23.9f, Floor, 3.6f), Crowd = new(27f, 0f, 3.9f);

    // The grass ledge above the flooded street, and what they look at from there.
    const float Ledge = 1.68f;
    static readonly Vector3 StreetElder = new(-13.9f, Ledge, -12.45f), Sunken = new(-13f, 0f, -23f);

    // From the castle's side, out of the picture, along the yard and down the steps to the others.
    static readonly Vector3[] HeraldWay =
    {
        new(-2.4f, 3.4f, -10.3f), new(-9f, 3.4f, -10.4f),
        new(-9f, 3.4f, -11f), new(-9f, Ledge, -12.6f), new(-9.9f, Ledge, -12.5f)
    };
    const float HeraldPace = 5.4f;
    static readonly float HeraldLength = Length(HeraldWay);
    const float HeedTime = .6f;                                           // to turn to him, once he is called
    public static float CallTime => HeraldLength / HeraldPace;            // he is there

    sealed class Sailor
    {
        public Vector3 Aboard, Ashore, Place, Street;
        public float After;           // seconds to wait for the one before
        public Transform Body;
        public BlockFigure Dog;       // or
        public AdmiralFigure Admiral;
        public float Steps;
    }

    DogIsland _island;
    Sailor[] _crew;
    readonly List<(BlockFigure dog, Vector3 pier, Vector3 street)> _greeters = new();
    bool _atStreet;
    BlockFigure _herald;
    float _called = float.PositiveInfinity;
    float _clock, _landed = float.PositiveInfinity;

    // admiral: as AdmiralFigure knows them, null for none.
    public static HomecomingCast Gather(DogIsland island, string admiral)
    {
        var go = new GameObject("Homecoming cast");
        go.transform.SetParent(island.transform, false);
        var cast = go.AddComponent<HomecomingCast>();
        cast.Fill(island, admiral);
        foreach (var part in go.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = island.gameObject.layer;
        return cast;
    }

    void Fill(DogIsland island, string admiral)
    {
        _island = island;
        Greeter(TroopFigure.PlainDog, new Vector3(22.7f, Bank, 5.5f), new Vector3(-14.5f, Ledge, -11.4f));
        Greeter(TroopFigure.Puppy, new Vector3(24.4f, Bank, 5.5f), new Vector3(-13f, Ledge, -12.7f));
        Greeter(TroopFigure.PlainDog, new Vector3(23.5f, Bank, 6.6f), new Vector3(-15.8f, Ledge, -11.4f));
        Place(street: false);
        _herald = BlockFigure.Create(TroopFigure.HeraldDog, Spot(HeraldWay[0]), ModelScales.Of(TroopFigure.HeraldDog) * Ashore);
        _herald.transform.parent.gameObject.SetActive(false);

        var navigator = Aboard(27.4f, 3.5f, new Vector3(27.4f, Floor, 3.5f), new Vector3(-15.1f, Ledge, -12.45f), 0f);
        var helmsman = Aboard(28.3f, 3.5f, new Vector3(28.5f, Floor, 3.5f), new Vector3(-16.3f, Ledge, -12.45f), .35f);
        navigator.Dog = BlockFigure.Create(f => NavigatorDog.Build(f, holding: false), navigator.Body, ModelScales.Of(TroopFigure.AnnouncerDog) * Ashore, "NavigatorDogFree");
        helmsman.Dog = BlockFigure.Create(global::Dog.BuildHelmsman, helmsman.Body, ModelScales.Of("Helmsman") * Ashore, "Helmsman");
        _crew = new[] { navigator, helmsman };
        if (admiral != null)
        {
            var leader = Aboard(26.5f, 4.4f, new Vector3(26.2f, Floor, 4.2f), new Vector3(-11.6f, Ledge, -12.2f), .7f);
            leader.Body.localScale = Vector3.one * Ashore;
            leader.Admiral = AdmiralFigure.Create(admiral, leader.Body);
            if (leader.Admiral != null)
            {
                leader.Admiral.StandHere();
                _crew = new[] { navigator, helmsman, leader };
            }
        }
        foreach (var one in _crew) one.Body.localRotation = Quaternion.LookRotation(Vector3.left);
    }

    // One at the ship's rail, who jumps straight across to the pier and walks to a place.
    Sailor Aboard(float x, float ashore, Vector3 place, Vector3 street, float after) => new()
    {
        Aboard = new Vector3(x, Deck, 1.16f), Ashore = new Vector3(x, Floor, ashore), Place = place, Street = street, After = after, Body = Spot(Vector3.zero)
    };

    Transform Spot(Vector3 at)
    {
        var spot = new GameObject("Spot").transform;
        spot.SetParent(transform, false);
        spot.localPosition = at;
        return spot;
    }

    void Greeter(TroopFigure kind, Vector3 pier, Vector3 street)
    {
        var dog = BlockFigure.Create(kind, Spot(pier), ModelScales.Of(kind) * Ashore);
        dog.Posing = Wave;
        _greeters.Add((dog, pier, street));
    }

    public void ToStreet() => Place(street: true);

    // The herald sets off.
    public void Call()
    {
        _called = Mathf.Min(_called, _clock);
        _herald.transform.parent.gameObject.SetActive(true);
    }

    // As it all ends, at once.
    public void Finish()
    {
        LandNow();
        ToStreet();
        Call();
        _called = _clock - CallTime;
    }

    void Run(float t)
    {
        float gone = t * HeraldPace;
        var spot = _herald.transform.parent;
        for (int i = 1; i < HeraldWay.Length; i++)
        {
            var step = HeraldWay[i] - HeraldWay[i - 1];
            if (gone < step.magnitude)
            {
                spot.localPosition = HeraldWay[i - 1] + step.normalized * gone;
                _herald.Aim(step);
                step.y = 0f;
                _herald.Moving = step.normalized * HeraldPace;
                return;
            }
            gone -= step.magnitude;
        }
        spot.localPosition = HeraldWay[^1];
        _herald.Aim(StreetElder - HeraldWay[^1]);
        _herald.Moving = Vector3.zero;
    }

    static float Length(Vector3[] way)
    {
        float length = 0f;
        for (int i = 1; i < way.Length; i++) length += Vector3.Distance(way[i - 1], way[i]);
        return length;
    }

    // Everybody at once, above the flooded street or on the pier.
    void Place(bool street)
    {
        _atStreet = street;
        if (!street) _island.Elder(Elder, Vector3.right);
        foreach (var (dog, pier, there) in _greeters)
        {
            dog.transform.parent.localPosition = street ? there : pier;
            dog.Aim(Crowd - pier);
        }
        if (street) Look();
    }

    // Above the street: which way one standing there faces. The drowned houses, then the herald from when he is called.
    Vector3 Facing(Vector3 at)
    {
        float heed = Mathf.SmoothStep(0f, 1f, (_clock - _called) / HeedTime);
        var houses = Sunken - at;
        houses.y = 0f;
        if (heed <= 0f) return houses;
        var herald = _herald.transform.parent.localPosition - at;
        herald.y = 0f;
        return Vector3.Slerp(houses.normalized, herald.normalized, heed);
    }

    void Look()
    {
        _island.Elder(StreetElder, Facing(StreetElder));
        foreach (var (dog, _, there) in _greeters) dog.Aim(Facing(there));
    }

    // Till the crew is ashore.
    void Wave(BlockFigure dog)
    {
        float k = 1f - Mathf.SmoothStep(0f, 1f, (_clock - _landed - LandTime) / .4f);
        if (k <= 0f) return;
        var up = Quaternion.Euler(-158f, 0f, 24f + 18f * Mathf.Sin(_clock * 9f + dog.transform.position.x * 3f));
        dog.ArmR.localRotation = Quaternion.Slerp(dog.ArmR.localRotation, up, k);
    }

    public void Land() => _landed = Mathf.Min(_landed, _clock);

    void LandNow() => _landed = _clock - LandTime - 1f;

    void LateUpdate()   // after the ship has moved
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, .06f);
        _clock += dt;
        if (_clock >= _called) Run(_clock - _called);
        if (_atStreet) Look();
        foreach (var one in _crew) Move(one, _clock - _landed - one.After, dt);
    }

    void Move(Sailor one, float t, float dt)
    {
        Vector3 at, way = Vector3.zero;
        var walk = one.Place - one.Ashore;
        float walked = Mathf.Max(0f, t - JumpTime) * Pace;
        if (t < JumpTime)
        {
            float k = Mathf.Clamp01(t / JumpTime);
            at = Vector3.Lerp(one.Aboard + _island.Offshore, one.Ashore, k) + Vector3.up * (4f * JumpHeight * k * (1f - k));
            if (k > 0f) way = one.Ashore - one.Aboard;
        }
        else
        {
            at = Vector3.MoveTowards(one.Ashore, one.Place, walked);
            if (walked < walk.magnitude) way = walk;
        }
        if (_atStreet)
        {
            at = one.Street;
            way = Vector3.zero;
        }
        bool walking = walked > 0f && way != Vector3.zero;
        one.Body.localPosition = at;
        var facing = way != Vector3.zero ? way : _atStreet ? Facing(at) : t > 0f ? Elder - at : Vector3.left;
        facing.y = 0f;
        if (one.Dog != null)
        {
            one.Dog.Aim(facing);
            one.Dog.Moving = walking ? walk.normalized * Pace : Vector3.zero;
            return;
        }
        // The admirals have no legs to walk with: they rock from foot to foot.
        var (breath, lean) = one.Admiral.Idle(_clock);
        one.Steps = Mathf.MoveTowards(one.Steps, walking ? 1f : 0f, dt * 6f);
        float step = _clock * 11f;
        var heading = Quaternion.RotateTowards(Quaternion.Euler(0f, one.Body.localEulerAngles.y, 0f), Quaternion.LookRotation(facing), Turn * dt);
        one.Body.localRotation = heading * Quaternion.Euler(0f, 0f, lean + 6f * Mathf.Sin(step) * one.Steps);
        one.Body.localPosition += Vector3.up * (.07f * Mathf.Abs(Mathf.Cos(step)) * one.Steps);
        one.Body.localScale = new Vector3(1f, 1f + breath, 1f) * Ashore;
    }
}
