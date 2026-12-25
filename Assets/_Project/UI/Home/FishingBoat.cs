using System.Collections.Generic;
using UnityEngine;

// The fisher aboard his boat off the home island (DogIsland, Building.Fishing): the ship's own fisher (Dog.Fisher) in the
// bow with a big bucket beside him, the treasure in it as high as the bucket is full. While there is any he pulls up one
// of its kinds every few seconds; with an empty bucket he only waits, his line in the water.
public sealed class FishingBoat : MonoBehaviour
{
    // In the boat's frame, as island.js draws her: the deck's top, the water, and the two on the deck.
    const float Deck = .38f, Water = .04f;
    static readonly Vector3 Seat = new(-.35f, Deck, -.95f), BucketAt = new(.48f, Deck, -.62f), Outward = new(-.24f, 0f, -.97f);
    const float BucketScale = 1.2f;       // against the ship's own: it is what the player taps
    const float RestMin = 3f, RestMax = 7f;
    static readonly Color Gold = new(1f, .76f, .2f), GoldDark = new(.85f, .5f, .1f), CardBack = new(.16f, .47f, .81f),
        CardRim = new(1f, .85f, .38f), Cord = new(.92f, .92f, .88f), Cork = new(.9f, .2f, .16f);

    BlockFigure _fisher;
    Transform _rod, _tip, _line, _float, _coin, _card, _caught;
    readonly GameObject[] _heap = new GameObject[3];
    readonly List<Transform> _kinds = new();
    float _wait = 1.5f, _pull = -1f;

    public static FishingBoat Crew(Transform boat)
    {
        var go = new GameObject("Fisher");
        go.transform.SetParent(boat, false);
        var crew = go.AddComponent<FishingBoat>();
        crew.Build();
        foreach (var part in go.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = boat.gameObject.layer;
        return crew;
    }

    // What the bucket holds and how full it is, 0 to 1.
    public void Fill(IReadOnlyList<Prize> held, float full)
    {
        _kinds.Clear();
        foreach (var prize in held)
        {
            var kind = prize.kind is PrizeKind.Card or PrizeKind.RandomCard ? _card : _coin;
            if (!_kinds.Contains(kind)) _kinds.Add(kind);
        }
        for (int i = 0; i < _heap.Length; i++) _heap[i].SetActive(held.Count > 0 && full * _heap.Length > i);
    }

    void Build()
    {
        var seat = Child("Seat", transform);
        seat.localPosition = Seat;
        seat.localRotation = Quaternion.LookRotation(Outward);
        _fisher = Dog.Fisher(seat, ModelScales.Of("Fisher") * HomecomingCast.Ashore);
        Dog.SeatFisher(_fisher);
        Transform bucket = null;
        foreach (var part in _fisher.GetComponentsInChildren<Transform>(true))
            switch (part.name)
            {
                case "Rod": _rod = part; break;
                case "RodTip": _tip = part; break;
                case "Bucket": bucket = part; break;
            }
        bucket.SetPositionAndRotation(transform.TransformPoint(BucketAt), transform.rotation);
        bucket.localScale *= BucketScale;

        // The bucket's rim is .07 up, in its own frame.
        for (int i = 0; i < _heap.Length; i++)
        {
            var layer = Child("Heap", bucket);
            _heap[i] = layer.gameObject;
            float wide = .056f - .014f * i, y = .071f + .009f * i;
            Box(layer, new Vector3(0f, y, 0f), new Vector3(wide, .01f, wide), Gold);
            Box(layer, new Vector3(wide * .22f, y + .006f, -wide * .2f), new Vector3(.018f, .006f, .018f), GoldDark, new Vector3(18f, 35f, 0f));
        }
        Box(_heap[1].transform, new Vector3(-.018f, .09f, .008f), new Vector3(.022f, .03f, .004f), CardBack, new Vector3(-12f, 60f, 14f));

        _coin = Child("Coin", _fisher.transform);
        Box(_coin, Vector3.zero, new Vector3(.34f, .34f, .1f), GoldDark);
        Box(_coin, Vector3.zero, new Vector3(.26f, .26f, .13f), Gold);
        _card = Child("Card", _fisher.transform);
        Box(_card, Vector3.zero, new Vector3(.3f, .06f, .4f), CardRim);
        Box(_card, Vector3.zero, new Vector3(.22f, .08f, .32f), CardBack);
        _coin.gameObject.SetActive(false);
        _card.gameObject.SetActive(false);

        _line = Child("Line", transform);
        Box(_line, Vector3.zero, new Vector3(.025f, 1f, .025f), Cord, shadow: false);
        _float = Child("Float", transform);
        Box(_float, new Vector3(0f, .06f, 0f), new Vector3(.17f, .17f, .17f), Cork);
        Box(_float, new Vector3(0f, -.05f, 0f), new Vector3(.15f, .1f, .15f), Cord);
    }

    static Transform Child(string name, Transform parent)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    static void Box(Transform parent, Vector3 at, Vector3 size, Color color, Vector3 turn = default, bool shadow = true) =>
        BlockFigure.Cube(parent, at, size, color, turn, shadow);

    void OnDisable()   // which ends the pull half way
    {
        if (_caught) _caught.gameObject.SetActive(false);
        _pull = -1f;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (_pull >= 0f && (_pull += dt) > DogShip.SnapDone + .1f)
        {
            _pull = -1f;
            _wait = Random.Range(RestMin, RestMax);
        }
        if (_pull < 0f)
        {
            _rod.localRotation = Quaternion.Euler(-(Dog.RodPitch + 2f * Mathf.Sin(Time.time * 1.3f)), 0f, 0f);
            if (_kinds.Count > 0 && (_wait -= dt) <= 0f)
            {
                _caught = _kinds[Random.Range(0, _kinds.Count)];
                _pull = 0f;
                StartCoroutine(FigureMoves.Catch(_fisher, _caught));
            }
        }
        Hang();
    }

    // The line from the rod's tip to what is on it, else to the float on the water.
    void Hang()
    {
        var tip = transform.InverseTransformPoint(_tip.position);
        bool holding = _pull >= 0f && _pull < DogShip.LetGo && _caught.gameObject.activeSelf;
        var end = holding ? transform.InverseTransformPoint(_caught.position)
            : new Vector3(tip.x, Water + .03f * Mathf.Sin(Time.time * 2.1f), tip.z);
        _float.gameObject.SetActive(!holding);
        _float.localPosition = end;
        var way = end - tip;
        _line.localPosition = (tip + end) * .5f;
        _line.localRotation = Quaternion.FromToRotation(Vector3.up, way);
        _line.localScale = new Vector3(1f, way.magnitude, 1f);
    }
}
