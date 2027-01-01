// 270101_code
// 261231_documentation
using System.Numerics;
using Shvlchck.Audio;
using Shvlchck.Core;
using Shvlchck.Games.Spaces.Shared;
using Shvlchck.Graphics;
using Shvlchck.Physics;
using Shvlchck.Placeholders;

namespace Shvlchck.Games.Spaces.Physics.BallsAndPlatforms;

/// <summary>Balls that roll, push each other and ride on a platform. The player brings them into a field.</summary>
internal sealed class BallsSpace : ISpace, IDisposable
{
    private readonly SpaceTools tools;
    private readonly BallsFile file;
    private readonly PhysicsWorld world;
    private readonly (Ball Ball, Vector3 Start)[] balls;
    private readonly HashSet<Surface> bumpers = [];
    private readonly Area goal;
    private readonly FollowCamera camera;
    private readonly Mesh ground;
    private readonly Sound hitSound;
    private readonly Sound goalSound;
    private readonly Sound fallSound;
    private float platformSeconds;

    public BallsSpace(SpaceTools tools)
    {
        this.tools = tools;
        file = tools.Data.Read(BallsFile.FileName, BallsFile.Format);

        if (file.Grounds.Any(piece => piece.Points.Count < 2))
        {
            throw DataMistake.In(BallsFile.FileName, "Each of 'grounds' needs at least two points.");
        }

        world = new PhysicsWorld { Gravity = new Vector3(0f, -file.Gravity, 0f) };

        foreach (GroundPiece piece in file.Grounds)
        {
            world.Add(CreateSurface(piece.CreateTriangles()));
        }

        AddBlocks();
        Platform = new MovingSurface(CreateSurface(WorldBlock.CreateTriangles(Vector3.Zero, file.Platform.Size.ToVector())), file.Platform.FindPlace(0f));
        world.Add(Platform);

        Vector3 halfGoal = file.Goal.Size.ToVector() / 2f;
        goal = new Area(file.Goal.Middle.ToVector() - halfGoal, file.Goal.Middle.ToVector() + halfGoal);
        world.Add(goal);

        balls = [.. file.Balls.Prepend(file.Player).Select(AddBall)];
        camera = new FollowCamera(file.Camera, Player.Position);
        ground = tools.Worlds.CreateMesh(file.Grounds.SelectMany(piece =>
            piece.CreateTriangles().Select(triangle => (triangle.First, triangle.Second, triangle.Third, piece.Color))));
        hitSound = Sound.Load(tools.Data, file.HitSound);
        goalSound = Sound.Load(tools.Data, file.GoalSound);
        fallSound = Sound.Load(tools.Data, file.FallSound);
    }

    public Ball Player => balls[0].Ball;

    public MovingSurface Platform { get; }

    public IReadOnlyList<Ball> Balls => world.Balls;

    /// <summary>How many balls are in the field now.</summary>
    public int BallsInGoal => goal.BallsInside.Count;

    public string TopText => file.TopText.Fill(("inside", BallsInGoal), ("all", balls.Length));

    public string HelpText => file.HelpText;

    public void Step(InputState input)
    {
        float seconds = 1f / tools.StepsPerSecond;
        Vector2 way = input.GetDirection("move-left", "move-right", "move-down", "move-up");
        Player.Push = new Vector3(way.X, 0f, -way.Y) * file.Push;

        // The platform gets its place after the next step. When it had to wait for a ball, its timetable waits too.
        Platform.NextPosition = file.Platform.FindPlace(platformSeconds + seconds);
        world.Step(seconds);
        platformSeconds += seconds * Platform.MovedShare;

        if (input.WasPressed("use"))
        {
            PutAllBack();
        }

        BringBackWhatFell();
        PlaySounds();
        camera.Follow(Player.Position, seconds);
    }

    public void Draw(Frame frame, float blend)
    {
        (WorldPainter worlds, BlocksLook look) = (tools.Worlds, tools.Blocks.Look);
        frame.UseCamera(camera.GetCamera(blend));
        worlds.UseDaylight(frame);
        frame.Draw(new MeshInstance(ground, worlds.White));

        foreach (WorldBlock block in file.Walls.Concat(file.Bumpers))
        {
            worlds.DrawBlock(frame, block);
        }

        // The field is as high as the area that counts, and only its ground is seen.
        Vector3 size = file.Goal.Size.ToVector();
        Vector3 floor = file.Goal.Middle.ToVector() - new Vector3(0f, size.Y / 2f, 0f);
        worlds.DrawBox(frame, floor, size with { Y = 0.04f }, file.Goal.Color);

        Vector3 platform = Vector3.Lerp(Platform.PreviousPosition, Platform.Position, blend);
        worlds.DrawBox(frame, platform, file.Platform.Size.ToVector(), file.Platform.Color);

        foreach ((Ball ball, _) in balls)
        {
            worlds.DrawBall(
                frame,
                Vector3.Lerp(ball.PreviousPosition, ball.Position, blend),
                ball.Radius,
                ball == Player ? look.Player : look.Friend,
                Quaternion.Slerp(ball.PreviousRotation, ball.Rotation, blend));
        }
    }

    public void ReportState(GameState state)
    {
        state.Add("player", Player.Position);
        state.Add("platform", Platform.Position);
        state.Add("ballsInGoal", BallsInGoal);
    }

    public void Dispose()
    {
        ground.Dispose();
    }

    private void AddBlocks()
    {
        foreach (WorldBlock wall in file.Walls)
        {
            world.Add(CreateSurface(WorldBlock.CreateTriangles(wall.Middle.ToVector(), wall.Size.ToVector())));
        }

        foreach (WorldBlock bumper in file.Bumpers)
        {
            Surface surface = CreateSurface(WorldBlock.CreateTriangles(bumper.Middle.ToVector(), bumper.Size.ToVector()), file.BumperSpeed);
            bumpers.Add(surface);
            world.Add(surface);
        }
    }

    private (Ball Ball, Vector3 Start) AddBall(BallPlace place)
    {
        Ball ball = new(place.Radius, file.HighestSpeed);
        ball.PlaceAt(place.Middle.ToVector());
        world.Add(ball);
        return (ball, place.Middle.ToVector());
    }

    private void PutAllBack()
    {
        foreach ((Ball ball, Vector3 start) in balls)
        {
            ball.PlaceAt(start);
        }

        camera.JumpTo(Player.Position);
    }

    private void BringBackWhatFell()
    {
        foreach ((Ball ball, Vector3 start) in balls.Where(each => each.Ball.Position.Y < file.LowestHeight))
        {
            ball.PlaceAt(start);
            tools.Mixer.PlayEffect(fallSound);
        }
    }

    private void PlaySounds()
    {
        if (world.AreaEvents.Any(each => each.IsEntry))
        {
            tools.Mixer.PlayEffect(goalSound);
        }

        if (balls.SelectMany(each => each.Ball.Contacts).Any(IsHeard))
        {
            tools.Mixer.PlayEffect(hitSound);
        }
    }

    private bool IsHeard(Contact contact)
    {
        return (contact.Surface is Surface surface && bumpers.Contains(surface))
            || (contact.OtherBall is not null && contact.Strength > file.SoftestHit);
    }

    private Surface CreateSurface(IEnumerable<(Vector3 First, Vector3 Second, Vector3 Third)> triangles, float kickSpeed = 0f)
    {
        SurfaceBuilder builder = new();

        foreach ((Vector3 first, Vector3 second, Vector3 third) in triangles)
        {
            builder.AddTriangle(first, second, third, file.Feel);
        }

        return builder.Build(kickSpeed);
    }
}
