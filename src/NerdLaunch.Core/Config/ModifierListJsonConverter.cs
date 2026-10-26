using System.Text.Json;
using System.Text.Json.Serialization;
using NerdLaunch.Core.Shortcuts;

namespace NerdLaunch.Core.Config;

/// <summary>
/// Reads and writes <see cref="ModifierKeys"/> as ["ctrl", "alt", "shift", "win"].
/// </summary>
public sealed class ModifierListJsonConverter : JsonConverter<ModifierKeys>
{
    public override ModifierKeys Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
        {
            throw new JsonException("Modifiers must be an array, such as [\"ctrl\", \"alt\"].");
        }

        var modifiers = ModifierKeys.None;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            var name = reader.TokenType == JsonTokenType.String ? reader.GetString() : null;
            var modifier = name is null ? ModifierKeys.None : Shortcut.ParseModifier(name);
            if (modifier == ModifierKeys.None)
            {
                throw new JsonException($"Unknown modifier {name ?? reader.TokenType.ToString()}. Use ctrl, alt, shift or win.");
            }

            modifiers |= modifier;
        }

        return modifiers;
    }

    public override void Write(Utf8JsonWriter writer, ModifierKeys value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);

        writer.WriteStartArray();
        foreach (var modifier in Shortcut.ModifierOrder)
        {
            if (value.HasFlag(modifier))
            {
                writer.WriteStringValue(modifier.ToString().ToLowerInvariant());
            }
        }

        writer.WriteEndArray();
    }
}
