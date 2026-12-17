using Frosty.Core.Mod;
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Frosty.ModSupport
{
    /// <summary>
    /// Computes a fingerprint of the *effective result* of applying an ordered mod list.
    ///
    /// Frosty rebuilds the whole ModData tree whenever the order of the applied mods
    /// changes, even when the change cannot affect the game data (for example moving a
    /// mod past mods it shares no resources with). This signature records which mods
    /// contribute to which resource, in application order, so a launch can prove the
    /// result is unchanged and reuse the existing ModData instead of rebuilding it.
    ///
    /// Absolute load order is deliberately not part of the fingerprint: only the
    /// relative order of mods that touch the same resource can change the output.
    /// Only mod resource tables are read, never the resource payloads, so building the
    /// signature is cheap compared to a full apply.
    /// </summary>
    internal static class ModOutcomeSignature
    {
        public const string SignatureFileName = "mods.signature";

        private sealed class ModSegment
        {
            public string Identity;
            public List<KeyValuePair<string, string>> Entries;
        }

        public static string GetPath(string modDataPath, string patchPath)
        {
            return Path.Combine(Path.Combine(modDataPath, patchPath), SignatureFileName);
        }

        /// <summary>
        /// Returns a hex digest, or null when the mod list cannot be fingerprinted
        /// safely (missing file, legacy mod, unreadable collection). A null result
        /// always falls back to a normal rebuild.
        /// </summary>
        public static string Compute(string[] modPaths, string rootPath)
        {
            if (modPaths == null || modPaths.Length == 0)
                return null;

            ModSegment[] segments = new ModSegment[modPaths.Length];

            try
            {
                ParallelOptions options = new ParallelOptions
                {
                    MaxDegreeOfParallelism = Math.Max(1, Math.Min(Environment.ProcessorCount, 8))
                };

                Parallel.For(0, modPaths.Length, options, i =>
                {
                    segments[i] = Collect(modPaths[i], rootPath);
                });
            }
            catch
            {
                return null;
            }

            Dictionary<string, List<string>> contributors = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            List<string> inventory = new List<string>(modPaths.Length);

            foreach (ModSegment segment in segments)
            {
                if (segment == null || segment.Identity == null)
                    return null;

                inventory.Add(segment.Identity);

                foreach (KeyValuePair<string, string> entry in segment.Entries)
                {
                    if (!contributors.TryGetValue(entry.Key, out List<string> list))
                    {
                        list = new List<string>();
                        contributors.Add(entry.Key, list);
                    }

                    // entries are appended in mod application order, so each list
                    // captures the only ordering that can affect the output
                    list.Add(entry.Value);
                }
            }

            // the set of installed mods matters, but their global order does not
            inventory.Sort(StringComparer.Ordinal);

            List<string> keys = new List<string>(contributors.Keys);
            keys.Sort(StringComparer.Ordinal);

            StringBuilder canonical = new StringBuilder(keys.Count * 48);
            canonical.Append("inventory\n");
            foreach (string identity in inventory)
                canonical.Append(identity).Append('\n');

            foreach (string key in keys)
            {
                canonical.Append("resource ").Append(key).Append('\n');
                foreach (string contributor in contributors[key])
                    canonical.Append(contributor).Append('\n');
            }

            using (SHA256 sha = SHA256.Create())
                return ToHex(sha.ComputeHash(Encoding.UTF8.GetBytes(canonical.ToString())));
        }

        private static ModSegment Collect(string relativePath, string rootPath)
        {
            ModSegment segment = new ModSegment { Entries = new List<KeyValuePair<string, string>>() };

            FileInfo fi = new FileInfo(Path.Combine(rootPath, relativePath));
            if (!fi.Exists)
                return null;

            string fileFingerprint = fi.Length.ToString("X") + ":" + fi.LastWriteTimeUtc.Ticks.ToString("X");

            if (fi.Extension.Equals(".fbmod", StringComparison.OrdinalIgnoreCase))
            {
                FrostyMod mod = new FrostyMod(fi.FullName);

                // legacy mods do not expose a resource table we can trust, so never
                // take the fast path for them
                if (!mod.NewFormat)
                    return null;

                segment.Identity = fileFingerprint + "|" + relativePath;
                AddResources(segment.Entries, mod, fileFingerprint);
            }
            else if (fi.Extension.Equals(".fbcollection", StringComparison.OrdinalIgnoreCase))
            {
                FrostyModCollection collection = new FrostyModCollection(fi.FullName);
                if (!collection.IsValid)
                    return null;

                segment.Identity = fileFingerprint + "|" + relativePath;
                foreach (FrostyMod mod in collection.Mods)
                    AddResources(segment.Entries, mod, fileFingerprint);
            }
            else
            {
                return null;
            }

            return segment;
        }

        private static void AddResources(List<KeyValuePair<string, string>> entries, FrostyMod mod, string fileFingerprint)
        {
            if (mod.Resources == null)
                return;

            foreach (BaseModResource resource in mod.Resources)
            {
                string key = resource.Type + "|" + (resource.Name ?? "");

                List<int> bundles = new List<int>(resource.AddedBundles);
                bundles.Sort();

                StringBuilder record = new StringBuilder(96);
                record.Append(fileFingerprint).Append('|')
                      .Append(mod.Filename ?? "").Append('|')
                      .Append(ToHex(resource.Sha1.ToByteArray())).Append('|')
                      .Append(resource.Handler).Append('|')
                      .Append(resource.IsModified ? '1' : '0')
                      .Append(resource.IsAdded ? '1' : '0')
                      .Append(resource.IsTocChunk ? '1' : '0')
                      .Append('|')
                      .Append(resource.UserData ?? "");

                foreach (int bundle in bundles)
                    record.Append(',').Append(bundle);

                entries.Add(new KeyValuePair<string, string>(key, record.ToString()));
            }
        }

        private static string ToHex(byte[] bytes)
        {
            if (bytes == null)
                return "";

            StringBuilder sb = new StringBuilder(bytes.Length * 2);
            foreach (byte b in bytes)
                sb.Append(b.ToString("x2"));

            return sb.ToString();
        }
    }
}
