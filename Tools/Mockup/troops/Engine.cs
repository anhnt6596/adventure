// The little of UnityEngine the troops' code uses, so that the game's own files run outside Unity (Record.cs).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float sqrMagnitude => x * x + y * y;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public static Vector2 zero => default;
        public static Vector2 one => new Vector2(1f, 1f);
        public static Vector2 operator *(Vector2 a, float k) => new Vector2(a.x * k, a.y * k);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
    }

    public struct Vector2Int { public int x, y; public Vector2Int(int x, int y) { this.x = x; this.y = y; } }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static implicit operator Vector3(Vector4 v) => new Vector3(v.x, v.y, v.z);
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z = 0f) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => default;
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 left => new Vector3(-1, 0, 0);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public static Vector3 back => new Vector3(0, 0, -1);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public void Normalize() => this = normalized;
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float k) => new Vector3(a.x * k, a.y * k, a.z * k);
        public static Vector3 operator *(float k, Vector3 a) => a * k;
        public static Vector3 operator /(Vector3 a, float k) => new Vector3(a.x / k, a.y / k, a.z / k);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) =>
            new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(MathF.Min(a.x, b.x), MathF.Min(a.y, b.y), MathF.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(MathF.Max(a.x, b.x), MathF.Max(a.y, b.y), MathF.Max(a.z, b.z));
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float step)
        {
            Vector3 d = b - a;
            float m = d.magnitude;
            return m <= step || m < 1e-9f ? b : a + d / m * step;
        }
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            var u = new Vector3(q.x, q.y, q.z);
            Vector3 t = Vector3.Cross(u, v) * 2f;
            return v + t * q.w + Vector3.Cross(u, t);
        }
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        Quaternion Unit { get { float m = MathF.Sqrt(x * x + y * y + z * z + w * w); return new Quaternion(x / m, y / m, z / m, w / m); } }
        public static float Dot(Quaternion a, Quaternion b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
        public static Quaternion AngleAxis(float deg, Vector3 axis)
        {
            float a = deg * Mathf.Deg2Rad * 0.5f, s = MathF.Sin(a);
            axis = axis.normalized;
            return new Quaternion(axis.x * s, axis.y * s, axis.z * s, MathF.Cos(a));
        }
        // Unity's order: about z, then x, then y.
        public static Quaternion Euler(float x, float y, float z) =>
            AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion Euler(Vector3 e) => Euler(e.x, e.y, e.z);
        public Vector3 eulerAngles
        {
            get
            {
                Vector3 f = this * Vector3.forward, r = this * Vector3.right, u = this * Vector3.up;
                float px = MathF.Asin(Mathf.Clamp(-f.y, -1f, 1f)) * Mathf.Rad2Deg;
                float py = MathF.Atan2(f.x, f.z) * Mathf.Rad2Deg, pz = MathF.Atan2(r.y, u.y) * Mathf.Rad2Deg;
                return new Vector3(Mathf.Repeat(px, 360f), Mathf.Repeat(py, 360f), Mathf.Repeat(pz, 360f));
            }
        }
        public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up);
        public static Quaternion LookRotation(Vector3 f, Vector3 up)
        {
            f = f.normalized;
            Vector3 r = Vector3.Cross(up, f);
            if (r.sqrMagnitude < 1e-8f) return FromToRotation(Vector3.forward, f);
            r = r.normalized;
            Vector3 u = Vector3.Cross(f, r);
            float t = r.x + u.y + f.z;
            Quaternion q;
            if (t > 0f) q = new Quaternion(u.z - f.y, f.x - r.z, r.y - u.x, t + 1f);
            else if (r.x > u.y && r.x > f.z) q = new Quaternion(1f + r.x - u.y - f.z, r.y + u.x, f.x + r.z, u.z - f.y);
            else if (u.y > f.z) q = new Quaternion(r.y + u.x, 1f + u.y - r.x - f.z, u.z + f.y, f.x - r.z);
            else q = new Quaternion(f.x + r.z, u.z + f.y, 1f + f.z - r.x - u.y, r.y - u.x);
            return q.Unit;
        }
        public static Quaternion FromToRotation(Vector3 a, Vector3 b)
        {
            a = a.normalized; b = b.normalized;
            float d = Vector3.Dot(a, b);
            if (d < -0.99999f) return AngleAxis(180f, Mathf.Abs(a.x) < 0.9f ? Vector3.Cross(a, Vector3.right) : Vector3.Cross(a, Vector3.up));
            Vector3 c = Vector3.Cross(a, b);
            return new Quaternion(c.x, c.y, c.z, 1f + d).Unit;
        }
        public static float Angle(Quaternion a, Quaternion b) => 2f * MathF.Acos(Mathf.Min(1f, Mathf.Abs(Dot(a, b)))) * Mathf.Rad2Deg;
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
        {
            t = Mathf.Clamp01(t);
            float d = Dot(a, b);
            if (d < 0f) { b = new Quaternion(-b.x, -b.y, -b.z, -b.w); d = -d; }
            float p = 1f - t, q = t;
            if (d < 0.9995f)
            {
                float o = MathF.Acos(d), s = MathF.Sin(o);
                p = MathF.Sin(p * o) / s;
                q = MathF.Sin(q * o) / s;
            }
            return new Quaternion(a.x * p + b.x * q, a.y * p + b.y * q, a.z * p + b.z * q, a.w * p + b.w * q).Unit;
        }
        public static Quaternion RotateTowards(Quaternion a, Quaternion b, float deg)
        {
            float angle = Angle(a, b);
            return angle < 1e-4f ? b : Slerp(a, b, Mathf.Min(1f, deg / angle));
        }
    }

    // Only as far as the files kept out of the recording (models, dumps) need to compile.
    public struct Matrix4x4
    {
        public static Matrix4x4 TRS(Vector3 p, Quaternion r, Vector3 s) => default;
        public float this[int row, int column] => 0f;
        public Vector4 GetColumn(int i) => default;
        public Quaternion rotation => Quaternion.identity;
        public Vector3 lossyScale => Vector3.one;
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => default;
    }

    public struct Color : IEquatable<Color>
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1);
        public static Color magenta => new Color(1, 0, 1);
        public static Color clear => new Color(0, 0, 0, 0);
        public static Color Lerp(Color x, Color y, float t)
        {
            t = Mathf.Clamp01(t);
            return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t);
        }
        public bool Equals(Color o) => r == o.r && g == o.g && b == o.b && a == o.a;
        public override bool Equals(object o) => o is Color c && Equals(c);
        public override int GetHashCode() => HashCode.Combine(r, g, b, a);
        public static bool operator ==(Color x, Color y) => x.Equals(y);
        public static bool operator !=(Color x, Color y) => !x.Equals(y);
        public static Color operator *(Color x, float k) => new Color(x.r * k, x.g * k, x.b * k, x.a * k);
    }

    public static class Mathf
    {
        public const float PI = MathF.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI;
        public static float Sin(float a) => MathF.Sin(a);
        public static float Cos(float a) => MathF.Cos(a);
        public static float Abs(float a) => MathF.Abs(a);
        public static float Sqrt(float a) => MathF.Sqrt(a);
        public static float Exp(float a) => MathF.Exp(a);
        public static float Floor(float a) => MathF.Floor(a);
        public static int FloorToInt(float a) => (int)MathF.Floor(a);
        public static int RoundToInt(float a) => (int)MathF.Round(a);
        public static int CeilToInt(float a) => (int)MathF.Ceiling(a);
        public static float Round(float a) => MathF.Round(a);
        public static float Pow(float a, float b) => MathF.Pow(a, b);
        public static float Min(float a, float b) => a < b ? a : b;
        public static float Max(float a, float b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float InverseLerp(float a, float b, float v) => a == b ? 0f : Clamp01((v - a) / (b - a));
        public static float Repeat(float t, float l) => Clamp(t - Floor(t / l) * l, 0f, l);
        public static float Asin(float x) => MathF.Asin(x);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); return a + (b - a) * t * t * (3f - 2f * t); }
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360f); return d > 180f ? d - 360f : d; }
        public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + MathF.Sign(b - a) * d;
        // Smooth noise along x, enough for a flickering flame.
        public static float PerlinNoise(float x, float y)
        {
            float i = Floor(x), f = x - i;
            f = f * f * (3f - 2f * f);
            return Lerp(Hash(i, y), Hash(i + 1f, y), f);
        }
        static float Hash(float a, float b) { float s = Sin(a * 127.1f + b * 311.7f) * 43758.547f; return s - Floor(s); }
    }

    public static class Random
    {
        static System.Random _r = new System.Random(1);
        public static void InitState(int seed) => _r = new System.Random(seed);
        public static float value => (float)_r.NextDouble();
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => _r.Next(a, b);
        public static Vector3 insideUnitSphere
        {
            get
            {
                while (true)
                {
                    var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f));
                    if (v.sqrMagnitude <= 1f) return v;
                }
            }
        }
        public static Vector3 onUnitSphere { get { Vector3 v; do v = insideUnitSphere; while (v.sqrMagnitude < 1e-3f); return v.normalized; } }
        public static Quaternion rotation => Quaternion.AngleAxis(Range(0f, 360f), onUnitSphere);
    }

    public static class Time { public static float time, deltaTime; }
    public static class LayerMask { public static int NameToLayer(string name) => 0; }
    public static class Application { public static bool isPlaying => true; public static string dataPath => "."; }
    public static class Debug
    {
        public static void Log(object o) { }
        public static void LogWarning(object o, object on = null) => Console.WriteLine("warning: " + o);
        public static void LogError(object o) => throw new Exception("" + o);
    }

    public class Object
    {
        public virtual string name { get; set; } = "";
        internal bool Dead;
        public static bool operator ==(Object a, Object b)
        {
            bool x = a is null || a.Dead, y = b is null || b.Dead;
            return x || y ? x && y : ReferenceEquals(a, b);
        }
        public static bool operator !=(Object a, Object b) => !(a == b);
        public static implicit operator bool(Object o) => o != null;
        public static void Destroy(Object o) { if (o != null) Scene.Doomed.Add(o); }
        public static T Instantiate<T>(T source, Transform parent, bool worldStays) where T : Object => throw new NotSupportedException();
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public override string name { get => gameObject.name; set => gameObject.name = value; }
        public T GetComponent<T>() => gameObject.GetComponent<T>();
        public bool TryGetComponent<T>(out T found) { found = GetComponent<T>(); return found != null; }
        public T GetComponentInParent<T>()
        {
            for (var t = transform; t is not null; t = t.parent) if (t.GetComponent<T>() is T c) return c;
            return default;
        }
        public T[] GetComponentsInChildren<T>(bool inactive = false) => gameObject.GetComponentsInChildren<T>(inactive);
        public T GetComponentInChildren<T>() => GetComponentsInChildren<T>().FirstOrDefault();
    }

    public class Behaviour : Component { public bool enabled = true; }
    public class Coroutine { internal IEnumerator Steps; internal MonoBehaviour Owner; internal float Until; }
    public class WaitForSeconds { internal float Seconds; public WaitForSeconds(float s) => Seconds = s; }

    public class MonoBehaviour : Behaviour
    {
        internal bool Started;
        public Coroutine StartCoroutine(IEnumerator steps)
        {
            var c = new Coroutine { Steps = steps, Owner = this };
            if (Scene.Step(c)) Scene.Routines.Add(c);
            return c;
        }
    }

    public class ScriptableObject : Object { }

    public sealed class GameObject : Object
    {
        public int layer;
        public bool activeSelf = true;
        public Transform transform;
        internal readonly List<Component> Parts = new List<Component>();
        public GameObject(string name = "") { this.name = name; transform = AddComponent<Transform>(); Scene.Roots.Add(transform); }
        public bool activeInHierarchy { get { for (var t = transform; t is not null; t = t.parent) if (!t.gameObject.activeSelf) return false; return true; } }
        public void SetActive(bool on) => activeSelf = on;
        public T AddComponent<T>() where T : Component
        {
            var c = (T)Activator.CreateInstance(typeof(T), true);
            c.gameObject = this;
            Parts.Add(c);
            if (c is MonoBehaviour m) { Scene.Behaviours.Add(m); Scene.Call(m, "Awake"); }
            if (c is Renderer r) Scene.Renderers.Add(r);
            return c;
        }
        public T GetComponent<T>() { foreach (var c in Parts) if (c is T t) return t; return default; }
        public T[] GetComponentsInChildren<T>(bool inactive = false)
        {
            var found = new List<T>();
            void Walk(Transform t)
            {
                if (!inactive && !t.gameObject.activeSelf) return;
                foreach (var c in t.gameObject.Parts) if (c is T x) found.Add(x);
                foreach (var k in t.Children) Walk(k);
            }
            Walk(transform);
            return found.ToArray();
        }
        public static GameObject CreatePrimitive(PrimitiveType shape)
        {
            var go = new GameObject(shape.ToString());
            go.AddComponent<Collider>();
            go.AddComponent<MeshRenderer>().Shape = shape;
            return go;
        }
    }

    public enum Space { World, Self }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }

    public sealed class Transform : Component, IEnumerable
    {
        public void SetPositionAndRotation(Vector3 at, Quaternion turn) { position = at; rotation = turn; }
        internal readonly List<Transform> Children = new List<Transform>();
        public Transform parent { get; private set; }
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;
        public int childCount => Children.Count;
        public Transform GetChild(int i) => Children[i];
        IEnumerator IEnumerable.GetEnumerator() => Children.ToList().GetEnumerator();

        public Quaternion rotation
        {
            get => parent is null ? localRotation : parent.rotation * localRotation;
            set => localRotation = parent is null ? value : Quaternion.Inverse(parent.rotation) * value;
        }
        public Vector3 position
        {
            get => parent is null ? localPosition : parent.TransformPoint(localPosition);
            set => localPosition = parent is null ? value : parent.InverseTransformPoint(value);
        }
        public Vector3 lossyScale => parent is null ? localScale : Vector3.Scale(parent.lossyScale, localScale);
        public Vector3 localEulerAngles => localRotation.eulerAngles;
        public Vector3 eulerAngles => rotation.eulerAngles;
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public Matrix4x4 localToWorldMatrix => default;
        public Matrix4x4 worldToLocalMatrix => default;
        public Vector3 TransformPoint(Vector3 p)
        {
            for (var t = this; t is not null; t = t.parent) p = t.localPosition + t.localRotation * Vector3.Scale(t.localScale, p);
            return p;
        }
        public Vector3 InverseTransformPoint(Vector3 p)
        {
            if (parent is not null) p = parent.InverseTransformPoint(p);
            p = Quaternion.Inverse(localRotation) * (p - localPosition);
            return new Vector3(p.x / localScale.x, p.y / localScale.y, p.z / localScale.z);
        }
        public Vector3 TransformDirection(Vector3 d) => rotation * d;
        public bool IsChildOf(Transform t) { for (var x = this; x is not null; x = x.parent) if (ReferenceEquals(x, t)) return true; return false; }
        public void SetParent(Transform to, bool worldStays = true)
        {
            Vector3 p = position, s = lossyScale;
            Quaternion q = rotation;
            (parent is null ? Scene.Roots : parent.Children).Remove(this);
            parent = to is null || to.Dead ? null : to;
            (parent is null ? Scene.Roots : parent.Children).Add(this);
            if (!worldStays) return;
            position = p;
            rotation = q;
            Vector3 k = parent is null ? Vector3.one : parent.lossyScale;
            localScale = new Vector3(s.x / k.x, s.y / k.y, s.z / k.z);
        }
        public void Rotate(float x, float y, float z, Space space = Space.Self) => Turn(Quaternion.Euler(x, y, z), space);
        public void Rotate(Vector3 e, Space space = Space.Self) => Turn(Quaternion.Euler(e), space);
        public void Rotate(Vector3 axis, float deg, Space space = Space.Self) => Turn(Quaternion.AngleAxis(deg, axis), space);
        void Turn(Quaternion q, Space space) { if (space == Space.Self) localRotation = localRotation * q; else rotation = q * rotation; }
    }

    public struct Bounds { public Vector3 center, extents; public Bounds(Vector3 c, Vector3 s) { center = c; extents = s * 0.5f; } public Vector3 size => extents * 2f; public Vector3 min => center - extents; public Vector3 max => center + extents;
        public void Encapsulate(Bounds b) { Encapsulate(b.min); Encapsulate(b.max); }
        public void Encapsulate(Vector3 p)
        {
            Vector3 a = Vector3.Min(min, p), b = Vector3.Max(max, p);
            center = (a + b) * 0.5f; extents = (b - a) * 0.5f;
        }
    }
    public class Collider : Component { }
    public class Texture : Object { }
    public class Texture2D : Texture { }
    public class Sprite : Object { }
    public class AudioClip : Object { }
    public class TextAsset : Object { }
    public class Mesh : Object
    {
        public void SetVertices(List<Vector3> v) { }
        public void SetNormals(List<Vector3> v) { }
        public void SetUVs(int c, List<Vector2> v) { }
        public void SetTriangles(List<int> v, int s) { }
        public void RecalculateBounds() { }
    }
    public class MeshFilter : Component { public Mesh sharedMesh; }

    public class Shader : Object
    {
        static readonly Dictionary<string, int> Ids = new Dictionary<string, int>();
        public static int PropertyToID(string n) { if (!Ids.TryGetValue(n, out int i)) Ids[n] = i = Ids.Count; return i; }
        public static Shader Find(string n) => new Shader();
    }

    public class Material : Object
    {
        public Color color = Color.white;
        public int renderQueue;
        public Material(Shader s) { }
        public Material(Material m) { }
        public bool HasProperty(string n) => n == "_BaseColor";
        public void SetColor(string n, Color c) => color = c;
        public void SetFloat(string n, float v) { }
        public void SetInt(string n, int v) { }
        public void SetTexture(string n, Texture t) { }
        public void EnableKeyword(string n) { }
    }

    public class MaterialPropertyBlock
    {
        internal readonly Dictionary<int, float> Floats = new Dictionary<int, float>();
        public void SetFloat(int id, float v) => Floats[id] = v;
        public void SetColor(int id, Color v) { }
    }

    public static class Resources { public static T Load<T>(string path) where T : Object => typeof(T) == typeof(Material) ? (T)(Object)new Material((Material)null) : null; }

    public class Renderer : Component
    {
        public bool enabled = true, receiveShadows;
        public Material sharedMaterial;
        public Material[] sharedMaterials { get => new[] { sharedMaterial }; set { } }
        public Rendering.ShadowCastingMode shadowCastingMode = Rendering.ShadowCastingMode.On;
        public Bounds bounds => default;
        public Bounds localBounds => new Bounds(Vector3.zero, Vector3.one);   // every one drawn is the unit cube
        internal PrimitiveType Shape = PrimitiveType.Cube;
        internal float Fade = 1f;
        internal float Flash;
        public void SetPropertyBlock(MaterialPropertyBlock b)
        {
            Fade = b != null && b.Floats.TryGetValue(Shader.PropertyToID("_Fade"), out float f) ? f : 1f;
            Flash = b != null && b.Floats.TryGetValue(Shader.PropertyToID("_Hit"), out float w) ? w : 0f;
        }
    }
    public class MeshRenderer : Renderer { }

    public class LineRenderer : Renderer
    {
        public bool useWorldSpace, loop;
        public int positionCount;
        public float startWidth, endWidth;
        public Color startColor, endColor;
        internal float Radius;
        public void SetPosition(int i, Vector3 p) => Radius = p.magnitude;
    }

    public class TrailRenderer : Renderer { public void Clear() { } public float time, startWidth, endWidth; public Color startColor, endColor; }

    // Runs what is alive a frame at a time, in Unity's order: starts, updates, coroutines, late updates, then the
    // destroyed go.
    public static class Scene
    {
        public static List<Transform> Roots = new List<Transform>();
        internal static List<MonoBehaviour> Behaviours = new List<MonoBehaviour>();
        internal static List<Renderer> Renderers = new List<Renderer>();
        internal static List<Object> Doomed = new List<Object>();
        internal static List<Coroutine> Routines = new List<Coroutine>();
        static readonly Dictionary<(Type, string), MethodInfo> Methods = new Dictionary<(Type, string), MethodInfo>();

        public static void Clear(int seed)
        {
            foreach (var t in Roots.ToArray()) Kill(t.gameObject);   // so that a pool kept from the last scene knows its own are gone
            Roots.Clear(); Behaviours.Clear(); Renderers.Clear(); Doomed.Clear(); Routines.Clear();
            Time.time = 0f;
            Random.InitState(seed);
        }

        internal static void Call(MonoBehaviour m, string name)
        {
            var key = (m.GetType(), name);
            if (!Methods.TryGetValue(key, out var method))
            {
                for (var t = m.GetType(); t != null && method == null; t = t.BaseType)
                    method = t.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly, Type.EmptyTypes);
                Methods[key] = method;
            }
            method?.Invoke(m, null);
        }

        static void All(string name)
        {
            foreach (var m in Behaviours.ToArray())
            {
                if (m.Dead || !m.enabled || !m.gameObject.activeInHierarchy) continue;
                if (!m.Started) { m.Started = true; Call(m, "Start"); }
                Call(m, name);
            }
        }

        internal static bool Step(Coroutine c)
        {
            if (c.Owner.Dead || !c.Steps.MoveNext()) return false;
            c.Until = c.Steps.Current is WaitForSeconds w ? Time.time + w.Seconds : 0f;
            return true;
        }

        public static IEnumerable<Renderer> All() => Renderers;

        public static void Frame(float dt)
        {
            Time.time += dt;
            Time.deltaTime = dt;
            All("Update");
            foreach (var c in Routines.ToArray())
                if (Time.time >= c.Until && !Step(c)) Routines.Remove(c);
            All("LateUpdate");
            for (int i = 0; i < Doomed.Count; i++) Kill(Doomed[i]);
            Doomed.Clear();
            Behaviours.RemoveAll(m => m.Dead);
            Renderers.RemoveAll(r => r.Dead);
        }

        static void Kill(Object o)
        {
            if (o is null || o.Dead) return;
            if (o is GameObject go)
            {
                foreach (var k in go.transform.Children.ToArray()) Kill(k.gameObject);
                foreach (var c in go.Parts) { if (c is MonoBehaviour m) Call(m, "OnDestroy"); c.Dead = true; }
                (go.transform.parent is null ? Roots : go.transform.parent.Children).Remove(go.transform);
            }
            else if (o is Component c) c.gameObject.Parts.Remove(c);
            o.Dead = true;
        }
    }

    public class SerializeField : Attribute { }
    public class SerializeReference : Attribute { }
    public class HideInInspector : Attribute { }
    [AttributeUsage(AttributeTargets.All, AllowMultiple = true)] public class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    public class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    public class MinAttribute : Attribute { public MinAttribute(float v) { } }
    public class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    public class SpaceAttribute : Attribute { public SpaceAttribute(float h = 0f) { } }
    public class TextAreaAttribute : Attribute { public TextAreaAttribute(int a = 0, int b = 0) { } }
    public class CreateAssetMenuAttribute : Attribute { public string menuName, fileName; public int order; }
    // A level copied for a hunt: never in the demo.
    public static class JsonUtility
    {
        public static string ToJson(object value) => throw new NotSupportedException();
        public static T FromJson<T>(string json) => throw new NotSupportedException();
    }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
    public enum BlendMode { SrcAlpha, OneMinusSrcAlpha }
    public enum RenderQueue { Transparent = 3000 }
}

namespace UnityEngine.Pool
{
    public static class ListPool<T>
    {
        public readonly struct Lease : System.IDisposable { public void Dispose() { } }
        public static Lease Get(out System.Collections.Generic.List<T> list) { list = new System.Collections.Generic.List<T>(); return default; }
    }
}
