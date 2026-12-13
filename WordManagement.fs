namespace DigitalDictionary

/// Member 2: add, update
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

    /// Member 3: deletes an existing word.
    let delete (word: string) (dict: WordDictionary)
        : Result<WordDictionary, DictionaryError> =
        if System.String.IsNullOrWhiteSpace word then
            Error EmptyWord
        elif not (WordDictionary.contains word dict) then
            Error (WordNotFound word)
        else
            Ok (WordDictionary.remove word dict)