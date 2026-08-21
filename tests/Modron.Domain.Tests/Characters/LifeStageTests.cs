using FluentAssertions;
using Modron.Domain.Characters;
using Xunit;

namespace Modron.Domain.Tests.Characters;

// Covers the life stage capability rules in docs/GAME_DESIGN.md section 3.3.
public sealed class LifeStageTests
{
    [Theory]
    [InlineData(LifeStage.Adult, true)]
    [InlineData(LifeStage.Elder, true)]
    [InlineData(LifeStage.Child, true)]
    [InlineData(LifeStage.Infant, false)]
    public void GivenALifeStage_WhenItIsAskedWhetherItCanAct_ThenOnlyTheInfantCannot(
        LifeStage stage,
        bool expected)
    {
        stage.CanAct().Should().Be(expected);
    }

    [Theory]
    [InlineData(LifeStage.Adult, false)]
    [InlineData(LifeStage.Elder, false)]
    [InlineData(LifeStage.Child, true)]
    [InlineData(LifeStage.Infant, false)]
    public void GivenALifeStage_WhenTheBoardStyleIsAsked_ThenOnlyTheChildUsesTheSimpleBoard(
        LifeStage stage,
        bool expected)
    {
        stage.UsesSimpleBoard().Should().Be(expected);
    }

    [Fact]
    public void GivenAnInfantLifeStage_WhenAnAccountIsLinked_ThenTheCallFails()
    {
        LifeStage.Infant.CanLinkAccount().Should().BeFalse();
    }
}
