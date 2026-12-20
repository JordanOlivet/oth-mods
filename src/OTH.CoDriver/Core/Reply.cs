using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;

namespace OTH.CoDriver.Core;

/// <summary>
/// The answer to one command, written as one JSON line of the outbox: <c>file</c>, <c>line</c>, <c>cmd</c>,
/// <c>ok</c>, then the command's own fields, and <c>error</c> when it failed (ADR-011).
/// </summary>
internal sealed class Reply
{
    private Reply(bool ok, IReadOnlyDictionary<string, object?> fields, string? error)
    {
        Ok = ok;
        Fields = fields;
        Error = error;
    }

    public bool Ok { get; }

    public IReadOnlyDictionary<string, object?> Fields { get; }

    public string? Error { get; }

    public static Reply Success(IReadOnlyDictionary<string, object?> fields) => new(true, fields, null);

    public static Reply Success() => new(true, new Dictionary<string, object?>(), null);

    public static Reply Failure(string error) => new(false, new Dictionary<string, object?>(), error);

    public static Reply Failure(string error, IReadOnlyDictionary<string, object?> fields) => new(false, fields, error);

    /// <summary>The reply of a command not run because an earlier one of its file failed (ADR-016).</summary>
    public static Reply Skipped(string error) => new(false, new Dictionary<string, object?> { ["skipped"] = true }, error);

    /// <summary>The outbox line for this reply to <paramref name="command"/>, without its line break.</summary>
    public string ToJsonLine(Command command)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteString("file", command.File);
            writer.WriteNumber("line", command.Line);
            writer.WriteString("cmd", command.Text);
            writer.WriteBoolean("ok", Ok);
            foreach (KeyValuePair<string, object?> field in Fields)
            {
                writer.WritePropertyName(field.Key);
                WriteValue(writer, field.Value);
            }
            if (Error != null)
            {
                writer.WriteString("error", Error);
            }
            writer.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    private static void WriteValue(Utf8JsonWriter writer, object? value)
    {
        switch (value)
        {
            case null:
                writer.WriteNullValue();
                break;
            case string text:
                writer.WriteStringValue(text);
                break;
            case bool flag:
                writer.WriteBooleanValue(flag);
                break;
            case int number:
                writer.WriteNumberValue(number);
                break;
            case long number:
                writer.WriteNumberValue(number);
                break;
            case float number:
                WriteDouble(writer, number);
                break;
            case double number:
                WriteDouble(writer, number);
                break;
            case IReadOnlyDictionary<string, object?> map:
                writer.WriteStartObject();
                foreach (KeyValuePair<string, object?> entry in map)
                {
                    writer.WritePropertyName(entry.Key);
                    WriteValue(writer, entry.Value);
                }
                writer.WriteEndObject();
                break;
            case IEnumerable items:
                writer.WriteStartArray();
                foreach (object? item in items)
                {
                    WriteValue(writer, item);
                }
                writer.WriteEndArray();
                break;
            default:
                throw new ArgumentException($"A reply field cannot hold a {value.GetType().Name}", nameof(value));
        }
    }

    // JSON has no NaN nor infinity: they are written as null, which the comparison rules also give them.
    private static void WriteDouble(Utf8JsonWriter writer, double number)
    {
        if (double.IsFinite(number))
        {
            writer.WriteNumberValue(number);
        }
        else
        {
            writer.WriteNullValue();
        }
    }
}
