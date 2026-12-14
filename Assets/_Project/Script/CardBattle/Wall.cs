using UnityEngine;

// Marks a structure as a wall: hostile troops break one only when it fences off what they are after. A wall
// built over a standing one stacks onto it; Layers counts how many it holds.
public class Wall : MonoBehaviour
{
    public int Layers = 1;
}
