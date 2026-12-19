using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text.RegularExpressions;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>
/// The conventions CLAUDE.md states for the code under src that no analyser holds, read from the syntax tree so a comment,
/// a string holding <c>!=</c> or a doc comment naming a keyword is not mistaken for code.
/// </summary>
public sealed class SourceConventionsShould
{
    private const string CoreFolder = @"src\Source191.Cader.Core\";
    private const string ApplicationFolder = @"src\Source191.Cader.Core\Application";
    private const string SharedSnapshotFile = @"src\Source191.Cader.Core\Application\SharedSnapshot.cs";

    private static readonly string[] ArgumentExceptionFiles =
    [
        @"src\Source191.Cader.Infrastructure\Claude\ClaudeSettings.cs",
    ];

    private static readonly string[] OpenHierarchies =
    [
        "Outcome", "DiagnosticEvent", "ViewEffect", "ViewInput", "StatusMessage", "LaunchProblem", "WizardProblem", "WizardInput",
    ];

    private static readonly string[] StateFileRecords = ["UserConfig", "EditorSetting", "TabFile", "UpdateCheckFile", "LastRunFile"];

    private static readonly string[] AmericanWords =
    [
        "color", "colors", "colored", "behavior", "center", "centered", "canceled", "favorite", "gray", "initialize",
        "initialized", "organize", "analyze", "catalog", "normalize", "recognize", "customize", "disk",
    ];

    private static readonly Regex AmericanWord = new($@"\b({string.Join('|', AmericanWords)})\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    [Fact]
    public void UseNoNullForgivingOperator()
    {
        List<string> offenders = [.. Find(["src"], item => item.AsNode() is PostfixUnaryExpressionSyntax postfix && postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression)).Select(Describe)];

        offenders.ShouldBeEmpty($"{offenders.Count} uses of the null-forgiving operator:{Environment.NewLine}{string.Join(Environment.NewLine, offenders)}");
    }

    [Fact]
    public void KeepVolatileInsideSharedSnapshot()
    {
        List<string> files = [.. Find(["src"], item => item.IsToken && item.IsKind(SyntaxKind.VolatileKeyword)).Select(found => found.RelativePath).Distinct(StringComparer.Ordinal)];

        files.ShouldBe([SharedSnapshotFile]);
    }

    [Fact]
    public void CatchArgumentExceptionOnlyWhereNamed()
    {
        List<string> files = [.. Find(["src"], item => item.AsNode() is CatchDeclarationSyntax { Type: var type } && type.ToString() is "ArgumentException" or "System.ArgumentException")
            .Select(found => found.RelativePath)
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];

        files.ShouldBe([.. ArgumentExceptionFiles.Order(StringComparer.Ordinal)]);
    }

    /// <summary>The uninstall names every file and folder the state store writes, so removing the settings leaves nothing behind.</summary>
    [Fact]
    public void RemoveEveryStateFileOnUninstall()
    {
        string store = File.ReadAllText(Path.Combine(RepositoryFolder.Root(), @"src\Source191.Cader.Infrastructure\State\JsonFileStore.cs"));
        string script = File.ReadAllText(Path.Combine(RepositoryFolder.Root(), "install.ps1"));
        string removed = script[script.IndexOf("function Remove-CaderSettings", StringComparison.Ordinal)..];

        string[] written = [.. Regex.Matches(store, "Path\\.Combine\\(folder, \"([^\"]+)\"\\)").Select(match => match.Groups[1].Value)];

        written.Length.ShouldBeGreaterThan(5);
        written.Where(name => !removed.Contains($"'{name}'", StringComparison.Ordinal)).ShouldBeEmpty();
    }

    /// <summary>
    /// The times that stay beside the code they limit: how late, slow or long is too much, how long something may take to
    /// settle, how long something stays on screen, and how long something saved is kept. A refresh or a cache's life belongs in RefreshTimes.
    /// </summary>
    private static readonly string[] LocalTimes =
    [
        "ConfirmedProcess.Rounding",
        "ConsoleRecovery.SettleTime",
        "GitHubClient.Timeout",
        "Heartbeat.Freeze",
        "Heartbeat.Interval",
        "Heartbeat.Sleep",
        "Heartbeat.Stall",
        "PeriodicCounts.Every",
        "RecordedProcessRunner.Slow",
        "RefreshCounts.Slow",
        "SessionDescriptionPruning.KeptUnlisted",
        "StartFacts.StartUpTime",
        "StatusLayout.SuccessShownFor",
        "TabRegistration.PendingGracePeriod",
        "TidyRules.FinishedFor",
        "WorktreeRemover.BetweenAttempts",
    ];

