using MessagePack;
using SerializerFoundation;
using System;
using WorldSerialization;

namespace Formatters;

public sealed partial class WorldFormatterFactory : MessagePackFormatterFactory
{
#if NET9_0_OR_GREATER
    public override object? CreateFormatter<TWriteBuffer, TReadBuffer>(Type type)
#else
    public object? CreateFormatter<TWriteBuffer, TReadBuffer>(Type type)
        where TWriteBuffer : struct, IWriteBuffer
        where TReadBuffer : struct, IReadBuffer
#endif
    {
        if (type == typeof(SerializedWorld))
            return new WorldFormatter<TWriteBuffer, TReadBuffer>();
        else if (type == typeof(SerializedComponent))
            return new SerializedComponentFormatter<TWriteBuffer, TReadBuffer>();
        else if (type == typeof(SerializedObject))
            return new SerializedObjectFormatter<TWriteBuffer, TReadBuffer>();
        return null;
    }
}