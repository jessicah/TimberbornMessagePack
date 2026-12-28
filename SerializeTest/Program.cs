
using Formatters;
using MessagePack;
using MessagePack.Unity;
using System.Diagnostics;
using System.Text.Json;
using WorldSerialization;

string worldJsonFilename = @"O:\OneDrive\Documents\Timberborn Save\world.json";

SerializedObjectReaderWriter readerWriter = new();

Stopwatch stopwatch = Stopwatch.StartNew();

var obj = readerWriter.ReadJson(File.OpenRead(worldJsonFilename));

stopwatch.Stop();

Console.WriteLine($"Deserialized payload with version: ${obj.Get<string>("GameVersion")} in {stopwatch.Elapsed}");

// Convert the object into a SerializedWorld

var world = new SerializedWorld(obj.Get<string>("GameVersion"));

var singletons = obj.Get<SerializedObject>("Singletons");
var entities = obj.GetArray<SerializedObject>("Entities");

Console.WriteLine($"singletons: {singletons.Properties().Count()}");
Console.WriteLine($"entities: {entities.Length}");

foreach (var key in singletons.Properties())
{
    world.AddSingleton(new(key, singletons.Get<SerializedObject>(key)));
}

foreach (var entity in entities)
{
    var serializedEntity = new SerializedEntity(entity.Get<Guid>("Id"), entity.Get<string>("Template"));
    var components = entity.Get<SerializedObject>("Components");

    foreach (var property in components.Properties())
    {
        var component = new SerializedComponent(property, components.Get<SerializedObject>(property));
        serializedEntity.AddComponent(component);
    }

    world.AddEntity(serializedEntity);
}

Console.WriteLine($"Processed {singletons.Properties().Count()} singletons & {entities.Length} entities");

stopwatch.Restart();

var options = new MessagePackSerializerOptions(
    MessagePackFormatterFactory.Combine(new WorldFormatterFactory(), new StringInterningFormatterFactory(), MessagePackFormatterFactory.DotNetOptimizedAot.WithUnity()));

string messagePackFilename = @"O:\OneDrive\Documents\Timberborn Save\world.new.msgpack";

byte[] bytes = MessagePackSerializer.Serialize(world, options);

stopwatch.Stop();

world = null;

Console.WriteLine($"Serialized {bytes.Length} in {stopwatch.Elapsed}");
Console.WriteLine($" - Wrote {Stats.QuaternionCount} quarternions");
Console.WriteLine($" - Wrote {Stats.Vector3Count} vector3s");
Console.WriteLine($" - Wrote {Stats.Vector2Count} vector2s");
Console.WriteLine($" - Wrote {Stats.ColorCount} colours");

stopwatch.Restart();

SerializedWorld world2 = MessagePackSerializer.Deserialize<SerializedWorld>(bytes, options);

stopwatch.Stop();

Console.WriteLine($"Deserialized {bytes.Length} in {stopwatch.Elapsed}");

stopwatch.Restart();

File.WriteAllBytes(messagePackFilename, bytes);

stopwatch.Stop();

Console.WriteLine($"Wrote messagepack to file in {stopwatch.Elapsed}");
