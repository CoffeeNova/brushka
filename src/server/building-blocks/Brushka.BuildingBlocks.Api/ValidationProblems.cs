using Brushka.BuildingBlocks.Contracts.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Brushka.BuildingBlocks.Api;

public static class ValidationProblems
{
    public static ValidationProblem From(ValidationError error) => Of(string.Empty, error.Errors);

    public static ValidationProblem Of(string field, params IEnumerable<string> errors) =>
        TypedResults.ValidationProblem(new Dictionary<string, string[]> { [field] = [.. errors] });

    // The JSON reader accepts a null item in a list, and built-in validation skips it.
    public static bool HasNullItem<T>(IEnumerable<T?> items)
        where T : class => items.Any(item => item is null);
}
