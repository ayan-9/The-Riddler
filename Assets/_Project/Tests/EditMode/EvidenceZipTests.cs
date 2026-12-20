using System.IO;
using System.IO.Compression;
using System.Linq;
using NUnit.Framework;
using Riddler.Puzzles;

namespace Riddler.Tests
{
    /// <summary>The web build downloads each case file as a zip: it must open in standard tools with exact bytes.</summary>
    public class EvidenceZipTests
    {
        [Test]
        public void CaseFileZipsOpenWithExactBytes([Values(1, 7, 12, 18, 20)] int riddle)
        {
            const int seed = 926737;
            var p = new PuzzleSet(seed).Get(riddle);
            var files = EvidenceExporter.Collect(p, seed);
            var zipBytes = EvidenceExporter.ExportZip(p, seed, out var name);
            StringAssert.StartsWith($"TheRiddler_Run{seed}_R{riddle:00}_", name);
            StringAssert.EndsWith(".zip", name);
            using var zip = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read);
            Assert.AreEqual(files.Count, zip.Entries.Count);
            foreach (var f in files)
            {
                var entry = zip.Entries.FirstOrDefault(e => e.FullName.EndsWith("/" + f.Key));
                Assert.IsNotNull(entry, $"missing {f.Key}");
                using var s = entry.Open(); var ms = new MemoryStream(); s.CopyTo(ms);
                CollectionAssert.AreEqual(f.Value, ms.ToArray(), $"{f.Key} bytes differ");
            }
            Assert.IsTrue(files.Any(f => f.Key == "answer_template.json"));
        }
    }
}
