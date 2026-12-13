using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Reporting;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Collections.Frozen;
using System.Diagnostics;

namespace Source191.Cader.Tui;

/// <summary>
/// Every effect that needs a dialog, for every tab. Each flow asks its question, then hands the answer back through
/// the reducer or dispatches the effect it settles on; the work itself is always a handler's.
/// </summary>
public sealed class DialogEffects(RepositoryCatalogue catalogue, IRecentRepositories recent, TrustRecords trust, IFolders folders, CurrentSettings settings, SolutionFinder solutions, UpdateCheck updates, InstallKind installed, PackagedNotes packaged, DeleteSessionHandler deleteSession, RemoveWorktreeHandler removeWorktree, ProblemReports reports, IProcessRegistry processes, EditorPresets presets, TimeProvider clock, BaseFetches fetches, SettingsReset reset, TidyUpLines tidyUpLines)
{
    /// <summary>One flow per dialog effect, keyed by the effect's type; <see cref="Handles"/> lets <c>DialogEffectsShould</c> check the set is complete.</summary>
    private static readonly FrozenDictionary<Type, Action<DialogEffects, IEffectContext, ViewEffect>> Flows = new Dictionary<Type, Action<DialogEffects, IEffectContext, ViewEffect>>
    {
        [typeof(ShowHelp)] = (_, context, _) => HelpDialog.Show(context.App, context.Diagnostics, Wording.KeysTitle, context.HelpText),
        [typeof(OpenLaunchWizard)] = (self, context, _) => self.StartSession(context, new WizardOrigin.Anywhere()),
        [typeof(StartSessionIn)] = (self, context, effect) => self.StartSession(context, WizardOrigin.In(((StartSessionIn)effect).Row.Path)),
        [typeof(AskForNewName)] = (_, context, effect) => Rename(context, ((AskForNewName)effect).Session),
        [typeof(AskForDescription)] = (_, context, effect) => Describe(context, (AskForDescription)effect),
        [typeof(AskForAccountLabel)] = (_, context, effect) => RenameAccount(context, ((AskForAccountLabel)effect).Account),
        [typeof(CloseEmptyTerminals)] = (_, context, effect) => ConfirmCloseEmpty(context, (CloseEmptyTerminals)effect),
        [typeof(DeleteSession)] = (self, context, effect) => self.ConfirmDelete(context, (DeleteSession)effect),
        [typeof(ConfirmForceRemove)] = (_, context, effect) => ConfirmForce(context, (ConfirmForceRemove)effect),
        [typeof(ConfirmDeleteBranch)] = (_, context, effect) => ConfirmDeleteBranchRow(context, ((ConfirmDeleteBranch)effect).Branch),
        [typeof(RemoveWorktree)] = (self, context, effect) => self.Remove(context, (RemoveWorktree)effect),
        [typeof(FindSolution)] = (self, context, effect) => self.OpenSolutionOf(context, (FindSolution)effect),
        [typeof(EditSetting)] = (self, context, effect) => self.EditSettings(context, ((EditSetting)effect).Scope),
        [typeof(AskToReset)] = (self, context, effect) => self.ConfirmReset(context, ((AskToReset)effect).Target),
        [typeof(SelfUpdate)] = (self, context, _) => self.ConfirmUpdate(context),
        [typeof(ShowProblemReport)] = (self, context, effect) => self.ReportProblem(context, (ShowProblemReport)effect),
        [typeof(ShowMemory)] = (self, context, effect) => self.ShowMemoryOf(context, (ShowMemory)effect),
        [typeof(ClearDiagnosticLog)] = (_, context, effect) => ConfirmClearLog(context, (ClearDiagnosticLog)effect),
        [typeof(OpenTidyUp)] = (self, context, effect) => self.TidyUpFrom(context, (OpenTidyUp)effect),
    }.ToFrozenDictionary();

    /// <summary>Whether an effect of this type has a dialog flow.</summary>
    public static bool Handles(Type effectType) => Flows.ContainsKey(effectType);

    internal void Show(IEffectContext context, ViewEffect effect)
    {
        if (Flows.TryGetValue(effect.GetType(), out Action<DialogEffects, IEffectContext, ViewEffect>? flow))
        {
            flow(this, context, effect);
            return;
        }

        context.ShowMessage(new StatusMessage.NoDialogFor(effect.GetType().Name));
    }

