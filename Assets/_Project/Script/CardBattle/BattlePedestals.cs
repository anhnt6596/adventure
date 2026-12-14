using System.Collections.Generic;
using UnityEngine;

// Where the tower pedestals of a card-battle map stand, anywhere on the ground, not tied to cells. Positions are
// local to this object. Place them in the scene from its inspector.
public class BattlePedestals : MonoBehaviour
{
    public List<Vector3> points = new List<Vector3>();
}
