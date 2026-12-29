// 261229_code
// 261229_documentation
using System.Numerics;
using Shvlchck.Core;
using Shvlchck.Effects;
using Shvlchck.Graphics;
using Shvlchck.Particles;

namespace Shvlchck.Editors.SFXEDTR;

/// <summary>
/// A small shop, for rewards and signs. Something is picked up from a table and flies to where coins are counted, a chest opens, or a shine runs
/// over one of the cards.
/// </summary>
internal sealed class ShopScene(ShopPictures pictures) : IEffectScene
{
    private const float SecondsUntilStart = 0.35f;
    private const float SecondsOfMoment = 0.8f;
    private const float SecondsOfMomentWithoutEnd = 1.2f;
    private const float PartOfEffectForMoment = 0.4f;
    private const float RoomBesideCounter = 1f;
    private const float WidthOfCards = 3.4f;
    private const float WidthOfChest = 2.6f;

    private readonly FigureLook card = new() { Height = pictures.Entry.CardHeight };
    private EffectPlayer? player;
    private EffectFile? file;
    private Effect? edited;
    private Vector2 middle;
    private float seconds;
    private int chance;
    private bool hasBegun;

    private ShopEntry Shop => pictures.Entry;

    private EffectSpot Spot => file?.Spot ?? EffectSpot.Pickup;

    public bool IsOver => hasBegun;

    public bool HasGoodMoment => hasBegun && seconds - SecondsUntilStart >= (edited!.Seconds is float length
        ? MathF.Min(length * PartOfEffectForMoment, SecondsOfMoment)
        : SecondsOfMomentWithoutEnd);

    public float? Width => Spot switch
    {
        EffectSpot.Chest => WidthOfChest,
        EffectSpot.Card => WidthOfCards,
        _ => (2f * MathF.Max(MathF.Abs(Shop.Counter.X), MathF.Abs(Shop.Pickup.X))) + RoomBesideCounter,
    };

    /// <summary>Whether an effect belongs into a shop: it is picked up, comes out of a chest or lies on a card.</summary>
    public static bool IsFor(EffectFile file)
    {
        return file.Spot is EffectSpot.Pickup or EffectSpot.Chest or EffectSpot.Card;
    }

    /// <inheritdoc/>
    public void SetUp(EffectFile shown, Effect effect, ArtStyle style)
    {
        file = shown;
        edited = effect;
    }

    /// <inheritdoc/>
    public void Restart(EffectPlayer usedPlayer, int usedChance, Vector2 usedMiddle)
    {
        player = usedPlayer;
        player.WordFont = pictures.Words;
        chance = usedChance;
        middle = usedMiddle;
        seconds = 0f;
        hasBegun = false;
        card.Restore();
    }

    /// <inheritdoc/>
    public void Step(float stepSeconds)
    {
        seconds += stepSeconds;

        if (!hasBegun && seconds >= SecondsUntilStart)
        {
            Begin();
        }
    }

    /// <inheritdoc/>
    public void Draw(Frame frame, Backdrops backdrops, int layer)
    {
        if (Spot == EffectSpot.Card)
        {
            DrawCards(frame, layer);
            return;
        }

        if (Spot == EffectSpot.Chest)
        {
            DrawChest(frame, layer);
            return;
        }

        DrawTable(frame, backdrops, layer);
        DrawCounter(frame, backdrops, layer);
    }

    private void Begin()
    {
        hasBegun = true;

        SpotEntry spot = Spot switch
        {
            EffectSpot.Chest => Shop.Chest,
            EffectSpot.Card => Shop.Card,
            _ => Shop.Pickup,
        };

        Vector3 place = Find(spot.X, spot.Y);
        PlayingEffect playing = player!.Start(edited!, place, chance);

        if (Spot == EffectSpot.Pickup)
        {
            playing.ReachTo(Find(Shop.Counter.X, Shop.Counter.Y));
        }
        else if (Spot == EffectSpot.Card)
        {
            // Nothing was drawn yet when somebody goes to a moment.
            card.Remember([CreateCard(0, spot.X, frame: null)]);

            playing.ShowOn(card);
        }
    }

    /// <summary>Gives a place in the world from one to the right of the middle and above the ground.</summary>
    private Vector3 Find(float x, float height)
    {
        // Seen from above, height goes up the picture as well.
        return player!.View switch
        {
            ParticleView.FromAbove => ParticleCloud.GetPlace(new Vector2(middle.X + x, middle.Y), height),
            ParticleView.Space => new Vector3(x, height, 0f),
            _ => new Vector3(middle.X + x, middle.Y + height, 0f),
        };
    }

