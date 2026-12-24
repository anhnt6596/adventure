using System;
using System.Collections.Generic;
using UnityEngine;

// Apart from the game's own: a draft may have the name of the troop made from it.
namespace Mockup;

// A troop that is only a draft (Docs/ui-mockups/troops.html), moved by poses set at moments of a move and blended in
// between. A pose is laid over what the figure's own walk and idle do.
abstract class Actor
{
    // Arms and what the paws hold are turned as Unity's Euler angles in the torso's frame: pitch 0 hangs down, -90
    // points ahead, -180 up; then yaw. Legs left at NaN walk.
    protected struct K
    {
        public float T;
        public bool Snap;                      // reached gathering speed, as a blow is
        public Vector3 R, L, HR, HL, Torso, Head;
        public Vector3 At;                     // the body off its spot, in body heights
        public Vector3 Reach;                  // the head off its place
        public float Yaw, Low, Sunk;           // turned about; squatting by; the head drawn into the body by
        public float LegL, LegR;
        public float A, B;                     // what else a troop moves of its own
    }

    sealed class Move
    {
        public K[] Keys;
        public (float at, Action what)[] Events;
    }

    protected BlockFigure F;
    protected Transform GripL;
    protected K Rest;                          // standing
    protected K? Stride;                       // on the move; none: as it stands
    protected float Swing = 30f;               // of the arms as it walks
    readonly Dictionary<string, Move> _moves = new Dictionary<string, Move>();
    Move _move;
    float _hip;
    Vector3 _head;
    protected bool Level;                      // its back stays level as it walks, where one on two legs leans ahead
    protected float LegSwing = 1f;             // of the game's own walk
    protected float Age;
    protected float Walking { get; private set; }
    protected float Hip => _hip;

    public int Places;                         // how many places of the formation it takes up, one behind another; 0: one, as most
    public Action Strike = () => { };          // a blow landing on whoever stands before it
    public Vector3 Target;                     // where that one stands, in the world
    public Damageable Foe, Self;

    protected static Vector3 V(float x, float y = 0f, float z = 0f) => new Vector3(x, y, z);
    protected static K Still => new K { LegL = float.NaN, LegR = float.NaN };

    protected abstract void Lay(BlockFigure f);
    protected virtual void Also(K now) { }

    public void Build(BlockFigure f)
    {
        F = f;
        Rest = Still;
        Lay(f);
        _hip = f.LegL.localPosition.y;
        _head = f.Head.localPosition;
        f.Posing = _ => Pose();
    }

    // The left paw's own grip, as Frame gives the right.
    protected Transform LeftGrip() => GripL = F.Pivot("GripL", F.ArmL, F.Grip.localPosition);

    protected void Define(string name, K[] keys, params (float, Action)[] events) => _moves[name] = new Move { Keys = keys, Events = events };

    protected bool Playing(string name) => _move != null && _move == _moves[name];
    public void Play(string name) { _move = _moves[name]; Age = 0f; }

    protected float Tall => F.transform.lossyScale.y;
    protected Vector3 World(float x, float y, float z) => F.Body.TransformPoint(V(x, y, z));

    // One of the other side to show a skill on, facing the troop.
    protected static BlockFigure Foil(Vector3 at, TroopFigure kind = TroopFigure.RecklessCat, float height = 0.42f)
    {
        var spot = new GameObject("Foil").transform;
        spot.position = at;
        spot.rotation = Quaternion.Euler(0f, 180f, 0f);
        return BlockFigure.Create(kind, spot, height);
    }

