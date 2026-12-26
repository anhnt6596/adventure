using System;
using System.Threading;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;
using Object = UnityEngine.Object;

// The game's first minutes (Docs/design/FTUE.md): out of the clouds to the ship at sea, shot at from the cats' island,
// and the choice of the first admiral, on OceanStage. Nobody speaks while the camera is on its way: a move is seen
// through first, and starts only after the last line is read.
public static class OpeningSequence
{
    public const string Id = "opening";
    const float FadeTime = .6f;
    const int ZoomTime = 300;      // ms, as the popups' own zoom
    const float CardGap = 25f, TailTip = 21f;
    public static readonly string[] Starters = { "Chief", "Bang", "Frost" };   // the admirals to choose from, by name

    public static async UniTask Run(VisualElement root, BattleCamera rig, CardCollection cards, SettingsService settings,
        string island, CancellationToken token)
    {
        var camera = rig.View;
        var overlay = new VisualElement();
        overlay.AddToClassList("kit");
        overlay.StretchToParentSize();
        overlay.styleSheets.Add(Kit.Style("Dialogue"));
        root.Add(overlay);
        await AssetService.Preload<GameObject>("Stages/OceanStage");
        token.ThrowIfCancellationRequested();
        var stage = Object.Instantiate(AssetService.Get<GameObject>("Stages/OceanStage")).GetComponent<OceanStage>();
        bool wasEnabled = rig.enabled;
        var (fov, near, far) = (camera.fieldOfView, camera.nearClipPlane, camera.farClipPlane);
        var original = new Pose(camera.transform.position, camera.transform.rotation);
        rig.enabled = false;
        try
        {
            camera.nearClipPlane = 0.05f;
            stage.Open(camera, Starters, island);
            await Reveal(overlay, stage, token);
            if (!settings.LanguageChosen)
            {
                await PickLanguage(overlay, token);
                settings.LanguageChosen = true;
            }

            using var box = new DialogueBox(overlay, skippable: true);
            using (var both = CancellationTokenSource.CreateLinkedTokenSource(token, box.Skipped))
            {
                try
                {
                    await UnderFire(stage, box, both.Token);
                }
                catch (OperationCanceledException) when (box.Skipped.IsCancellationRequested && !token.IsCancellationRequested)
                {
                    stage.SkipShots();
                }
            }
            box.Quiet();
            box.OfferSkip(false);
            await ChooseAdmiral(overlay, stage, box, cards, token);

            // Dark; the light comes back on the landing of the first battle.
            var dark = Sheet(overlay, Color.black);
            await stage.During(FadeTime, k => dark.style.opacity = k * k, token);
        }
        finally
        {
            overlay.RemoveFromHierarchy();
            if (stage != null)
            {
                stage.gameObject.SetActive(false);
                Object.Destroy(stage.gameObject);
            }
            if (camera != null)
            {
                (camera.fieldOfView, camera.nearClipPlane, camera.farClipPlane) = (fov, near, far);
                camera.transform.SetPositionAndRotation(original.position, original.rotation);
            }
            if (rig != null) rig.enabled = wasEnabled;
        }
    }

    // ---------- the ship at sea, and the shot ----------

    static async UniTask Reveal(VisualElement root, OceanStage stage, CancellationToken token)
    {
        var veil = Sheet(root, Color.white);
        await UniTask.Yield(PlayerLoopTiming.Update, token);
        await stage.Descend(k => veil.style.opacity = Mathf.Clamp01(1f - k * 9f), token);
        veil.RemoveFromHierarchy();
    }

