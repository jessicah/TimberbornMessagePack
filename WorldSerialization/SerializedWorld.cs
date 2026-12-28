using System;
using System.Collections.Generic;

namespace WorldSerialization;

public class SerializedWorld
{
    private readonly Dictionary<string, SerializedSingleton> _singletons = new Dictionary<string, SerializedSingleton>();

    private readonly List<SerializedEntity> _entities = new List<SerializedEntity>();

    public string Version { get; }

    public SerializedWorld(string version)
    {
        Version = version;
    }

    public IEnumerable<SerializedEntity> Entities()
    {
        return _entities.AsReadOnlyEnumerable();
    }

    public IEnumerable<SerializedSingleton> Singletons()
    {
        return _singletons.Values.AsReadOnlyEnumerable();
    }

    public void AddEntity(SerializedEntity serializedEntity)
    {
        _entities.Add(serializedEntity);
    }

    public void AddSingleton(SerializedSingleton serializedSingleton)
    {
        _singletons.Add(serializedSingleton.Name, serializedSingleton);
    }

    public SerializedObject GetOrAddSingleton(string name)
    {
        if (!_singletons.TryGetValue(name, out SerializedSingleton value))
        {
            value = new SerializedSingleton(name);
            _singletons.Add(name, value);
        }
        return value.Value;
    }

    public SerializedObject GetSingleton(string name)
    {
        if (_singletons.TryGetValue(name, out SerializedSingleton value))
        {
            return value.Value;
        }
        throw new ArgumentException("Singleton '" + name + "' does not exist.");
    }

    public bool HasSingleton(string name)
    {
        return _singletons.ContainsKey(name);
    }

    public void EnsureSingletonCapacity(int length) => _singletons.EnsureCapacity(length);

    public void EnsureEntityCapacity(int length) => _entities.Capacity = length;
}