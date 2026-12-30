using System.Collections;
using System.Reflection;

using Dynastream.Fit;

using File = System.IO.File;

// Shifts every longitude in FIT files by a fixed number of degrees and rewrites the files in place.
//
//   dotnet run --project src/TrainLab.Tools.FitAnonymizer -- tests/TestData/fit -14.1
//
// Only the longitude moves. Distances along a line of latitude stay identical, so route
// lengths, shapes and the summary values in the golden JSON files don't change.
// Files that are not valid FIT files (the corrupt test fixtures) are skipped.
//
// Known issue: on the test files a shift of -14.1 moved positions by -28.2 degrees (cause not yet
// found). Always check the result with a FIT viewer before committing, and never run it twice.

if (args.Length != 2 || !Directory.Exists(args[0]) || !double.TryParse(args[1], out var shiftDegrees))
{
    Console.Error.WriteLine("Usage: dotnet run --project src/TrainLab.Tools.FitAnonymizer -- <folder> <longitude shift in degrees>");
    return 2;
}

// FIT stores positions in semicircles: 2^31 semicircles = 180 degrees.
const double SemicirclesPerDegree = 2147483648.0 / 180.0;
var shift = (long)Math.Round(shiftDegrees * SemicirclesPerDegree);

foreach (var path in Directory.GetFiles(args[0], "*.fit").OrderBy(p => p, StringComparer.Ordinal))
{
    var name = Path.GetFileName(path);
    var messages = new List<Mesg>();

    using (var input = File.OpenRead(path))
    {
        var decoder = new Decode();
        if (!decoder.IsFIT(input) || !Rewind(input) || !decoder.CheckIntegrity(input))
        {
            Console.WriteLine($"skip     {name} (not a valid FIT file)");
            continue;
        }

        Rewind(input);
        decoder.MesgEvent += (_, e) => messages.Add(e.mesg);
        decoder.Read(input);
    }

    var shifted = 0;
    foreach (var mesg in messages)
    {
        foreach (var field in FieldsOf(mesg))
        {
            if (!field.GetName().EndsWith("Long", StringComparison.Ordinal))
                continue;

            for (var i = 0; i < field.GetNumValues(); i++)
            {
                if (field.GetValue(i) is not int value || value == int.MaxValue)
                    continue; // missing value

                field.SetValue(i, (object)Wrap(value + shift));
                shifted++;
            }
        }
    }

    var temp = path + ".tmp";
    using (var output = File.Create(temp))
    {
        var encoder = new Encode(ProtocolVersion.V20);
        encoder.Open(output);
        foreach (var mesg in messages)
            encoder.Write(mesg);
        encoder.Close();
    }

    using (var check = File.OpenRead(temp))
    {
        if (!new Decode().CheckIntegrity(check))
        {
            Console.Error.WriteLine($"FAILED   {name}: the rewritten file did not pass the checksum; original kept.");
            continue;
        }
    }

    File.Move(temp, path, overwrite: true);
    Console.WriteLine($"shifted  {name} ({shifted} positions)");
}

return 0;

static bool Rewind(Stream stream)
{
    stream.Position = 0;
    return true;
}

// Keeps a longitude in the valid range after shifting (crossing 180 degrees wraps around).
static int Wrap(long semicircles)
{
    const long Full = 1L << 32;
    var wrapped = ((semicircles + (1L << 31)) % Full + Full) % Full - (1L << 31);
    return (int)wrapped;
}

// The SDK keeps a message's fields in a list that isn't part of its typed API,
// so find it by type instead of hard-coding every message that can hold a position.
static IEnumerable<Field> FieldsOf(Mesg mesg)
{
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    for (var type = mesg.GetType(); type is not null; type = type.BaseType)
    {
        foreach (var property in type.GetProperties(Flags))
        {
            if (property.GetIndexParameters().Length == 0 && typeof(IEnumerable<Field>).IsAssignableFrom(property.PropertyType))
                return ((IEnumerable)property.GetValue(mesg)!).Cast<Field>();
        }
        foreach (var member in type.GetFields(Flags))
        {
            if (typeof(IEnumerable<Field>).IsAssignableFrom(member.FieldType))
                return ((IEnumerable)member.GetValue(mesg)!).Cast<Field>();
        }
    }
    throw new InvalidOperationException("Could not find the field list on Mesg; the FIT SDK changed.");
}
