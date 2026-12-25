using Core.UI;
using UnityEngine;

// The haggler before the chest shop on the home island (DogIsland, Building.Chests), there once the player has her card:
// every little while she complains of the prices, her words over her head for whoever has come close enough to hear.
public sealed class StallHaggler : MonoBehaviour
{
    // In the shop's frame, as island.js draws it: at the very left end of its step, past the counter and well clear of the customer, her side to those who look on.
    static readonly Vector3 Place = new(-2.45f, .18f, -1.93f), Facing = new(1f, 0f, .3f);
    const float AmongVillagers = 2.6f;   // short of body and big of head, the villagers beside her: her head as high as theirs
    const float HeadTop = 2.05f;
    const float RestMin = 5f, RestMax = 10f, FirstRest = 1.2f, Heard = 3f;
    const int Lines = 6;

    DogIsland _island;
    BlockFigure _figure;
    HeadBubble _bubble;
    float _wait = FirstRest, _said;
    int _line = -1;

    public static StallHaggler Bring(DogIsland island, Transform shop)
    {
        var go = new GameObject("Haggler");
        go.transform.SetParent(shop, false);
        go.transform.localPosition = Place;
        go.transform.localRotation = Quaternion.LookRotation(Facing);
        var haggler = go.AddComponent<StallHaggler>();
        haggler._island = island;
        haggler._figure = BlockFigure.Create(TroopFigure.HagglerDog, go.transform,
            ModelScales.Of(TroopFigure.HagglerDog) * AmongVillagers);
        foreach (var part in go.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = shop.gameObject.layer;
        return haggler;
    }

    void OnDisable()
    {
        Hush();
        _wait = FirstRest;
    }

    void Update()
    {
        if (_bubble != null && (_said += Time.deltaTime) > Heard) Hush();
        if (_figure.Busy() || (_wait -= Time.deltaTime) > 0f) return;
        _wait = Random.Range(RestMin, RestMax);
        _figure.Cast((_, _) => Say());
    }

    void Say()
    {
        Hush();
        if (!_island.CloseTo(DogIsland.Building.Chests)) return;
        _line = (_line + Random.Range(1, Lines)) % Lines;   // never the same one twice running
        _said = 0f;
        _bubble = _island.Speak(() => _island.CloseTo(DogIsland.Building.Chests) ? transform.position + Vector3.up * HeadTop : null,
            L.Text("haggler.line" + (_line + 1)));
    }

    void Hush()
    {
        _bubble?.Dispose();
        _bubble = null;
    }
}
