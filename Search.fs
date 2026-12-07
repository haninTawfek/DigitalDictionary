namespace DigitalDictionary

[<RequireQualifiedAccess>]
module Search =

   
    let byWord (word: string) (dict: WordDictionary) : Entry option =
        WordDictionary.tryFind word dict


    let byKeyword (keyword: string) (dict: WordDictionary) : Entry list =
        let cleanKeyword = WordDictionary.normalize keyword
        if cleanKeyword = "" then
            []
        else
            dict
            |> WordDictionary.toList
            |> List.filter (fun entry ->
                (WordDictionary.normalize entry.Word).Contains(cleanKeyword))
