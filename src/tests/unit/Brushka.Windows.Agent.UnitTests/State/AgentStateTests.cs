using Brushka.Windows.Agent.State;

namespace Brushka.Windows.Agent.UnitTests.State;

public sealed class AgentStateTests
{
    [Test]
    public void Current_IsDisconnected_WhenNothingHappened()
    {
        // Act
        var state = new AgentState();

        // Assert
        state.Current.ShouldBe(new AgentStatus(IsConnected: false, MinutesLeft: null));
    }

    [Test]
    public void Update_RaisesChanged_WhenStatusArrives()
    {
        // Arrange
        var state = new AgentState();
        List<AgentStatus> seen = [];
        state.Changed += (_, _) => seen.Add(state.Current);

        // Act
        state.Update(new AgentStatus(IsConnected: true, MinutesLeft: 5));

        // Assert
        seen.ShouldBe([new AgentStatus(IsConnected: true, MinutesLeft: 5)]);
    }
}
