using Source191.Cader.Domain;

namespace Source191.Cader.Application.Launch;

/// <summary>
/// The launch rules: the session's name, where it starts and its opening prompt, checked and turned into a
/// <see cref="LaunchPlanResult"/>, a plan or the <see cref="LaunchProblem"/> that refused it.
/// </summary>
public static class LaunchPlanBuilder
{
    public static LaunchPlanResult Build(LaunchRequest request, FolderPath worktreeRoot, Func<string, bool> folderExists)
    {
        return SessionName.Validate(request.NameText) switch
        {
            SessionNameValidation.Valid valid => Build(request, valid.Name, worktreeRoot, folderExists) switch
            {
                LaunchPlanResult.Planned planned => Described(planned.Plan, request.DescriptionText),
                LaunchPlanResult.Refused refused => refused,
            },
            SessionNameValidation.Refused refused => new LaunchPlanResult.Refused(new LaunchProblem.InvalidName(refused.Problem)),
        };
    }

    private static LaunchPlanResult Build(LaunchRequest request, SessionName name, FolderPath worktreeRoot, Func<string, bool> folderExists)
    {
        OpeningPrompt prompt = Blank(request.OpeningPromptText) ? new OpeningPrompt.None() : new OpeningPrompt.Text(request.OpeningPromptText.Trim());
        if (prompt is OpeningPrompt.Text { Words: string text } && text.StartsWith('-'))
        {
            return new LaunchPlanResult.Refused(new LaunchProblem.PromptLooksLikeAnOption());
        }

        // No worktree can be made from a folder that is not a repository, so it starts in the folder whatever Where says.
        if (request.Mode == LaunchMode.CurrentBranch || !request.Repository.IsRepository)
        {
            return new LaunchPlanResult.Planned(new LaunchPlan(request.Repository.Path, name, new LaunchPlace.CurrentBranch(), request.Base, prompt, request.Repository, request.BeforeBranching));
        }

        if (!WorktreeSlug.TryParse(name.Value, out WorktreeSlug? slug))
        {
            return new LaunchPlanResult.Refused(new LaunchProblem.WorktreeNeedsLetters());
        }

        PlannedWorktree worktree = PlannedWorktree.For(worktreeRoot, request.Repository.Path, slug);
        LaunchPlace place = folderExists(worktree.Path.Value) ? new LaunchPlace.ExistingWorktree(worktree) : new LaunchPlace.NewWorktree(worktree);

        return new LaunchPlanResult.Planned(new LaunchPlan(worktree.Path, name, place, request.Base, prompt, request.Repository, request.BeforeBranching));
    }

    private static LaunchPlanResult Described(LaunchPlan plan, string text)
    {
        if (Blank(text))
        {
            return new LaunchPlanResult.Planned(plan);
        }

        return SessionDescription.Validate(text) switch
        {
            SessionDescriptionValidation.Valid valid => new LaunchPlanResult.Planned(plan with { Description = new OptionalDescription.Given(valid.Description) }),
            SessionDescriptionValidation.Refused refused => new LaunchPlanResult.Refused(new LaunchProblem.InvalidDescription(refused.Problem)),
        };
    }

    private static bool Blank(string text) => string.IsNullOrWhiteSpace(text);
}