    [Fact]
    public void KeepRefreshTimesTogether()
    {
        string[] fields =
        [
            .. Find(["src"], item => item.AsNode() is FieldDeclarationSyntax { Declaration.Type: IdentifierNameSyntax { Identifier.ValueText: "TimeSpan" } } field && field.Modifiers.Any(SyntaxKind.StaticKeyword))
                .Select(found => $"{Path.GetFileNameWithoutExtension(found.RelativePath)}.{Regex.Match(found.Text, @"TimeSpan (\w+) =").Groups[1].Value}")
                .Where(name => !name.StartsWith("RefreshTimes.", StringComparison.Ordinal))
                .Order(StringComparer.Ordinal),
        ];

        fields.ShouldBe(LocalTimes);
    }

    [Fact]
    public void GiveNoParameterADefaultValue()
    {
        List<string> offenders = [.. Find(["src"], IsParameterWithDefaultValue).Select(Describe)];

        offenders.ShouldBeEmpty($"{offenders.Count} parameters with a default value:{Environment.NewLine}{string.Join(Environment.NewLine, offenders)}");
    }

    private static bool IsParameterWithDefaultValue(SyntaxNodeOrToken item)
    {
        bool hasDefault = item.AsNode() is ParameterSyntax { Default: not null };

        return hasDefault && !IsStateFileRecordParameter(item.AsNode());
    }

    private static bool IsStateFileRecordParameter(SyntaxNode? parameter)
    {
        RecordDeclarationSyntax? record = parameter?.Parent?.Parent as RecordDeclarationSyntax;

        return record is not null && StateFileRecords.Contains(record.Identifier.Text);
    }

    [Fact]
    public void SpellBritish()
    {
        List<string> offenders = [.. Find(["src"], IsWordingText)
            .SelectMany(found => AmericanWord.Matches(found.Text).Select(match => $"{Describe(found)}: {match.Value}"))];

        offenders.ShouldBeEmpty($"{offenders.Count} American spellings in Wording and the command line:{Environment.NewLine}{string.Join(Environment.NewLine, offenders)}");
    }

    private static bool IsWordingText(SyntaxNodeOrToken item)
    {
        bool isText = item.IsToken && (item.IsKind(SyntaxKind.StringLiteralToken) || item.IsKind(SyntaxKind.InterpolatedStringTextToken) || item.IsKind(SyntaxKind.Utf8StringLiteralToken));
        string? file = item.SyntaxTree?.FilePath;

        return isText && file is not null && IsWordingFile(file);
    }

    private static bool IsWordingFile(string relativePath)
    {
        string name = Path.GetFileName(relativePath);
        bool inApplication = string.Equals(Path.GetDirectoryName(relativePath), ApplicationFolder, StringComparison.Ordinal);

        return inApplication && (name == "CommandLine.cs" || name.StartsWith("Wording", StringComparison.Ordinal));
    }

    /// <summary>
    /// A hierarchy is a <c>closed</c> record, so its switches need no discard arm and a new case fails the build. The open
    /// ones grow a case per feature, with one top-level case per file or a fallback arm the reflection facts rely on
    /// (<c>effects-and-views.md</c>), and stay abstract.
    /// </summary>
    [Fact]
    public void DeclareEveryHierarchyClosedButTheOpenOnes()
    {
        List<string> offenders = [.. Find(["src", "tools"], IsAbstractRecordNotNamedOpen).Select(found => $"{Describe(found)}: {found.Text.Split('\n')[0].Trim()}")];

        offenders.ShouldBeEmpty($"{offenders.Count} abstract records not named open:{Environment.NewLine}{string.Join(Environment.NewLine, offenders)}");
    }

    [Fact]
    public void KeepEveryOpenHierarchyAbstract()
    {
        List<string> open = [.. SourceFiles.Under(CoreFolder)
            .SelectMany(relativePath => SourceFiles.Parse(SourceFiles.Read(relativePath), relativePath).GetRoot().DescendantNodes().OfType<RecordDeclarationSyntax>())
            .Where(record => record.Modifiers.Any(SyntaxKind.AbstractKeyword))
            .Select(record => record.Identifier.Text)
            .Order(StringComparer.Ordinal)];

        open.ShouldBe([.. OpenHierarchies.Order(StringComparer.Ordinal)]);
    }

