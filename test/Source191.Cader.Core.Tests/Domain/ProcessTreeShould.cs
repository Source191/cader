using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class ProcessTreeShould
{
    [Fact]
    public void SumTheRootAndEverythingUnderIt()
    {
        FakeProcessRegistry processes = new FakeProcessRegistry()
            .InTree(100, "claude", 1).Using(100, Fixtures.Noon, MemorySize.FromMegabytes(296))
            .InTree(200, "cmd", 100).Using(200, Fixtures.Noon.AddSeconds(1), MemorySize.FromMegabytes(8))
            .InTree(201, "node", 200).Using(201, Fixtures.Noon.AddSeconds(2), MemorySize.FromMegabytes(92))
            .InTree(300, "uvx", 100).Using(300, Fixtures.Noon.AddSeconds(1), MemorySize.FromMegabytes(30))
            .InTree(999, "explorer", 1).Using(999, Fixtures.Noon.AddHours(-1), MemorySize.FromMegabytes(500));

        ProcessTree tree = ProcessTree.Under(100, processes.Snapshot(), processes.UsageOf).ShouldBeOfType<ProcessTreeLookup.Found>().Tree;

        tree.Process.Name.ShouldBe("claude");
        tree.Usage.ShouldBeOfType<ProcessMeasure.Measured>().Usage.PrivateMemory.ShouldBe(MemorySize.FromMegabytes(296));
        tree.Total.ShouldBe(MemorySize.FromMegabytes(426));
        tree.Count.ShouldBe(4);
        tree.Children.Select(child => child.Process.ProcessId).ShouldBe([200, 300]);
        tree.Children[0].Total.ShouldBe(MemorySize.FromMegabytes(100));
    }

    /// <summary>The root's parent (50) has gone and its id went to a child the root started, which refuses to be measured, so the parent ids form a loop.</summary>
    [Fact]
    public void StopAtACycleOfParentIdsThroughAnUnmeasuredChild()
    {
        FakeProcessRegistry processes = new FakeProcessRegistry()
            .InTree(100, "claude", 50).Using(100, Fixtures.Noon, MemorySize.FromMegabytes(296))
            .InTree(50, "conhost", 100);

        ProcessTree tree = ProcessTree.Under(100, processes.Snapshot(), processes.UsageOf).ShouldBeOfType<ProcessTreeLookup.Found>().Tree;

        tree.Count.ShouldBe(2);
        tree.Children.Single().Process.ProcessId.ShouldBe(50);
        tree.Children.Single().Children.ShouldBeEmpty();
    }

    [Fact]
    public void LeaveOutAChildThatStartedBeforeItsParentBecauseTheIdentifierWasReused()
    {
        FakeProcessRegistry processes = new FakeProcessRegistry()
            .InTree(100, "claude", 1).Using(100, Fixtures.Noon, MemorySize.FromMegabytes(296))
            .InTree(200, "Wispr Flow", 100).Using(200, Fixtures.Noon.AddHours(-3), MemorySize.FromMegabytes(400))
            .InTree(201, "Wispr Flow", 200).Using(201, Fixtures.Noon.AddSeconds(1), MemorySize.FromMegabytes(40))
            .InTree(300, "uvx", 100).Using(300, Fixtures.Noon.AddSeconds(1), MemorySize.FromMegabytes(30));

        ProcessTree tree = ProcessTree.Under(100, processes.Snapshot(), processes.UsageOf).ShouldBeOfType<ProcessTreeLookup.Found>().Tree;

        tree.Children.Select(child => child.Process.ProcessId).ShouldBe([300]);
        tree.Total.ShouldBe(MemorySize.FromMegabytes(326));
        tree.Count.ShouldBe(2);
    }

    [Fact]
    public void KeepAChildItCouldNotMeasureAsUnmeasured()
    {
        FakeProcessRegistry processes = new FakeProcessRegistry()
            .InTree(100, "claude", 1).Using(100, Fixtures.Noon, MemorySize.FromMegabytes(296))
            .InTree(200, "cmd", 100)
            .InTree(201, "node", 200).Using(201, Fixtures.Noon.AddSeconds(2), MemorySize.FromMegabytes(92))
            .InTree(202, "stale", 200).Using(202, Fixtures.Noon.AddHours(-1), MemorySize.FromMegabytes(500));

        ProcessTree tree = ProcessTree.Under(100, processes.Snapshot(), processes.UsageOf).ShouldBeOfType<ProcessTreeLookup.Found>().Tree;

        tree.Children.Single().Usage.ShouldBe(new ProcessMeasure.Unmeasured());
        tree.Children.Single().Children.Select(child => child.Process.ProcessId).ShouldBe([201]);
        tree.Total.ShouldBe(MemorySize.FromMegabytes(388));
        tree.Count.ShouldBe(3);
    }

    [Fact]
    public void BeNotMeasurableWhenTheRootIsNotListedOrCannotBeMeasured()
    {
        FakeProcessRegistry processes = new FakeProcessRegistry().InTree(100, "claude", 1);

        ProcessTree.Under(100, processes.Snapshot(), processes.UsageOf).ShouldBeOfType<ProcessTreeLookup.NotMeasurable>();
        ProcessTree.Under(42, processes.Snapshot(), processes.UsageOf).ShouldBeOfType<ProcessTreeLookup.NotMeasurable>();
    }
}