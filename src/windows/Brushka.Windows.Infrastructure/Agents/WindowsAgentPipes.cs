using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Brushka.Windows.Application.Agents;

namespace Brushka.Windows.Infrastructure.Agents;

internal sealed class WindowsAgentPipes : IAgentPipes
{
    // The agent asks for exactly these. They leave out creating further instances of the pipe.
    private const PipeAccessRights ClientRights =
        PipeAccessRights.ReadData
        | PipeAccessRights.WriteData
        | PipeAccessRights.ReadAttributes
        | PipeAccessRights.WriteAttributes
        | PipeAccessRights.ReadPermissions
        | PipeAccessRights.Synchronize;

    private const int BufferSize = 4096;
    private const int Win32CodeMask = 0xFFFF;

    public CreatePipeResult Create(string name, string userSid) => Create(name, new SecurityIdentifier(userSid));

    public CreatePipeResult CreateForCurrentUser(string name)
    {
        using var identity = WindowsIdentity.GetCurrent();
        return Create(name, identity.User!);
    }

    private static CreatePipeResult Create(string name, SecurityIdentifier user)
    {
        try
        {
            return new AgentPipeCreated(new WindowsAgentPipe(Server(name, Security(user))));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new PipeCreationFailedError(exception.HResult & Win32CodeMask);
        }
    }

    // One instance, and the first one: nobody else can hold the name at the same time.
    private static NamedPipeServerStream Server(string name, PipeSecurity security) =>
        NamedPipeServerStreamAcl.Create(
            name,
            PipeDirection.InOut,
            maxNumberOfServerInstances: 1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous | PipeOptions.FirstPipeInstance,
            BufferSize,
            BufferSize,
            security
        );

    private static PipeSecurity Security(SecurityIdentifier user)
    {
        var security = new PipeSecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(
            new PipeAccessRule(
                Known(WellKnownSidType.NetworkSid),
                PipeAccessRights.FullControl,
                AccessControlType.Deny
            )
        );
        security.AddAccessRule(
            new PipeAccessRule(
                Known(WellKnownSidType.LocalSystemSid),
                PipeAccessRights.FullControl,
                AccessControlType.Allow
            )
        );
        security.AddAccessRule(new PipeAccessRule(user, ClientRights, AccessControlType.Allow));
        return security;
    }

    private static SecurityIdentifier Known(WellKnownSidType sid) => new(sid, domainSid: null);
}
