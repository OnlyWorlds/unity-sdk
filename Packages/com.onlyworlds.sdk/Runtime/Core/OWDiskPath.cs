using System.IO;

namespace OnlyWorlds.Sdk
{
    /// <summary>
    /// The spelling of a path a file is opened by. Windows' plain paths end at 259 characters, and Unity's Mono keeps to
    /// that whatever the system's setting (<c>LongPathsEnabled</c>): past it a file is listed, found by
    /// <see cref="File.Exists"/>, removed and its folder made, and only opening it fails, with "Could not find a part of
    /// the path" (measured on 6000.4's Mono, 2026-12-28). A world kept deep in a synced folder gets there.
    /// </summary>
    /// <remarks>
    /// Every call here that opens a file of a world, an archive or an export asks this first, to read and to write. A path
    /// is named to people as they gave it, so what this answers goes to the file system and into no result.
    /// </remarks>
    internal static class OWDiskPath
    {
        /// <summary>The path as given, or on Windows, from 260 characters on, in the form that has no limit.</summary>
        internal static string ToOpen(string path)
        {
#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && (UNITY_STANDALONE_WIN || UNITY_WSA))
            if (string.IsNullOrEmpty(path)) return path;
            return Path.GetFullPath(path).Length < 260 ? path : OWDiskLink.Unlimited(path);
#else
            return path;
#endif
        }
    }
}
