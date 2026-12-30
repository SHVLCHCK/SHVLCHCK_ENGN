// 261229_code
// 261229_documentation
using System.Globalization;
using System.Numerics;

namespace Shvlchck.Manuals;

/// <summary>
/// Reads a manual page by page: what shows, how far it is scrolled, which link is selected and what each key does. Games and editors share
/// all of it, and only draw it in their own ways.
/// </summary>
internal sealed class ManualReading
{
    private const int NoLink = -1;
    private const int ContentsPage = -1;
    private const float LinesPerPress = 3f;
    private const float SecondsBeforeRepeating = 0.4f;
    private const float SecondsBetweenRepeats = 0.09f;

    /// <summary>How fast the picture follows. After a tenth of a second, less than a sixth of the way is left.</summary>
    private const float FollowSpeed = 18f;

    private const string YesTarget = "yes";
    private const string NoTarget = "no";

    private readonly GameManual manual;
    private readonly ReadingTexts texts;
    private readonly Stack<Place> followed = new();
    private ReadingLook look;
    private ExtraTable? extra;

    /// <summary>The address that the page asks about, or null.</summary>
    private string? asked;
    private Place beforeQuestion;

    /// <summary>Whether going back leads to the list of pages. A page that was opened directly is left at once.</summary>
    private bool wasInContents;

    /// <summary>1 while the key for down is held, -1 for up, and else 0.</summary>
    private int heldDirection;
    private float secondsUntilRepeat;

    public ManualReading(GameManual manual, ReadingTexts texts, ReadingLook look)
    {
        this.manual = manual;
        this.texts = texts;
        this.look = look;
        Layout = null!;
        Open(null);
    }

    /// <summary>The number of the page, where 0 is the first one, or -1 for the list of all pages.</summary>
    public int Page { get; private set; }

    public bool IsInContents => Page == ContentsPage && asked is null;

    public string? AskedAddress => asked;

    public PageLayout Layout { get; private set; }

    /// <summary>The number of the selected link, or -1.</summary>
    public int SelectedLink { get; private set; } = NoLink;

    /// <summary>How much of the page is above what shows, once the picture has followed.</summary>
    public float Scroll { get; private set; }

    /// <summary>The same for the picture, which moves there softly.</summary>
    public float ShownScroll { get; private set; }

    public float LastScroll => MathF.Max(0f, Layout.Height - look.ViewHeight);

    public float ViewHeight => look.ViewHeight;

    public bool HasPrevious => asked is null && Page >= 0;

    public bool HasNext => asked is null && Page + 1 < manual.Pages.Count;

    public int PageCount => manual.Pages.Count;

    /// <summary>The title of what shows.</summary>
    public string Title => Page == ContentsPage ? texts.Contents : manual.Pages[Page].Title;

    private float LineHeight => look.Letters.GetLineHeight(TextLook.Plain);

    /// <summary>Opens the manual anew.</summary>
    /// <param name="goal">The page, or null for the list of all pages.</param>
    public void Open(ManualGoal? goal)
    {
        followed.Clear();
        asked = null;
        wasInContents = goal is null;
        Show(goal ?? ManualGoal.ToPage(ContentsPage, null));
    }

    /// <summary>Puts a table into the manual, or a newer one in place of it.</summary>
    public void SetExtra(ExtraTable? table)
    {
        extra = table;
        LayOutAgain();
    }

    /// <summary>Uses another room or other letters. The same part of the page goes on showing.</summary>
    public void SetLook(ReadingLook newLook)
    {
        look = newLook;
        LayOutAgain();
    }

    /// <summary>Shows the list of all pages, with the one selected that showed until now.</summary>
    public void ShowContents()
    {
        if (IsInContents)
        {
            return;
        }

        int before = asked is null ? Page : beforeQuestion.Page;
        asked = null;
        followed.Clear();
        wasInContents = true;
        Show(ManualGoal.ToPage(ContentsPage, null));
        int link = Layout.Links.ToList().FindIndex(link => link.Goal.Page == before);

        if (link >= 0)
        {
            Select(link);
            ShownScroll = Scroll;
        }
    }

    /// <summary>Shows the page before or behind this one. The list of all pages is before the first one.</summary>
    /// <returns>False when there is none.</returns>
    public bool TurnPage(int direction)
    {
        if (direction > 0 ? !HasNext : !HasPrevious)
        {
            return false;
        }

        if (Page + direction == ContentsPage)
        {
            ShowContents();
            return true;
        }

        followed.Clear();
        wasInContents |= IsInContents;
        Show(ManualGoal.ToPage(Page + direction, null));
        return true;
    }

