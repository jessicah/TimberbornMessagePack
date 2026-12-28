using MessagePack;
using MessagePack.Formatters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using WorldSerialization;

namespace Formatters;

public sealed partial class SerializedComponentFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, SerializedComponent>
{
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, string?> stringFormatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, SerializedObject?> objectFormatter = null!;

    public void Initialize(MessagePackFormatterResolver resolver)
    {
        stringFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, string?>();
        objectFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, SerializedObject?>();
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, SerializedComponent value)
    {
        state.Enter();

        buffer.WriteArrayHeader(2);
        stringFormatter.Serialize(ref buffer, ref state, value.Name);
        objectFormatter.Serialize(ref buffer, ref state, value.Value);

        state.Exit();
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref SerializedComponent? value)
    {
        string? name = null;
        SerializedObject? obj = null;

        state.Enter();

        var count = buffer.ReadArrayHeader(ref state);
        for (int ix = 0; ix < count; ix++)
        {
            switch (ix)
            {
                case 0:
                    stringFormatter.Deserialize(ref buffer, ref state, ref name);
                    break;
                case 1:
                    objectFormatter.Deserialize(ref buffer, ref state, ref obj);
                    break;
                default:
                    buffer.Skip();
                    break;
            }
        }

        state.Exit();

        if (name is not null && obj is not null)
        {
            value = new(name, obj);
        }
    }
}