using System.Collections.Generic;
using UnityEngine;

// The fishing boat by the island: there only once the player has a fisher to man her.
public sealed partial class DogIsland
{
    FishingBoat _boat;
    GameObject _ground;   // over the boat, whose own switch the island's animation holds

    // held: what is in the fisher's bucket; null without a fisher. full: how full it is, 0 to 1.
    public void ShowFisher(IReadOnlyList<Prize> held, float full = 0f)
    {
        var boat = _spots[(int)Building.Fishing].node;
        if (!_ground)
        {
            _ground = Child(boat.parent, "Fishing ground").gameObject;
            boat.SetParent(_ground.transform, false);
        }
        _ground.SetActive(held != null);
        if (held == null) return;
        if (!_boat) _boat = FishingBoat.Crew(boat);
        _boat.Fill(held, full);
    }

    // The building seen at a point of the page.
    public Building? BuildingAt(Vector2 at) => SpotAt(at) is Spot spot ? (Building)_spots.IndexOf(spot) : null;
}
