namespace DigitalDictionary

/// Member 4: save to a JSON file and load it back.
[<RequireQualifiedAccess>]
module Storage =

    /// Saves all entries. Return Error with a message instead of throwing.
    /// Hint: WordDictionary.toList, List.toArray, System.Text.Json.JsonSerializer.Serialize,
    ///       System.IO.File.WriteAllText
    let save (path: string) (dict: WordDictionary) : Result<unit, string> =
        failwith "TODO: member 4"

    /// Loads a saved file. Handle a missing or broken file.
    /// Hint: System.IO.File.ReadAllText, JsonSerializer.Deserialize<Entry[]>,
    ///       WordDictionary.ofSeq, Result.mapError
    let load (path: string) : Result<WordDictionary, string> =
        failwith "TODO: member 4"
