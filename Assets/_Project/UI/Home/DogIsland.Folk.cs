using System.Collections.Generic;
using System.IO;
using UnityEngine;

// The islanders (Villagers): seen only from close by; from further off they are neither drawn nor moved.
public sealed partial class DogIsland
{
    Villagers _folk;
    bool _folkAway;

    // One who carries from the landing or the field to the market and comes back for more, along a way of straight legs.
    sealed class Courier
    {
        const float PutDown = .68f, TurnRound = .62f;   // seconds
        readonly Villagers.One _one;
        readonly Vector3[] _way;
        readonly float _length, _speed, _pause;

        public Courier(Villagers.One one, Vector3[] way, float speed, float pause)
        {
            (_one, _way, _speed, _pause) = (one, way, speed, pause);
            for (int i = 1; i < way.Length; i++) _length += Vector3.Distance(way[i - 1], way[i]);
        }

        static float Ease(float x) => Mathf.SmoothStep(0f, 1f, x);

        public void Step(float time)
        {
            float travel = _length / _speed, leg = travel + _pause, cycle = (time + 3f / _speed) % (2f * leg);
            bool outward = cycle < leg;
            float gone = cycle % leg, stop = gone - travel, far = Mathf.Min(gone / travel, 1f) * _length;
            if (!outward) far = _length - far;
            int i = 1;
            for (; i < _way.Length - 1 && far > Vector3.Distance(_way[i - 1], _way[i]); i++) far -= Vector3.Distance(_way[i - 1], _way[i]);
            var along = (_way[i] - _way[i - 1]).normalized;
            // He puts his load down before he turns, and takes one up only when he has turned.
            float turn = Ease((stop - (outward ? PutDown : 0f)) / TurnRound);
            float facing = Mathf.Atan2(-along.x, -along.z) + Mathf.PI * ((outward ? 0f : 1f) + turn);
            _one.At.SetLocalPositionAndRotation(_way[i - 1] + along * far, Quaternion.Euler(0f, facing * Mathf.Rad2Deg, 0f));
            _one.Hold = outward ? 1f - Ease(stop / PutDown) : Ease((stop - TurnRound) / PutDown);
            _one.Stride = Mathf.Sin(gone * _speed * 7f) * Ease(-stop * 5f) * Ease(gone * 5f);
        }
    }

    readonly List<Courier> _couriers = new();

    void ReadFolk(BinaryReader r, List<Transform> things)
    {
        _folk = new Villagers(transform);
        for (int left = r.ReadUInt16(); left > 0; left--)
        {
            var role = System.Enum.Parse<Villagers.Role>(r.ReadString());
            var cloth = Rgb(r);
            int on = r.ReadInt16();
            var pose = new Pose(r);
            float scale = r.ReadSingle(), phase = r.ReadSingle();
            _folk.Add(role, cloth, on < 0 ? transform : things[on], pose.position, pose.rotation, scale, phase);
        }
        for (int left = r.ReadUInt16(); left > 0; left--)
        {
            string load = r.ReadString();
            var cloth = Rgb(r);
            float phase = r.ReadSingle(), speed = r.ReadSingle(), pause = r.ReadSingle();
            var way = new Vector3[r.ReadUInt16()];
            for (int i = 0; i < way.Length; i++) way[i] = Vec(r);
            var one = _folk.Add(Villagers.Role.Carry, cloth, transform, way[0], Quaternion.identity, phase: phase, load: load);
            _couriers.Add(new Courier(one, way, speed, pause));
        }
        _folk.Done(Around);
        Own(_folk.Mesh);
    }

    void PoseFolk()
    {
        foreach (var courier in _couriers) courier.Step(_time);
        _folk.Pose(_time);
    }

    void ShowFolk(bool there)
    {
        if (there != _folkAway) return;
        _folkAway = !there;
        _folk.Shown = there;
        if (_haggler) _haggler.gameObject.SetActive(there && _hagglerIn);
        if (there) PoseFolk();
    }
}
