
namespace Source191.Cader.Domain;

/// <summary>
/// A process and everything it started, as the table listed them, each with what it uses. The root must be measurable;
/// a member that refuses counts as nothing and keeps its children.
/// </summary>
public sealed record ProcessTree(ProcessFacts Process, ProcessMeasure Usage, IReadOnlyList<ProcessTree> Children)
{
    /// <summary>The tree under a root, or <see cref="ProcessTreeLookup.NotMeasurable"/> when the root is not in the table or cannot be measured.</summary>
    public static ProcessTreeLookup Under(int rootId, IReadOnlyList<ProcessFacts> snapshot, Func<int, ProcessUsage?> usageOf)
    {
        ProcessFacts? root = snapshot.FirstOrDefault(process => process.ProcessId == rootId);
        if (root is null || usageOf(rootId) is not { } usage)
        {
            return new ProcessTreeLookup.NotMeasurable();
        }

        ILookup<int, ProcessFacts> byParent = snapshot.ToLookup(process => process.ParentId);

        return new ProcessTreeLookup.Found(Build(root, new ProcessMeasure.Measured(usage), usage.StartedAt, byParent, usageOf, [rootId]));
    }

    public MemorySize Total => Children.Aggregate(Own, (sum, child) => sum + child.Total);

    public int Count => 1 + Children.Sum(child => child.Count);

    /// <summary>What this member uses by itself, without its children; nothing when it refused to be measured.</summary>
    public MemorySize Own => Usage switch
    {
        ProcessMeasure.Measured measured => measured.Usage.PrivateMemory,
        ProcessMeasure.Unmeasured => MemorySize.Zero,
    };

    /// <summary>
    /// Windows reuses identifiers, so a process whose recorded parent is this one may be older than it: an orphan of
    /// the identifier's previous owner. A child is kept only when it started after the nearest measured ancestor. A process
    /// already in the tree is never added again: an unmeasured child holding a gone ancestor's id would make a loop.
    /// </summary>
    private static ProcessTree Build(ProcessFacts process, ProcessMeasure measure, DateTimeOffset ancestorStartedAt, ILookup<int, ProcessFacts> byParent, Func<int, ProcessUsage?> usageOf, HashSet<int> visited)
    {
        List<ProcessTree> children = [];
        foreach (ProcessFacts child in byParent[process.ProcessId].Where(child => visited.Add(child.ProcessId)))
        {
            ProcessMeasure childMeasure = usageOf(child.ProcessId) is { } usage ? new ProcessMeasure.Measured(usage) : new ProcessMeasure.Unmeasured();
            DateTimeOffset childStartedAt = StartedAt(childMeasure, ancestorStartedAt);
            if (childStartedAt < ancestorStartedAt)
            {
                continue;
            }

            children.Add(Build(child, childMeasure, childStartedAt, byParent, usageOf, visited));
        }

        return new ProcessTree(process, measure, children);
    }

    /// <summary>When a measured member started; an unmeasured one stands at its nearest measured ancestor's start.</summary>
    private static DateTimeOffset StartedAt(ProcessMeasure measure, DateTimeOffset ancestorStartedAt) => measure switch
    {
        ProcessMeasure.Measured measured => measured.Usage.StartedAt,
        ProcessMeasure.Unmeasured => ancestorStartedAt,
    };
}