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

    /// Member 3: Valid, Delete 

    /// Valid function for EXISTING word, use in Add,Update and Delete 
    let valid (word: string) (filePath: string)
    : Result<unit, DictionaryError> =

    match loadDictionary filePath with
    | Error _ ->
        printfn "File not found"
        Ok ()

    | Ok dict ->
        if WordDictionary.contains word dict then
            Ok ()
        else
            printfn "Word not found"
            Ok ()
    /// Deletes an EXISTING word. If missing: Error (WordNotFound word).
    /// Hint: WordDictionary.contains, then WordDictionary.remove
    let delete (word: string) (filePath: string) =

    match loadDictionary filePath with
    | Error _ ->
        printfn "File not found"

    | Ok dict ->
        if WordDictionary.contains word dict then
            let updatedDict = WordDictionary.remove word dict

            match saveDictionary filePath updatedDict with
            | Ok () ->
                printfn "Word deleted successfully"

            | Error _ ->
                printfn "Error saving dictionary"

        else
            printfn "Word not found"
