using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Api.Shared.Persistence;

internal static class JsonbPropertyExtensions
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public static PropertyBuilder<TProperty> HasJsonbConversion<TProperty>(
        this PropertyBuilder<TProperty> builder) where TProperty : class, new()
    {
        var converter = new ValueConverter<TProperty, string>(
            value => JsonSerializer.Serialize(value, SerializerOptions),
            json => string.IsNullOrWhiteSpace(json)
                ? new TProperty()
                : JsonSerializer.Deserialize<TProperty>(json, SerializerOptions) ?? new TProperty());

        var comparer = new ValueComparer<TProperty>(
            (left, right) => JsonSerializer.Serialize(left, SerializerOptions) ==
                             JsonSerializer.Serialize(right, SerializerOptions),
            value => value == null ? 0 : JsonSerializer.Serialize(value, SerializerOptions).GetHashCode(),
            value => JsonSerializer.Deserialize<TProperty>(
                JsonSerializer.Serialize(value, SerializerOptions), SerializerOptions) ?? new TProperty());

        builder.HasConversion(converter, comparer);
        builder.HasColumnType("jsonb");

        return builder;
    }
}
