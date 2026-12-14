namespace DigitalDictionary

/// Member 2: add, update
[<RequireQualifiedAccess>]
module WordManagement =

    /// Adds a new word, rejecting duplicates.
    let add (word: string) (definition: string) (dict: WordDictionary)
        : Result<WordDictionary, DictionaryError> =
        if WordDictionary.contains word dict then
            Error (WordAlreadyExists word)
        else
            WordDictionary.put word definition dict

    /// Updates an existing word's definition.
    let update (word: string) (definition: string) (dict: WordDictionary)
        : Result<WordDictionary, DictionaryError> =
        if System.String.IsNullOrWhiteSpace word then
            Error EmptyWord
        elif not (WordDictionary.contains word dict) then
            Error (WordNotFound word)
        else
            WordDictionary.put word definition dict

    /// Member 3: deletes an existing word.
    let delete (word: string) (dict: WordDictionary)
        : Result<WordDictionary, DictionaryError> =
        if System.String.IsNullOrWhiteSpace word then
            Error EmptyWord
        elif not (WordDictionary.contains word dict) then
            Error (WordNotFound word)
        else
            Ok (WordDictionary.remove word dict)