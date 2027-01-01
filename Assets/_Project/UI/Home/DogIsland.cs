using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

// The home island (Docs/ui-mockups/island.js): its land is a model, and so is each thing that stands on it, for any scene to use
// (Models/Village); DogIsland.bytes says which stands where.
// Layer 28 and a separate camera keep the lobby out of the active battle.
public sealed partial class DogIsland : MonoBehaviour
{
    const int Layer = 28;
    Vector4 _area = new(-64,-64,128,128);
    public int TriangleCount { get; private set; }   // of a Preview
    readonly List<Object> _owned = new();
    Loop _loop;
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
    static Color32 Rgb(BinaryReader r) => new(r.ReadByte(),r.ReadByte(),r.ReadByte(),255);

    readonly struct Pose
    {
        public readonly Vector3 position;
        public readonly Quaternion rotation;
        public Pose(BinaryReader r)
        {
            position = Vec(r);
            const float scale = 1f / 32767;
            rotation = new Quaternion(r.ReadInt16()*scale, r.ReadInt16()*scale,
                r.ReadInt16()*scale, r.ReadInt16()*scale).normalized;
        }
        public void Apply(Transform target) => target.SetLocalPositionAndRotation(position, rotation);
    }

    // What floats, flies and turns, over and over.
    sealed class Loop
    {
        readonly Transform[] targets;
        readonly Pose[] poses;
        readonly float duration;
        readonly int frames;
        int last = -1;
        // lantern: the lighthouse's, which comes after the things.
        public Loop(BinaryReader r, List<Transform> things, Transform lantern)
        {
            duration = r.ReadSingle();
            frames = r.ReadUInt16();
            targets = new Transform[r.ReadUInt16()+1];
            for (int i=0; i<targets.Length-1; i++) targets[i]=things[r.ReadUInt16()];
            targets[^1] = lantern;
            poses = new Pose[frames*targets.Length];
            for (int i=0; i<poses.Length; i++) poses[i]=new Pose(r);
        }
        public void Play(float time)
        {
            int frame = (int)(time % duration / duration * frames) % frames;
            if (frame == last) return;
            last = frame;
            for (int i=0; i<targets.Length; i++) poses[frame*targets.Length+i].Apply(targets[i]);
        }
    }

    // Where the sun's rays fall on the sea: x, z, how wide, their own rhythm (island.js, SeaBeams).
    static readonly Vector4[] Beams =
        { new(24f,-9f,1.2f,.4f), new(34f,9f,.8f,2.9f), new(-33f,-19f,1.1f,1.7f), new(-8f,-25f,.9f,5.5f), new(8f,24f,1.1f,4.1f) };
    DepthSea _sea;

    // The sea has no mesh, only its colours and its depths. It lies at this node's level.
    void Flood(BinaryReader r, Transform node)
    {
        const int Size=256;
        var water=new Color32[3];
        for (int i=0; i<3; i++) water[i]=Rgb(r);
        // In squares, as the land is: broken rock going down as steeply as the shore over it, deeper the further out, and clear enough to look down into (island.js).
        var bed=new DepthSea.Bed { Depths=r.ReadBytes(Size*Size), Size=Size, Area=_area, Water=water,
            Open=5.2f, Relief=2.6f, Sinking=.22f, SinksFrom=32f, Murk=.4f, Blocks=2f };
        _sea=DepthSea.Create(node,0f,bed,Beams);
        Stock(node,bed);
        if (_light) _sea.Sun=_light.SunFrom;
    }

    // Everything here that is there many times over and moves is drawn as one (ModelCrowd).
    static bool Many(string model) => model is "VillageBoat" or "VillageGull";
    static readonly Bounds Around = new(new Vector3(0f,8f,0f),new Vector3(110f,60f,110f));   // the island, its boats and its gulls

    // The blocks lack the face they stand on, so both sides of them cast.
    static void Settle(GameObject model)
    {
        foreach (var piece in model.GetComponentsInChildren<Renderer>(true))
        {
            if (piece.shadowCastingMode!=ShadowCastingMode.Off) piece.shadowCastingMode=ShadowCastingMode.TwoSided;
            piece.lightProbeUsage=LightProbeUsage.Off;
            piece.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }
    }

    // One thing of the island: a place, and the model that stands on it, if any.
    Transform Stand(BinaryReader r, List<Transform> things, ModelCrowd afloat)
    {
        string name=r.ReadString();
        int on=r.ReadInt16();
        var place=Child(on<0 ? transform : things[on],name=="" ? "Place" : name);
        new Pose(r).Apply(place);
        place.localScale=Vector3.one*r.ReadSingle();
        float turn=r.ReadSingle(), size=r.ReadSingle();
        var parts=new string[r.ReadByte()];
        for (int i=0; i<parts.Length; i++) parts[i]=r.ReadString();
        Color paint=Rgb(r);
        if (name=="") return place;
        if (!Many(name))
        {
            var model=FigureModel.Place(name,place);
            model.transform.localRotation=Quaternion.AngleAxis(turn*Mathf.Rad2Deg,Vector3.up)*model.transform.localRotation;
            model.transform.localScale*=size;
            Settle(model);
            return place;
        }
        // The fisher's boat comes and goes, and answers a tap: she is drawn by herself.
        bool own=things.Count==(int)Building.Fishing;
        var crowd=own ? new ModelCrowd() : afloat;
        foreach (var part in AssetService.Get<GameObject>(ModelKey.Of(name)).GetComponentsInChildren<MeshFilter>(true))
            if (parts.Length==0 || System.Array.IndexOf(parts,part.name)>=0) crowd.Add(part,place,paint);
        if (own) Own(crowd.Done(name,place,new Bounds(Vector3.zero,Vector3.one*16f),casts:false).sharedMesh);
        return place;
    }

