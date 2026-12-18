using System.Text;
using System.Text.Json;
using TypingTrainer.Core.Models;
using TypingTrainer.Core.Services;

namespace TypingTrainer.Core.Storage;


public static class SeedData
{
    public static List<WordDictionary> Load()
    {
        var asm = typeof(SeedData).Assembly;
        var result = new List<WordDictionary>();
        foreach (var name in asm.GetManifestResourceNames().Where(n => n.StartsWith("Seed.")).OrderBy(n => n))
        {
            using var stream = asm.GetManifestResourceStream(name);
            if (stream == null) continue;
            using var reader = new StreamReader(stream, Encoding.UTF8);
            var d = JsonSerializer.Deserialize<WordDictionary>(reader.ReadToEnd(), JsonDefaults.Options);
            if (d == null) continue;
            DictionaryValidator.Normalize(d);
            result.Add(d);
        }
        return result;
    }
}
