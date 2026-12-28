using MessagePack;
using MessagePack.Formatters;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Resources;
using System.Text;
using UnityEngine;
using WorldSerialization;
using static MessagePack.DecodedMessage;

namespace Formatters;

public enum Tag : byte
{
    Int,
    Float,
    Boolean,
    String,
    Object,
    Char,
    Quaternion,
    Vector3,
    Vector3Int,
    Vector2,
    Vector2Int,
    Guid,
    Color,
    Enum,
    Array,
    TypedArray
}

public static class Stats
{
    public static int QuaternionCount { get; set; }
    public static int Vector3Count { get; set; }
    public static int Vector2Count { get; set; }
    public static int ColorCount { get; set; }
}

public sealed partial class SerializedObjectFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, SerializedObject>
{
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, string?> stringFormatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, Guid?> guidFormatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, Quaternion?> quaternionFormatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, Vector3?> vector3Formatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, Vector3Int?> vector3IntFormatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, Vector2?> vector2Formatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, Vector2Int?> vector2IntFormatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, Color?> colorFormatter = null!;

    public void Initialize(MessagePackFormatterResolver resolver)
    {
        stringFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, string?>();
        guidFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Guid?>();
        quaternionFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Quaternion?>();
        vector3Formatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Vector3?>();
        vector3IntFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Vector3Int?>();
        vector2Formatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Vector2?>();
        vector2IntFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Vector2Int?>();
        colorFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Color?>();
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, SerializedObject value)
    {
        state.Enter();

        var keys = value.Properties().ToList();

        buffer.WriteMapHeader(keys.Count);

        foreach (var key in keys)
        {
            stringFormatter.Serialize(ref buffer, ref state, key);
            var obj = value.GetSerialized(key);
            SerializePrimitiveValue(ref buffer, ref state, obj);
        }

        state.Exit();
    }

    private Tag SerializeObjectTag(SerializedObject value)
    {
        var props = value.Properties().ToArray();

        switch (props)
        {
            case ["X", "Y", "Z", "W"]:
                return Tag.Quaternion;
            case ["X", "Y", "Z"]:
                {
                    var (xf, yf, zf) = (value.Get<float>("X"), value.Get<float>("Y"), value.Get<float>("Z"));
                    if ((int)xf == xf && (int)yf == yf && (int)zf == zf)
                    {
                        return Tag.Vector3Int;
                    }
                    else
                    {
                        return Tag.Vector3;
                    }
                }
            case ["X", "Y"]:
                {
                    var (xf, yf) = (value.Get<float>("X"), value.Get<float>("Y"));
                    if ((int)xf == xf && (int)yf == yf)
                    {
                        return Tag.Vector2Int;
                    }
                    else
                    {
                        return Tag.Vector2;
                    }
                }
            case ["r", "g", "b", "a"]:
                return Tag.Color;
            default:
                return Tag.Object;
        }
    }

    private Tag SerializeTag(ref TWriteBuffer buffer, object value, bool write = true)
    {
        Tag tag = value switch
        {
            int => Tag.Int,
            float => Tag.Float,
            bool => Tag.Boolean,
            char => Tag.Char,
            string s => Guid.TryParse(s, out var _result) ? Tag.Guid : Tag.String,
            object[] array => AsTypedArray(array) ? Tag.TypedArray : Tag.Array,
            Guid => Tag.Guid,
            Quaternion => Tag.Quaternion,
            Vector2 => Tag.Vector2,
            Vector2Int => Tag.Vector2Int,
            Vector3 => Tag.Vector3,
            Vector3Int => Tag.Vector3Int,
            Color => Tag.Color,
            SerializedObject serialized => SerializeObjectTag(serialized),
            _ => throw new ArgumentOutOfRangeException(nameof(value), $"Unknown type to serialize: {value.GetType()}")
        };

        if (write)
        {
            buffer.WriteByte((byte)tag);
        }

        return tag;
    }

    private bool AsTypedArray(object[] array)
    {
        if (array.Length == 0) return false;
        if (array.Length == 1) return true;

        Type first = array[0].GetType();

        if (first.IsArray) return false;

        return array.All(item => item.GetType() == first);
    }

