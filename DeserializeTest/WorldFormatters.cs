using MessagePack;
using MessagePack.Formatters;
using WorldSerialization;

namespace DeserializeTest;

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
        SerializedObject? props = null;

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
                    objectFormatter.Deserialize(ref buffer, ref state, ref props);
                    break;
                default:
                    buffer.Skip();
                    break;
            }
        }

        state.Exit();

        if (name is null || props is null)
        {
            throw new ArgumentException("Unable to parse serialized component");
        }

        value = new(name, props);
    }
}

public sealed partial class SerializedEntityFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, SerializedEntity>
{
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, string?> stringFormatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, SerializedComponent?> componentFormatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, Guid?> guidFormatter = null!;

    public void Initialize(MessagePackFormatterResolver resolver)
    {
        stringFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, string?>();
        componentFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, SerializedComponent?>();
        guidFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Guid?>();
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, SerializedEntity value)
    {
        state.Enter();

        buffer.WriteArrayHeader(3);
        guidFormatter.Serialize(ref buffer, ref state, value.Id);
        stringFormatter.Serialize(ref buffer, ref state, value.TemplateName);

        var keys = value.Components().ToArray();

        buffer.WriteMapHeader(keys.Count());

        for (int ix = 0; ix < keys.Count(); ++ix)
        {
            stringFormatter.Serialize(ref buffer, ref state, keys[ix]);
            componentFormatter.Serialize(ref buffer, ref state, value.GetComponent(keys[ix]));
        }

        state.Exit();
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref SerializedEntity? value)
    {
        Guid? id = null;
        string? templateName = null;
        Dictionary<string, SerializedComponent?> components = [];

        state.Enter();

        var count = buffer.ReadArrayHeader(ref state);
        for (int ix = 0; ix < count; ix++)
        {
            switch (ix)
            {
                case 0:
                    guidFormatter.Deserialize(ref buffer, ref state, ref id);
                    break;
                case 1:
                    stringFormatter.Deserialize(ref buffer, ref state, ref templateName);
                    break;
                case 2:
                    {
                        string? componentName = null;
                        SerializedComponent? props = null;

                        int componentCount = buffer.ReadMapHeader(ref state);
                        
                        for (int jx = 0; jx < componentCount; ++jx)
                        {
                            stringFormatter.Deserialize(ref buffer, ref state, ref componentName);
                            componentFormatter.Deserialize(ref buffer, ref state, ref props);

                            if (componentName is not null && props is not null)
                            {
                                components.Add(componentName, props);
                            }
                            else throw new ArgumentException("Unable to parse component");

                            componentName = null;
                            props = null;
                        }

                        break;
                    }
                default:
                    Console.WriteLine($"Unknown SerializedComponent field: {ix}");
                    buffer.Skip();
                    break;
            }
        }

        state.Exit();

        if (id is null || templateName is null)
        {
            throw new ArgumentException("Unable to parse serialized component");
        }

        value = new(id.Value, templateName);
        foreach (var component in components)
        {
            if (component.Value is not null)
                value.AddComponent(component.Value);
        }
    }
}

public sealed partial class SerializedSingletonFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, SerializedSingleton>
{
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, string?> stringFormatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, SerializedObject?> objectFormatter = null!;

    public void Initialize(MessagePackFormatterResolver resolver)
    {
        stringFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, string?>();
        objectFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, SerializedObject?>();
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, SerializedSingleton value)
    {
        state.Enter();

        buffer.WriteArrayHeader(2);
        stringFormatter.Serialize(ref buffer, ref state, value.Name);
        objectFormatter.Serialize(ref buffer, ref state, value.Value);

        state.Exit();
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref SerializedSingleton? value)
    {
        string? name = null;
        SerializedObject? props = null;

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
                    objectFormatter.Deserialize(ref buffer, ref state, ref props);
                    break;
                default:
                    Console.WriteLine($"Unknown SerializedSingleton field: {ix}");
                    buffer.Skip();
                    break;
            }
        }

        state.Exit();

        if (name is null || props is null)
        {
            throw new ArgumentException("Unable to parse serialized singleton");
        }

        value = new(name, props);
    }
}

public sealed partial class SerializedWorldFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, SerializedWorld>
{
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, string?> stringFormatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, SerializedSingleton?> singletonFormatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, SerializedEntity?> entityFormatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, SerializedObject?> objectFormatter = null!;

    public void Initialize(MessagePackFormatterResolver resolver)
    {
        stringFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, string?>();
        singletonFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, SerializedSingleton?>();
        entityFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, SerializedEntity?>();
        objectFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, SerializedObject?>();
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, SerializedWorld value)
    {
        state.Enter();

        buffer.WriteMapHeader(4);
        stringFormatter.Serialize(ref buffer, ref state, "GameVersion");
        stringFormatter.Serialize(ref buffer, ref state, value.Version);
        stringFormatter.Serialize(ref buffer, ref state, "Timestamp");
        stringFormatter.Serialize(ref buffer, ref state, string.Empty);
        stringFormatter.Serialize(ref buffer, ref state, "Singletons");
        buffer.WriteMapHeader(value.Singletons().Count());
        foreach (var singleton in value.Singletons())
        {
            stringFormatter.Serialize(ref buffer, ref state, singleton.Name);
            objectFormatter.Serialize(ref buffer, ref state, singleton.Value);
        }
        stringFormatter.Serialize(ref buffer, ref state, "Entities");
        buffer.WriteArrayHeader(value.Entities().Count());
        foreach (var entity in value.Entities())
        {

        }

        state.Exit();
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref SerializedWorld? value)
    {
        string? name = null;
        SerializedObject? props = null;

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
                    objectFormatter.Deserialize(ref buffer, ref state, ref props);
                    break;
                default:
                    buffer.Skip();
                    break;
            }
        }

        state.Exit();

        if (name is null || props is null)
        {
            throw new ArgumentException("Unable to parse serialized singleton");
        }

        
    }
}
