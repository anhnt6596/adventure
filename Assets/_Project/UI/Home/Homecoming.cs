using System;
using System.Threading;
using Core.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

// The first time home. A flight first, which the player may skip (GullFlight). Then the story, which may not be skipped:
// at the harbour, then above the flooded street, where the king's herald brings an order, ending where the lobby has the camera. The treasure is not
// spoken of: the empty pedestal is only seen in passing. The lobby's controls are away meanwhile.
public static class Homecoming
{
    const string Away = "home--scene";
    const float Noon = 12f;   // the sun at its strongest

    // The views as the mockup writes them: aim, yaw and pitch in radians, distance.
    static DogIsland.View At(float x, float y, float z, float yaw, float pitch, float far) =>
        new(new Vector3(x, y, z), -yaw * Mathf.Rad2Deg, pitch * Mathf.Rad2Deg, far);

    enum Who { Navigator, Helmsman, Admiral, Elder, Pup, Herald }

    static readonly DogIsland.View Pier = DogIsland.View.From(new Vector3(34.5f, 6.3f, 13.5f), new Vector3(26f, .9f, 3.9f), 32f);

    static readonly DogIsland.View Street = At(-12f, .1f, -17f, -.1f, .3f, 20f);       // the drowned houses, everybody above them
    static readonly DogIsland.View Ledge = At(-12.6f, 2.2f, -12.2f, -.55f, .26f, 13f);    // close on everybody, from the side the herald faces

    // What happens before a line. ToStreet: the screen goes dark and comes up there, everybody with it. Herald: he comes
    // running from the castle, the camera moving up from the houses to the people. Change the place with the subject, not with every line.
    enum Turn { None, ToStreet, Herald }

    // The story once the crew is ashore, line by line. Seconds: a silence before the line.
    static readonly (Who who, string line, Turn turn, float seconds)[] Lines =
    {
        (Who.Pup, "homecoming.pup", Turn.None, .3f),
        (Who.Navigator, "homecoming.gift", Turn.None, 0f),
        (Who.Elder, "homecoming.welcome", Turn.None, 0f),
        (Who.Admiral, "homecoming", Turn.None, 0f),         // each admiral's own
        (Who.Navigator, "homecoming.pier", Turn.None, 1.2f),
        (Who.Elder, "homecoming.leaving", Turn.None, 0f),
        (Who.Elder, "homecoming.yard", Turn.ToStreet, 0f),
        (Who.Elder, "homecoming.tide", Turn.None, 0f),
        (Who.Elder, "homecoming.raid", Turn.None, .8f),
        (Who.Elder, "homecoming.lord", Turn.None, 0f),
        (Who.Herald, "homecoming.order", Turn.Herald, 0f),
        (Who.Helmsman, "homecoming.promise", Turn.None, 0f),
    };

    // island: none when it could not be built; the story is told all the same.
    // admiral: the player's, by their card's id; null for none.
    public static async UniTask Run(VisualElement root, DogIsland island, string admiral, CancellationToken token)
    {
        var cast = island ? HomecomingCast.Gather(island, AdmiralFigure.NameOf(admiral)) : null;
        var scene = new VisualElement();   // over the lobby, which takes no taps meanwhile
        scene.StretchToParentSize();
        root.Add(scene);
        root.AddToClassList(Away);
        if (island) island.Hour = Noon;
        try
        {
            using var box = new DialogueBox(scene);
            using var both = CancellationTokenSource.CreateLinkedTokenSource(token, box.Skipped);
            try
            {
                await Story(scene, box, island, cast, admiral, both.Token);
            }
            catch (OperationCanceledException) when (box.Skipped.IsCancellationRequested && !token.IsCancellationRequested) { }
        }
        finally
        {
            if (island)
            {
                GullFlight.Show(island, GullFlight.Seconds);
                cast.Finish();
                island.Hour = DogIsland.LobbyHour;
                island.Release();
            }
            root.RemoveFromClassList(Away);
            scene.pickingMode = PickingMode.Ignore;
            scene.schedule.Execute(scene.RemoveFromHierarchy).StartingIn(DialogueBox.ShadeTime);   // the dark lifts first
        }
    }

