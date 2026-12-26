using UnityEngine;
using UnityEngine.Rendering;

// Rain or snow over a battle: one mesh of quads that Game/Falling lets fall, round the ground the camera looks at.
[DefaultExecutionOrder(200)]   // after whatever moves the camera
public sealed class Downfall : MonoBehaviour
{
    const int Streaks = 1100, Flakes = 1300;
    const float Reach = 45f;   // how far off the ground looked at may lie, when the camera looks along it
    static readonly int At = Shader.PropertyToID("_At"), Tint = Shader.PropertyToID("_Color"), Flake = Shader.PropertyToID("_Flake");

    Transform _view;
    Mesh _mesh;
    Material _look;

    public static void Open(Transform parent, Camera cam, BattleLights.Look light)
    {
        if (light.rain > 0f) Of(false, light.rain);
        if (light.snow > 0f) Of(true, light.snow);

        void Of(bool snow, float share)
        {
            var piece = new GameObject(snow ? "Snow" : "Rain") { layer = BattleVisual.Layer };
            piece.transform.SetParent(parent, false);
            piece.AddComponent<Downfall>().Build(cam.transform, snow, Mathf.CeilToInt((snow ? Flakes : Streaks) * share), Color.Lerp(light.sky, Color.white, .45f));
        }
    }

    void Build(Transform view, bool snow, int many, Color colour)
    {
        _view = view;
        var dice = new System.Random(7);
        float Roll() => (float)dice.NextDouble();
        var places = new Vector3[many * 4];
        var corners = new Vector3[many * 4];
        var triangles = new int[many * 6];
        for (int i = 0, v = 0, k = 0; i < many; i++, v += 4)
        {
            var place = new Vector3(Roll(), Roll(), Roll());
            float pace = .8f + .4f * Roll();
            for (int c = 0; c < 4; c++)
            {
                places[v + c] = place;
                corners[v + c] = new Vector3(c % 2 * 2 - 1, c / 2 * 2 - 1, pace);
            }
            foreach (int c in new[] { 0, 2, 1, 1, 2, 3 }) triangles[k++] = v + c;
        }
        _mesh = new Mesh { name = name, vertices = places };
        _mesh.SetUVs(0, corners);
        _mesh.triangles = triangles;
        _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000f);   // the shader moves it: always drawn
        _mesh.UploadMeshData(true);

        colour.a = snow ? .9f : .34f;
        _look = new Material(AssetService.Get<Material>("Look/Falling"));
        _look.SetColor(Tint, colour);
        _look.SetFloat(Flake, snow ? 1f : 0f);
        gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
        var renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = _look;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    void LateUpdate()
    {
        if (_view == null) return;
        Vector3 eye = _view.position, way = _view.forward;
        float far = way.y < 0f ? Mathf.Min(Reach, -eye.y / way.y) : Reach;
        Vector3 at = eye + way * Mathf.Max(0f, far);
        at.y = 0f;
        _look.SetVector(At, at);
    }

    void OnDestroy()
    {
        Destroy(_mesh);
        Destroy(_look);
    }
}
