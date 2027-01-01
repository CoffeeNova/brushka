using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Media;

namespace Brushka.Windows.Agent.Pairing;

// Drawn from modules of whole device pixels, so the code stays sharp at every scaling.
internal sealed class QrCodeView : Control
{
    public static readonly StyledProperty<QrMatrix?> MatrixProperty = AvaloniaProperty.Register<QrCodeView, QrMatrix?>(
        nameof(Matrix)
    );

    public static readonly StyledProperty<double> ModuleSizeProperty = AvaloniaProperty.Register<QrCodeView, double>(
        nameof(ModuleSize)
    );

    public static readonly StyledProperty<IBrush?> DarkProperty = AvaloniaProperty.Register<QrCodeView, IBrush?>(
        nameof(Dark)
    );

    public static readonly StyledProperty<IBrush?> LightProperty = AvaloniaProperty.Register<QrCodeView, IBrush?>(
        nameof(Light)
    );

    // The QR code standard asks for this margin. Without it a phone may not find the code.
    private const int QuietZone = 4;

    static QrCodeView()
    {
        AffectsMeasure<QrCodeView>(MatrixProperty, ModuleSizeProperty);
        AffectsRender<QrCodeView>(MatrixProperty, ModuleSizeProperty, DarkProperty, LightProperty);
    }

    public QrMatrix? Matrix
    {
        get => GetValue(MatrixProperty);
        set => SetValue(MatrixProperty, value);
    }

    /// <summary>Size of one module before it is rounded down to whole device pixels.</summary>
    public double ModuleSize
    {
        get => GetValue(ModuleSizeProperty);
        set => SetValue(ModuleSizeProperty, value);
    }

    public IBrush? Dark
    {
        get => GetValue(DarkProperty);
        set => SetValue(DarkProperty, value);
    }

    public IBrush? Light
    {
        get => GetValue(LightProperty);
        set => SetValue(LightProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Matrix is not { } matrix || Dark is not { } dark || Light is not { } light)
            return;

        var module = DeviceModuleSize;
        var side = SideOf(matrix, module);
        context.FillRectangle(light, new Rect(0, 0, side, side));
        for (var y = 0; y < matrix.Size; y++)
        {
            for (var x = 0; x < matrix.Size; x++)
            {
                if (matrix.IsDark(x, y))
                    context.FillRectangle(dark, ModuleAt(x, y, module));
            }
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Matrix is not { } matrix)
            return default;

        var side = SideOf(matrix, DeviceModuleSize);
        return new Size(side, side);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ImagePeer(this);

    private double DeviceModuleSize
    {
        get
        {
            var scaling = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
            return Math.Max(1, Math.Floor(ModuleSize * scaling)) / scaling;
        }
    }

    private static double SideOf(QrMatrix matrix, double module) => (matrix.Size + 2 * QuietZone) * module;

    private static Rect ModuleAt(int x, int y, double module) =>
        new((x + QuietZone) * module, (y + QuietZone) * module, module, module);

    // Without it a screen reader skips the control and its name.
    private sealed class ImagePeer : ControlAutomationPeer
    {
        public ImagePeer(Control owner)
            : base(owner) { }

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
    }
}
