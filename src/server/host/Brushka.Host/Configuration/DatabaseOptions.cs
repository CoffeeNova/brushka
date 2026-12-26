using System.ComponentModel.DataAnnotations;

namespace Brushka.Host.Configuration;

internal sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required(ErrorMessage = "Environment variable Database__ConnectionString is required.")]
    public required string ConnectionString { get; init; }
}
