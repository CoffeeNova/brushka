using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.BuildingBlocks.Domain.Text;

namespace Brushka.Devices.Domain.Devices;

public static class DeviceName
{
    public static bool IsValid(string name) =>
        name.Trim().Length is > 0 and <= Device.NameMaxLength && !InvisibleNameCharacters.AreIn(name);

    public static ValidationError Invalid() =>
        new([
            $"The device name must have 1 to {Device.NameMaxLength} characters and no control, invisible formatting, or line separator characters.",
        ]);
}