    // A foil sent flying age seconds ago: back and up from at, over onto its back, there a while, then on its feet again.
    protected static void Tossed(BlockFigure foil, Vector3 at, float age, float far, float high, float flight = 0.45f, float lies = 0.5f)
    {
        if (foil == null || age < 0f) return;
        float t = Mathf.Clamp01(age / flight), up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - flight - lies) / 0.3f));
        foil.transform.parent.position = at + V(0f, 4f * high * t * (1f - t) + 0.07f * t * (1f - up), far * t);
        foil.transform.parent.rotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(-90f * t * (1f - up), 0f, 0f);
    }

    static Quaternion Q(Vector3 e) => Quaternion.Euler(e);
    static Quaternion Back(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);

    void Pose()
    {
        float before = Age, dt = Time.deltaTime;
        Walking = Mathf.Clamp01(F.Moving.magnitude);
        K a = Walking > 0f ? Stride ?? Rest : Rest, b = a;
        float k = 0f;
        if (_move != null)
        {
            Age += dt;
            b = _move.Keys[_move.Keys.Length - 1];
            foreach (var key in _move.Keys)
            {
                if (key.T > Age) { b = key; break; }
                a = key;
            }
            float t = b.T > a.T ? Mathf.Clamp01((Age - a.T) / (b.T - a.T)) : 1f;
            k = b.Snap ? t * t : Mathf.SmoothStep(0f, 1f, t);
        }
        float step = Mathf.DeltaAngle(0f, F.LegL.localEulerAngles.x) / 40f * Swing;
        Vector3 Mix(Vector3 x, Vector3 y) => x + (y - x) * k;
        float Leg(float x, float y, Transform leg)
        {
            float own = Mathf.DeltaAngle(0f, leg.localEulerAngles.x) * LegSwing;
            return Mathf.Lerp(float.IsNaN(x) ? own : x, float.IsNaN(y) ? own : y, k);
        }
        var now = new K
        {
            At = Mix(a.At, b.At), Yaw = Mathf.Lerp(a.Yaw, b.Yaw, k), Low = Mathf.Lerp(a.Low, b.Low, k), Sunk = Mathf.Lerp(a.Sunk, b.Sunk, k),
            LegL = Leg(a.LegL, b.LegL, F.LegL), LegR = Leg(a.LegR, b.LegR, F.LegR), A = Mathf.Lerp(a.A, b.A, k), B = Mathf.Lerp(a.B, b.B, k),
        };
        F.ArmR.localRotation = Quaternion.Slerp(Q(a.R + V(step)), Q(b.R + V(step)), k);
        F.ArmL.localRotation = Quaternion.Slerp(Q(a.L - V(step)), Q(b.L - V(step)), k);
        F.Grip.localRotation = Back(F.ArmR.localRotation) * Quaternion.Slerp(Q(a.HR), Q(b.HR), k);
        if (GripL != null) GripL.localRotation = Back(F.ArmL.localRotation) * Quaternion.Slerp(Q(a.HL), Q(b.HL), k);
        if (Level) F.Torso.localRotation = Quaternion.identity;
        F.Torso.localRotation *= Quaternion.Slerp(Q(a.Torso), Q(b.Torso), k);
        F.Head.localRotation *= Quaternion.Slerp(Q(a.Head), Q(b.Head), k);
        F.Head.localPosition = _head + Mix(a.Reach, b.Reach) - V(0f, now.Sunk);
        F.LegL.localRotation = Quaternion.Euler(now.LegL, 0f, 0f);
        F.LegR.localRotation = Quaternion.Euler(now.LegR, 0f, 0f);
        F.LegL.localScale = F.LegR.localScale = V(1f, 1f - now.Low / _hip, 1f);
        F.LegL.localPosition = V(F.LegL.localPosition.x, _hip - now.Low, F.LegL.localPosition.z);
        F.LegR.localPosition = V(F.LegR.localPosition.x, _hip - now.Low, F.LegR.localPosition.z);
        F.Torso.localPosition -= V(0f, now.Low);
        F.Body.localPosition += now.At;
        F.Body.localRotation = Quaternion.Euler(0f, now.Yaw, 0f);
        Also(now);
        if (_move == null) return;
        foreach (var (at, what) in _move.Events)
            if (before < at && Age >= at) what();
    }

    // A white cut hanging in the air: an arc of the given turn about at, in the plane facing turns to.
    protected static void Cut(Vector3 at, Quaternion facing, float radius, float turn, Color color, float width = 0.05f, float life = 0.16f)
    {
        const int parts = 7;
        BossFx.Shape(at, t =>
        {
            for (int i = 0; i < parts; i++)
            {
                float u = (i + 0.5f) / parts, angle = (u - 0.5f) * turn;
                Vector3 out_ = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                float w = width * Mathf.Sin(u * Mathf.PI) + 0.008f;
                BlockFigure.Cube(t, out_ * radius, V(radius * turn * Mathf.Deg2Rad / parts * 1.15f, 0.012f, w), color, V(0f, angle), false);
            }
        }, Vector3.zero, life, 0f, facing);
    }
}
