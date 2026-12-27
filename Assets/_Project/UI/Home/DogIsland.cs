using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

// The same merged batches as island.js. The bake excludes Three's viewer-only Z mirror.
// Layer 28 and a separate camera keep the lobby out of the active battle.
public sealed partial class DogIsland : MonoBehaviour
{
    const int Layer = 28;
    Vector4 _area = new(-64,-64,128,128);
    public int TriangleCount { get; private set; }
    readonly List<Object> _owned = new();
    readonly List<Material> _cloth = new();
    readonly List<Clip> _clips = new();
    Camera _eye;
    RenderTexture _texture;
    VisualElement _page;
    // How far the eye stands: as the lobby opens, the nearest and the furthest.
    const float OpeningZoom = .77f, NearestZoom = .38f, FurthestZoom = OpeningZoom * 1.1f;
    const float OpeningYaw = -.24f * Mathf.Rad2Deg;
    float _yaw = OpeningYaw, _pitch = .53f * Mathf.Rad2Deg, _zoom = OpeningZoom;
    float _time, _nextPose;
    DragGlide _glide;   // of the turn, in degrees
    float _yawWas;
    int _pointer = -1, _second = -1;
    Vector2 _last, _other;

    T Own<T>(T obj) where T : Object { _owned.Add(obj); return obj; }

    static Transform Child(Transform parent, string name)
    {
        var t = new GameObject(name) { layer = parent.gameObject.layer }.transform;
        t.SetParent(parent, false);
        return t;
    }

    static Vector3 Vec(BinaryReader r) => new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    struct Pose
    {
        public Vector3 position;
        public Quaternion rotation;
        public bool visible;
        public Pose(BinaryReader r, bool active)
        {
            visible = active;
            position = Vec(r);
            const float scale = 1f / 32767;
            rotation = new Quaternion(r.ReadInt16()*scale, r.ReadInt16()*scale,
                r.ReadInt16()*scale, r.ReadInt16()*scale).normalized;
        }
        public void Apply(Transform target)
        {
            target.SetLocalPositionAndRotation(position, rotation);
            if (target.gameObject.activeSelf != visible) target.gameObject.SetActive(visible);
        }
    }

    // The two couriers each have their full round trip. Villagers and boats share
    // short loops. Only rigid transforms are sampled, never per-frame vertices.
    sealed class Clip
    {
        readonly Transform[] targets;
        readonly Pose[] poses;
        readonly float duration;
        readonly int frames;
        int last = -1;
        public Clip(BinaryReader r, List<Transform> all)
        {
            duration = r.ReadSingle();
            frames = r.ReadUInt16();
            targets = new Transform[r.ReadUInt16()];
            for (int i=0; i<targets.Length; i++) targets[i]=all[r.ReadUInt16()];
            poses = new Pose[frames*targets.Length];
            for (int i=0; i<poses.Length; i++) poses[i]=new Pose(r,r.ReadBoolean());
        }
        public void Play(float time)
        {
            int frame = (int)(time % duration / duration * frames) % frames;
            if (frame == last) return;
            last = frame;
            for (int i=0; i<targets.Length; i++) poses[frame*targets.Length+i].Apply(targets[i]);
        }
    }