    private void SerializePrimitiveValue(ref TWriteBuffer buffer, ref SerializeState state, object obj, bool includeTag = true)
    {
        state.Enter();

        Tag? tag = null;

        if (includeTag)
        {
            buffer.WriteArrayHeader(2);
            tag = SerializeTag(ref buffer, obj);
        }

        switch (obj)
        {
            case int num:
                buffer.WriteInt32(num);
                break;
            case float num:
                buffer.WriteSingle(num);
                break;
            case bool flag:
                buffer.WriteBoolean(flag);
                break;
            case char chr:
                buffer.WriteChar(chr);
                break;
            case string str:
                if (Guid.TryParse(str, out var id))
                {
                    guidFormatter.Serialize(ref buffer, ref state, id);
                }
                else
                {
                    stringFormatter.Serialize(ref buffer, ref state, str);
                }
                break;
            case SerializedObject serialized:
                if (TrySerializePrimitive(ref buffer, ref state, serialized) == false)
                {
                    Serialize(ref buffer, ref state, serialized);
                }
                break;
            case object[] array:
                if (tag.HasValue && tag == Tag.TypedArray)
                {
                    Tag typedArrayTag = SerializeTag(ref buffer, array[0], write: false);
                    buffer.WriteArrayHeader(array.Length + 1);
                    buffer.WriteByte((byte)typedArrayTag);

                    foreach (var item in array)
                    {
                        SerializePrimitiveValue(ref buffer, ref state, item, includeTag: false);
                    }
                }
                else
                {
                    buffer.WriteArrayHeader(array.Length);
                    
                    foreach (var item in array)
                    {
                        SerializePrimitiveValue(ref buffer, ref state, item);
                    }
                }
                break;
            case Guid guid:
                guidFormatter.Serialize(ref buffer, ref state, guid);
                break;

            default:
                throw new ArgumentException($"Unable to serialize object of type: {obj.GetType()}");
        }

        state.Exit();
    }

    private bool TrySerializePrimitive(ref TWriteBuffer buffer, ref SerializeState state, SerializedObject value)
    {
        bool serialized = false;

        state.Enter();

        var props = value.Properties().ToArray();

        switch (props)
        {
            case ["X", "Y", "Z", "W"]:
                quaternionFormatter.Serialize(ref buffer, ref state, new(value.Get<float>("X"), value.Get<float>("Y"), value.Get<float>("Z"), value.Get<float>("W")));
                serialized = true;
                ++Stats.QuaternionCount;
                break;
            case ["X", "Y", "Z"]:
                {
                    var (xf, yf, zf) = (value.Get<float>("X"), value.Get<float>("Y"), value.Get<float>("Z"));
                    if ((int)xf == xf && (int)yf == yf && (int)zf == zf)
                    {
                        vector3IntFormatter.Serialize(ref buffer, ref state, new((int)xf, (int)yf, (int)zf));
                    }
                    else
                    {
                        vector3Formatter.Serialize(ref buffer, ref state, new(xf, yf, zf));
                    }
                    serialized = true;
                    ++Stats.Vector3Count;
                    break;
                }
            case ["X", "Y"]:
                {
                    var (xf, yf) = (value.Get<float>("X"), value.Get<float>("Y"));
                    if ((int)xf == xf && (int)yf == yf)
                    {
                        vector2IntFormatter.Serialize(ref buffer, ref state, new((int)xf, (int)yf));
                    }
                    else
                    {
                        vector2Formatter.Serialize(ref buffer, ref state, new(value.Get<float>("X"), value.Get<float>("Y")));
                    }
                    serialized = true;
                    ++Stats.Vector2Count;
                    break;
                }
            case ["r", "g", "b", "a"]:
                colorFormatter.Serialize(ref buffer, ref state, new(value.Get<float>("r"), value.Get<float>("g"), value.Get<float>("b"), value.Get<float>("a")));
                serialized = true;
                ++Stats.ColorCount;
                break;
            default:
                //Console.WriteLine($"No handle for type with properties: {string.Join(", ", props)}");
                break;
        }

        state.Exit();

        return serialized;
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref SerializedObject? value)
    {
        string? property = null;
        object? obj = null;

        state.Enter();

        var propertyCount = buffer.ReadMapHeader(ref state);

        Dictionary<string, object> values = [];

        for (int ix = 0; ix < propertyCount; ++ix)
        {
            stringFormatter.Deserialize(ref buffer, ref state, ref property);
            DeserializePrimitiveValue(ref buffer, ref state, ref obj);
            //Console.WriteLine($"{property} = {obj.ToString()}");

            values[property] = obj;

            property = null;
        }

        value = new SerializedObject(values);

        state.Exit();
    }

