using System;
using System.Threading;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

public static class OpeningSequence
{
    public const string Id = "opening";
    const string LanguageChosen = "opening-language-chosen";
    static readonly string[] Models = { "Chief", "Bang", "Frost" };
    static readonly string[] Cards = { "admiral", "admiralBang", "admiralFrost" };

    public static string ModelFor(string id)
    {
        int index = Array.IndexOf(Cards, id);
        return index < 0 ? null : Models[index];
    }

    public static async UniTask Run(VisualElement root, CameraRig rig, CardCollection cards, CancellationToken token)
    {
        var camera = rig.GetComponent<Camera>();
        var stage = Object.Instantiate(Resources.Load<GameObject>("OceanStage")).GetComponent<OceanStage>();
        var overlay = new VisualElement();
        overlay.AddToClassList("kit");
        overlay.StretchToParentSize();
        overlay.styleSheets.Add(Resources.Load<StyleSheet>("Dialogue"));
        root.Add(overlay);
        bool wasEnabled = rig.enabled;
        float oldFov = camera.fieldOfView;
        float oldNear = camera.nearClipPlane;
        var original = new Pose(camera.transform.position, camera.transform.rotation);
        rig.enabled = false;
        try
        {
            camera.nearClipPlane = 0.05f;
            stage.Open(camera);
            if (PlayerPrefs.HasKey(LanguageChosen))
                await Reveal(overlay, stage, token);
            else
                await UniTask.WhenAll(Reveal(overlay, stage, token), PickLanguage(overlay, token));

            await DialogueService.PlayWithCue(overlay, token,
                key => key == "opening.correction" ? stage.CannonSplash(overlay, token) : UniTask.CompletedTask,
                (TroopFigure.AnnouncerDog, "speaker.radio", false, "opening.weather"),
                (TroopFigure.AnnouncerDog, "speaker.radio", false, "opening.safe"),
                (TroopFigure.AnnouncerDog, "speaker.radio", false, "opening.correction"),
                (TroopFigure.GuardDog, "speaker.deckhand", true, "opening.flag"),
                (TroopFigure.AnnouncerDog, "speaker.radio", false, "opening.escape"),
                (TroopFigure.GuardDog, "speaker.deckhand", true, "opening.orders"));

            stage.Arrange(Models);
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < 1.25f)
            {
                stage.FocusDeck((Time.unscaledTime - start) / 1.25f);
                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }
            stage.FocusDeck(1f);
            await PickAdmiral(overlay, stage, cards, token);
            var fade = new VisualElement();
            fade.StretchToParentSize();
            fade.style.backgroundColor = Color.white;
            overlay.Add(fade);
            start = Time.unscaledTime;
            while (Time.unscaledTime - start < 0.35f)
            {
                fade.style.opacity = (Time.unscaledTime - start) / 0.35f;
                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }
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
                camera.nearClipPlane = oldNear;
                camera.fieldOfView = oldFov;
                camera.transform.SetPositionAndRotation(original.position, original.rotation);
            }
            if (rig != null) rig.enabled = wasEnabled;
        }
    }

    static async UniTask Reveal(VisualElement root, OceanStage stage, CancellationToken token)
    {
        const int size = 96;
        var mist = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                float horizontal = column / (size - 1f);
                float vertical = row / (size - 1f);
                float radius = new Vector2(horizontal - 0.5f, vertical - 0.5f).magnitude;
                float noise = Mathf.PerlinNoise(horizontal * 6f, vertical * 5f);
                float alpha = Mathf.SmoothStep(0f, 1f, (0.42f + noise * 0.08f - radius) * 6f);
                mist.SetPixel(column, row, new Color(0.88f + noise * 0.12f, 0.95f + noise * 0.05f, 1f, alpha));
            }
        }
        mist.Apply(false, true);
        var veil = new VisualElement { pickingMode = PickingMode.Ignore };
        veil.StretchToParentSize();
        veil.style.backgroundColor = Color.white;
        root.Add(veil);
        var clouds = new Image[6];
        for (int index = 0; index < clouds.Length; index++)
        {
            var cloud = new Image { image = mist, scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
            cloud.style.position = Position.Absolute;
            cloud.style.width = Length.Percent(116);
            cloud.style.height = Length.Percent(136);
            cloud.style.top = Length.Percent(-54 + index / 2 * 36);
            veil.Add(cloud);
            clouds[index] = cloud;
        }
        try
        {
            float start = Time.unscaledTime;
            while (Time.unscaledTime - start < 3.4f)
            {
                float progress = (Time.unscaledTime - start) / 3.4f;
                stage.Approach(progress);
                veil.style.backgroundColor = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - progress * 3f));
                for (int index = 0; index < clouds.Length; index++)
                {
                    float drift = Mathf.SmoothStep(0f, 1f, progress * (1.4f - index / 2 * 0.2f));
                    float side = index % 2 == 0 ? -1f : 1f;
                    clouds[index].style.left = Length.Percent(-8f + side * (15f + drift * 92f));
                    clouds[index].style.opacity = 1f - drift;
                }
                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }
            stage.Approach(1f);
        }
        finally
        {
            veil.RemoveFromHierarchy();
            Object.Destroy(mist);
        }
    }

    static Button ActionButton(VisualElement parent, string text, Action click)
    {
        var button = new Button(click) { text = text };
        button.AddToClassList("dialogue-action");
        parent.Add(button);
        return button;
    }

    static VisualElement Panel(VisualElement root, string heading)
    {
        var panel = new VisualElement();
        panel.AddToClassList("opening-panel");
        var title = new Label(heading);
        title.AddToClassList("opening-title");
        panel.Add(title);
        root.Add(panel);
        return panel;
    }

    static async UniTask PickLanguage(VisualElement root, CancellationToken token)
    {
        await UniTask.Delay(1850, ignoreTimeScale: true, cancellationToken: token);
        var panel = Panel(root, "Language  /  Ngôn ngữ");
        var row = new VisualElement();
        row.AddToClassList("opening-row");
        panel.Add(row);
        string code = null;
        ActionButton(row, "English", () => code = "en");
        ActionButton(row, "Tiếng Việt", () => code = "vi");
        while (true)
        {
            await UniTask.WaitUntil(() => code != null, cancellationToken: token);
            panel.SetEnabled(false);
            L.SetLanguage(code);
            var table = LocalizationSettings.StringDatabase.GetTableAsync(L.DefaultTable);
            await UniTask.WaitUntil(() => table.IsDone, cancellationToken: token);
            if (table.Result != null && table.Result.LocaleIdentifier.Code == code) break;
            panel.Q<Label>().text = "Try again  /  Thử lại";
            code = null;
            panel.SetEnabled(true);
        }
        PlayerPrefs.SetInt(LanguageChosen, 1);
        PlayerPrefs.Save();
        panel.RemoveFromHierarchy();
    }

    static async UniTask PickAdmiral(VisualElement root, OceanStage stage, CardCollection cards, CancellationToken token)
    {
        var title = new Label(L.Text("opening.title"));
        title.AddToClassList("opening-heading");
        root.Add(title);
        var panel = Panel(root, "");
        var name = panel.Q<Label>();
        var hint = new Label();
        hint.AddToClassList("body-text");
        hint.AddToClassList("opening-hint");
        panel.Add(hint);
        var row = new VisualElement();
        row.AddToClassList("opening-row");
        panel.Add(row);
        int selected = 0;
        bool confirming = false;
        bool done = false;
        string Key(string field) => $"opening.{Models[selected].ToLowerInvariant()}.{field}";

        void Select(int index)
        {
            if (stage.Turning || confirming || done) return;
            selected = (index + Models.Length) % Models.Length;
            stage.Select(selected);
            name.text = L.Text(Key("name"));
            hint.text = L.Text(Key("hint"));
        }

        var previous = ActionButton(row, "<", () => Select(selected - 1));
        var choose = ActionButton(row, L.Text("opening.choose"), () =>
        {
            if (stage.Turning || done) return;
            if (confirming) done = true;
            else confirming = true;
        });
        choose.AddToClassList("enabled");
        var next = ActionButton(row, ">", () => Select(selected + 1));
        var change = ActionButton(row, L.Text("opening.change"), () => confirming = false);
        Select(0);
        void TapFigure(ClickEvent click)
        {
            if (click.target != root || stage.Turning || confirming || done) return;
            Vector2 point = root.WorldToLocal(click.position);
            for (int index = 0; index < Models.Length; index++)
            {
                var center = stage.PanelPoint(root, index);
                if (Mathf.Abs(point.x - center.x) < root.layout.height * 0.15f &&
                    Mathf.Abs(point.y - center.y) < root.layout.height * 0.25f)
                {
                    Select(index);
                    return;
                }
            }
        }
        root.RegisterCallback<ClickEvent>(TapFigure);
        try
        {
            while (!done)
            {
                choose.text = L.Text(confirming ? "opening.confirm" : "opening.choose");
                next.style.display = previous.style.display = confirming ? DisplayStyle.None : DisplayStyle.Flex;
                change.style.display = confirming ? DisplayStyle.Flex : DisplayStyle.None;
                bool previousState = confirming;
                await UniTask.WaitUntil(() => done || confirming != previousState, cancellationToken: token);
            }
        }
        finally
        {
            root.UnregisterCallback<ClickEvent>(TapFigure);
        }
        cards.ChooseFirstAdmiral(Cards[selected]);
        stage.Solo();
        title.RemoveFromHierarchy();
        row.RemoveFromHierarchy();
        hint.text = L.Text(Key("reply"));
        bool skipReply = false;
        var skip = ActionButton(root, L.Text("dialogue.skip") + " >>", () => skipReply = true);
        skip.AddToClassList("opening-skip");
        float end = Time.unscaledTime + 3.2f;
        await UniTask.WaitUntil(() => skipReply || Time.unscaledTime >= end, cancellationToken: token);
    }
}
