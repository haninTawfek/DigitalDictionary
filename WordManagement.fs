namespace DigitalDictionary

/// Member 2: add, update, delete.
[<RequireQualifiedAccess>]
module WordManagement =

    /// Adds a NEW word. If it already exists: Error (WordAlreadyExists word).
    /// Hint: WordDictionary.contains, then WordDictionary.put
    let add (word: string) (definition: string) (dict: WordDictionary)
        : Result<WordDictionary, DictionaryError> =
        failwith "TODO: member 2"

    /// Changes the definition of an EXISTING word. If missing: Error (WordNotFound word).
    /// Hint: WordDictionary.contains, then WordDictionary.put
    let update (word: string) (definition: string) (dict: WordDictionary)
        : Result<WordDictionary, DictionaryError> =
        failwith "TODO: member 2"

    /// Deletes an EXISTING word. If missing: Error (WordNotFound word).
    /// Hint: WordDictionary.contains, then WordDictionary.remove
    let delete (word: string) (dict: WordDictionary)
        : Result<WordDictionary, DictionaryError> =
        failwith "TODO: member 2"