    /// <summary>Scrolls to a place at once, such as while the mouse drags the bar.</summary>
    /// <param name="scroll">How much of the page is above what shows.</param>
    public void ScrollTo(float scroll)
    {
        SetScroll(scroll);
        ShownScroll = Scroll;
        DropHiddenSelection();
    }

    public ReadingResponse Step(in ReadingInput input, float seconds)
    {
        (int Page, int Link, float Scroll, string? Asked) before = (Page, SelectedLink, Scroll, asked);

        if (input.IsBackPressed)
        {
            bool isLeaving = !GoBack();
            return new ReadingResponse(HasMoved: !isLeaving, HasChosen: false, isLeaving, AddressToOpen: null);
        }

        MoveWithKeys(input, seconds);
        MoveWithPresses(input);
        int? pointed = MoveWithMouse(input);
        bool isChosen = SelectedLink != NoLink && (input.IsSelectPressed || (input.IsClicked && pointed is not null));
        string? address = null;

        if (isChosen)
        {
            address = Follow(Layout.Links[SelectedLink].Goal);
        }
        else if (input.IsPreviousPressed != input.IsNextPressed)
        {
            TurnWithKeys(input.IsNextPressed ? 1 : -1);
        }

        FollowScroll(seconds);
        return new ReadingResponse(before != (Page, SelectedLink, Scroll, asked), isChosen, IsLeaving: false, address);
    }

    /// <summary>Goes back to where the last link was followed, or to the list of all pages.</summary>
    /// <returns>False when the player leaves the manual with that.</returns>
    public bool GoBack()
    {
        if (asked is not null)
        {
            StopAsking();
            return true;
        }

        if (followed.TryPop(out Place place))
        {
            ShowAgain(place);
            return true;
        }

        if (Page == ContentsPage || !wasInContents)
        {
            return false;
        }

        ShowContents();
        return true;
    }

    private void TurnWithKeys(int direction)
    {
        // In the list, the key for the next page opens the selected one.
        if (direction > 0 && IsInContents && SelectedLink != NoLink)
        {
            Follow(Layout.Links[SelectedLink].Goal);
        }
        else
        {
            TurnPage(direction);
        }
    }

    /// <summary>Does what a link does.</summary>
    /// <returns>The address to open, or null.</returns>
    private string? Follow(in ManualGoal goal)
    {
        switch (goal.Kind)
        {
            case GoalKind.Page:
                if (Page != ContentsPage)
                {
                    followed.Push(new Place(Page, Scroll, SelectedLink));
                }

                Show(goal);
                return null;

            case GoalKind.Address:
                beforeQuestion = new Place(Page, Scroll, SelectedLink);
                asked = goal.Address;
                Show(ManualGoal.ToPage(Page, null));
                Select(Layout.Links.Length - 1);
                ShownScroll = Scroll;
                return null;

            case GoalKind.Yes:
                string? address = asked;
                StopAsking();
                return address;

            default:
                StopAsking();
                return null;
        }
    }

    private void StopAsking()
    {
        asked = null;
        ShowAgain(beforeQuestion);
    }

    private void Show(in ManualGoal goal)
    {
        Page = goal.Page;
        Layout = CreateLayout();
        SelectedLink = IsInContents && Layout.Links.Length > 0 ? 0 : NoLink;
        SetScroll(goal.HeadingName is string heading ? Layout.HeadingTops.GetValueOrDefault(heading) : 0f);
        ShownScroll = Scroll;
    }

    private void ShowAgain(in Place place)
    {
        Show(ManualGoal.ToPage(place.Page, null));
        SetScroll(place.Scroll);
        ShownScroll = Scroll;
        SelectedLink = place.Link;
    }

    private void LayOutAgain()
    {
        float share = Layout.Height > 0f ? Scroll / Layout.Height : 0f;
        Layout = CreateLayout();
        SelectedLink = SelectedLink < Layout.Links.Length ? SelectedLink : NoLink;
        ScrollTo(share * Layout.Height);
    }