    private Sprite CreateCard(int number, float x, Frame? frame)
    {
        SpotEntry spot = Shop.Card;
        PixelRegion region = pictures.GetCard(number);
        Vector3 place = frame?.IsInSpace ?? player!.View == ParticleView.Space
            ? new Vector3(x, spot.Y, 0f)
            : new Vector3(middle.X + x, middle.Y + spot.Y, 0f);

        return new Sprite(pictures.Cards) { Region = region, Position = place, Size = new Vector2(Shop.CardHeight * region.Width / region.Height, Shop.CardHeight) };
    }

    private void DrawCards(Frame frame, int layer)
    {
        // The one in the middle is changed by the effect, and the others show the difference.
        for (int number = 0; number < 3; number++)
        {
            float x = Shop.Card.X + ((number == 0 ? 0 : number == 1 ? -1 : 1) * Shop.CardDistance);
            Sprite sprite = CreateCard(number, x, frame) with { Layer = layer };

            if (frame.IsInSpace)
            {
                sprite = sprite with { Facing = SpriteFacing.Upright };
            }

            if (number == 0)
            {
                card.Draw(frame, sprite);
            }
            else
            {
                frame.Draw(sprite);
            }
        }
    }

    private void DrawChest(Frame frame, int layer)
    {
        bool isOpen = hasBegun;
        PixelRegion region = pictures.GetChest(isOpen);
        float height = region.Height / pictures.PixelsPerUnit;
        float width = region.Width / pictures.PixelsPerUnit;

        // Both pictures of the chest stand on the same ground.
        Vector3 place = frame.IsInSpace
            ? new Vector3(Shop.Chest.X, height / 2f, 0f)
            : new Vector3(middle.X + Shop.Chest.X, middle.Y + (height / 2f), 0f);
        Sprite sprite = new(pictures.Things) { Region = region, Position = place, Size = new Vector2(width, height), Layer = layer };
        frame.Draw(frame.IsInSpace ? sprite with { Facing = SpriteFacing.Upright, IsLit = true } : sprite);
    }

    private void DrawTable(Frame frame, Backdrops backdrops, int layer)
    {
        const float Depth = 0.7f;
        const float Width = 1.3f;
        const float TopHeight = 0.12f;
        float height = Shop.Pickup.Y - 0.15f;

        if (frame.IsInSpace)
        {
            backdrops.DrawSolid(frame, new SolidEntry { X = Shop.Pickup.X, Z = 0f, Width = Width, Depth = Depth, Height = TopHeight, Bottom = height - TopHeight, Color = Shop.TableColor });
            backdrops.DrawSolid(frame, new SolidEntry { X = Shop.Pickup.X, Z = 0f, Width = Width * 0.8f, Depth = Depth * 0.6f, Height = height - TopHeight, Color = Shop.LegColor });
            return;
        }

        backdrops.DrawBox(frame, new Vector2(middle.X + Shop.Pickup.X, middle.Y + height - (TopHeight / 2f)), new Vector2(Width, TopHeight), Shop.TableColor, layer);
        backdrops.DrawBox(frame, new Vector2(middle.X + Shop.Pickup.X, middle.Y + ((height - TopHeight) / 2f)), new Vector2(Width * 0.8f, height - TopHeight), Shop.LegColor, layer);
    }

    /// <summary>A plate with a gold coin, where a game shows how many it has.</summary>
    private void DrawCounter(Frame frame, Backdrops backdrops, int layer)
    {
        const float PlateWidth = 1f;
        const float PlateHeight = 0.55f;
        const float CoinSize = 0.3f;

        if (frame.IsInSpace)
        {
            backdrops.DrawSolid(frame, new SolidEntry { X = Shop.Counter.X, Z = -0.25f, Width = PlateWidth, Depth = 0.1f, Height = PlateHeight, Bottom = Shop.Counter.Y - (PlateHeight / 2f), Color = Shop.PlateColor });
            backdrops.DrawSolid(frame, new SolidEntry { X = Shop.Counter.X, Z = -0.15f, Width = CoinSize, Depth = 0.08f, Height = CoinSize, Bottom = Shop.Counter.Y - (CoinSize / 2f), Color = Shop.CoinColor, OwnLight = 0.4f });
            return;
        }

        Vector2 place = new(middle.X + Shop.Counter.X, middle.Y + Shop.Counter.Y);
        backdrops.DrawBox(frame, place, new Vector2(PlateWidth, PlateHeight), Shop.PlateColor, layer);
        backdrops.DrawBox(frame, place, new Vector2(CoinSize), Shop.CoinColor, layer);
    }
}