    // The file holds no shape: which model stands where, the villagers, the motion, the sea and the tap boxes, as
    // dog_island.py (places) writes them. The things begin with the buildings, in the order of Building.
    void ReadScene(TextAsset data, GameObject land)
    {
        using var stream=new MemoryStream(data.bytes);
        using var zip=new GZipStream(stream,CompressionMode.Decompress);
        using var buffer=new BufferedStream(zip,65536);
        using var r=new BinaryReader(buffer);
        if (r.ReadUInt16()!=3) throw new InvalidDataException("Unknown DogIsland bake");
        var ground=FigureModel.Place(land.name,transform);
        Settle(ground);
        foreach (var piece in ground.GetComponentsInChildren<MeshFilter>()) _solid.Add((piece.transform,piece.sharedMesh));

        var water=Child(transform,"Sea");
        water.localPosition=new Vector3(0f,r.ReadSingle(),0f);
        Flood(r,water);

        var afloat=new ModelCrowd();
        var things=new List<Transform>();
        for (int count=r.ReadUInt16(); things.Count<count;) things.Add(Stand(r,things,afloat));
        Own(afloat.Done("Afloat",transform,Around,casts:false).sharedMesh);
        ReadSpots(r,things);
        _berth=things[r.ReadUInt16()];
        TakeScout(things[r.ReadUInt16()]);
        _elder=things[r.ReadUInt16()];
        TakeWheel(Part(things[(int)Building.Wheel],"Up"),Part(things[(int)Building.Wheel],"Footing"));
        ReadFolk(r,things);
        _loop=new Loop(r,things,Part(things[(int)Building.Lighthouse],"Lantern"));
        _loop.Play(0f);
        PoseFolk();
        if (_eye) ShowFisher(null);
    }

    static Transform Part(Transform thing, string name)
    {
        foreach (var t in thing.GetComponentsInChildren<Transform>(true)) if (t.name==name) return t;
        throw new InvalidDataException($"{thing.name} has no {name}");
    }

    // Gallery owns the camera, floor and lighting. Use the same mesh reader and
    // animation playback without attaching the lobby UI or its render texture.
    public static DogIsland Preview(Transform parent, string resource, Vector4 area)
    {
        var data=AssetService.Get<TextAsset>(ModelKey.Of(resource));
        var model=AssetService.Get<GameObject>(ModelKey.Of(resource));
        if (!data || !model)
        {
            Debug.LogError($"[Gallery] Missing island {ModelKey.Of(resource)}, .fbx or .bytes");
            return null;
        }
        var root=Child(parent,resource);
        var preview=root.gameObject.AddComponent<DogIsland>();
        preview._area=area;
        preview.ReadScene(data,model);
        foreach (var piece in root.GetComponentsInChildren<Renderer>())
        {
            var mesh=piece is SkinnedMeshRenderer skin ? skin.sharedMesh : piece.TryGetComponent<MeshFilter>(out var filter) ? filter.sharedMesh : null;
            for (int i=0; mesh && i<mesh.subMeshCount; i++) preview.TriangleCount+=(int)mesh.GetIndexCount(i)/3;
        }
        return preview;
    }

    // Built once and kept, asleep while it is not seen (Rest), through the scenes that come and go: whoever attached it owns it.
    public static DogIsland Attach(VisualElement page)
    {
#if UNITY_EDITOR
        var watch=System.Diagnostics.Stopwatch.StartNew();
#endif
        var data=AssetService.Get<TextAsset>(ModelKey.Of("DogIsland"));
        var model=AssetService.Get<GameObject>(ModelKey.Of("DogIsland"));
        if (!data || !model) return null; // USS artwork remains available when previewing without the bake.
#if UNITY_EDITOR
        long loaded=watch.ElapsedMilliseconds;
#endif
        var root=new GameObject("Dog Island") { layer=Layer };
        root.transform.position=new Vector3(0,-1200,0);
        DontDestroyOnLoad(root);
        var island=root.AddComponent<DogIsland>();
        try
        {
            island.Setup(page);
            island.ReadScene(data,model);
#if UNITY_EDITOR
            Debug.Log($"[DogIsland] files {loaded} ms, put together {watch.ElapsedMilliseconds-loaded} ms, {Time.realtimeSinceStartup:0.0} s after Play");
#endif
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
        set
        {
            _light.Hour=value;
            if(_sea) _sea.Sun=_light.SunFrom;
        }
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

    // Seen from further than this the labels are their icons alone, and the small fish are not there (Swim).
    const float IconsFrom = OpeningZoom * 1.05f;
    // Its people are there only from close by (ShowFolk).
    const float FolkWithin = .5f;
    bool Within(float zoom) => _directed || _focus!=null || _gone<1f || _zoom<=zoom;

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
            _loop.Play(_time);
            if(!_folkAway) PoseFolk();
        }
        Look();
        Swim();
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
        ShowFolk(Within(FolkWithin));
        var rotation=Quaternion.Euler(view.Pitch,view.Yaw,0);
        _eye.transform.SetLocalPositionAndRotation(view.Aim+rotation*Vector3.back*radius,rotation);
        MoveSpots(dt);
        if(_sea) _sea.Clock=_time;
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
