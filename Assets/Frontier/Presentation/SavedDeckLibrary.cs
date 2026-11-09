using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace Frontier
{
    [Serializable]
    public sealed class SavedDeckPlan
    {
        [SerializeField] private string civilization;
        [SerializeField] private string name;
        [SerializeField] private string[] cards;

        public string Civilization => civilization;
        public string Name => name;
        public IList<string> Cards => Array.AsReadOnly(cards);

        internal SavedDeckPlan(string civilization, string name, IList<string> cards)
        {
            this.civilization = civilization;
            this.name = name;
            this.cards = cards.ToArray();
        }

        internal bool HasValidCardIds => cards != null && cards.Length >= 1 && cards.Length <= 64 &&
            cards.All(id => !string.IsNullOrEmpty(id) && id.Length <= 96) &&
            cards.Distinct(StringComparer.Ordinal).Count() == cards.Length;

        internal bool Matches(IList<string> draft)
        {
            if (draft.Count != cards.Length) return false;
            for (int i = 0; i < cards.Length; i++)
                if (draft[i] != cards[i]) return false;
            return true;
        }
    }

    public sealed class SavedDeckLibrary
    {
        public const int CapacityPerCivilization = 6;
        public const int MaxNameLength = 24;
        private const int MaxFileBytes = 128 * 1024;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        [Serializable]
        private sealed class FileData
        {
            public int schema;
            public SavedDeckPlan[] decks;
        }

        private readonly RuleCatalog rules;
        private readonly string path;
        private SavedDeckPlan[] decks = Array.Empty<SavedDeckPlan>();
        private string loadedJson;
        public string LoadError { get; private set; } = "";

        private SavedDeckLibrary(RuleCatalog rules, string directory)
        {
            this.rules = rules;
            path = directory == null ? null : Path.Combine(directory, "shipment-decks.json");
        }

        public static SavedDeckLibrary Load(RuleCatalog rules, string directory)
        {
            var library = new SavedDeckLibrary(rules, directory);
            if (library.path == null) return library;
            try
            {
                library.loadedJson = ReadFile(library.path);
                if (library.loadedJson == null) return library;
                var data = JsonUtility.FromJson<FileData>(library.loadedJson);
                if (!ValidFile(data)) throw new FormatException("Unsupported or invalid deck library");
                library.decks = data.decks;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                                          error is ArgumentException || error is FormatException)
            {
                library.LoadError = "Saved decks could not be read. Move shipment-decks.json out of Preferences and restart to create a new library.";
            }
            return library;
        }

        public IReadOnlyList<SavedDeckPlan> ForCivilization(string civilization) =>
            decks.Where(deck => deck.Civilization == civilization).ToArray();

        internal string MatchingName(string civilization, IList<string> draft, string preferred)
        {
            string match = "";
            foreach (var deck in decks)
            {
                if (deck.Civilization != civilization || !deck.Matches(draft)) continue;
                if (deck.Name == preferred) return preferred;
                if (match == "") match = deck.Name;
            }
            return match;
        }

        public bool TrySave(string civilization, string name, IList<string> cards, bool replace, out string error)
        {
            name = name?.Trim();
            if (!ValidName(name)) { error = "Enter a deck name of 1–24 characters."; return false; }
            if (rules.Civ(civilization) == null) { error = "Choose a civilization first."; return false; }
            error = DeckLibrary.Validate(rules, civilization, cards);
            if (error != "") return false;

            var next = new List<SavedDeckPlan>(decks);
            int index = next.FindIndex(deck => SameName(deck, civilization, name));
            if (index >= 0 && !replace) { error = "That name is already used for this civilization."; return false; }
            if (index < 0 && replace) { error = "That saved deck is no longer in the library."; return false; }
            if (index < 0 && next.Count(deck => deck.Civilization == civilization) >= CapacityPerCivilization)
            { error = "This civilization already has six saved decks."; return false; }

            var plan = new SavedDeckPlan(civilization, name, cards);
            if (index < 0) next.Add(plan);
            else next[index] = plan;
            return TryWrite(next.ToArray(), out error);
        }

        public bool TryDelete(string civilization, string name, out string error)
        {
            var next = decks.Where(deck => !SameName(deck, civilization, name)).ToArray();
            if (next.Length == decks.Length) { error = "That saved deck is no longer in the library."; return false; }
            return TryWrite(next, out error);
        }

        private static bool SameName(SavedDeckPlan deck, string civilization, string name) =>
            deck.Civilization == civilization && string.Equals(deck.Name, name, StringComparison.OrdinalIgnoreCase);

        private static bool ValidName(string name) =>
            !string.IsNullOrEmpty(name) && name.Length <= MaxNameLength && name.Trim() == name &&
            !name.Any(ch => char.IsControl(ch) || ch == '\u2028' || ch == '\u2029');

        private static bool ValidFile(FileData data)
        {
            if (data == null || data.schema != 1 || data.decks == null) return false;
            var names = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (var deck in data.decks)
            {
                if (deck == null || string.IsNullOrEmpty(deck.Civilization) || deck.Civilization.Length > 96 ||
                    !ValidName(deck.Name) || !deck.HasValidCardIds) return false;
                if (!names.TryGetValue(deck.Civilization, out var civilizationNames))
                    names.Add(deck.Civilization, civilizationNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase));
                if (!civilizationNames.Add(deck.Name) || civilizationNames.Count > CapacityPerCivilization) return false;
            }
            return true;
        }

        private static string ReadFile(string file)
        {
            try
            {
                using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (stream.Length > MaxFileBytes) throw new IOException("Deck library is too large");
                    var bytes = new byte[(int)stream.Length];
                    int offset = 0;
                    while (offset < bytes.Length)
                    {
                        int count = stream.Read(bytes, offset, bytes.Length - offset);
                        if (count == 0) throw new IOException("Deck library was truncated");
                        offset += count;
                    }
                    if (stream.ReadByte() != -1) throw new IOException("Deck library changed during the read");
                    return Utf8.GetString(bytes);
                }
            }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }

        private bool TryWrite(SavedDeckPlan[] next, out string error)
        {
            error = LoadError;
            if (error != "") return false;
            if (path != null)
            {
                try
                {
                    var json = JsonUtility.ToJson(new FileData { schema = 1, decks = next }, true);
                    byte[] bytes = Utf8.GetBytes(json);
                    if (bytes.Length > MaxFileBytes) throw new IOException("Deck library is too large");

                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    using (new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None))
                    {
                        if (!string.Equals(ReadFile(path), loadedJson, StringComparison.Ordinal))
                        { error = "The deck library changed on disk. Restart the game to reload it."; return false; }
                        string temporary = path + ".tmp-" + Guid.NewGuid().ToString("N");
                        try
                        {
                            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                            {
                                stream.Write(bytes, 0, bytes.Length);
                                stream.Flush(true);
                            }
                            if (loadedJson == null) File.Move(temporary, path);
                            else File.Replace(temporary, path, null);
                        }
                        finally
                        {
                            if (File.Exists(temporary)) File.Delete(temporary);
                        }
                    }
                    loadedJson = json;
                }
                catch (Exception failure) when (failure is IOException || failure is UnauthorizedAccessException ||
                                                failure is ArgumentException)
                {
                    error = "Could not write the deck library. Check access to the Preferences folder.";
                    return false;
                }
            }
            decks = next;
            return true;
        }
    }
}