    private void DeserializeTypedValue(ref TReadBuffer buffer, ref DeserializeState state, ref object? value, Tag tag)
    {
        state.Enter();

        switch (tag)
        {
            case Tag.Int:
                value = buffer.ReadInt32();
                break;
            case Tag.Float:
                value = buffer.ReadSingle();
                break;
            case Tag.Boolean:
                value = buffer.ReadBoolean();
                break;
            case Tag.Char:
                value = buffer.ReadChar();
                break;
            case Tag.Guid:
                {
                    Guid? guid = null;
                    guidFormatter.Deserialize(ref buffer, ref state, ref guid);
                    value = guid;
                    break;
                }
            case Tag.String:
                {
                    string? str = null;
                    stringFormatter.Deserialize(ref buffer, ref state, ref str);
                    value = str;
                    break;
                }
            case Tag.Quaternion:
                {
                    Quaternion? quaternion = null;
                    quaternionFormatter.Deserialize(ref buffer, ref state, ref quaternion);
                    SerializedObject obj = new(new()
                    {
                        ["X"] = quaternion.Value.x,
                        ["Y"] = quaternion.Value.y,
                        ["Z"] = quaternion.Value.z,
                        ["W"] = quaternion.Value.w,
                    });
                    value = obj;
                    break;
                }
            case Tag.Vector2:
                {
                    Vector2? vector = null;
                    vector2Formatter.Deserialize(ref buffer, ref state, ref vector);
                    SerializedObject obj = new(new()
                    {
                        ["X"] = vector.Value.x,
                        ["Y"] = vector.Value.y,
                    });
                    value = obj;
                    break;
                }
            case Tag.Vector2Int:
                {
                    Vector2Int? vector = null;
                    vector2IntFormatter.Deserialize(ref buffer, ref state, ref vector);
                    SerializedObject obj = new(new()
                    {
                        ["X"] = vector.Value.x,
                        ["Y"] = vector.Value.y,
                    });
                    value = obj;
                    break;
                }
            case Tag.Vector3:
                {
                    Vector3? vector = null;
                    vector3Formatter.Deserialize(ref buffer, ref state, ref vector);
                    SerializedObject obj = new(new()
                    {
                        ["X"] = vector.Value.x,
                        ["Y"] = vector.Value.y,
                        ["Z"] = vector.Value.z,
                    });
                    value = obj;
                    break;
                }
            case Tag.Vector3Int:
                {
                    Vector3Int? vector = null;
                    vector3IntFormatter.Deserialize(ref buffer, ref state, ref vector);
                    SerializedObject obj = new(new()
                    {
                        ["X"] = vector.Value.x,
                        ["Y"] = vector.Value.y,
                        ["Z"] = vector.Value.z,
                    });
                    value = obj;
                    break;
                }
            case Tag.Color:
                {
                    Color? color = null;
                    colorFormatter.Deserialize(ref buffer, ref state, ref color);
                    SerializedObject obj = new(new()
                    {
                        ["r"] = color.Value.r,
                        ["g"] = color.Value.g,
                        ["b"] = color.Value.b,
                        ["a"] = color.Value.a,
                    });
                    value = obj;
                    break;
                }
            case Tag.Array:
                {
                    var arrayLength = buffer.ReadArrayHeader(ref state);
                    Array array = Array.CreateInstance(typeof(object), arrayLength);
                    for (int jx = 0; jx < arrayLength; ++jx)
                    {
                        object? item = null;
                        DeserializePrimitiveValue(ref buffer, ref state, ref item);
                        array.SetValue(item, jx);
                    }
                    value = array;
                    break;
                }
            case Tag.Object:
                {
                    SerializedObject? obj = null;
                    Deserialize(ref buffer, ref state, ref obj);
                    value = obj;
                    break;
                }
            case Tag.TypedArray:
                {
                    var arrayLength = buffer.ReadArrayHeader(ref state);
                    Array array = Array.CreateInstance(typeof(object), arrayLength - 1);
                    byte typedArrayTag = buffer.ReadByte();
                    for (int jx = 1; jx < arrayLength; ++jx)
                    {
                        object? item = null;
                        DeserializeTypedValue(ref buffer, ref state, ref item, (Tag)typedArrayTag);
                        array.SetValue(item, jx - 1);
                    }
                    value = array;
                    break;
                }
        }

        state.Exit();
    }

    private void DeserializePrimitiveValue(ref TReadBuffer buffer, ref DeserializeState state, ref object? value)
    {
        Tag? tag = null;

        state.Enter();

        var arrayCount = buffer.ReadArrayHeader(ref state);

        for (int ix = 0; ix < arrayCount; ++ix)
        {
            switch (ix)
            {
                case 0:
                    tag = (Tag)buffer.ReadByte();
                    break;
                case 1:
                    {
                        if (tag is null)
                        {
                            // Serialization error...
                            Console.WriteLine($"Unable to deserialize unknown tag");
                            buffer.Skip();
                            break;
                        }

                        DeserializeTypedValue(ref buffer, ref state, ref value, tag.Value);

                        tag = null;

                        break;
                    }
                default:
                    buffer.Skip();
                    break;
            }
        }

        state.Exit();
    }
}