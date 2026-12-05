namespace DigitalDictionary

/// Member 3: case-insensitive search.
[<RequireQualifiedAccess>]
module Search =

    /// Exact word search.
    /// Hint: WordDictionary.tryFind
    let byWord (word: string) (dict: WordDictionary) : Entry option =
        failwith "TODO: member 3"

    /// All entries whose word contains the keyword. An empty keyword returns [].
    /// Hint: WordDictionary.toList, List.filter, WordDictionary.normalize, String.Contains
    let byKeyword (keyword: string) (dict: WordDictionary) : Entry list =
        failwith "TODO: member 3"
