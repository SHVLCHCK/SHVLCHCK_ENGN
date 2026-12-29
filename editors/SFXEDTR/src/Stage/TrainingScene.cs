// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Animation;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>
/// Lets a figure swing a weapon at a post or shoot at it, and starts the effects at the right moments, as a game does. For an effect that changes a
/// figure, the figure itself walks or stands.
/// </summary>
internal sealed class TrainingScene(TrainingGround ground) : IEffectScene
{
    private const float UsualSecondsOfRound = 1.6f;

    /// <summary>When the effect on a figure begins.</summary>
    private const float SecondsUntilLook = 0.3f;

    /// <summary>How far the figure goes to each side of the middle.</summary>
    private const float HalfWay = 1.9f;
    private const float DashSpeed = 9f;
    private const float WalkSpeed = 2.4f;
    private const int MostShots = 4;
    private const float PicturesUntilFlash = 2f;
    private const float HeightOfFigure = 2.1f;
    private const float GoodPartOfFlight = 0.45f;
    private const float GoodPartOfLook = 0.35f;

    /// <summary>What goes on until the game ends it, such as ice, needs this long until all of it is there.</summary>
    private const float SecondsUntilConditionIsThere = 1.4f;

    private static readonly Color LampColor = new(1f, 0.86f, 0.62f);

    private readonly Shot[] shots = new Shot[MostShots];
    private readonly FigureLook look = new() { Height = HeightOfFigure };
    private readonly List<Effect> hits = [];
    private readonly Vector2[] lash = new Vector2[LashPieces];
    private EffectPlayer? player;
    private EffectFile? file;
    private Effect? edited;
    private Effect? weaponEffect;
    private Effect? shotEffect;
    private Effect? sparks;
    private PlayingEffect playing;
    private Vector2 middle;
    private float seconds;
    private float previousSeconds;
    private bool hasBegun;
    private int shotCount;
    private int chance;
    private int figureLayer;
    private bool hasHit;
    private bool isSeenInLight;

    private const int LashPieces = 40;

    /// <summary>Which material of the post was chosen. An effect that shows one material has that one.</summary>
    public int Material { get; set; }

    public WeaponEntry Weapon { get; private set; } = ground.Entry.Weapons[0];

    /// <summary>The material that is seen.</summary>
    public PostMaterialEntry ShownMaterial => ground.Entry.Materials[OwnMaterial ?? Material];

    /// <summary>The material for which the effect was made, or null when somebody can choose one.</summary>
    public int? OwnMaterial { get; private set; }

    /// <summary>Whether a figure stands or walks, and nobody hits anything.</summary>
    public bool ShowsFigure { get; private set; }

    /// <summary>Whether the figure goes behind a wall.</summary>
    public bool HasWall { get; private set; }

    /// <summary>How long one round takes, without the rest of the effects.</summary>
    public float SecondsOfRound => ShowsFigure
        ? MathF.Max(UsualSecondsOfRound, SecondsUntilLook + (Moves ? HalfWay * 2f / FigureSpeed : 0f) + 0.4f)
        : ground.Fighter[Weapon.Motion].FrameCount / PicturesPerSecond;

    /// <inheritdoc/>
    public float? Width => ShowsFigure ? null : Weapon.Reach;

    /// <summary>Whether the figure is back where it began, and nothing flies any more.</summary>
    public bool IsOver => seconds >= SecondsOfRound && shotCount == 0;

    /// <summary>Whether the effect can be seen well for the first time, for a picture that stands still.</summary>
    public bool HasGoodMoment => file!.Spot switch
    {
        EffectSpot.Weapon => hasHit || (shotCount > 0 && Picture >= Weapon.BeginsAt + PicturesUntilFlash),
        EffectSpot.Shot => shotCount > 0 && shots[0].Flown > Weapon.Reach * GoodPartOfFlight,
        EffectSpot.Figure => seconds >= SecondsUntilLook + (edited!.Seconds * GoodPartOfLook ?? SecondsUntilConditionIsThere),
        _ => hasHit,
    };

    private bool Moves { get; set; }

    private bool Dashes { get; set; }

    private float FigureSpeed => Dashes ? DashSpeed : WalkSpeed;

    private float PicturesPerSecond => ground.Fighter[Weapon.Motion].FramesPerSecond ?? 60f;

    private float Picture => FindPicture(seconds);

    private float PostX => middle.X + (Weapon.Reach / 2f);

    private float FeetX => middle.X - (Weapon.Reach / 2f);

