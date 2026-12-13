using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Remembers, per Build All step, a fingerprint of the files the step reads (and writes): their
    /// paths, sizes and last-write times. When nothing in them changed since the last successful
    /// Build All, the step is skipped. Kept in Library/CakeDog (local to this computer, never committed),
    /// so after a pull, an art change or a code change the affected steps run again by themselves.
    /// </summary>
    public static class BuildCache
    {
        const string CacheFile = "Library/CakeDog/BuildAllCache.txt";

        static Dictionary<string, string> stored;

        /// <summary>A hash over every file under the given project-relative folders or files (missing ones count too).</summary>
        public static string Fingerprint(IEnumerable<string> roots)
        {
            var text = new StringBuilder();
            foreach (string root in roots.Distinct().OrderBy(r => r, StringComparer.Ordinal))
            {
                string full = Path.GetFullPath(root);
                if (File.Exists(full))
                {
                    Append(text, root, new FileInfo(full));
                }
                else if (Directory.Exists(full))
                {
                    var files = new List<string>(Directory.EnumerateFiles(full, "*", SearchOption.AllDirectories));
                    files.Sort(StringComparer.Ordinal);
                    foreach (string file in files)
                    {
                        if (file.EndsWith("~") || file.EndsWith(".tmp")) continue;
                        Append(text, file.Substring(full.Length), new FileInfo(file));
                    }
                }
                else
                {
                    text.Append(root).Append("|missing\n");
                }
            }

            using (var md5 = MD5.Create())
            {
                byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes(text.ToString()));
                return BitConverter.ToString(hash).Replace("-", "");
            }
        }

        static void Append(StringBuilder text, string name, FileInfo info)
        {
            text.Append(name.Replace('\\', '/')).Append('|').Append(info.Length).Append('|')
                .Append(info.LastWriteTimeUtc.Ticks).Append('\n');
        }

        public static bool IsUpToDate(string step, string fingerprint)
        {
            Load();
            return stored.TryGetValue(step, out string old) && old == fingerprint;
        }

        public static void Store(string step, string fingerprint)
        {
            Load();
            stored[step] = fingerprint;
        }

        /// <summary>Forgets everything, so the next Build All runs every step.</summary>
        public static void Clear()
        {
            stored = new Dictionary<string, string>();
            if (File.Exists(CacheFile)) File.Delete(CacheFile);
        }

        public static void Save()
        {
            Load();
            Directory.CreateDirectory(Path.GetDirectoryName(CacheFile));
            File.WriteAllLines(CacheFile, stored.OrderBy(p => p.Key).Select(p => p.Key + "=" + p.Value));
        }

        static void Load()
        {
            if (stored != null) return;
            stored = new Dictionary<string, string>();
            if (!File.Exists(CacheFile)) return;
            foreach (string line in File.ReadAllLines(CacheFile))
            {
                int equals = line.IndexOf('=');
                if (equals > 0) stored[line.Substring(0, equals)] = line.Substring(equals + 1);
            }
        }
    }
}
