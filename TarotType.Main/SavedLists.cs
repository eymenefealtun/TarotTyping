using LexiExtract;
using System;
using System.IO;
using System.Linq;

namespace TarotType.Main
{
    /// <summary>
    /// The word lists that are saved on this computer, and the choice of the user whether to save them.
    /// </summary>
    internal static class SavedLists
    {
        // A folder of its own: the usual one of LexiExtract is shared with other programs, whose lists must not be deleted here.
        static string _folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TarotTyping");

        static string ListFolder => Path.Combine(_folder, "Lists");
        static string OffFile => Path.Combine(_folder, "do-not-save-lists"); // Lists are saved as long as this file is not there.

        /// <summary>
        /// Whether the lists are saved.
        /// </summary>
        public static bool IsOn { get; private set; } = true;

        /// <summary>
        /// Call this once, before the first list is loaded.
        /// </summary>
        public static void Start()
        {
            IsOn = !File.Exists(OffFile);

            if (IsOn)
                LexiExtractor.UseCache(ListFolder);
            else
                Delete();
        }

        /// <summary>
        /// Turns the saving on or off and remembers it for the next start. Turning it off deletes the saved lists.
        /// </summary>
        public static void Turn(bool isOn)
        {
            IsOn = isOn;

            if (isOn)
                LexiExtractor.UseCache(ListFolder);
            else
                Delete();

            try
            {
                if (isOn)
                {
                    File.Delete(OffFile);
                }
                else
                {
                    Directory.CreateDirectory(_folder);
                    File.WriteAllText(OffFile, string.Empty);
                }
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                // The choice cannot be remembered, but it counts until the program is closed.
            }
        }

        /// <summary>
        /// Call this after a list is loaded: LexiExtract cannot stop saving before the next start of the program.
        /// </summary>
        public static void DeleteIfOff()
        {
            if (!IsOn)
                Delete();
        }

        public static void Delete()
        {
            foreach (FileInfo file in GetFiles())
            {
                try
                {
                    file.Delete();
                }
                catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
                {
                    // It is in use. The size in the settings shows that it is still there.
                }
            }
        }

        /// <summary>
        /// Returns how many lists are saved and how many bytes they take.
        /// </summary>
        public static (int Count, long Size) GetSize()
        {
            FileInfo[] files = GetFiles();
            return (files.Length, files.Sum(file => file.Length));
        }

        private static FileInfo[] GetFiles()
        {
            try
            {
                return new DirectoryInfo(ListFolder).GetFiles("*.lexiextract*");
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                return Array.Empty<FileInfo>(); // Nothing has been saved yet.
            }
        }
    }
}