    Material MaterialFor(BinaryReader r, int kind, bool receive)
    {
        if (kind == 2 || kind == 5)
        {
            var water = Own(new Material(AssetService.Get<Material>("Look/Water")));
            if (kind == 5)
                foreach (string property in new[] { "_Shallow", "_Mid", "_Deep" })
                    water.SetColor(property,new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255));
            var depth = Own(new Texture2D(256,256,TextureFormat.R8,false,true) {wrapMode=TextureWrapMode.Clamp});
            depth.LoadRawTextureData(r.ReadBytes(256*256));
            depth.Apply(false,true);
            water.SetTexture("_DepthTex",depth);
            water.SetVector("_Area",_area);
            if (_eye) { water.SetFloat("_Far",1); _sea=water; }
            return water;
        }
        if (kind == 3)
        {
            var beam = Own(new Material(AssetService.Get<Material>("Look/Ground")));
            beam.SetColor("_BaseColor",new Color(1,.82f,.36f,.12f));
            return beam;
        }
        if (kind == 6) return AssetService.Get<Material>("Look/Stream");
        string suffix = receive ? "" : "NoShadows";
        if (kind != 4) return AssetService.Get<Material>("Look/Figure"+suffix);
        int index = r.ReadByte();
        if (index>0) return _cloth[index-1];
        int w=r.ReadUInt16(), h=r.ReadUInt16();
        var tex=Own(new Texture2D(w,h,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp});
        tex.SetPixelData(r.ReadBytes(w*h*4),0);   // the full-size picture only; Apply makes the smaller ones
        tex.Apply(true,true);
        var cloth=Own(new Material(AssetService.Get<Material>("Look/Cloth"+suffix)));
        cloth.SetTexture("_BaseMap",tex);
        _cloth.Add(cloth);
        return cloth;
    }

    void ReadMesh(BinaryReader r, Transform node, List<Transform> all, int kind)
    {
        bool cast=r.ReadBoolean(), receive=r.ReadBoolean();
        var material=MaterialFor(r,kind,receive);
        int joints=r.ReadUInt16();
        var bones=new Transform[joints];
        var bind=new Matrix4x4[joints];
        for (int i=0; i<joints; i++)
        {
            bones[i]=Child(node,"Joint");
            for (int j=0; j<16; j++) bind[i][j]=r.ReadSingle();
            bones[i].localScale=Vec(r);
            all.Add(bones[i]);
        }
        int count=r.ReadUInt16();
        var positions=new Vector3[count];
        var normals=new Vector3[count];
        var colors=kind==1 || kind==6 ? new Color32[count] : null;
        var uv=kind==4 ? new Vector2[count] : null;
        bool repeat=false;
        var weights=joints>0 ? new BoneWeight[count] : null;
        for (int i=0; i<count; i++)
        {
            positions[i]=Vec(r);
            normals[i]=Vec(r);
            if (colors != null) colors[i]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),255);
            if (uv != null)
            {
                uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                repeat |= uv[i].x < 0 || uv[i].x > 1 || uv[i].y < 0 || uv[i].y > 1;
            }
            if (weights != null) weights[i]=new BoneWeight{boneIndex0=r.ReadUInt16(),weight0=1};
        }
        var indices=new int[r.ReadUInt16()*3];
        for (int i=0; i<indices.Length; i++) indices[i]=r.ReadUInt16();
        var mesh=Own(new Mesh {name=gameObject.name,vertices=positions,normals=normals,triangles=indices});
        if (colors != null) mesh.colors32=colors;
        if (uv != null)
        {
            mesh.uv=uv;
            // Courtyard brick UVs repeat across many tiles. Atlases stay clamped.
            if (repeat) material.GetTexture("_BaseMap").wrapMode=TextureWrapMode.Repeat;
        }
        if (_eye && joints==0 && node.parent==all[0] && (kind==1 || kind==4 || kind==6)) _solid.Add((node,positions,indices));
        Renderer renderer;
        if (weights != null)
        {
            mesh.bindposes=bind;
            mesh.boneWeights=weights;
            var skin=node.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.quality=SkinQuality.Bone1;
            skin.rootBone=node;
            skin.bones=bones;
            skin.sharedMesh=mesh;
            var bounds=mesh.bounds;
            bounds.Expand(4f);
            skin.localBounds=bounds;
            renderer=skin;
        }
        else
        {
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=node.gameObject.AddComponent<MeshRenderer>();
            FlatMesh.Weld(mesh);
            mesh.UploadMeshData(true);
        }
        renderer.sharedMaterial=material;
        renderer.shadowCastingMode=cast ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
        renderer.receiveShadows=receive;
        renderer.lightProbeUsage=LightProbeUsage.Off;
        renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }

    void ReadScene(TextAsset data)
    {
        using var stream=new MemoryStream(data.bytes);
        using var zip=new GZipStream(stream,CompressionMode.Decompress);
        using var buffer=new BufferedStream(zip,65536);
        using var r=new BinaryReader(buffer);
        if (r.ReadUInt16()!=1) throw new InvalidDataException("Unknown DogIsland bake");
        int count=r.ReadUInt16();
        var all=new List<Transform>(count);
        for(int i=0;i<count;i++) all.Add(null);
        for(int i=0;i<count;i++)
        {
            int parent=r.ReadUInt16()-1;
            var node=all[i]=Child(parent<0 ? transform : all[parent],"Island "+i);
            new Pose(r,true).Apply(node);
            node.localScale=Vec(r);
            int kind=r.ReadByte();
            if(kind!=0) ReadMesh(r,node,all,kind);
        }
        TriangleCount=r.ReadUInt16();
        int clips=r.ReadUInt16();
        for(int i=0;i<clips;i++) _clips.Add(new Clip(r,all));
        foreach(var clip in _clips) clip.Play(0);
        if(_eye) { ReadSpots(r,all); ShowFisher(null); _berth=all[r.ReadUInt16()]; ReadScout(r,all); _elder=all[r.ReadUInt16()]; ReadWheel(r,all); }
    }

    // Gallery owns the camera, floor and lighting. Use the same mesh reader and
    // animation playback without attaching the lobby UI or its render texture.
    public static DogIsland Preview(Transform parent, string resource, Vector4 area)
    {
        var data=AssetService.Get<TextAsset>(ModelKey.Of(resource));
        if (!data)
        {
            Debug.LogError($"[Gallery] Missing island bake {ModelKey.Of(resource)}.bytes");
            return null;
        }
        var root=Child(parent,resource);
        var preview=root.gameObject.AddComponent<DogIsland>();
        preview._area=area;
        preview.ReadScene(data);
        return preview;
    }

    // Built once and kept, asleep while it is not seen (Rest), through the scenes that come and go: whoever attached it owns it.
    public static DogIsland Attach(VisualElement page)
    {
        var data=AssetService.Get<TextAsset>(ModelKey.Of("DogIsland"));
        if (!data) return null; // USS artwork remains available when previewing without the bake.
        var root=new GameObject("Dog Island") { layer=Layer };
        root.transform.position=new Vector3(0,-1200,0);
        DontDestroyOnLoad(root);
        var island=root.AddComponent<DogIsland>();
        try
        {
            island.Setup(page);
            island.ReadScene(data);
            return island;
        }
        catch(System.Exception error)
        {
            Debug.LogException(error);
            Destroy(root);
            return null;
        }
    }

    DogIslandLight _light;

    // The hour its light is of (Resources/DayLights/DayLightIsland).
    public const float LobbyHour=12f;
    public float Hour
    {
        get => _light.Hour;
        set => _light.Hour=value;
    }

    void Setup(VisualElement page)
    {
        _page=page;
        _eye=Child(transform,"Lobby camera").gameObject.AddComponent<Camera>();
        _eye.enabled=false;
        _eye.cullingMask=1<<Layer;
        _eye.nearClipPlane=.85f;
        _eye.allowHDR=false;
        _light=_eye.gameObject.AddComponent<DogIslandLight>();
        Hour=LobbyHour;
        page.RegisterCallback<PointerDownEvent>(Down);
        page.RegisterCallback<PointerMoveEvent>(Move);
        page.RegisterCallback<PointerUpEvent>(Up);
        page.RegisterCallback<PointerCancelEvent>(Cancel);
        page.RegisterCallback<PointerCaptureOutEvent>(Lost);
        page.RegisterCallback<WheelEvent>(Wheel);
        page.RegisterCallback<DetachFromPanelEvent>(Detach);
    }

    void Down(PointerDownEvent e)
    {
        if (_directed || e.target!=_page || e.button!=0 || _second>=0) return;
        if (_pointer<0)
        {
            _last=e.position;
            _pointer=e.pointerId;
            _pressAt=e.localPosition;
            _press=SpotAt(_pressAt);
            _held=0;
        }
        else if (e.pointerType==UnityEngine.UIElements.PointerType.touch && e.pointerId!=_pointer)
        {
            _other=e.position;
            _second=e.pointerId;
            _press=null; // a pinch is never a tap
        }
        else return;
        _page.CapturePointer(e.pointerId);
    }

    void Move(PointerMoveEvent e)
    {
        if(_second>=0)
        {
            float before=Vector2.Distance(_last,_other);
            if(e.pointerId==_pointer) _last=e.position;
            else if(e.pointerId==_second) _other=e.position;
            else return;
            float after=Vector2.Distance(_last,_other);
            if(before>4 && after>4) Zoom(before/after);
            return;
        }
        if(e.pointerId!=_pointer) return;
        if(_press!=null || _focus!=null)
        {
            if(Vector2.Distance(e.localPosition,_pressAt)<=DragSlop) return;
            _press=null;
            Unfocus();
        }
        // Round the island only: its tilt is fixed.
        _yaw+=(e.position.x-_last.x)*TurnPerUnit;
        _last=e.position;
    }

    // How far a drag across the whole page turns the island, in degrees, seen from the nearest and from the furthest.
    const float NearTurn=120f, FarTurn=180f;
    const float MostRunOn=8f;   // degrees: a flick goes on a little, it does not send the island spinning
    float TurnPerUnit => Mathf.Lerp(NearTurn,FarTurn,Mathf.InverseLerp(NearestZoom,FurthestZoom,_zoom))/_page.layout.width;

    void Wheel(WheelEvent e)
    {
        if(_directed || e.target!=_page) return;
        Zoom(Mathf.Exp(e.delta.y*.042f));
        e.StopPropagation();
    }

    // Seen from further than this the labels are their icons alone.
    const float IconsFrom = OpeningZoom * 1.05f;

    void Zoom(float by)
    {
        if(_focus!=null)
        {
            if(by>1) Unfocus();
            return;
        }
        _zoom=Mathf.Clamp(_zoom*by,NearestZoom,FurthestZoom);
        _page.EnableInClassList("lobby-island--far",_zoom>IconsFrom);
    }

    // Held, the turn is measured; let go, it runs on.
    void Coast(float dt)
    {
        if(_directed || _second>=0) _glide.Stop();
        else if(_pointer>=0) _glide.Drag(new Vector3(_yaw-_yawWas,0,0),Time.unscaledDeltaTime,MostRunOn);
        else _yaw+=_glide.Step(dt).x;
        _yawWas=_yaw;
    }

    void Up(PointerUpEvent e)
    {
        var tapped=e.pointerId==_pointer ? _press : null;
        Release(e.pointerId);
        if(tapped!=null) Tap(tapped,e.localPosition);
    }
    void Cancel(PointerCancelEvent e) => Release(e.pointerId);
    void Lost(PointerCaptureOutEvent e) => Release(e.pointerId);
    void Release(int id)
    {
        if(id<0 || (id!=_pointer && id!=_second)) return;
        if(id==_pointer)
        {
            _pointer=_second;
            _press=null;
            _last=_other;
        }
        _second=-1;
        if(_page.HasPointerCapture(id)) _page.ReleasePointer(id);
    }

    void Update()
    {
        _time+=Time.unscaledDeltaTime;
        if(_time>=_nextPose)
        {
            _nextPose=_time+.04f;
            foreach(var clip in _clips) clip.Play(_time);
        }
        Look();
    }

    // Sets the camera and its picture for this frame. Called by itself when the island has just been woken: without it the page
    // over it is gone a frame before there is a picture, as the camera has none until the next Update.
    public void Look()
    {
        if(_page==null || _page.panel==null || _page.layout.width<=0 || _page.layout.height<=0) return;
        float aspect=_page.layout.width/_page.layout.height;
        if(!float.IsFinite(aspect)) return;
        int width=Mathf.Clamp(Screen.width,320,1600);
        int height=Mathf.Clamp(Mathf.RoundToInt(width/aspect),180,1200);
        width=Mathf.Clamp(Mathf.RoundToInt(height*aspect),1,1600);
        if(!_texture || _texture.width!=width || _texture.height!=height || _texture.antiAliasing!=GraphicsQuality.Samples)
        {
            ReleaseTexture();
            _texture=new RenderTexture(width,height,24){name="Dog Island",antiAliasing=GraphicsQuality.Samples};
            _texture.Create();
            _eye.targetTexture=_texture;
            _page.style.backgroundImage=Background.FromRenderTexture(_texture);
            _eye.enabled=true;
        }
        _eye.aspect=aspect;
        float dt=Mathf.Min(Time.unscaledDeltaTime,.06f);
        Hold(dt);
        Coast(dt);
        var view=_directed ? _shot : Seen(dt);
        float radius=view.Far;
        _eye.fieldOfView=view.Lens;
        _eye.farClipPlane=radius+(_directed ? 640 : 360);   // a scene sees its clouds
        _light.Distance=radius;
        var rotation=Quaternion.Euler(view.Pitch,view.Yaw,0);
        _eye.transform.SetLocalPositionAndRotation(view.Aim+rotation*Vector3.back*radius,rotation);
        MoveSpots(dt);
        Wash(dt);
        TurnClouds(dt);
        PlaceTags();
    }

    void ReleaseTexture()
    {
        if(!_texture) return;
        if(_eye) { _eye.enabled=false; _eye.targetTexture=null; }
        _page.style.backgroundImage=StyleKeyword.Null;
        _texture.Release();
        Destroy(_texture);
        _texture=null;
    }

    void OnDisable()
    {
        Release(_second);
        Release(_pointer);
        ForgetFocus();
        ReleaseTexture();
    }

    void Detach(DetachFromPanelEvent e)
    {
        if(e.target==_page) Rest();
    }

    // Away from the lobby: neither drawn nor moved, and next seen as it first was. What a scene has changed on it is not undone:
    // that island goes, and the next is built anew.
    public void Rest()
    {
        if(_staged) { Close(); return; }
        gameObject.SetActive(false);
        _yaw=_yawWas=OpeningYaw;
        _glide.Stop();
        _zoom=OpeningZoom;
        _page.RemoveFromClassList("lobby-island--far");
    }

    void Close()
    {
        gameObject.SetActive(false);
        Unbind();
        Destroy(gameObject);
    }

    void Unbind()
    {
        if(_page==null) return;
        _page.UnregisterCallback<PointerDownEvent>(Down);
        _page.UnregisterCallback<PointerMoveEvent>(Move);
        _page.UnregisterCallback<PointerUpEvent>(Up);
        _page.UnregisterCallback<PointerCancelEvent>(Cancel);
        _page.UnregisterCallback<PointerCaptureOutEvent>(Lost);
        _page.UnregisterCallback<WheelEvent>(Wheel);
        _page.UnregisterCallback<DetachFromPanelEvent>(Detach);
        _page=null;
    }

    void OnDestroy()
    {
        Unbind();
        foreach(var item in _owned) if(item) Destroy(item);
    }
}