    static async UniTask Story(VisualElement scene, DialogueBox box, DogIsland island, HomecomingCast cast, string admiral, CancellationToken token)
    {
        // The crew on the left, those who meet them on the right, as they stand on the pier.
        Speaker navigator = Speaker.Navigator, helmsman = Speaker.Helmsman.On(right: false);
        var elder = new Speaker(CardPortrait.Of(TroopFigure.WizardDog), "speaker.elder", right: true);
        var pup = new Speaker(CardPortrait.Of(TroopFigure.Puppy), "speaker.pup", right: true);
        var herald = new Speaker(CardPortrait.Of(TroopFigure.HeraldDog), "speaker.herald", right: true);

        if (island)
        {
            await Arrive(scene, island, token);
            cast.Land();
            await UniTask.WhenAll(island.Glide(Pier, HomecomingCast.LandTime, token, rise: 3f),
                UniTask.Delay(TimeSpan.FromSeconds(HomecomingCast.LandTime), ignoreTimeScale: true, cancellationToken: token));
        }
        foreach (var (who, line, turn, seconds) in Lines)
        {
            if (who == Who.Admiral && admiral == null) continue;
            if (turn != Turn.None || seconds > 0f) box.Quiet();
            if (island && turn == Turn.ToStreet) await ToStreet(scene, island, cast, token);
            if (island && turn == Turn.Herald)
            {
                cast.Call();
                await UniTask.WhenAll(island.Glide(Ledge, HomecomingCast.CallTime, token),
                    UniTask.Delay(TimeSpan.FromSeconds(HomecomingCast.CallTime), ignoreTimeScale: true, cancellationToken: token));
            }
            if (seconds > 0f) await UniTask.Delay(TimeSpan.FromSeconds(seconds), ignoreTimeScale: true, cancellationToken: token);
            await box.Say(who switch { Who.Navigator => navigator, Who.Helmsman => helmsman, Who.Elder => elder, Who.Pup => pup, Who.Herald => herald, _ => Speaker.Admiral(admiral) },
                who == Who.Admiral ? Speaker.AdmiralKey(line, admiral) : line, token);
        }
        box.Quiet();
        if (island) await island.Glide(island.Lobby, 2.6f, token, rise: 4f, hour: DogIsland.LobbyHour);
    }

    // Through the dark: the camera and everybody are there when it lifts.
    static async UniTask ToStreet(VisualElement scene, DogIsland island, HomecomingCast cast, CancellationToken token)
    {
        var dark = Veil(Color.black);
        scene.Add(dark);
        try
        {
            await Kit.Fade(dark, 0f, 1f, .35f, token);
            cast.ToStreet();
            island.Cut(Street);
            await UniTask.Delay(TimeSpan.FromSeconds(.2f), ignoreTimeScale: true, cancellationToken: token);
            await Kit.Fade(dark, 1f, 0f, .45f, token);
        }
        finally
        {
            dark.RemoveFromHierarchy();
        }
    }

    static VisualElement Veil(Color color)
    {
        var veil = new VisualElement { pickingMode = PickingMode.Ignore };
        veil.StretchToParentSize();
        veil.style.backgroundColor = color;
        return veil;
    }

    // The flight, or as much of it as the player cares to see; either way it leaves the ship at her berth, the camera on her.
    static async UniTask Arrive(VisualElement scene, DogIsland island, CancellationToken token)
    {
        using var skip = new CancellationTokenSource();
        using var both = CancellationTokenSource.CreateLinkedTokenSource(token, skip.Token);
        var corner = new VisualElement { pickingMode = PickingMode.Ignore };
        corner.styleSheets.Add(Kit.Style("Dialogue"));
        corner.AddToClassList("kit");
        corner.AddToClassList("dialogue-actions");
        var button = new Button(skip.Cancel) { text = L.Text("dialogue.skip") };
        button.AddToClassList("dialogue-action");
        corner.Add(button);
        scene.Add(corner);
        Lift(scene, both.Token).Forget();
        try
        {
            await island.Play(GullFlight.Seconds, both.Token, s => GullFlight.Show(island, s));
        }
        catch (OperationCanceledException) when (skip.IsCancellationRequested && !token.IsCancellationRequested)
        {
            Lift(scene, token).Forget();   // the cut goes through the haze too
        }
        finally
        {
            corner.RemoveFromHierarchy();
        }
        GullFlight.Show(island, GullFlight.Seconds);
    }

    // Out of a white haze, under the buttons.
    static async UniTaskVoid Lift(VisualElement scene, CancellationToken token)
    {
        var haze = Veil(Color.white);
        scene.Insert(0, haze);
        try
        {
            await Kit.Fade(haze, 1f, 0f, 1.4f, token);
        }
        catch (OperationCanceledException) { }
        finally
        {
            haze.RemoveFromHierarchy();
        }
    }
}
