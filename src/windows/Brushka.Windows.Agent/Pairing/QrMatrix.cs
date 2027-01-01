using Net.Codecrete.QrCodeGenerator;

namespace Brushka.Windows.Agent.Pairing;

internal sealed class QrMatrix
{
    private readonly QrCode _code;

    private QrMatrix(QrCode code)
    {
        _code = code;
    }

    /// <summary>Modules per side, without the quiet zone.</summary>
    public int Size => _code.Size;

    public static QrMatrix Encode(string text) => new(QrCode.EncodeText(text, QrCode.Ecc.Medium));

    public bool IsDark(int x, int y) => _code.GetModule(x, y);
}
