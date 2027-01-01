using UnityEngine;

// The lucky wheel on its knoll: there only once the player has its card. Until then only its footing is there, and
// a tap on it does nothing.
public sealed partial class DogIsland
{
    Transform _wheelUp, _footing;

    void TakeWheel(Transform up, Transform footing)
    {
        (_wheelUp, _footing) = (up, footing);
        ShowWheel(false);
    }

    public void ShowWheel(bool there)
    {
        _wheelUp.gameObject.SetActive(there);
        _footing.gameObject.SetActive(!there);
        _spots[(int)Building.Wheel].shut = !there;
    }
}
