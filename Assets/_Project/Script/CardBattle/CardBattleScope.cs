using UnityEngine;
using VContainer;
using VContainer.Unity;

// Scene scope for the card-battle prototype.
public class CardBattleScope : LifetimeScope
{
    [SerializeField] CameraRig _cameraRig;
    [SerializeField] DayLightConfig _dayLightConfig;
    [SerializeField] CardBattleConfig _config;

    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterComponent(_cameraRig);
        builder.RegisterInstance(_dayLightConfig);
        builder.RegisterInstance(_config);
        builder.RegisterInstance<ITimeOfDay>(new FixedTimeOfDay(_config != null ? _config.hour : 12f));
        builder.Register<CardCollection>(Lifetime.Singleton);
        builder.RegisterEntryPoint<CardBattleMatch>().AsSelf();
    }
}

// A sky that never moves: the match is lit at one hour throughout.
public class FixedTimeOfDay : ITimeOfDay
{
    public FixedTimeOfDay(float hour) => Hour = Mathf.Repeat(hour, 24f);
    public float Hour { get; }
    public float Time01 => Hour / 24f;
    public int Day => 0;
}