    /// <summary>Whether an effect belongs to a weapon or a figure.</summary>
    public static bool IsFor(EffectFile file)
    {
        return file.Spot is EffectSpot.Weapon or EffectSpot.Shot or EffectSpot.Hit or EffectSpot.Figure;
    }

    /// <summary>Takes an effect.</summary>
    /// <param name="shown">The file of the effect.</param>
    /// <param name="effect">The same, ready to be played.</param>
    /// <param name="style">Its style.</param>
    public void SetUp(EffectFile shown, Effect effect, ArtStyle style)
    {
        TrainingEntry entry = ground.Entry;
        file = shown;
        edited = effect;
        EffectWeapon wanted = shown.Weapon ?? EffectWeapon.Sword;
        Weapon = entry.Weapons.FirstOrDefault(weapon => weapon.Weapon == wanted) ?? entry.Weapons[0];
        ShowsFigure = shown.Spot == EffectSpot.Figure;
        LookPart[] looks = [.. (shown.Parts ?? []).OfType<LookPart>().Where(part => !EffectTimes.IsOff(part))];
        HasWall = looks.Any(part => part.ThroughWalls ?? false);
        Dashes = !HasWall && looks.Any(part => part.Form == LookForm.Copies);

        // What only bends the picture is hardly seen while it stands still.
        Moves = HasWall || Dashes || looks.Any(part => part.Form == LookForm.Shimmer);
        isSeenInLight = looks.Any(part => part.Form == LookForm.Light) && !(shown.Parts ?? []).Any(part => part is LampPart);
        look.Lamp = null;

        int own = entry.Materials.ToList().FindIndex(material => ground.FindEffect(material.Sparks, style)?.Name == shown.Name);
        OwnMaterial = own < 0 ? null : own;
        weaponEffect = shown.Spot == EffectSpot.Weapon ? effect : ground.FindEffect(Weapon.Effect, style);
        shotEffect = shown.Spot == EffectSpot.Shot ? effect : ground.FindEffect(Weapon.Shot, style);
        sparks = Weapon.ShowsMaterial ?? false ? ground.FindEffect(ShownMaterial.Sparks, style) : null;
        hits.Clear();

        if (shown.Spot != EffectSpot.Hit)
        {
            hits.AddRange(Weapon.Hits.Select(name => ground.FindEffect(name, style)).OfType<Effect>());
            return;
        }

        // What somebody works on takes the place of what is like it.
        sparks = OwnMaterial is null ? sparks : null;
        bool isFelt = shown.Parts?.Any(part => part is FeelPart) ?? false;
        hits.AddRange(Weapon.Hits.Select(name => ground.FindEffect(name, style)).OfType<Effect>()
            .Where(hit => hit.Name != shown.Name && !(isFelt && OwnMaterial is null)));
        hits.Add(effect);
    }

    /// <summary>Begins a round.</summary>
    /// <param name="usedPlayer">What plays the effects.</param>
    /// <param name="usedChance">The number for chance.</param>
    /// <param name="usedMiddle">The spot on the ground between the figure and the post: to the right and up the picture, or the height of the ground.</param>
    public void Restart(EffectPlayer usedPlayer, int usedChance, Vector2 usedMiddle)
    {
        player = usedPlayer;
        player.WordFont = ground.Words;
        chance = usedChance;
        middle = usedMiddle;
        seconds = 0f;
        previousSeconds = 0f;
        shotCount = 0;
        hasBegun = false;
        hasHit = false;
        playing = default;
        look.Restore();
    }

    /// <summary>Goes on, before the effects do.</summary>
    /// <param name="stepSeconds">The length of the step, or 0 while the figure is frozen.</param>
    public void Step(float stepSeconds)
    {
        previousSeconds = seconds;
        seconds += stepSeconds;

        if (ShowsFigure)
        {
            StepFigure();
            return;
        }

        StepShots(stepSeconds);
        StepWeapon();
        float before = FindPicture(previousSeconds);
        float now = FindPicture(seconds);

        foreach (int moment in Weapon.HitsAt)
        {
            if (before < moment && now >= moment)
            {
                Release();
            }
        }
    }

