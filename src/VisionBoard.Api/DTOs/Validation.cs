using System.Collections;
using System.ComponentModel.DataAnnotations;

namespace VisionBoard.Api.DTOs;

/// <summary>Rejects lists containing null, which JSON allows even when the element type does not.</summary>
public sealed class NoNullItemsAttribute : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        value is not IEnumerable items || items.Cast<object?>().All(item => item is not null);

    public override string FormatErrorMessage(string name) => $"{name} must not contain null items.";
}

/// <summary>A positive decimal that fits the database column.</summary>
public sealed class AmountAttribute() : RangeAttribute(0.01, 1_000_000_000_000);
