using UnityEngine;

// The lucky wheel on its knoll: there only once the player has its card. Until then its footing waits for it, and a tap
// there still answers.
public sealed partial class DogIsland
{
    const float FootingTap = 1.4f;   // how high the footing's tap box is
    Transform _wheelUp, _footing;
    float _wheelTap;

    void TakeWheel(Transform up, Transform footing)
    {
        (_wheelUp, _footing) = (up, footing);
        _wheelTap = _spots[(int)Building.Wheel].size.y;
        ShowWheel(false);
    }

    public void ShowWheel(bool there)
    {
        _wheelUp.gameObject.SetActive(there);
        _footing.gameObject.SetActive(!there);
        _spots[(int)Building.Wheel].size.y = there ? _wheelTap : FootingTap;
    }
}