    /// <summary>Draws the figure and the post.</summary>
    /// <param name="frame">The picture.</param>
    /// <param name="backdrops">What draws simple shapes.</param>
    /// <param name="layer">The layer in a flat world.</param>
    public void Draw(Frame frame, Backdrops backdrops, int layer)
    {
        figureLayer = layer;
        float moment = float.Lerp(previousSeconds, seconds, frame.Blend);

        if (ShowsFigure)
        {
            DrawFigure(frame, backdrops, moment);
            return;
        }

        backdrops.DrawPost(frame, ground.Entry, ShownMaterial, ToGround(PostX), layer);
        int picture = (int)FindPicture(moment);
        Sprite fighter = ground.FighterPicture.CreateSprite(ground.Fighter[Weapon.Motion].GetCell(picture), ToGround(FeetX));
        frame.Draw(Place(frame.IsInSpace, fighter, layer));
        IReadOnlyList<float> places = ground.Places[Weapon.Motion][picture];

        if (places.Count > 4)
        {
            DrawLash(frame, backdrops, places, layer);
        }
    }

    /// <summary>Gives the picture of the figure at a moment. What is between two pictures counts for the places of the weapon.</summary>
    private float FindPicture(float moment)
    {
        // Many small steps add up to a little less than the moment of a picture.
        const float Missing = 0.01f;
        return MathF.Min((moment * PicturesPerSecond) + Missing, ground.Fighter[Weapon.Motion].FrameCount - 1);
    }

    /// <summary>Gives where something is that is so far above the ground.</summary>
    private Vector3 ToWorld(float x, float height)
    {
        return player!.View == ParticleView.FromAbove
            ? ParticleCloud.GetPlace(new Vector2(x, middle.Y), height)
            : new Vector3(x, middle.Y + height, 0f);
    }

    private Vector2 ToGround(float x)
    {
        return new Vector2(x, middle.Y);
    }

    private void StepWeapon()
    {
        float picture = Picture;

        if (!hasBegun && picture >= Weapon.BeginsAt)
        {
            hasBegun = true;
            playing = Start(weaponEffect, FindTip(picture));
        }

        if (!hasBegun)
        {
            return;
        }

        if (picture > Weapon.EndsAt)
        {
            // Smoke and empty shells come after the shot, and end by themselves.
            if (weaponEffect?.Seconds is null)
            {
                playing.End();
            }

            return;
        }

        playing.Swing(FindHand(picture), FindTip(picture));
    }

    private Vector3 FindHand(float picture)
    {
        return FindPlace(picture, first: 0);
    }

    private Vector3 FindTip(float picture)
    {
        return FindPlace(picture, first: 2);
    }

    private Vector3 FindPlace(float picture, int first)
    {
        IReadOnlyList<IReadOnlyList<float>> places = ground.Places[Weapon.Motion];
        int before = (int)picture;
        int after = Math.Min(before + 1, places.Count - 1);
        float share = picture - before;
        return ToWorld(
            FeetX + float.Lerp(places[before][first], places[after][first], share),
            float.Lerp(places[before][first + 1], places[after][first + 1], share));
    }

    /// <summary>The weapon hits, or something leaves it.</summary>
    private void Release()
    {
        Vector3 tip = FindTip(Picture);
        float tipHeight = GetHeight(tip);

        if (Weapon.Shot is null || shotCount == MostShots)
        {
            Hit(tipHeight);
            return;
        }

        float height = Weapon.ShotOnGround ?? false ? 0f : tipHeight;
        float from = tip.X;
        PlayingEffect flying = Start(shotEffect, ToWorld(from, height));
        shots[shotCount] = new Shot(flying, from, height, Flown: 0f);
        shotCount++;
    }

    private float GetHeight(Vector3 place)
    {
        return player!.View == ParticleView.FromAbove ? place.Y : place.Y - middle.Y;
    }

    private void StepShots(float stepSeconds)
    {
        int kept = 0;

        for (int index = 0; index < shotCount; index++)
        {
            Shot shot = shots[index] with { Flown = shots[index].Flown + (stepSeconds * (Weapon.ShotSpeed ?? 1f)) };
            float end = PostX - (ground.Entry.PostWidth / 2f);
            shot.Playing.MoveTo(ToWorld(MathF.Min(shot.From + shot.Flown, end), shot.Height));

            if (shot.From + shot.Flown < end)
            {
                shots[kept] = shot;
                kept++;
                continue;
            }

            shot.Playing.End();
            Hit(shot.Height);
        }

        shotCount = kept;
    }

    private void Hit(float height)
    {
        const float LeastHeight = 0.25f;
        hasHit = true;
        TrainingEntry entry = ground.Entry;
        bool isOnGround = Weapon.ShotOnGround ?? false;
        float shownHeight = isOnGround ? 0f : Math.Clamp(height, LeastHeight, entry.PostHeight * 0.92f);
        Vector3 place = ToWorld(PostX - (isOnGround ? 0f : entry.PostWidth / 2f), shownHeight);

        if (sparks is not null)
        {
            StartHit(sparks, place).Adjust(Weapon.SparksSize ?? 1f, speed: 1f, strength: 1f);
        }

        foreach (Effect hit in hits)
        {
            StartHit(hit, place);
        }
    }

