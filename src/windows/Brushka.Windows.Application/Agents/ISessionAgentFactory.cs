using Brushka.Windows.Application.Sessions;

namespace Brushka.Windows.Application.Agents;

internal interface ISessionAgentFactory
{
    ISessionAgent Create(SignIn signIn);
}
