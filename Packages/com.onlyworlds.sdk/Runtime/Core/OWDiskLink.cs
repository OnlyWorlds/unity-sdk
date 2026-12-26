using System;
using System.Collections.Generic;
using System.IO;
#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && (UNITY_STANDALONE_WIN || UNITY_WSA))
using System.Runtime.InteropServices;
#endif

namespace OnlyWorlds.Sdk
{
    /// <summary>
    /// Whether a name on disk is a link: a symbolic link, or on Windows also a junction or mount point. The one question
    /// the folder reader, the writer and the pack ask of each name they list, since what a link leads to is not in the
    /// world's folder. (Between elements a link is a field; this one is the file system's.)
    /// </summary>
    /// <remarks>
    /// <para>
    /// Asked of what stands inside a world, never of the folder a caller names: that path may be a link, or lie under one.
    /// </para>
    /// <para>
    /// Nothing else is a link. Windows gives <see cref="FileAttributes.ReparsePoint"/> to OneDrive's files, compressed
    /// files and app aliases too, and a world kept in OneDrive reads whole, so where the attribute is set the tag beside
    /// it decides. On every other system the runtimes set the attribute for a symbolic link alone.
    /// </para>
    /// </remarks>
    internal static class OWDiskLink
    {
        /// <summary>Why a link is in a folder read's skipped list; the Python package's words.</summary>
        internal const string Reason = "a link: not followed, so what it leads to was not read";

        /// <summary>
        /// Whether <paramref name="path"/> itself is a link, whatever it leads to and also when that is gone. False where
        /// nothing stands. For one name at a time (<c>world.json</c>, <c>elements</c>); of a folder's names, ask
        /// <see cref="In"/>.
        /// </summary>
        internal static bool Is(string path)
        {
            FileAttributes attributes;
            try
            {
                attributes = File.GetAttributes(path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is NotSupportedException)
            {
                return false; // nothing there, or nothing this process may look at, which it can't open either
            }

            return (attributes & FileAttributes.ReparsePoint) != 0 && HasLinkTag(path);
        }

        /// <summary>
        /// The names in a folder that are links. From one listing, which carries each name's attributes: asking for them
        /// name by name (<see cref="File.GetAttributes"/>) took 200 ms where this took 6, for 5,000 files on Windows.
        /// </summary>
        /// <exception cref="DirectoryNotFoundException">There is no such folder.</exception>
        internal static HashSet<string> In(string directory)
        {
            HashSet<string> links = null;
            foreach (var entry in new DirectoryInfo(directory).EnumerateFileSystemInfos())
            {
                if ((entry.Attributes & FileAttributes.ReparsePoint) == 0 || !HasLinkTag(Path.Combine(directory, entry.Name))) continue;
                links = links ?? new HashSet<string>(StringComparer.Ordinal);
                links.Add(entry.Name);
            }

            return links ?? None;
        }

        private static readonly HashSet<string> None = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Whether a name that carries the reparse attribute is a link.</summary>
        private static bool HasLinkTag(string path)
        {
#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && (UNITY_STANDALONE_WIN || UNITY_WSA))
            // A tag that can't be read is taken for a link's: the name is then reported, never followed or removed through.
            return !TryReadTag(path, out var tag) || IsLinkTag(tag);
#else
            return true;
#endif
        }

        /// <summary>Whether a Windows reparse tag is a link's: a symbolic link's, or a junction's or mount point's.</summary>
        internal static bool IsLinkTag(uint tag) => tag == 0xA000000C || tag == 0xA0000003;

#if UNITY_EDITOR_WIN || (!UNITY_EDITOR && (UNITY_STANDALONE_WIN || UNITY_WSA))
        // Compiled for the Windows editor and Windows players only: no other build holds the import.
        internal static bool TryReadTag(string path, out uint tag)
        {
            // A listing of the one name: it answers from the folder's entry, so nothing behind the name is opened.
            var handle = FindFirstFileW(Unlimited(path), out var found);
            tag = found.Reserved0;
            if (handle == new IntPtr(-1)) return false;
            FindClose(handle);
            return true;
        }

        /// <summary>
        /// The full path in the form Windows takes at any length (<c>\\?\C:\...</c>, <c>\\?\UNC\server\share\...</c>). As it
        /// stands, a path of 260 characters or more is refused, while a listing and <see cref="File.GetAttributes"/>
        /// reach one: a file OneDrive keeps in a deep folder would have no tag to read, and be taken for a link.
        /// </summary>
        internal static string Unlimited(string path)
        {
            var full = Path.GetFullPath(path);
            if (full.StartsWith(@"\\?\", StringComparison.Ordinal) || full.StartsWith(@"\\.\", StringComparison.Ordinal)) return full;
            return full.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + full.Substring(2) : @"\\?\" + full;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern IntPtr FindFirstFileW(string fileName, out FindData data);

        [DllImport("kernel32.dll", ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FindClose(IntPtr handle);

        /// <summary>WIN32_FIND_DATAW. <see cref="Reserved0"/> is the reparse tag where the attributes say there is one.</summary>
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct FindData
        {
            public uint Attributes;
            public uint CreationTimeLow;
            public uint CreationTimeHigh;
            public uint LastAccessTimeLow;
            public uint LastAccessTimeHigh;
            public uint LastWriteTimeLow;
            public uint LastWriteTimeHigh;
            public uint FileSizeHigh;
            public uint FileSizeLow;
            public uint Reserved0;
            public uint Reserved1;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string FileName;

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)]
            public string AlternateFileName;
        }
#endif
    }
}
