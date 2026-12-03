using Source191.Cader.Application.Views;

namespace Source191.Cader.Core.Tests.Application.Views;

public sealed class WizardDraftsShould
{
    [Fact]
    public void StayNoneOnNextWithNoDraft()
    {
        WizardDrafts.None.Next().ShouldBe(WizardDrafts.None);
    }
}
