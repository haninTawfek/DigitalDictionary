namespace DigitalDictionary

open System

/// A single dictionary entry (immutable record).
type Entry =
    { Word: string          // keeps the user's original casing, for display
      Definition: string }

/// Reasons a dictionary operation can be rejected.
type DictionaryError =
    | EmptyWord
    | EmptyDefinition
    | WordAlreadyExists of word: string
    | WordNotFound of word: string

/// The dictionary. The Map is private, so all access goes through the module below.
/// Key = normalized word, Value = entry.
type WordDictionary = private { Entries: Map<string, Entry> }

/// Core API. Every function is pure: a "change" returns a NEW dictionary.
[<RequireQualifiedAccess>]
module WordDictionary =

    /// Turns a word into its Map key (trimmed + lower case).
    let normalize (word: string) : string =
        if String.IsNullOrWhiteSpace word then ""
        else word.Trim().ToLowerInvariant()

    /// A dictionary with no words.
    let empty : WordDictionary = { Entries = Map.empty }

    /// Number of stored words.
    let count (dict: WordDictionary) : int =
        dict.Entries.Count

    /// True if the word exists (case-insensitive).
    let contains (word: string) (dict: WordDictionary) : bool =
        dict.Entries.ContainsKey(normalize word)

    /// Exact word lookup (case-insensitive).
    let tryFind (word: string) (dict: WordDictionary) : Entry option =
        dict.Entries.TryFind(normalize word)

    /// Inserts the word, or replaces it if it already exists.
    /// Rejects empty words and empty definitions.
    let put (word: string) (definition: string) (dict: WordDictionary)
        : Result<WordDictionary, DictionaryError> =
        if String.IsNullOrWhiteSpace word then
            Error EmptyWord
        elif String.IsNullOrWhiteSpace definition then
            Error EmptyDefinition
        else
            let entry =
                { Word = word.Trim()
                  Definition = definition.Trim() }
            Ok { dict with Entries = dict.Entries.Add(normalize word, entry) }

    /// Removes the word. Returns the dictionary unchanged if it is not there.
    let remove (word: string) (dict: WordDictionary) : WordDictionary =
        { dict with Entries = dict.Entries.Remove(normalize word) }

    /// All entries, ordered by normalized word. Use it for searching, printing and saving.
    let toList (dict: WordDictionary) : Entry list =
        dict.Entries |> Map.toList |> List.map snd

    /// Builds a dictionary from entries (e.g. after loading a file).
    /// Stops at the first invalid entry. If a word repeats, the last one wins.
    let ofSeq (entries: seq<Entry>) : Result<WordDictionary, DictionaryError> =
        entries
        |> Seq.fold
            (fun state entry ->
                state |> Result.bind (put entry.Word entry.Definition))
            (Ok empty)
