using Source191.Cader.Application;
using Source191.Cader.Application.Views;

namespace Source191.Cader.HeadlessTerminal.Tests;

public sealed class SmokeScriptShould
{
    private const string Worktree = "Northwind.Smoke-smoke";
    private const string Escape = "\u001b";
    private const string F3 = "\u001bOR";
    private const string Down = "\u001b[B";
    private const string Right = "\u001b[C";
    private const string Left = "\u001b[D";

    private static readonly IReadOnlyList<SmokeStep> Steps = SmokeScript.Build(Worktree);

    [Fact]
    public void WaitForEachDialogsTabTitleAndForTheMainTitleAfterItCloses()
    {
        string[] titles = [.. Steps.Select(step => step.Marker).OfType<CaptureMarker.Title>().Select(title => title.Text)];

        titles.ShouldBe(
        [
            Wording.TabTitleDuring(DialogName.Keys), Wording.TabTitle,
            Wording.TabTitleDuring(DialogName.NewSession), Wording.TabTitle,
            Wording.TabTitleDuring(DialogName.ProblemReport), Wording.TabTitle,
            Wording.TabTitleDuring(DialogName.Settings), Wording.TabTitleDuring(DialogName.FolderPicker), Wording.TabTitleDuring(DialogName.Settings), Wording.TabTitle,
            Wording.TabTitleDuring(DialogName.Settings), Wording.TabTitleDuring(DialogName.FilePicker), Wording.TabTitleDuring(DialogName.Settings), Wording.TabTitle,
            Wording.TabTitleDuring(DialogName.Settings), Wording.TabTitle,
            Wording.TabTitleDuring(DialogName.Settings), Wording.TabTitle,
            Wording.TabTitleDuring(DialogName.Keys), Wording.TabTitle,
            Wording.TabTitleDuring(DialogName.TidyUp), Wording.TabTitle,
            Wording.TabTitleDuring(DialogName.ForceRemove), Wording.TabTitle,
            Wording.TabTitle,
            Wording.TabTitleDuring(DialogName.OpenSolution), Wording.TabTitle,
        ]);
    }

    [Fact]
    public void RecogniseEachViewByAColumnOnlyThatViewHas()
    {
        string[] sessions = [.. Wording.SessionsColumns.Select(column => column.Name)];
        string[] worktrees = [.. Wording.WorktreesColumns.Select(column => column.Name)];
        string[] texts = [.. Steps.Select(step => step.Marker).OfType<CaptureMarker.ScreenText>().Select(text => text.Text)];

        texts.Length.ShouldBe(11);
        texts[0].ShouldBeOneOf(sessions);
        texts[0].ShouldNotBeOneOf(worktrees);
        texts[1].ShouldBe(Wording.WizardBeforeBranchingCaption, "the wizard's Before branching choice must fit the dialog");
        texts[2].ShouldBe("Nothing", "its last choice is the bottom of the selector");
        texts[3].ShouldBe("SETTING", "the Config tab is recognised by a column neither other view has");
        texts[4].ShouldBe(Wording.BeforeBranchingCaption);
        texts[5].ShouldBe("Nothing");
        texts[6].ShouldBe(Wording.RefreshCaption, "the Sessions refresh dialog shows its caption over its one box");
        texts[7].ShouldBeOneOf(worktrees);
        texts[7].ShouldNotBeOneOf(sessions);
        texts[8].ShouldBe(", selected: ", "the scan has finished once the table's title names a selection; the WORKTREE cell no longer shows the folder name");
        texts[9].ShouldBe($"New session in {Worktree}", "the fixed-folder wizard is recognised by its own title");
        texts[10].ShouldBe(texts[0]);
    }

    [Fact]
    public void SendTheKeysWordingGivesForEachHintInOrder()
    {
        string[] keys = [.. Steps.Select(step => step.Keys)];

        keys.ShouldBe(
        [
            Key(Wording.SessionsKeys, "Help"), Escape,
            Key(Wording.SessionsKeys, "New session"), string.Empty, string.Empty, Escape,
            Key(Wording.SessionsKeys, "Report"), Escape,
            Right + Right, Key(Wording.ConfigKeys, "Edit"), F3, Escape, Escape,
            Key(Wording.ConfigKeys, "Filter") + "with", "\r", Key(Wording.ConfigKeys, "Edit"), Down + Down + Down + Down + " " + F3, Escape, Escape,
            Key(Wording.ConfigKeys, "Filter") + "branching", "\r", Key(Wording.ConfigKeys, "Edit"), string.Empty, string.Empty, Escape,
            Key(Wording.ConfigKeys, "Filter") + "Sessions", "\r", Key(Wording.ConfigKeys, "Edit"), string.Empty, Escape,
            Left, string.Empty,
            Key(Wording.WorktreesKeys, "Help"), Escape,
            Key(Wording.WorktreesKeys, "Tidy up"), Escape,
            Key(Wording.WorktreesKeys, "Filter") + Worktree, "\r",
            Key(Wording.WorktreesKeys, "Force remove"), Escape,
            Key(Wording.WorktreesKeys, "New session"), Escape,
            Key(Wording.WorktreesKeys, "Open solution"), Escape,
            Left,
            Key(Wording.SessionsKeys, "Quit"),
        ]);
    }