    private static bool IsAbstractRecordNotNamedOpen(SyntaxNodeOrToken item)
    {
        bool isAbstractRecord = item.AsNode() is RecordDeclarationSyntax record && record.Modifiers.Any(SyntaxKind.AbstractKeyword);
        string file = item.SyntaxTree?.FilePath ?? string.Empty;
        bool isOpen = file.StartsWith(CoreFolder, StringComparison.Ordinal) && item.AsNode() is RecordDeclarationSyntax named && OpenHierarchies.Contains(named.Identifier.Text);

        return isAbstractRecord && !isOpen;
    }

    [Fact]
    public void FindAThrowingDiscardOnlyInASwitchOverAClosedType()
    {
        SyntaxTree probe = SourceFiles.Parse(ClosedSwitchProbe, "probe.cs");

        ThrowingDiscardsOverClosedTypes([probe]).ShouldBe(["probe.cs(18)"]);
    }

    /// <summary>
    /// The compiler knows every case of a closed type, so a switch expression over one needs no discard arm and a new case
    /// fails the build with CS8509 where an arm that throws would hide it until run time. A switch statement is not checked
    /// by the compiler, so it keeps its throwing default, and so does a switch over a tuple, whose discard stands for pairs
    /// the code never builds (CS8509 names one when it goes).
    /// </summary>
    [Fact]
    public void KeepNoThrowingDiscardInASwitchOverAClosedType()
    {
        List<SyntaxTree> trees = [.. SourceFiles.Under("src", "tools").Select(relativePath => SourceFiles.Parse(SourceFiles.Read(relativePath), relativePath))];

        List<string> offenders = [.. ThrowingDiscardsOverClosedTypes(trees)];

        offenders.ShouldBeEmpty($"{offenders.Count} throwing discard arms over a closed type:{Environment.NewLine}{string.Join(Environment.NewLine, offenders)}");
    }

    private const string ClosedSwitchProbe = """
        namespace Northwind.Probe;

        public closed record Shape
        {
            public sealed record Circle : Shape;

            public sealed record Square(int Side) : Shape;
        }

        public abstract record Open;

        public static class Uses
        {
            public static int Sides(Shape shape) => shape switch
            {
                Shape.Circle => 0,
                Shape.Square square => 4,
                _ => throw new System.Diagnostics.UnreachableException(),
            };

            public static int Opened(Open open) => open switch
            {
                Open => 1,
                _ => throw new System.Diagnostics.UnreachableException(),
            };

            public static int Paired(Shape shape, bool flag) => (flag, shape) switch
            {
                (true, Shape.Circle) => 0,
                (_, Shape.Square or Shape.Circle) => 1,
                _ => throw new System.Diagnostics.UnreachableException(),
            };
        }
        """;