    /// <summary>What is thrown off a post flies back to where the hit came from.</summary>
    private PlayingEffect StartHit(Effect hit, Vector3 place)
    {
        PlayingEffect started = Start(hit, place);
        started.PointAlong(-Vector3.UnitX);
        return started;
    }

    private PlayingEffect Start(Effect? effect, Vector3 place)
    {
        return effect is null ? default : player!.Start(effect, place, chance);
    }

    private void StepFigure()
    {
        const float MiddleOfFigure = 1f;
        Vector3 place = ToWorld(FindFigure(seconds), MiddleOfFigure);

        if (!hasBegun && seconds >= SecondsUntilLook)
        {
            hasBegun = true;
            playing = Start(edited, place);
            playing.ShowOn(look);
        }

        playing.MoveTo(place);
        playing.PointAlong(Vector3.UnitX);
        look.Lamp = isSeenInLight ? CreateLamp(seconds) : null;
        look.Remember([CreateFigure(seconds)]);
    }

    private Sprite CreateFigure(float moment)
    {
        float x = FindFigure(moment);
        bool walks = Moves && moment > SecondsUntilLook && x < middle.X + HalfWay;
        SpriteAnimation movement = ground.Walker[walks ? "walk-right" : "stand-right"];
        float rate = walks ? movement.FramesPerUnit ?? 1f : movement.FramesPerSecond ?? 1f;
        int picture = (int)((walks ? x - middle.X + HalfWay : moment) * rate) % movement.FrameCount;
        Sprite figure = ground.WalkerPicture.CreateSprite(movement.GetCell(picture), ToGround(x));
        return Place(player!.View == ParticleView.FromAbove, figure, figureLayer);
    }

    private float FindFigure(float moment)
    {
        float gone = MathF.Max(moment - SecondsUntilLook, 0f) * FigureSpeed;
        return middle.X + (Moves ? MathF.Min(gone - HalfWay, HalfWay) : 0f);
    }

    /// <summary>A lamp that somebody moves past the figure and back.</summary>
    private Lamp CreateLamp(float moment)
    {
        const float Reach = 1.7f;
        const float HalfWayOfLamp = 1.5f;
        const float SecondsThereAndBack = 5f;
        const float HeightOfLamp = 1.2f;
        const float InFront = 0.9f;
        const float Strength = 1.6f;
        float x = middle.X - (HalfWayOfLamp * MathF.Cos(moment * MathF.Tau / SecondsThereAndBack));
        return new Lamp(Reach)
        {
            Position = player!.View == ParticleView.Space ? new Vector3(x, middle.Y + HeightOfLamp, InFront) : new Vector3(x, middle.Y + HeightOfLamp, 0f),
            Color = LampColor,
            Strength = Strength,
        };
    }

    private void DrawFigure(Frame frame, Backdrops backdrops, float moment)
    {
        if (isSeenInLight && frame.CanShowLamps)
        {
            frame.Draw(CreateLamp(moment));
        }

        if (HasWall && frame.IsInSpace)
        {
            backdrops.DrawSolid(frame, ground.Entry.Wall);
        }

        look.Draw(frame, CreateFigure(moment));
    }

    /// <summary>Draws the lash of a whip from the end of its handle to its tip.</summary>
    private void DrawLash(Frame frame, Backdrops backdrops, IReadOnlyList<float> places, int layer)
    {
        const float Stiffness = 0.55f;
        Vector2 hand = new(places[0], places[1]);
        Vector2 tip = new(places[2], places[3]);
        Vector2 end = new(places[4], places[5]);
        Vector2 bend = end + (Vector2.Normalize(end - hand) * Vector2.Distance(end, tip) * Stiffness);

        for (int piece = 0; piece < LashPieces; piece++)
        {
            float share = piece / (LashPieces - 1f);
            Vector2 place = Vector2.Lerp(Vector2.Lerp(end, bend, share), Vector2.Lerp(bend, tip, share), share);
            lash[piece] = ToGround(FeetX) + place;
        }

        backdrops.DrawLash(frame, lash, layer);
    }

    private static Sprite Place(bool isInSpace, Sprite sprite, int layer)
    {
        return isInSpace ? sprite with { Facing = SpriteFacing.Upright, IsLit = true } : sprite with { Layer = layer };
    }

    /// <summary>Something that flies to the post.</summary>
    private readonly record struct Shot(PlayingEffect Playing, float From, float Height, float Flown);
}
