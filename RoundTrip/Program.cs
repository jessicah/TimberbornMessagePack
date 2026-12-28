
using Formatters;
using MessagePack;
using MessagePack.Unity;
using System.Diagnostics;
using System.Text.Json;
using WorldSerialization;

Stopwatch stopwatch = Stopwatch.StartNew();

var options = new MessagePackSerializerOptions(
    MessagePackFormatterFactory.Combine(new WorldFormatterFactory(), new StringInterningFormatterFactory(), MessagePackFormatterFactory.DotNetOptimizedAot.WithUnity()))
{
    MaxBufferedMessageSize = long.MaxValue
};

#if false
string messagePackFilename = @"O:\OneDrive\Documents\Timberborn Save\world.new.msgpack";
#else
string messagePackFilename = @"O:\OneDrive\Documents\Timberborn Save\world.typed.array.msgpack";
#endif

SerializedWorld world = MessagePackSerializer.Deserialize<SerializedWorld>(File.OpenRead(messagePackFilename), options);

stopwatch.Stop();

Console.WriteLine($"Deserialized world in {stopwatch.Elapsed}");

stopwatch.Restart();

byte[] bytes = MessagePackSerializer.Serialize(world, options);

stopwatch.Stop();

Console.WriteLine($"Serialized world to {BytesWithUnits(bytes.Length)} in {stopwatch.Elapsed}");

File.WriteAllBytes(@"O:\OneDrive\Documents\Timberborn Save\world.typed.array.msgpack", bytes);

MessagePackSerializer.Deserialize<SerializedWorld>(bytes, options);

var json = MessagePackSerializer.ConvertToJson(bytes);

using var document = JsonDocument.Parse(json);

using var writer = new Utf8JsonWriter(File.OpenWrite(@"O:\OneDrive\Documents\Timberborn Save\singletons.json"), new()
{
    Indented = true,
    IndentCharacter = '\t',
    SkipValidation = true
});

document.RootElement.EnumerateArray().ElementAt(2).WriteTo(writer);

static string BytesWithUnits(int length) => length switch
{
    < 1024 => $"{length} bytes",
    < (1024 * 1024) => $"{length / 1024} kB",
    < (1024 * 1024 * 1024) => $"{length / 1024 / 1024} MB",
    _ => $"{length / 1024 / 1024 / 1024} GB"
};