    static async UniTask UnderFire(OceanStage stage, DialogueBox box, CancellationToken token)
    {
        Speaker navigator = Speaker.Navigator, helmsman = Speaker.Helmsman;
        var gunner = new Speaker(CardPortrait.Of("CatGunner", OceanStage.BuildKitten, -24f, 2.3f, 1.25f), "speaker.gunner", right: true);

        await stage.Later(1f, token);   // a breath of open sea before anyone speaks
        await box.Say(navigator, "opening.weather", token);
        await box.Say(navigator, "opening.safe", token);

        box.Quiet();
        stage.Sight();
        // Seen from the last stretch of its flight, so that it lands almost at once.
        const float flown = .7f;
        stage.Fire(-5.2f, -4.6f, flown);
        await stage.Later(OceanStage.Flight * (1f - flown), token);
        stage.StopSailing();
        stage.Act(OceanStage.Mood.Startled);
        await stage.Later(1.15f, token);
        await box.Say(navigator, "opening.correction", token);

        box.Quiet();
        stage.Act(OceanStage.Mood.Point);
        await stage.Travel(OceanStage.Lookout, 1.9f, token, OceanStage.OverShoulder);
        stage.Fire(-14f, -23f);
        await stage.Later(.35f, token);
        await box.Say(navigator, "opening.flag", token);
        await box.Say(helmsman, "opening.escape", token);

        box.Quiet();
        await stage.Travel(OceanStage.Cannon, 1.9f, token);
        stage.Fire(-20f, -25f);
        await stage.Later(1f, token);
        stage.Upset();
        await box.Say(gunner, "opening.empty", token);

        box.Quiet();
        stage.Act(OceanStage.Mood.Salute);
        await stage.Travel(OceanStage.Orders, 0f, token);
        await stage.Later(.3f, token);
        await box.Say(navigator, "opening.orders", token);
    }

    // ---------- the language ----------

    static async UniTask PickLanguage(VisualElement root, CancellationToken token)
    {
        var panel = new VisualElement();
        panel.AddToClassList("opening-panel");
        var retry = new Label("Try again  /  Thử lại");
        retry.AddToClassList("opening-retry");
        retry.style.display = DisplayStyle.None;
        panel.Add(retry);
        var row = new VisualElement();
        row.AddToClassList("opening-row");
        panel.Add(row);
        string code = null;
        ActionButton(row, "English", () => code = "en", "opening-language");
        ActionButton(row, "Tiếng Việt", () => code = "vi", "opening-language");
        root.Add(panel);
        ZoomIn(panel);
        while (true)
        {
            await UniTask.WaitUntil(() => code != null, cancellationToken: token);
            panel.SetEnabled(false);
            L.SetLanguage(code);
            var table = LocalizationSettings.StringDatabase.GetTableAsync(L.DefaultTable);
            await UniTask.WaitUntil(() => table.IsDone, cancellationToken: token);
            if (table.Result != null && table.Result.LocaleIdentifier.Code == code) break;
            retry.style.display = DisplayStyle.Flex;
            code = null;
            panel.SetEnabled(true);
        }
        panel.RemoveFromHierarchy();
    }

    // ---------- the admiral ----------

    static async UniTask ChooseAdmiral(VisualElement root, OceanStage stage, DialogueBox box, CardCollection cards, CancellationToken token)
    {
        stage.Act(OceanStage.Mood.Salute);
        BringSoon(stage, token).Forget();
        await stage.Travel(OceanStage.Choice, .9f, token);
        int chosen = await Pick(root, stage, token);
        string id = AdmiralFigure.CardOf(Starters[chosen]);
        cards.ChooseFirstAdmiral(id);
        stage.LeaveAlone();
        await stage.Travel(OceanStage.Reply, .8f, token);
        string key = "opening." + Starters[chosen].ToLowerInvariant();
        await box.Say(Speaker.Admiral(id), key + ".reply", token, skippable: false);
        box.Quiet();
    }

    static async UniTaskVoid BringSoon(OceanStage stage, CancellationToken token)
    {
        await stage.Later(.6f, token);
        stage.BringAdmirals();
    }