    private static IEnumerable<string> ThrowingDiscardsOverClosedTypes(IReadOnlyList<SyntaxTree> trees)
    {
        HashSet<string> closed = [.. trees
            .SelectMany(tree => tree.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
            .Where(type => type.Modifiers.Any(modifier => modifier.Text == "closed"))
            .Select(type => type.Identifier.Text)];

        return trees
            .SelectMany(tree => tree.GetRoot().DescendantNodes().OfType<SwitchExpressionSyntax>())
            .Where(switchExpression => switchExpression.GoverningExpression is not TupleExpressionSyntax)
            .Where(switchExpression => switchExpression.Arms.Any(arm => NamesACaseOf(arm.Pattern, closed)))
            .SelectMany(switchExpression => switchExpression.Arms.Where(IsThrowingDiscard))
            .Select(arm => $"{arm.SyntaxTree.FilePath}({arm.GetLocation().GetLineSpan().StartLinePosition.Line + 1})");
    }

    private static bool IsThrowingDiscard(SwitchExpressionArmSyntax arm) => arm is { Pattern: DiscardPatternSyntax, WhenClause: null, Expression: ThrowExpressionSyntax };

    // shortcut: a case named bare (a switch inside its own closed type) is not seen; none exists, so read the governing type with a semantic model once one does.
    private static bool NamesACaseOf(PatternSyntax pattern, HashSet<string> closed) => pattern.DescendantNodesAndSelf().Select(Qualifier).Any(name => name is not null && closed.Contains(name));

    /// <summary>The type a case is reached through: <c>Shape</c> in <c>Shape.Circle</c>, whether it is read as a type or a constant.</summary>
    private static string? Qualifier(SyntaxNode node) => node switch
    {
        QualifiedNameSyntax qualified => LastName(qualified.Left),
        MemberAccessExpressionSyntax access => LastName(access.Expression),
        _ => null,
    };

    private static string? LastName(SyntaxNode node) => node switch
    {
        SimpleNameSyntax simple => simple.Identifier.Text,
        QualifiedNameSyntax qualified => qualified.Right.Identifier.Text,
        MemberAccessExpressionSyntax access => access.Name.Identifier.Text,
        _ => null,
    };

    [Fact]
    public void WriteMultiLineWordingAsOneRawLiteral()
    {
        List<string> offenders = [.. Find([ApplicationFolder], IsQuotedTextWithALineBreak)
            .Where(found => Path.GetFileName(found.RelativePath).StartsWith("Wording", StringComparison.Ordinal))
            .Select(Describe)];

        offenders.ShouldBeEmpty($"{offenders.Count} quoted texts in Wording hold a line break; write them as one raw literal ending .ReplaceLineEndings(\"\\n\") (wording.md):{Environment.NewLine}{string.Join(Environment.NewLine, offenders)}");
    }

    [Fact]
    public void NormaliseEveryMultiLineRawLiteralToLineFeeds()
    {
        List<string> offenders = [.. Find(["src"], item => item.AsNode() is ExpressionSyntax expression && IsMultiLineRaw(expression) && !EndsWithLineFeeds(expression)).Select(Describe)];

        offenders.ShouldBeEmpty($"{offenders.Count} multi-line raw literals keep the file's own line breaks, CRLF on Windows and LF on Linux:{Environment.NewLine}{string.Join(Environment.NewLine, offenders)}");
    }

    /// <summary>A quoted (not raw) literal, or the text of a quoted interpolated one, holding a line break among words; a bare separator such as "\n" is not text.</summary>
    private static bool IsQuotedTextWithALineBreak(SyntaxNodeOrToken item)
    {
        bool quoted = item.IsToken && (item.IsKind(SyntaxKind.StringLiteralToken)
            || (item.IsKind(SyntaxKind.InterpolatedStringTextToken) && item.Parent?.Parent is InterpolatedStringExpressionSyntax { StringStartToken.RawKind: (int)SyntaxKind.InterpolatedStringStartToken or (int)SyntaxKind.InterpolatedVerbatimStringStartToken }));
        string text = item.AsToken().ValueText;

        return quoted && text.Contains('\n', StringComparison.Ordinal) && text.Any(char.IsLetter);
    }

    private static bool IsMultiLineRaw(ExpressionSyntax expression) => expression switch
    {
        LiteralExpressionSyntax literal => literal.Token.IsKind(SyntaxKind.MultiLineRawStringLiteralToken),
        InterpolatedStringExpressionSyntax interpolated => interpolated.StringStartToken.IsKind(SyntaxKind.InterpolatedMultiLineRawStringStartToken),
        _ => false,
    };

    private static bool EndsWithLineFeeds(ExpressionSyntax expression) =>
        expression.Parent is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ReplaceLineEndings" } access
        && access.Expression == expression
        && access.Parent is InvocationExpressionSyntax { ArgumentList.Arguments: [{ Expression: LiteralExpressionSyntax { Token.ValueText: "\n" } }] };

    private static string Describe(Found found) => $"{found.RelativePath}({found.Line})";

    private static IEnumerable<Found> Find(string[] folders, Func<SyntaxNodeOrToken, bool> matches)
    {
        foreach (string relativePath in SourceFiles.Under(folders))
        {
            SyntaxTree tree = SourceFiles.Parse(SourceFiles.Read(relativePath), relativePath);
            foreach (SyntaxNodeOrToken item in tree.GetRoot().DescendantNodesAndTokens().Where(matches))
            {
                yield return new Found(relativePath, item.GetLocation()?.GetLineSpan().StartLinePosition.Line + 1 ?? 0, item.ToString());
            }
        }
    }

    private sealed record Found(string RelativePath, int Line, string Text);
}