    private PageLayout CreateLayout()
    {
        PageLayouter layouter = new(look.Letters, look.MeasurePicture, look.Width, look.ViewHeight);

        if (asked is not null)
        {
            return layouter.Create(manual.Pages[0].File, CreateQuestion(asked), FindAnswer);
        }

        if (Page == ContentsPage)
        {
            return layouter.Create(
                manual.Pages[0].File,
                CreateContents(),
                link => ManualGoal.ToPage(int.Parse(link.Target, CultureInfo.InvariantCulture), null));
        }

        ScreenPage page = manual.Pages[Page];
        return layouter.Create(page.File, AddExtra(page), link => FindGoal(page.File, link));
    }

    private ManualGoal? FindGoal(ManualPage file, LinkText link)
    {
        LinkGoal goal = manual.Source.FindGoal(file, link);

        if (goal.Page is not null)
        {
            return manual.FindPlace(goal.Page, goal.HeadingName);
        }

        return goal.Address is null ? null : ManualGoal.ToAddress(goal.Address);
    }

    private static ManualGoal? FindAnswer(LinkText link)
    {
        return new ManualGoal(link.Target == YesTarget ? GoalKind.Yes : GoalKind.No, 0, null, null);
    }

    private List<MarkdownBlock> CreateQuestion(string address)
    {
        return
        [
            new HeadingBlock(1, "", [new PlainText(texts.Question, 0)], 0),
            new ParagraphBlock([new CodeText(address, 0)], 0),
            CreateList([CreateLink(YesTarget, texts.Yes), CreateLink(NoTarget, texts.No)]),
        ];
    }

    /// <summary>Lists the pages. With several files, it also says which file each page is from.</summary>
    private List<MarkdownBlock> CreateContents()
    {
        List<MarkdownBlock> blocks = [new HeadingBlock(1, "", [new PlainText(texts.Contents, 0)], 0)];
        (ScreenPage Page, int Number)[] pages = [.. manual.Pages.Select((page, number) => (page, number))];
        IGrouping<string, (ScreenPage Page, int Number)>[] files = [.. pages.GroupBy(page => page.Page.File.FileName)];

        if (files.Length == 1)
        {
            blocks.Add(CreateList([.. pages.Select(page => CreateLink(page.Number, page.Page.Title))]) with { IsLoose = true });
            return blocks;
        }

        foreach (IGrouping<string, (ScreenPage Page, int Number)> file in files)
        {
            string title = file.First().Page.File.Title;
            ParagraphBlock top = new([new BoldText(CreateLink(file.First().Number, title).Texts, 0)], 0);
            ParagraphBlock[] others =
            [
                .. file.Where(page => !(page.Page.IsTop && page.Page.Title == title)).Select(page => CreateLink(page.Number, page.Page.Title)),
            ];
            blocks.Add(top);

            if (others.Length > 0)
            {
                blocks.Add(CreateList(others));
            }
        }

        return blocks;
    }

    private static ParagraphBlock CreateLink(int page, string words)
    {
        return CreateLink(page.ToString(CultureInfo.InvariantCulture), words);
    }

    private static ParagraphBlock CreateLink(string target, string words)
    {
        return new ParagraphBlock([new LinkText(target, [new PlainText(words, 0)], 0)], 0);
    }

    private static ListBlock CreateList(IReadOnlyList<ParagraphBlock> lines)
    {
        return new ListBlock(null, IsLoose: false, [.. lines.Select(line => (IReadOnlyList<MarkdownBlock>)[line])], 0);
    }

    private IReadOnlyList<MarkdownBlock> AddExtra(ScreenPage page)
    {
        if (extra is null)
        {
            return page.Blocks;
        }

        List<MarkdownBlock> blocks = [.. page.Blocks];
        ScreenPage? pageWithHeading = manual.Pages.FirstOrDefault(other => other.HeadingNames.Contains(extra.Heading));

        if (pageWithHeading == page)
        {
            int heading = blocks.FindIndex(block => block is HeadingBlock { Name: string name } && name == extra.Heading);
            blocks.InsertRange(heading + 1, CreateExtra(extra));
        }
        else if (pageWithHeading is null && page == manual.Pages[0])
        {
            int firstOther = blocks.FindIndex(block => block is not (HeadingBlock or CenteredBlock));
            blocks.InsertRange(firstOther < 0 ? blocks.Count : firstOther, CreateExtra(extra));
        }

        return blocks;
    }

    private static MarkdownBlock[] CreateExtra(ExtraTable table)
    {
        const int SmallHeading = 3;
        return [new HeadingBlock(SmallHeading, "", [new PlainText(table.Title, 0)], 0), table.Table];
    }

