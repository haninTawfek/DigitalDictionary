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


    /// Member 3: validate, delete

    /// Validate EXISTING word use in Add Delete and update.
    let validateExists (word: string) (dict: WordDictionary)
    : Result<unit, DictionaryError> =
    
    if WordDictionary.contains word dict then
        Ok ()
    else
        Error (WordNotFound word)


    /// Deletes an EXISTING word. If missing: Error (WordNotFound word).
    /// Hint: WordDictionary.contains, then WordDictionary.remove
    let delete (word: string) (dict: WordDictionary)
    : Result<WordDictionary, DictionaryError> =

    match validateExists word dict with
    | Ok () -> Ok (WordDictionary.remove word dict)
    | Error err -> Error err