    /// <summary>
    /// Back on the UI thread after a start Claude Code refused as untrusted: while the console is in front, say where the repository is
    /// and how to come back, and open a tab there on the first button. The red line stays unless that tab is opened.
    /// </summary>
    private static StatusMessage AskToTrust(IEffectContext context, StartSessionOutcome.NotTrusted untrusted)
    {
        if (!context.InFront || !Confirm.Ask(context.App, context.Diagnostics, DialogName.UntrustedStart, Wording.UntrustedStartTitle, Wording.UntrustedStartMessage(untrusted), [.. Wording.UntrustedStartButtons]))
        {
            return new StatusMessage.Reported(untrusted);
        }

        OpenTrustTab trust = new(untrusted.Repository, TrustReturn.NewSession);
        context.Dispatch(trust);

        return new StatusMessage.Working(trust);
    }

    /// <summary>Back on the UI thread after a removal: ask about the branch it left, and delete it on a yes.</summary>
    private static StatusMessage AskAboutBranch(IEffectContext context, Outcome removal, BranchToConfirm branch, bool createdHere)
    {
        if (!Confirm.Ask(context.App, context.Diagnostics, DialogName.DeleteBranch, Wording.DeleteBranchTitle, Wording.DeleteBranchQuestion(branch, createdHere), [.. Wording.DeleteBranchButtons]))
        {
            return new StatusMessage.BranchKept(removal);
        }

        DeleteBranch deleteBranch = new(branch);
        context.Dispatch(deleteBranch, deleted => new StatusMessage.Followed(removal, deleted));

        return new StatusMessage.Working(deleteBranch);
    }

    /// <summary>d on a branch row: the same question and buttons as the branch a removal leaves, and the same DeleteBranch on a yes.</summary>
    private static void ConfirmDeleteBranchRow(IEffectContext context, BranchToConfirm branch)
    {
        if (!Confirm.Ask(context.App, context.Diagnostics, DialogName.DeleteBranch, Wording.DeleteBranchTitle, Wording.DeleteBranchRowQuestion(branch), [.. Wording.DeleteBranchButtons]))
        {
            context.ShowMessage(new StatusMessage.Kept());
            return;
        }

        context.Dispatch(new DeleteBranch(branch));
    }

    private static void Rename(IEffectContext context, Session.Background session)
    {
        ViewInput answered = NameDialog.Show(context.App, context.Diagnostics, DialogName.Rename, Wording.RenameTitle, Wording.RenamePrompt(session.Name), Wording.NameBoxCaption, Wording.NameBoxHint, Wording.Name(session.Name)) switch
        {
            TypedAnswer.Typed typed => new RenameConfirmed(session, typed.Text),
            TypedAnswer.Cancelled => new RenameCancelled(session),
        };
        context.Reduce(answered);
    }

    private static void Describe(IEffectContext context, AskForDescription ask)
    {
        switch (NameDialog.Show(context.App, context.Diagnostics, DialogName.Description, Wording.DescriptionTitle, Wording.DescriptionPrompt(ask.Name), Wording.DescriptionBoxCaption, Wording.DescriptionBoxHint, Wording.DescriptionText(ask.Current)))
        {
            case TypedAnswer.Typed typed:
                context.Reduce(new DescriptionConfirmed(ask.Job, ask.Name, typed.Text));
                break;
            case TypedAnswer.Cancelled:
                context.ShowMessage(new StatusMessage.Kept());
                break;
            default:
                throw new UnreachableException();
        }
    }

    private static void RenameAccount(IEffectContext context, KnownAccount account)
    {
        ViewInput answered = NameDialog.Show(context.App, context.Diagnostics, DialogName.AccountLabel, Wording.AccountLabelTitle, Wording.AccountLabelPrompt(account), Wording.NameBoxCaption, Wording.NameBoxHint, account.Label.Value) switch
        {
            TypedAnswer.Typed typed => new AccountLabelConfirmed(account, typed.Text),
            TypedAnswer.Cancelled => new AccountLabelCancelled(),
        };
        context.Reduce(answered);
    }