    private void MoveWithKeys(in ReadingInput input, float seconds)
    {
        int direction = (input.IsDownDown ? 1 : 0) - (input.IsUpDown ? 1 : 0);

        if (direction == 0 || direction != heldDirection)
        {
            heldDirection = direction;
            secondsUntilRepeat = SecondsBeforeRepeating;

            if (direction != 0)
            {
                Move(direction);
            }

            return;
        }

        secondsUntilRepeat -= seconds;

        if (secondsUntilRepeat <= 0f)
        {
            secondsUntilRepeat += SecondsBetweenRepeats;
            Move(direction);
        }
    }

    private void MoveWithPresses(in ReadingInput input)
    {
        for (int press = 0; press < Math.Abs(input.Presses); press++)
        {
            Move(Math.Sign(input.Presses));
        }

        if (input.Screens != 0)
        {
            // Some lines of the screen before still show, so that nobody loses the place.
            SetScroll(Scroll + (input.Screens * MathF.Max(LineHeight, look.ViewHeight - (LinesPerPress * LineHeight))));
            DropHiddenSelection();
        }
    }

    /// <summary>
    /// Selects the next link if it shows, and else scrolls. So one key is enough for reading, and what is selected can always be seen.
    /// </summary>
    private void Move(int direction)
    {
        int next = FindNextLink(direction);

        if (next != NoLink)
        {
            Select(next);
            return;
        }

        SetScroll(Scroll + (direction * LinesPerPress * LineHeight));
        DropHiddenSelection();
    }

    private int FindNextLink(int direction)
    {
        int first = direction > 0 ? 0 : Layout.Links.Length - 1;
        int link = SelectedLink == NoLink ? first : SelectedLink + direction;

        while (link >= 0 && link < Layout.Links.Length)
        {
            if (Shows(link))
            {
                return link;
            }

            // Without a selection, the search begins with those that show.
            if (SelectedLink != NoLink)
            {
                break;
            }

            link += direction;
        }

        return NoLink;
    }

    /// <summary>Selects a link, and moves it towards the middle so that the player sees what comes next.</summary>
    private void Select(int link)
    {
        PageLink area = Layout.Links[link];
        float middle = ((area.Top + area.Bottom) / 2f) - (look.ViewHeight / 2f);
        bool isGoingDown = SelectedLink == NoLink ? middle > Scroll : link > SelectedLink;
        SelectedLink = link;
        SetScroll(isGoingDown ? MathF.Max(Scroll, middle) : MathF.Min(Scroll, middle));

        if (!Shows(link))
        {
            SetScroll(middle);
        }
    }

    private int? MoveWithMouse(in ReadingInput input)
    {
        if (input.WheelTurn != 0f)
        {
            SetScroll(Scroll - (input.WheelTurn * LinesPerPress * LineHeight));
            DropHiddenSelection();
        }

        if (input.Pointer is not Vector2 pointer || !(input.HasPointerMoved || input.IsClicked))
        {
            return null;
        }

        Vector2 place = pointer + new Vector2(0f, ShownScroll);

        for (int link = 0; link < Layout.Links.Length; link++)
        {
            foreach (PageArea area in Layout.Links[link].Areas)
            {
                if (area.Contains(place))
                {
                    SelectedLink = link;
                    return link;
                }
            }
        }

        return null;
    }

    private bool Shows(int link)
    {
        const float Tolerance = 0.01f;
        PageLink area = Layout.Links[link];
        return area.Top >= Scroll - Tolerance && area.Bottom <= Scroll + look.ViewHeight + Tolerance;
    }

    private void DropHiddenSelection()
    {
        if (SelectedLink != NoLink && !Shows(SelectedLink))
        {
            SelectedLink = NoLink;
        }
    }

    private void SetScroll(float scroll)
    {
        Scroll = Math.Clamp(scroll, 0f, LastScroll);
    }

    private void FollowScroll(float seconds)
    {
        float rest = Scroll - ShownScroll;
        float nearlyThere = LineHeight * 0.02f;
        ShownScroll = MathF.Abs(rest) < nearlyThere ? Scroll : ShownScroll + (rest * (1f - MathF.Exp(-FollowSpeed * seconds)));
    }

    /// <summary>Where the player was.</summary>
    private readonly record struct Place(int Page, float Scroll, int Link);
}
