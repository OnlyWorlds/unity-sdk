using System;
using System.IO;

namespace OnlyWorlds.Sdk.Tests.Editor
{
    /// <summary>Where the tests find the package's own files.</summary>
    internal static class TestPackage
    {
        /// <summary>
        /// The package's own resolved path. Outside the Editor (a compile and test run with no engine, where the
        /// package manager cannot be asked) the working directory's <c>Packages/com.onlyworlds.sdk</c>, when it is
        /// there; null when neither is.
        /// </summary>
        public static string Root()
        {
            try
            {
                var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(TestPackage).Assembly);
                if (package != null) return package.resolvedPath;
            }
            catch (Exception)
            {
                // No Editor behind the call; try the working directory below.
            }

            var local = Path.Combine(Directory.GetCurrentDirectory(), "Packages", "com.onlyworlds.sdk");
            return Directory.Exists(local) ? local : null;
        }

        /// <summary>
        /// The path of one file of the vendored schema-dist copy at the repository's root (<c>codegen/schema-dist/</c>,
        /// two folders above the package), or null when there is none: a project that installed the package has no such
        /// folder.
        /// </summary>
        public static string DistFile(string relative)
        {
            var root = Root();
            if (root == null) return null;
            var path = Path.GetFullPath(Path.Combine(root, "..", "..", "codegen", "schema-dist", relative));
            return File.Exists(path) ? path : null;
        }

        /// <summary>The sha256 the vendored schema-dist's <c>MANIFEST.json</c> records for one of its files, or null.</summary>
        public static string DistSha256(string relative)
        {
            var manifest = DistFile("MANIFEST.json");
            if (manifest == null) return null;
            return (string)Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(manifest))["files"]?[relative];
        }

        /// <summary>The sha256 of a file's bytes, lowercase hex.</summary>
        public static string Sha256Of(string path)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant();
        }
    }
}
