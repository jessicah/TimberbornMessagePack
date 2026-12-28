using MessagePack;
using MessagePack.Unity;
using SerializerFoundation;
using System.Buffers;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.IO.Pipelines;
using System.Text.Json;
using System.Text.Json.Nodes;
using UnityEngine;

string worldJsonFilename = @"O:\OneDrive\Documents\Timberborn Save\world.json";

var json = JsonNode.Parse(File.OpenRead(worldJsonFilename));

var gameVersion = json!["GameVersion"];
var timestamp = json!["Timestamp"];
var singletons = json!["Singletons"];
var entities = json!["Entities"];

var options = new MessagePackSerializerOptions(
    MessagePackFormatterFactory.Combine(new StringInterningFormatterFactory(), MessagePackFormatterFactory.DotNetOptimizedAot.WithUnity()));

string messagePackFilename = @"O:\OneDrive\Documents\Timberborn Save\world.messagepack";

using var stream = File.OpenWrite(messagePackFilename);

//var output = new ArrayBufferWriter<byte>();
var output = PipeWriter.Create(stream);

var buffer = new BufferWriterWriteBuffer(output);

Stopwatch stopwatch = Stopwatch.StartNew();

buffer.WriteMapHeader(4);
buffer.WriteString("GameVersion");
buffer.WriteString(gameVersion.GetValue<string>());
buffer.WriteString("Timestamp");
buffer.WriteString(timestamp.GetValue<string>());
buffer.WriteString("Singletons");
WriteSingletons(ref buffer, singletons.AsObject());
buffer.WriteString("Entities");
WriteEntities(ref buffer, entities.AsArray());

buffer.Flush();

output.Complete();

stream.Close();

stopwatch.Stop();

Console.WriteLine($"Wrote message pack to: {messagePackFilename} in {stopwatch.Elapsed}");

void WriteSingletons(ref BufferWriterWriteBuffer buffer, JsonObject singletonObjects)
{
    buffer.WriteMapHeader(singletonObjects.Count);

    foreach (var singletonObject in singletonObjects)
    {
        WriteSingleton(ref buffer, singletonObject.Key, singletonObject.Value);
    }
}

void WriteSingleton(ref BufferWriterWriteBuffer buffer, string name, JsonNode value)
{
    buffer.WriteString(name);

    switch (value.GetValueKind())
    {
        case JsonValueKind.Array:
            {
                var arrayValue = value.AsArray();
                buffer.WriteArrayHeader(arrayValue.Count);
                foreach (var item in arrayValue)
                {
                    WritePrimitive(ref buffer, item);
                }
                break;
            }
        case JsonValueKind.Object:
            {
                var objectValue = value.AsObject();
                buffer.WriteMapHeader(objectValue.Count);
                foreach (var item in objectValue)
                {
                    buffer.WriteString(item.Key);
                    WritePrimitive(ref buffer, item.Value);
                }
                break;
            }
        default:
            {
                WritePrimitive(ref buffer, value);
                break;
            }
    }
}

void WriteEntities(ref BufferWriterWriteBuffer buffer, JsonArray entitiesArray)
{
    buffer.WriteArrayHeader(entitiesArray.Count);

    foreach (var entity in entitiesArray)
    {
        var entityObject = entity.AsObject();

        var id = entityObject["Id"].GetValue<string>();
        var template = entityObject["Template"].GetValue<string>();
        var components = entityObject["Components"];

        if (Guid.TryParse(id, out var guidId) == false)
        {
            throw new ArgumentException($"Unable to parse id '{id}' as guid");
        }

        buffer.WriteMapHeader(3);
        buffer.WriteByte(0);
        MessagePackSerializer.Serialize<Guid>(guidId, options);
        buffer.WriteByte(1);
        buffer.WriteString(template);
        buffer.WriteByte(2);
        WritePrimitive(ref buffer, components);
    }
}

TValue Get<TValue>(JsonObject value, string key)
{
    return value![key]!.GetValue<TValue>();
}

void WritePrimitive(ref BufferWriterWriteBuffer buffer, JsonNode value)
{
    if (value.GetValueKind() == JsonValueKind.Object)
    {
        var obj = value.AsObject();
        var keys = obj.Select(item => item.Key).ToList();

        if (keys.Count == 4 && keys.Intersect(["X", "Y", "Z", "W"]).Count() == 4)
        {
            // Have a quaternion
            MessagePackSerializer.Serialize<Quaternion>(new(Get<float>(obj, "X"), Get<float>(obj, "Y"), Get<float>(obj, "Z"), Get<float>(obj, "W")), options);
        }
        else if (keys.Count == 3 && keys.Intersect(["X", "Y", "Z"]).Count() == 3)
        {
            // have a vector3
            var (xf, yf, zf) = (Get<float>(obj, "X"), Get<float>(obj, "Y"), Get<float>(obj, "Z"));
            var (xi, yi, zi) = ((int)xf, (int)yf, (int)zf);

            if ((xi, yi, zi) == (xf, yf, zf))
            {
                MessagePackSerializer.Serialize<Vector3Int>(new(xi, yi, zi), options);
            }
            else
            {
                MessagePackSerializer.Serialize<Vector3>(new(xf, yf, zf), options);
            }
        }
        else if (keys.Count == 2 && keys.Intersect(["X", "Y"]).Count() == 2)
        {
            // have a vector2
            var (xf, yf) = (Get<float>(obj, "X"), Get<float>(obj, "Y"));
            var (xi, yi) = ((int)xf, (int)yf);

            if ((xi, yi) == (xf, yf))
            {
                MessagePackSerializer.Serialize<Vector2Int>(new(xi, yi), options);
            }
            else
            {
                MessagePackSerializer.Serialize<Vector2>(new(xf, yf), options);
            }
        }
        else if (keys.Count == 4 && keys.Intersect(["r", "g", "b", "a"]).Count() == 4)
        {
            // have a color
            var (r, g, b, a) = (Get<float>(obj, "r"), Get<float>(obj, "g"), Get<float>(obj, "b"), Get<float>(obj, "a"));

            MessagePackSerializer.Serialize<Color>(new(r, g, b, a), options);
        }
        else
        {
            buffer.WriteMapHeader(keys.Count);

            foreach (var item in obj)
            {
                buffer.WriteString(item.Key);
                WritePrimitive(ref buffer, item.Value);
            }
        }
    }
    else if (value.GetValueKind() == JsonValueKind.Array)
    {
        var array = value.AsArray();
        buffer.WriteArrayHeader(array.Count);
        foreach (var item in array)
        {
            WritePrimitive(ref buffer, item);
        }
    }
    else if (value.GetValueKind() == JsonValueKind.Null)
    {
        buffer.WriteNil();
    }
    else if (value.GetValueKind() == JsonValueKind.True)
    {
        buffer.WriteBoolean(true);
    }
    else if (value.GetValueKind() == JsonValueKind.False)
    {
        buffer.WriteBoolean(false);
    }
    else if (value.GetValueKind() == JsonValueKind.String)
    {
        buffer.WriteString(value.GetValue<string>());
    }
    else if (value.GetValueKind() == JsonValueKind.Number)
    {
        if ((float?)value is float floatValue)
        {
            int intValue = (int)floatValue;

            if (intValue == floatValue)
            {
                buffer.WriteInt32(intValue);
            }
            else
            {
                buffer.WriteSingle(floatValue);
            }
        }
        else
        {
            throw new ArgumentException("Unable to parse number");
        }
    }
}