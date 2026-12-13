using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Views;
using Source191.Cader.Tui;

namespace Source191.Cader.Core.Tests.Application;

/// <summary>
/// Every effect that leaves the console is the exit or one the terminal effects run, and every effect that switches
/// tab is one the console applies: a new marked effect fails here before it fails at a key.
/// </summary>
public sealed class EffectRoutingShould
{
    private static IEnumerable<Type> EffectsMarked<TMarker>() => typeof(ViewEffect).Assembly.GetTypes().Where(type => !type.IsAbstract && type.IsAssignableTo(typeof(ViewEffect)) && type.IsAssignableTo(typeof(TMarker)));

    [Fact]
    public void QuitOrUseTheTerminalForEveryEffectThatLeavesTheScreen()
    {
        EffectsMarked<ILeavesScreen>().ShouldAllBe(type => type == typeof(Quit) || TerminalEffects.Handles(type), "an effect that leaves the screen is neither the exit nor run by TerminalEffects");
        TerminalEffects.Handles(typeof(AttachToSession)).ShouldBeTrue();
        TerminalEffects.Handles(typeof(Quit)).ShouldBeFalse();
    }

    [Fact]
    public void ApplyEveryEffectThatSwitchesTab()
    {
        EffectsMarked<ISwitchesTab>().ShouldAllBe(type => ConsoleView.Handles(type), "an effect that switches tab has no case in ConsoleView.Apply");
        EffectsMarked<ISwitchesTab>().ShouldNotContain(type => type.IsAssignableTo(typeof(ILeavesScreen)), "a tab switch never leaves the screen");
    }

    [Fact]
    public void AnswerEveryEffectThatConsultsTheSessions()
    {
        EffectsMarked<IConsultsSessions>().ShouldNotBeEmpty();
        EffectsMarked<IConsultsSessions>().ShouldAllBe(type => ConsoleView.Answers(type), "an effect that consults the sessions has no answer in ConsoleView");
        EffectsMarked<IConsultsSessions>().ShouldNotContain(type => type.IsAssignableTo(typeof(ISwitchesTab)) || type.IsAssignableTo(typeof(ILeavesScreen)) || type.IsAssignableTo(typeof(IDialogEffect)), "an effect is routed by one marker");
        ConsoleView.Answers(typeof(Quit)).ShouldBeFalse();
    }

    [Fact]
    public void RefreshTheShownTabForEveryEffectThatRefreshesIt()
    {
        EffectsMarked<IRefreshesTab>().ShouldNotBeEmpty();
        EffectsMarked<IRefreshesTab>().ShouldAllBe(type => EffectRoutes.Of(type) == EffectRoute.Refresh, "an effect that refreshes the tab is not routed to ITabHost.RefreshShown by TableBody");
        EffectsMarked<IRefreshesTab>().ShouldNotContain(type => type.IsAssignableTo(typeof(ISwitchesTab)) || type.IsAssignableTo(typeof(ILeavesScreen)) || type.IsAssignableTo(typeof(IDialogEffect)) || type.IsAssignableTo(typeof(IConsultsSessions)), "an effect is routed by one marker");
    }

    [Fact]
    public void MarkEveryEffectARouteHandles()
    {
        IReadOnlyList<Type> effects = [.. typeof(ViewEffect).Assembly.GetTypes().Where(type => !type.IsAbstract && type.IsAssignableTo(typeof(ViewEffect)))];

        effects.Where(DialogEffects.Handles).ShouldAllBe(type => type.IsAssignableTo(typeof(IDialogEffect)), "an effect with a flow in DialogEffects is not marked IDialogEffect, so it is dispatched without its dialog");
        effects.Where(TerminalEffects.Handles).ShouldAllBe(type => type.IsAssignableTo(typeof(ILeavesScreen)), "an effect TerminalEffects runs is not marked ILeavesScreen");
        effects.Where(ConsoleView.Handles).ShouldAllBe(type => type.IsAssignableTo(typeof(ISwitchesTab)), "an effect ConsoleView.Apply handles is not marked ISwitchesTab");
        effects.Where(ConsoleView.Answers).ShouldAllBe(type => type.IsAssignableTo(typeof(IConsultsSessions)), "an effect ConsoleView answers is not marked IConsultsSessions");
    }

    [Fact]
    public void RouteEveryMarkerItsOwnWay()
    {
        EffectRoutes.Of(typeof(Quit)).ShouldBe(EffectRoute.Leave);
        EffectRoutes.Of(typeof(NextTab)).ShouldBe(EffectRoute.Switch);
        EffectRoutes.Of(typeof(OpenWorktreeSession)).ShouldBe(EffectRoute.Consult);
        EffectRoutes.Of(typeof(ClearDiagnosticLog)).ShouldBe(EffectRoute.Dialog);
        EffectRoutes.Of(typeof(ToggleUpdateCheck)).ShouldBe(EffectRoute.Dispatch);
    }
}