    // The three to turn between, by arrow or by tapping one; Choose, then Confirm or Change.
    static async UniTask<int> Pick(VisualElement root, OceanStage stage, CancellationToken token)
    {
        var screen = new VisualElement();
        screen.StretchToParentSize();
        root.Add(screen);
        var heading = new Label(L.Text("opening.title")) { pickingMode = PickingMode.Ignore };
        heading.AddToClassList("opening-heading");
        screen.Add(heading);
        ZoomIn(heading);

        var card = new VisualElement { pickingMode = PickingMode.Ignore };
        card.AddToClassList("opening-card");
        card.AddToClassList("opening-card--away");
        card.RegisterCallback<GeometryChangedEvent>(e =>
            card.style.transformOrigin = new TransformOrigin(e.newRect.width / 2f, e.newRect.height + TailTip));
        var tail = new VisualElement { pickingMode = PickingMode.Ignore };
        tail.AddToClassList("opening-card__tail");
        card.Add(tail);
        var name = new Label { pickingMode = PickingMode.Ignore };
        name.AddToClassList("opening-card__name");
        card.Add(name);
        var hint = new Label { pickingMode = PickingMode.Ignore };
        hint.AddToClassList("body-text");
        hint.AddToClassList("opening-card__hint");
        card.Add(hint);
        screen.Add(card);

        var row = new VisualElement { pickingMode = PickingMode.Ignore };
        row.AddToClassList("opening-buttons");
        screen.Add(row);
        bool sure = false, done = false;
        Button back = null, change = null, choose = null, on = null;
        // An arrow brings round the one on its own side; the next in order stands on the left.
        back = ActionButton(row, "‹", () => Turn(1), "opening-button", "opening-button--turn");
        change = ActionButton(row, L.Text("opening.change"), () => { sure = false; Show(); }, "opening-button");
        choose = ActionButton(row, "", () =>
        {
            if (!stage.Settled) return;
            if (sure) done = true;
            sure = true;
            Show();
        }, "opening-button", "opening-button--main");
        on = ActionButton(row, "›", () => Turn(-1), "opening-button", "opening-button--turn");
        screen.RegisterCallback<ClickEvent>(click =>
        {
            if (click.target == screen) Turn(stage.StepsTo(screen, screen.WorldToLocal(click.position)));
        });

        void Turn(int steps)
        {
            if (steps == 0 || sure) return;
            stage.Turn(steps);
            Show();
        }

        void Show()
        {
            string key = "opening." + Starters[stage.Front].ToLowerInvariant();
            name.text = L.Text(key + ".name");
            hint.text = L.Text(key + ".hint");
            choose.text = L.Text(sure ? "opening.confirm" : "opening.choose");
            choose.EnableInClassList("opening-button--sure", sure);
            change.style.display = sure ? DisplayStyle.Flex : DisplayStyle.None;
            back.style.display = on.style.display = sure ? DisplayStyle.None : DisplayStyle.Flex;
        }

        Show();
        try
        {
            while (!done)
            {
                // The card floats over the head of the one in front.
                await UniTask.Yield(PlayerLoopTiming.PostLateUpdate, token);
                var at = stage.OverFront(screen);
                card.style.left = at.x;
                card.style.top = at.y - CardGap;
                card.EnableInClassList("opening-card--away", !stage.Settled);
            }
        }
        finally
        {
            screen.RemoveFromHierarchy();
        }
        return stage.Front;
    }

    // ---------- pieces ----------

    static Button ActionButton(VisualElement parent, string text, Action click, params string[] classes)
    {
        var button = new Button(click) { text = text };
        button.AddToClassList("dialogue-action");
        foreach (var name in classes) button.AddToClassList(name);
        parent.Add(button);
        return button;
    }

    static VisualElement Sheet(VisualElement root, Color color)
    {
        var sheet = new VisualElement { pickingMode = PickingMode.Ignore };
        sheet.StretchToParentSize();
        sheet.style.backgroundColor = color;
        root.Add(sheet);
        return sheet;
    }

    static void ZoomIn(VisualElement element)
    {
        element.style.scale = new Scale(Vector3.zero);
        element.experimental.animation.Start(0f, 1f, ZoomTime, (e, v) => e.style.scale = new Scale(new Vector3(v, v, 1f))).Ease(Easing.OutBack);
    }
}
