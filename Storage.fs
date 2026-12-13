//0x3omar tested by me ;)
module JsonStorage

open System
open System.IO
open System.Text.Json
open System.Collections.Generic

let private jsonOptions =
    JsonSerializerOptions(WriteIndented = true)

let private mapToDictionary
    (dictionary: Map<string, string>) =

    let result = Dictionary<string, string>()

    dictionary
    |> Map.iter (fun word definition ->
        result.Add(word, definition)
    )

    result

// Save dictionary to JSON file
let saveDictionary
    (filePath: string)
    (dictionary: Map<string, string>)
    : Result<unit, string> =

    try
        let data = mapToDictionary dictionary

        let json =
            JsonSerializer.Serialize(data, jsonOptions)

        let fullPath = Path.GetFullPath(filePath)
        let directory = Path.GetDirectoryName(fullPath)

        Directory.CreateDirectory(directory) |> ignore

        File.WriteAllText(fullPath, json)

        Ok ()

    with ex ->
        Error ex.Message

// Load dictionary from JSON file
let loadDictionary
    (filePath: string)
    : Result<Map<string, string>, string> =

    try
        let fullPath = Path.GetFullPath(filePath)

        if not (File.Exists(fullPath)) then
            Ok Map.empty

        else
            let json = File.ReadAllText(fullPath)

            let data =
                JsonSerializer.Deserialize<Dictionary<string, string>>(
                    json
                )

            if isNull data then
                Error "Invalid dictionary data"

            else
                let dictionary =
                    data
                    |> Seq.map (fun entry ->
                        entry.Key, entry.Value
                    )
                    |> Map.ofSeq

                Ok dictionary

    with ex ->
        Error ex.Message
