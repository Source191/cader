using Source191.Cader.Domain;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Source191.Cader.Core.Tests.Architecture;

/// <summary>
/// A closed hierarchy is a <c>closed</c> record with its sealed cases nested inside it, so the cases are read as one
/// type's alternatives, no other file can add one and a switch over it needs no discard arm. Held for <c>Domain</c> and
/// <c>Ports</c>, found by the compiler's <see cref="IsClosedTypeAttribute"/>; <c>Application</c>'s open hierarchies
/// (<c>Outcome</c>, <c>DiagnosticEvent</c>, <c>ViewEffect</c>) have one top-level case per file by design.
/// </summary>
public sealed class ClosedHierarchiesShould
{
    private static readonly string[] Namespaces = ["Source191.Cader.Domain", "Source191.Cader.Ports"];

    [Fact]
    public void FindTheTopLevelCase()
    {
        Type[] probes = [typeof(ProbeShape), typeof(ProbeShape.Circle), typeof(ProbeSquare)];

        TopLevelCasesIn(probes, _ => true).ShouldBe([typeof(ProbeSquare).FullName]);
    }

    [Fact]
    public void FindTheHierarchyThatIsNotClosed()
    {
        Type[] probes = [typeof(ProbeShape), typeof(ProbeShape.Circle), typeof(ProbeOpen), typeof(ProbeOpen.Case)];

        OpenHierarchiesIn(probes, _ => true).ShouldBe([typeof(ProbeOpen).FullName]);
    }

    /// <summary>The two rules below pass on an empty scan, so the scan must find the hierarchies everyone knows.</summary>
    [Fact]
    public void FindTheKnownHierarchies()
    {
        Type[] closed = [.. Written(typeof(Session).Assembly.GetTypes()).Where(type => IsClosed(type) && Namespaces.Contains(type.Namespace))];

        closed.ShouldContain(typeof(Head));
        closed.ShouldContain(typeof(Session));
    }

    [Fact]
    public void MarkEveryHierarchyClosed()
    {
        Type[] types = typeof(Session).Assembly.GetTypes();

        OpenHierarchiesIn(types, type => Namespaces.Contains(type.Namespace)).ShouldBeEmpty();
    }

    [Fact]
    public void NestEveryCaseInsideItsBase()
    {
        Type[] types = typeof(Session).Assembly.GetTypes();

        TopLevelCasesIn(types, type => Namespaces.Contains(type.Namespace)).ShouldBeEmpty();
    }

    private static IEnumerable<string?> OpenHierarchiesIn(IEnumerable<Type> types, Func<Type, bool> bases) => Written(types)
        .Where(type => type.IsAbstract && !type.IsSealed && IsRecord(type) && !IsClosed(type) && bases(type))
        .Select(type => type.FullName);

    private static IEnumerable<string?> TopLevelCasesIn(IEnumerable<Type> types, Func<Type, bool> bases)
    {
        Type[] written = [.. Written(types)];
        Type[] hierarchies = [.. written.Where(type => IsClosed(type) && bases(type))];

        return written
            .Where(type => type.BaseType is Type parent && hierarchies.Contains(parent) && type.DeclaringType != parent)
            .Select(type => type.FullName);
    }

    private static IEnumerable<Type> Written(IEnumerable<Type> types) => types.Where(type => type.GetCustomAttribute<CompilerGeneratedAttribute>() is null);

    private static bool IsClosed(Type type) => type.GetCustomAttribute<IsClosedTypeAttribute>() is not null;

    private static bool IsRecord(Type type) => type.GetMethod("<Clone>$", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly) is not null;

    private closed record ProbeShape
    {
        public sealed record Circle : ProbeShape;
    }

    private sealed record ProbeSquare : ProbeShape;

    private abstract record ProbeOpen
    {
        public sealed record Case : ProbeOpen;
    }
}