    private static void ConfirmCloseEmpty(IEffectContext context, CloseEmptyTerminals close)
    {
        string question = Wording.CloseEmptyQuestion([.. close.Sessions.Select(session => session.Name)]);
        if (!Confirm.Ask(context.App, context.Diagnostics, DialogName.CloseEmpty, Wording.CloseEmptyTitle, question, [.. Wording.CloseEmptyButtons]))
        {
            context.ShowMessage(new StatusMessage.Kept());
            return;
        }

        context.Dispatch(close);
    }

    /// <summary>The question names the files as the tab last read them; the handler deletes whatever is there when Delete is chosen.</summary>
    private static void ConfirmClearLog(IEffectContext context, ClearDiagnosticLog clear)
    {
        if (!Confirm.Ask(context.App, context.Diagnostics, DialogName.ClearLog, Wording.ClearLogTitle, Wording.ClearLogQuestion(clear.Files), [.. Wording.DeleteButtons]))
        {
            context.ShowMessage(new StatusMessage.Kept());
            return;
        }

        context.Dispatch(clear);
    }

    private static void ConfirmForce(IEffectContext context, ConfirmForceRemove confirm)
    {
        TypedAnswer answer = TypedConfirmationDialog.Show(
            context.App,
            context.Diagnostics,
            confirm.Row.Placement switch { Placement.Folder => DialogName.ForceRemove, Placement.NoFolder => DialogName.ForceDeleteBranch },
            Wording.ForceTitle(confirm.Row.Placement),
            Wording.ForceWarning(confirm.Row),
            Wording.ForceHint(confirm.Row.Placement),
            confirm.ConfirmationText);
        ViewInput answered = answer switch
        {
            TypedAnswer.Typed typed => new ForceConfirmed(confirm.Row, confirm.ConfirmationText, typed.Text),
            TypedAnswer.Cancelled => new ForceCancelled(confirm.Row),
        };
        context.Reduce(answered);
    }

    /// <summary>
    /// With a newer release recorded, offers it at once with what changed and makes no request. Otherwise has the update check
    /// ask for the newest release off the UI thread, its answer, a newly found release included, going to the status line
    /// (with the check off it says so at once and makes no request), and opens the running version's notes at once, so the
    /// answer arrives behind them; notes not read yet or unreadable open nothing.
    /// </summary>
    private void ConfirmUpdate(IEffectContext context)
    {
        if (updates.Status is UpdateStatus.Available available)
        {
            context.ShowMessage(AskToUpdate(context, SelfUpdate.Offer(available, installed, updates.Notes, updates.OwnNotes)));
            return;
        }

        if (SelfUpdate.Asks(updates.Status))
        {
            context.RunInBackground(new StatusMessage.Working(new SelfUpdate()), updates.AskAsync, answer => SelfUpdate.Answer(updates.Status, answer));
        }
        else
        {
            context.ShowMessage(SelfUpdate.Answer(updates.Status, new UpdateAnswer.Unreachable()));
        }

        if (packaged.Shown is RunningNotes.Read read)
        {
            WhatsNewDialog.ShowNotes(context.App, context.Diagnostics, Wording.WhatsNewAfterUpdateTitle(read.Running), Wording.WhatsNewIn(read.Notes, read.Running));
        }
    }

    /// <summary>
    /// Asks before the update, then dispatches it; only a tab that opened makes the screen quit, so this process releases its
    /// files, and a missing winget leaves the console running with the reason on the status line.
    /// </summary>
    private static StatusMessage AskToUpdate(IEffectContext context, UpdateOffer offer)
    {
        string title = Wording.WhatsNewBeforeUpdateTitle(offer.Current, offer.Newest);
        if (!WhatsNewDialog.AskBeforeUpdate(context.App, context.Diagnostics, title, Wording.WhatsNewBeforeUpdate(offer)))
        {
            return StatusMessage.None;
        }

        StartUpdate start = new(offer.Current, offer.Newest);
        context.Dispatch(start, outcome =>
        {
            if (outcome is UpdateStartedOutcome)
            {
                context.Reduce(new UpdateTabOpened());
            }

            return new StatusMessage.Reported(outcome);
        });

        return new StatusMessage.Working(start);
    }