    [Fact]
    public void SendEnterAndDForceRemoveWithoutAMarkerOfTheirOwn()
    {
        Steps[37].Marker.ShouldBe(CaptureMarker.Nothing);
        Steps[38].Marker.ShouldBe(CaptureMarker.Nothing);
    }

    [Fact]
    public void EndTheConfigFilterAndEditTheRowWithoutAMarkerOfTheirOwn()
    {
        Steps[14].Marker.ShouldBe(CaptureMarker.Nothing);
        Steps[15].Marker.ShouldBe(CaptureMarker.Nothing);
        Steps[20].Marker.ShouldBe(CaptureMarker.Nothing);
        Steps[21].Marker.ShouldBe(CaptureMarker.Nothing);
        Steps[26].Marker.ShouldBe(CaptureMarker.Nothing);
        Steps[27].Marker.ShouldBe(CaptureMarker.Nothing);
    }

    [Fact]
    public void ChooseCustomTheLastEditorBeforeBrowsingForAFile()
    {
        Enum.GetValues<Source191.Cader.Domain.EditorPreset>()[^1].ShouldBe(Source191.Cader.Domain.EditorPreset.Custom, "the smoke reaches Custom by Down presses from the first choice");
        Steps[16].Keys.ShouldEndWith(" " + F3);
    }

    [Fact]
    public void AllowAMinuteForTheColdStartAndTheWorktreeScanAndTwentySecondsForTheRest()
    {
        TimeSpan[] timeouts = [.. Steps.Select(step => step.Timeout)];

        timeouts[0].ShouldBe(TimeSpan.FromSeconds(60));
        timeouts[32].ShouldBe(TimeSpan.FromSeconds(60));
        timeouts.Where((_, index) => index is not 0 and not 32).ShouldAllBe(timeout => timeout == TimeSpan.FromSeconds(20));
    }

    [Fact]
    public void OpenWhatsNewWithTheUpdateKeyAndCloseItWithEsc()
    {
        IReadOnlyList<SmokeStep> steps = SmokeScript.WhatsNewBeforeUpdate();

        steps.Select(step => step.Keys).ShouldBe([Key(Wording.SessionsKeys, "Update"), Escape, Key(Wording.SessionsKeys, "Quit")]);
        steps[1].Marker.ShouldBe(new CaptureMarker.Title(Wording.TabTitleDuring(DialogName.WhatsNew)));
        steps[2].Marker.ShouldBe(new CaptureMarker.Title(Wording.TabTitle));
    }

    [Fact]
    public void SayTheUpdateOnTheStatusLineThenShowWhatsNewOnTheUpdateKey()
    {
        IReadOnlyList<SmokeStep> steps = SmokeScript.WhatsNewOnStart();

        steps.Select(step => step.Keys).ShouldBe([Key(Wording.SessionsKeys, "Update"), Escape, Key(Wording.SessionsKeys, "Quit")]);
        steps[0].Marker.ShouldBe(new CaptureMarker.ScreenText(": press U to see what's new."), "the console opens at once and the status line says it was updated");
        steps[1].Marker.ShouldBe(new CaptureMarker.Title(Wording.TabTitleDuring(DialogName.WhatsNew)));
        steps[2].Marker.ShouldBe(new CaptureMarker.Title(Wording.TabTitle));
    }
    [Fact]
    public void TranslateTheNamedKeysToWhatATerminalSends()
    {
        SmokeScript.KeyFor([new KeyHelp(Source191.Cader.Application.Views.Key.Escape, "Back", "back", Tip: "Go back.")], "Back").ShouldBe(Escape);
        SmokeScript.KeyFor([new KeyHelp(Source191.Cader.Application.Views.Key.Enter, "Go", "go", Tip: "Go there.")], "Go").ShouldBe("\r");
        SmokeScript.KeyFor([new KeyHelp(Source191.Cader.Application.Views.Key.Of(','), "Settings", "settings", Tip: "Edit the settings.")], "Settings").ShouldBe(",");
    }

    [Fact]
    public void StepToATabWithTheArrowsTheHelpGives()
    {
        SmokeScript.TabKeys(Wording.SessionsKeys, ConsoleTab.Sessions, ConsoleTab.Config).ShouldBe(Right + Right);
        SmokeScript.TabKeys(Wording.ConfigKeys, ConsoleTab.Config, ConsoleTab.Worktrees).ShouldBe(Left);
        SmokeScript.TabKeys(Wording.WorktreesKeys, ConsoleTab.Worktrees, ConsoleTab.Sessions).ShouldBe(Left);
    }

    [Fact]
    public void TakeTheFirstKeyWithAHint()
    {
        SmokeScript.KeyFor([new KeyHelp(Source191.Cader.Application.Views.Key.Of('w'), "Sessions", "back", Tip: "Go back."), new KeyHelp(Source191.Cader.Application.Views.Key.Escape, "Sessions", "back", Tip: "Go back.")], "Sessions").ShouldBe("w");
    }

    [Fact]
    public void NameTheHintItCouldNotFind()
    {
        InvalidOperationException missing = Should.Throw<InvalidOperationException>(() => SmokeScript.KeyFor(Wording.SessionsKeys, "Teleport"));

        missing.Message.ShouldContain("\"Teleport\"");
    }

    private static string Key(IReadOnlyList<KeyHelp> keys, string hint)
    {
        string key = keys.First(help => help.Hint == hint).Key;

        return key switch
        {
            "esc" => Escape,
            "enter" => "\r",
            _ => key,
        };
    }
}