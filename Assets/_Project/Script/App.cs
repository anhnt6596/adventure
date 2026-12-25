using UnityEngine;
using VContainer;
using VContainer.Unity;
using Core;
using Core.UI;
using Core.Save;

public class App : LifetimeScope
{
    private static App _instance;

    [SerializeField] private UISystem _uiSystem;

    protected override void Awake()
    {
        if (_instance != null)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;

        // On a lag spike Time.deltaTime is clamped to this, so a fast body can't jump across water/wall in
        // one frame (tunneling) before collision can correct it. The game briefly slows instead of
        // teleporting through. Keep it below (cellSize / fastest speed) so a step never skips a cell.
        Time.maximumDeltaTime = 0.05f;

        DontDestroyOnLoad(gameObject);
        base.Awake();
    }

    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterInstance(new SaveService());   // default JSON serializer; instance dodges the optional-ctor-param resolve
        builder.Register<SettingsService>(Lifetime.Singleton);
        builder.RegisterEntryPoint<GraphicsQuality>();

        builder.Register<IEventBus, EventBus>(Lifetime.Singleton);
        builder.Register<Core.Tutorial.TutorialService>(Lifetime.Singleton);
        builder.Register<IDependencyInjector, VContainerInjector>(Lifetime.Singleton);
        builder.RegisterComponent(_uiSystem).As<IUISystem>().AsSelf();

        builder.Register<ISceneService, SceneService>(Lifetime.Singleton);

        // App scope, so the beat survives a scene load: what is counting seconds is the game running, not the
        // level that happens to be loaded. AsSelf because subscribers name the concrete service — there is one
        // heartbeat and nothing would ever swap it.
        builder.RegisterEntryPoint<TimeService>().AsSelf();

        builder.RegisterEntryPoint<LoadingFlow>();
    }

    private void Start()
    {
        _uiSystem.Initialize(
            Container.Resolve<IEventBus>(),
            Container.Resolve<IDependencyInjector>());
    }
}