    /// <summary>How the wizard opened on this origin fits the screen; a screen too small for it is refused on the status line.</summary>
    internal static WizardFit FitOrRefuse(IEffectContext context, int columns, int rows, WizardOrigin origin)
    {
        WizardFit fit = WizardFit.For(columns, rows, chooser: origin is WizardOrigin.Anywhere);
        if (fit is WizardFit.TooSmall small)
        {
            context.ShowMessage(new StatusMessage.WizardTooSmall(small.NeededColumns, small.NeededRows, columns, rows));
        }

        return fit;
    }

    private void StartSession(IEffectContext context, WizardOrigin origin)
    {
        if (FitOrRefuse(context, context.App.Screen.Width, context.App.Screen.Height, origin) is not WizardFit.Fits fits)
        {
            return;
        }

        switch (LaunchWizardDialog.Show(context.App, context.Diagnostics, clock, catalogue, recent, trust, folder => context.Dispatch(new OpenTrustTab(folder, TrustReturn.Wizard)), folders, settings.Value, origin, fetches, fits))
        {
            case WizardEffect.Launch launch:
                context.Dispatch(
                    new StartSession(launch.Plan),
                    outcome => outcome is StartSessionOutcome.NotTrusted untrusted ? AskToTrust(context, untrusted) : new StatusMessage.Reported(outcome));
                break;
            case WizardEffect.Close:
                break;
            default:
                throw new UnreachableException();
        }
    }

    /// <summary>A setting's dialog over the settings saved now; a save is dispatched, so the status line confirms it and the refresh after it uses the new values.</summary>
    private void EditSettings(IEffectContext context, SettingsScope scope)
    {
        switch (SettingsDialog.Show(context.App, context.Diagnostics, settings.Value, scope, folders.DirectoryExists, folders.FileExists, presets))
        {
            case SettingsEffect.Save save:
                context.Dispatch(new SaveSettings(save.Settings, scope));
                break;
            case SettingsEffect.Close:
                break;
            default:
                throw new UnreachableException();
        }
    }

    /// <summary>Asks with what would change, over the settings saved now; a setting already at its default is only said to be.</summary>
    private void ConfirmReset(IEffectContext context, ResetTarget target)
    {
        switch (reset.Decide(settings.Value, target))
        {
            case ResetDecision.Ask ask:
                AskToReset(context, ask);
                break;
            case ResetDecision.AlreadyDefault already:
                context.ShowMessage(new StatusMessage.AlreadyDefault(already.Target));
                break;
            default:
                throw new UnreachableException();
        }
    }

    private static void AskToReset(IEffectContext context, ResetDecision.Ask ask)
    {
        if (!Confirm.Ask(context.App, context.Diagnostics, DialogName.ResetSettings, Wording.ResetTitle(ask.Target), Wording.ResetQuestion(ask), [.. Wording.ResetButtons]))
        {
            context.ShowMessage(new StatusMessage.Kept());
            return;
        }

        context.Dispatch(new ResetSettings(ask.Target));
    }

    private void ConfirmDelete(IEffectContext context, DeleteSession deletion)
    {
        Session.Background session = deletion.Session;
        if (!Confirm.Ask(context.App, context.Diagnostics, DialogName.DeleteSession, Wording.DeleteSessionTitle, Wording.DeleteSessionQuestion(session.Name), [.. Wording.DeleteButtons]))
        {
            return;
        }

        context.RunInBackground(
            new StatusMessage.Working(deletion),
            token => deleteSession.DeleteAsync(session, forced: false, token),
            outcome => outcome is DeleteSessionOutcome.BranchNotMerged unmerged
                ? AskAboutBranch(context, outcome, unmerged.Branch, createdHere: true)
                : new StatusMessage.Reported(outcome));
    }

    private void Remove(IEffectContext context, RemoveWorktree remove)
    {
        context.RunInBackground(
            new StatusMessage.Working(remove),
            token => removeWorktree.RemoveAsync(remove.Row, remove.Forced, token),
            outcome => outcome is RemoveWorktreeOutcome.BranchKept kept
                ? AskAboutBranch(context, outcome, kept.Branch, kept.CreatedHere)
                : new StatusMessage.Reported(outcome));
    }

