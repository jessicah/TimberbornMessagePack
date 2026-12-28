using MessagePack;
using MessagePack.Formatters;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using WorldSerialization;

namespace Formatters;

public sealed partial class WorldFormatter<TWriteBuffer, TReadBuffer> : IMessagePackFormatter<TWriteBuffer, TReadBuffer, SerializedWorld>
{
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, string?> stringFormatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, SerializedObject?> objectFormatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, SerializedComponent?> componentFormatter = null!;
    IMessagePackFormatter<TWriteBuffer, TReadBuffer, Guid?> guidFormatter = null!;

    public void Initialize(MessagePackFormatterResolver resolver)
    {
        stringFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, string?>();
        objectFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, SerializedObject?>();
        componentFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, SerializedComponent?>();
        guidFormatter = resolver.GetFormatter<TWriteBuffer, TReadBuffer, Guid?>();
    }

    public void Serialize(ref TWriteBuffer buffer, ref SerializeState state, SerializedWorld value)
    {
        state.Enter();

        buffer.WriteArrayHeader(4);
        stringFormatter.Serialize(ref buffer, ref state, value.Version);
        stringFormatter.Serialize(ref buffer, ref state, string.Empty);
        buffer.WriteMapHeader(value.Singletons().Count());
        foreach (var singleton in value.Singletons())
        {
            stringFormatter.Serialize(ref buffer, ref state, singleton.Name);
            objectFormatter.Serialize(ref buffer, ref state, singleton.Value);
        }
        buffer.WriteArrayHeader(value.Entities().Count());
        foreach (var entity in value.Entities())
        {
            buffer.WriteArrayHeader(3);
            guidFormatter.Serialize(ref buffer, ref state, entity.Id);
            stringFormatter.Serialize(ref buffer, ref state, entity.TemplateName);

            string[] keys = [.. entity.Components()];

            buffer.WriteArrayHeader(keys.Length);

            foreach (var key in keys)
            {
                var component = entity.GetComponent(key);
                
                if (component.Name != key)
                {
                    throw new ArgumentException($"Component doesn't match key: {component.Name} != {key}");
                }
                
                componentFormatter.Serialize(ref buffer, ref state, component);
            }
        }

        state.Exit();
    }

    public void Deserialize(ref TReadBuffer buffer, ref DeserializeState state, ref SerializedWorld? value)
    {
        string? version = null;
        string? timestamp = null;

        state.Enter();

        var count = buffer.ReadArrayHeader(ref state);
        for (int ix = 0; ix < count; ix++)
        {
            switch (ix)
            {
                case 0:
                    stringFormatter.Deserialize(ref buffer, ref state, ref version);
                    value = new SerializedWorld(version);
                    break;
                case 1:
                    stringFormatter.Deserialize(ref buffer, ref state, ref timestamp);
                    break;
                case 2:
                    {
                        string? name = null;
                        SerializedObject? component = null;
                        
                        var singletonCount = buffer.ReadMapHeader(ref state);

                        value.EnsureSingletonCapacity(singletonCount);
                        
                        for (int jx = 0; jx < singletonCount; ++jx)
                        {
                            stringFormatter.Deserialize(ref buffer, ref state, ref name);
                            objectFormatter.Deserialize(ref buffer, ref state, ref component);

                            if (name is not null && component is not null)
                            {
                                value.AddSingleton(new(name, component));
                            }
                            else
                            {
                                Console.WriteLine($"Got a broken singleton: {name}");
                            }

                            name = null;
                            component = null;
                        }
                        break;
                    }
                case 3:
                    {
                        Guid? id = null;
                        string? templateName = null;
                        SerializedEntity? entity = null;

                        var entityCount = buffer.ReadArrayHeader(ref state);

                        value.EnsureEntityCapacity(entityCount);

                        for (int jx = 0; jx < entityCount; ++jx)
                        {
                            int propertyCount = buffer.ReadArrayHeader(ref state);

                            for (int kx = 0; kx < propertyCount; ++kx)
                            {
                                switch (kx)
                                {
                                    case 0:
                                        guidFormatter.Deserialize(ref buffer, ref state, ref id);
                                        break;
                                    case 1:
                                        stringFormatter.Deserialize(ref buffer, ref state, ref templateName);
                                        break;
                                    case 2:
                                        {
                                            if (id is not null && templateName is not null)
                                            {
                                                entity = new(id.Value, templateName);
                                            }

                                            SerializedComponent? component = null;

                                            var componentCount = buffer.ReadArrayHeader(ref state);

                                            for (int lx = 0; lx < componentCount; ++lx)
                                            {
                                                componentFormatter.Deserialize(ref buffer, ref state, ref component);

                                                if (entity is not null && component is not null)
                                                {
                                                    entity.AddComponent(component);
                                                }

                                                component = null;
                                            }
                                            break;
                                        }
                                    default:
                                        buffer.Skip();
                                        break;
                                }
                            }

                            if (entity is not null)
                            {
                                value.AddEntity(entity);
                            }

                            id = null;
                            templateName = null;
                            entity = null;
                        }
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