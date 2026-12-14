//0x3omar tested by me ;)
module JsonStorage

open System
open System.IO
open System.Text.Json
open System.Collections.Generic
open System.Xml.Linq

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

let private ensureDirectoryFor (fullPath: string) =
    let directory = Path.GetDirectoryName(fullPath)
    if not (String.IsNullOrWhiteSpace directory) then
        Directory.CreateDirectory(directory) |> ignore

// Save dictionary to JSON file
let saveDictionary
    (filePath: string)
    (dictionary: Map<string, string>)
    : Result<unit, string> =

    if String.IsNullOrWhiteSpace filePath then
        Error "File path cannot be empty."
    else
        try
            let data = mapToDictionary dictionary

            let json =
                JsonSerializer.Serialize(data, jsonOptions)

            let fullPath = Path.GetFullPath(filePath)
            ensureDirectoryFor fullPath

            File.WriteAllText(fullPath, json)

            Ok ()

        with ex ->
            Error ex.Message

// Load dictionary from JSON file
let loadDictionary
    (filePath: string)
    : Result<Map<string, string>, string> =

    if String.IsNullOrWhiteSpace filePath then
        Error "File path cannot be empty."
    else
        try
            let fullPath = Path.GetFullPath(filePath)

            if not (File.Exists(fullPath)) then
                Ok Map.empty
            else
                let json = File.ReadAllText(fullPath)

                if String.IsNullOrWhiteSpace json then
                    Ok Map.empty
                else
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

// Save dictionary to XML file
let saveXmlDictionary
    (filePath: string)
    (dictionary: Map<string, string>)
    : Result<unit, string> =

    if String.IsNullOrWhiteSpace filePath then
        Error "File path cannot be empty."
    else
        try
            let entries =
                dictionary
                |> Map.toSeq
                |> Seq.map (fun (word, definition) ->
                    XElement(
                        XName.Get "Entry",
                        XElement(XName.Get "Word", word),
                        XElement(XName.Get "Definition", definition)
                    ) :> obj)
                |> Seq.toArray

            let doc = XDocument(XElement(XName.Get "Dictionary", entries))
            let fullPath = Path.GetFullPath(filePath)
            ensureDirectoryFor fullPath
            doc.Save(fullPath)
            Ok ()
        with ex ->
            Error ex.Message

// Load dictionary from XML file
let loadXmlDictionary
    (filePath: string)
    : Result<Map<string, string>, string> =

    if String.IsNullOrWhiteSpace filePath then
        Error "File path cannot be empty."
    else
        try
            let fullPath = Path.GetFullPath(filePath)

            if not (File.Exists(fullPath)) then
                Ok Map.empty
            else
                let xml = File.ReadAllText(fullPath)

                if String.IsNullOrWhiteSpace xml then
                    Ok Map.empty
                else
                    let doc = XDocument.Parse(xml)
                    let root = doc.Root

                    if isNull root || root.Name.LocalName <> "Dictionary" then
                        Error "Invalid XML dictionary format."
                    else
                        let map =
                            root.Elements(XName.Get "Entry")
                            |> Seq.choose (fun el ->
                                let wordEl = el.Element(XName.Get "Word")
                                let defEl = el.Element(XName.Get "Definition")
                                if isNull wordEl || isNull defEl then
                                    None
                                else
                                    Some (wordEl.Value, defEl.Value))
                            |> Map.ofSeq

                        Ok map
        with ex ->
            Error ex.Message

// Save dictionary using file extension (.xml or .json)
let saveToFile (filePath: string) (dictionary: Map<string, string>) : Result<unit, string> =
    if String.Equals(Path.GetExtension(filePath), ".xml", StringComparison.OrdinalIgnoreCase) then
        saveXmlDictionary filePath dictionary
    else
        saveDictionary filePath dictionary

// Load dictionary using file extension (.xml or .json)
let loadFromFile (filePath: string) : Result<Map<string, string>, string> =
    if String.Equals(Path.GetExtension(filePath), ".xml", StringComparison.OrdinalIgnoreCase) then
        loadXmlDictionary filePath
    else
        loadDictionary filePath