    /// <summary>
    /// Builds the lines off the UI thread from the latest scan and listing; back on it, says why there is nothing to show,
    /// or shows the dialog and dispatches the removal of what was ticked.
    /// </summary>
    private void TidyUpFrom(IEffectContext context, OpenTidyUp open) => context.RunInBackground(new StatusMessage.Working(open), tidyUpLines.BuildAsync, build => build switch
    {
        TidyUpBuild.NotScannedYet => new StatusMessage.NotScannedYet(),
        TidyUpBuild.NothingToTidy => new StatusMessage.NothingToTidy(),
        TidyUpBuild.Lines lines => AskWhatToTidy(context, lines.All),
    });

    private static StatusMessage AskWhatToTidy(IEffectContext context, IReadOnlyList<TidyLine> lines) => TidyUpDialog.Show(context.App, context.Diagnostics, lines) switch
    {
        TidyUpEffect.Remove remove => Dispatched(context, new TidyUp(remove.Lines)),
        TidyUpEffect.NothingTicked => new StatusMessage.NothingTicked(),
        TidyUpEffect.Close or TidyUpEffect.None => StatusMessage.None,
    };

    /// <summary>Builds the report off the UI thread; back on it, the dialog shows it, and opening or copying is dispatched.</summary>
    private void ReportProblem(IEffectContext context, ShowProblemReport show) => context.RunInBackground(new StatusMessage.Working(show), _ => reports.BuildAsync(), report => AskAboutReport(context, report));

    private StatusMessage AskAboutReport(IEffectContext context, ProblemReport report)
    {
        ProblemReportEffect answer = ProblemReportDialog.Show(context.App, context.Diagnostics, report, reports.DefaultTitle);

        return answer switch
        {
            ProblemReportEffect.Open open => Dispatched(context, new OpenProblemReport(open.Title, report)),
            ProblemReportEffect.Copy copy => Dispatched(context, new CopyProblemReport(copy.Title, report)),
            _ => StatusMessage.None,
        };
    }

    private static StatusMessage.Working Dispatched(IEffectContext context, ViewEffect effect)
    {
        context.Dispatch(effect);

        return new StatusMessage.Working(effect);
    }

    /// <summary>Measures the session's tree off the UI thread (a snapshot of the whole table), then shows the breakdown; a process gone since the listing reads as nothing to measure.</summary>
    private void ShowMemoryOf(IEffectContext context, ShowMemory show)
    {
        context.RunInBackground(
            new StatusMessage.Working(show),
            _ => Task.FromResult(ProcessTree.Under(show.ProcessId, processes.Snapshot(), processes.UsageOf)),
            lookup => lookup switch
            {
                ProcessTreeLookup.Found found => ShowBreakdown(context, MemoryBreakdown.Of(show.Session.Name, found.Tree)),
                ProcessTreeLookup.NotMeasurable => new StatusMessage.NothingToMeasure(show.Session.Name),
            });
    }

    private static StatusMessage ShowBreakdown(IEffectContext context, MemoryBreakdown breakdown)
    {
        MemoryDialog.Show(context.App, context.Diagnostics, Wording.MemoryDialogTitle(breakdown.SessionName), Wording.MemoryBreakdownLines(breakdown));

        return StatusMessage.None;
    }

    /// <summary>Looks off the UI thread; back on it, one solution opens, none says so, and several are asked about.</summary>
    private void OpenSolutionOf(IEffectContext context, FindSolution find)
    {
        context.RunInBackground(
            new StatusMessage.Working(find),
            _ => Task.FromResult(solutions.Find(find.Folder, find.RepositoryName)),
            search => search switch
            {
                SolutionSearch.One one => Open(context, one.File),
                SolutionSearch.Several several => ChooseSolution(context, find, several.Files),
                _ => new StatusMessage.NoSolution(find.Folder.Name),
            });
    }

    private static StatusMessage ChooseSolution(IEffectContext context, FindSolution find, IReadOnlyList<string> files)
    {
        return ChooseSolutionDialog.Show(context.App, context.Diagnostics, find.Folder, files) switch
        {
            SolutionChoice.Chosen chosen => Open(context, chosen.File),
            SolutionChoice.NoneChosen => StatusMessage.None,
        };
    }

    private static StatusMessage.Working Open(IEffectContext context, string file)
    {
        OpenSolution open = new(file);
        context.Dispatch(open);

        return new StatusMessage.Working(open);
    }
}