open System
open System.IO
open DigitalDictionary

let rec private findProjectFolder (folder: string) =
    if File.Exists(Path.Combine(folder, "DictionaryCore.fs")) then
        folder
    else
        let parent = Directory.GetParent folder
        if isNull parent then folder else findProjectFolder parent.FullName

let private defaultDataPath =
    Path.Combine(findProjectFolder AppContext.BaseDirectory, "data", "dictionary.json")

let private explainError (error: DictionaryError) =
    match error with
    | EmptyWord -> "Word cannot be empty."
    | EmptyDefinition -> "Definition cannot be empty."
    | WordAlreadyExists word -> sprintf "Word \"%s\" already exists." word
    | WordNotFound word -> sprintf "Word \"%s\" was not found." word

let private toStorageMap (dict: WordDictionary) : Map<string, string> =
    dict
    |> WordDictionary.toList
    |> List.map (fun entry -> entry.Word, entry.Definition)
    |> Map.ofList

let private ofStorageMap (words: Map<string, string>) : Result<WordDictionary, DictionaryError> =
    words
    |> Map.toList
    |> List.map (fun (word, definition) -> { Word = word; Definition = definition })
    |> WordDictionary.ofSeq

let private loadFromPath (path: string) : Result<WordDictionary, string> =
    match JsonStorage.loadDictionary path with
    | Error msg -> Error msg
    | Ok words ->
        match ofStorageMap words with
        | Ok dict -> Ok dict
        | Error err -> Error (explainError err)

let private saveToPath (path: string) (dict: WordDictionary) : Result<unit, string> =
    dict |> toStorageMap |> JsonStorage.saveDictionary path

let private tryPrompt (label: string) : string option =
    printf "%s" label
    match Console.ReadLine() with
    | null -> None
    | text -> Some (text.Trim())

let private prompt (label: string) =
    tryPrompt label |> Option.defaultValue ""

let private printEntries (entries: Entry list) =
    if List.isEmpty entries then
        printfn "  (no entries found)"
    else
        for entry in entries do
            printfn "  - %s: %s" entry.Word entry.Definition

let rec private menuLoop (dict: WordDictionary) (currentPath: string) =
    printfn ""
    printfn "=========================================="
    printfn "  Digital Dictionary (%d word(s))" (WordDictionary.count dict)
    printfn "  File: %s" currentPath
    printfn "=========================================="
    printfn "  1. Add word"
    printfn "  2. Update word"
    printfn "  3. Delete word"
    printfn "  4. Search (exact word)"
    printfn "  5. Search (partial keyword)"
    printfn "  6. List all words"
    printfn "  7. Save dictionary to file (.json / .xml)"
    printfn "  8. Load dictionary from file (.json / .xml)"
    printfn "  0. Exit"

    match tryPrompt "Choose an option: " with
    | None ->
        printfn ""
        printfn "Goodbye!"
    | Some "1" ->
        let word = prompt "Word: "
        let definition = prompt "Definition: "
        match WordManagement.add word definition dict with
        | Ok updated ->
            printfn "Added \"%s\"." word
            menuLoop updated currentPath
        | Error err ->
            printfn "Error: %s" (explainError err)
            menuLoop dict currentPath
    | Some "2" ->
        let word = prompt "Word to update: "
        let definition = prompt "New definition: "
        match WordManagement.update word definition dict with
        | Ok updated ->
            printfn "Updated \"%s\"." word
            menuLoop updated currentPath
        | Error err ->
            printfn "Error: %s" (explainError err)
            menuLoop dict currentPath
    | Some "3" ->
        let word = prompt "Word to delete: "
        match WordManagement.delete word dict with
        | Ok updated ->
            printfn "Deleted \"%s\"." word
            menuLoop updated currentPath
        | Error err ->
            printfn "Error: %s" (explainError err)
            menuLoop dict currentPath
    | Some "4" ->
        let word = prompt "Exact word: "
        match Search.byWord word dict with
        | Some entry -> printfn "  %s: %s" entry.Word entry.Definition
        | None -> printfn "  Word \"%s\" was not found." word
        menuLoop dict currentPath
    | Some "5" ->
        let keyword = prompt "Keyword: "
        let matches = Search.byKeyword keyword dict
        printfn "Matches (%d):" matches.Length
        printEntries matches
        menuLoop dict currentPath
    | Some "6" ->
        let entries = WordDictionary.toList dict
        printfn "All words (%d):" entries.Length
        printEntries entries
        menuLoop dict currentPath
    | Some "7" ->
        let inputPath = prompt (sprintf "File path [Enter for %s]: " currentPath)
        let targetPath = if String.IsNullOrWhiteSpace inputPath then currentPath else inputPath
        match saveToPath targetPath dict with
        | Ok () ->
            printfn "Saved %d word(s) to %s." (WordDictionary.count dict) targetPath
            menuLoop dict targetPath
        | Error msg ->
            printfn "Save failed: %s" msg
            menuLoop dict currentPath
    | Some "8" ->
        let inputPath = prompt (sprintf "File path [Enter for %s]: " currentPath)
        let targetPath = if String.IsNullOrWhiteSpace inputPath then currentPath else inputPath
        match loadFromPath targetPath with
        | Ok loaded ->
            printfn "Loaded %d word(s) from %s." (WordDictionary.count loaded) targetPath
            menuLoop loaded targetPath
        | Error msg ->
            printfn "Load failed: %s" msg
            menuLoop dict currentPath
    | Some "0" ->
        printfn "Goodbye!"
    | Some _ ->
        printfn "Invalid choice. Please enter 0-8."
        menuLoop dict currentPath

[<EntryPoint>]
let main _ =
    let initialDict =
        match loadFromPath defaultDataPath with
        | Ok dict -> dict
        | Error msg ->
            printfn "Warning: could not load %s (%s). Starting empty." defaultDataPath msg
            WordDictionary.empty

    menuLoop initialDict defaultDataPath
    0
