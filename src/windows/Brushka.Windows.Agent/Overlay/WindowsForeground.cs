using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Brushka.Windows.Agent.Overlay;

internal sealed partial class WindowsForeground : IForeground
{
    public bool IsForeground(nint window) => window == GetForegroundWindow();

    // Windows lets only the process of the last input take the foreground. A mouse event without movement and buttons
    // makes that this process.
    public TakeForegroundResult Take(nint window)
    {
        Input[] nothing = [default];
        if (SendInput(1, nothing, Unsafe.SizeOf<Input>()) == 1 && SetForegroundWindow(window))
            return new ForegroundTaken();

        return new ForegroundRefusedError();
    }

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll", SetLastError = true)]
    private static partial uint SendInput(uint count, [In] Input[] inputs, int size);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetForegroundWindow(nint window);

    // INPUT with the largest member of its union, which gives the size that Windows checks. Type 0 is a mouse event.
    [StructLayout(LayoutKind.Sequential)]
    internal readonly struct Input
    {
        private readonly uint _type;
        private readonly MouseInput _mouse;
    }

    // A struct of its own, because its alignment leaves a gap after the type.
    [StructLayout(LayoutKind.Sequential)]
    private readonly struct MouseInput
    {
        private readonly int _x;
        private readonly int _y;
        private readonly uint _data;
        private readonly uint _flags;
        private readonly uint _time;
        private readonly nint _extraInfo;
    }
}
