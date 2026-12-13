module DictionaryGui


open System
open System.Drawing
open System.IO
open System.Windows.Forms
open DigitalDictionary


let rec private findProjectFolder (folder: string) =
    if File.Exists(Path.Combine(folder, "DictionaryCore.fs")) then
        folder
    else
        let parent = Directory.GetParent folder
        if isNull parent then folder else findProjectFolder parent.FullName

let private dataPath =
    Path.Combine(findProjectFolder AppContext.BaseDirectory, "data", "dictionary.json")

// ---------------------------------------------------------------------------
// Load and save
// ---------------------------------------------------------------------------

/// Read the JSON file and turn it into a WordDictionary.
let private loadDictionary () : WordDictionary =
    match JsonStorage.loadDictionary dataPath with
    | Ok words ->
        words
        |> Map.toList
        |> List.map (fun (word, definition) -> { Word = word; Definition = definition })
        |> WordDictionary.ofSeq
        |> function
            | Ok dict -> dict
            | Error _ -> WordDictionary.empty
    | Error _ -> WordDictionary.empty

/// Convert the WordDictionary to the simple map that JsonStorage expects.
let private saveDictionary (dict: WordDictionary) : Result<unit, string> =
    dict
    |> WordDictionary.toList
    |> List.map (fun entry -> entry.Word, entry.Definition)
    |> Map.ofList
    |> JsonStorage.saveDictionary dataPath

// ---------------------------------------------------------------------------
// The window
// ---------------------------------------------------------------------------

[<STAThread; EntryPoint>]
let main _ =
    Application.EnableVisualStyles()
    Application.SetCompatibleTextRenderingDefault(false)

    // The dictionary currently in memory, and the words shown in the list.
    let mutable dictionary = loadDictionary ()
    let mutable shown: Entry list = []

    // --- create the controls -------------------------------------------------

    let form =
        new Form(
            Text = "Digital Dictionary",
            ClientSize = new Size(760, 520),
            StartPosition = FormStartPosition.CenterScreen,
            FormBorderStyle = FormBorderStyle.FixedSingle,
            MaximizeBox = false
        )

    let searchLabel =
        new Label(Text = "Search:", Location = new Point(12, 16), AutoSize = true)

    let searchBox =
        new TextBox(Location = new Point(75, 13), Width = 665)

    let wordsLabel =
        new Label(Text = "Words", Location = new Point(12, 48), AutoSize = true)

    let listBox =
        new ListBox(Location = new Point(12, 70), Size = new Size(400, 360))

    let wordLabel =
        new Label(Text = "Word", Location = new Point(430, 70), AutoSize = true)

    let wordBox =
        new TextBox(Location = new Point(430, 92), Width = 310)

    let definitionLabel =
        new Label(Text = "Definition", Location = new Point(430, 128), AutoSize = true)

    let definitionBox =
        new TextBox(
            Location = new Point(430, 150),
            Size = new Size(310, 180),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical
        )

    let addButton =
        new Button(Text = "Add", Location = new Point(430, 345), Size = new Size(95, 30))

    let updateButton =
        new Button(Text = "Update", Location = new Point(535, 345), Size = new Size(95, 30))

    let deleteButton =
        new Button(Text = "Delete", Location = new Point(640, 345), Size = new Size(95, 30))

    let clearButton =
        new Button(Text = "Clear", Location = new Point(430, 385), Size = new Size(95, 30))

    let saveButton =
        new Button(Text = "Save", Location = new Point(535, 385), Size = new Size(95, 30))

    let reloadButton =
        new Button(Text = "Reload", Location = new Point(640, 385), Size = new Size(95, 30))

    let countLabel =
        new Label(Location = new Point(12, 442), AutoSize = true)

    let statusLabel =
        new Label(
            Location = new Point(12, 466),
            Size = new Size(720, 40),
            ForeColor = Color.DimGray
        )

    form.Controls.Add searchLabel
    form.Controls.Add searchBox
    form.Controls.Add wordsLabel
    form.Controls.Add listBox
    form.Controls.Add wordLabel
    form.Controls.Add wordBox
    form.Controls.Add definitionLabel
    form.Controls.Add definitionBox
    form.Controls.Add addButton
    form.Controls.Add updateButton
    form.Controls.Add deleteButton
    form.Controls.Add clearButton
    form.Controls.Add saveButton
    form.Controls.Add reloadButton
    form.Controls.Add countLabel
    form.Controls.Add statusLabel

    // --- small helpers -------------------------------------------------------

    /// Show a message at the bottom of the window.
    let showMessage (message: string) (isError: bool) =
        statusLabel.Text <- message
        statusLabel.ForeColor <- if isError then Color.Firebrick else Color.ForestGreen

    /// Empty the word and definition boxes.
    let clearEditor () =
        wordBox.Clear()
        definitionBox.Clear()
        listBox.ClearSelected()

    /// Fill the list with all words, or only the words that match the search box.
    let refreshList () =
        let keyword = searchBox.Text

        shown <-
            if String.IsNullOrWhiteSpace keyword then
                WordDictionary.toList dictionary
            else
                Search.byKeyword keyword dictionary

        listBox.BeginUpdate()
        listBox.Items.Clear()
        for entry in shown do
            listBox.Items.Add(entry.Word) |> ignore
        listBox.EndUpdate()

        countLabel.Text <-
            sprintf "%d shown  |  %d total" shown.Length (WordDictionary.count dictionary)

    // --- what the controls do ------------------------------------------------

    searchBox.TextChanged.Add(fun _ -> refreshList ())

    listBox.SelectedIndexChanged.Add(fun _ ->
        if listBox.SelectedIndex >= 0 && listBox.SelectedIndex < shown.Length then
            let entry = shown.[listBox.SelectedIndex]
            wordBox.Text <- entry.Word
            definitionBox.Text <- entry.Definition)

    addButton.Click.Add(fun _ ->
        let word = wordBox.Text.Trim()
        let definition = definitionBox.Text.Trim()

        if word = "" then
            showMessage "Please type a word." true
        elif definition = "" then
            showMessage "Please type a definition." true
        elif WordDictionary.contains word dictionary then
            showMessage (sprintf "\"%s\" is already in the dictionary." word) true
        else
            match WordDictionary.put word definition dictionary with
            | Ok newDictionary ->
                dictionary <- newDictionary
                refreshList ()
                clearEditor ()
                showMessage (sprintf "Added \"%s\"." word) false
            | Error error ->
                showMessage (sprintf "Could not add the word: %A" error) true)

    updateButton.Click.Add(fun _ ->
        let word = wordBox.Text.Trim()
        let definition = definitionBox.Text.Trim()

        if word = "" then
            showMessage "Please type a word." true
        elif definition = "" then
            showMessage "Please type a definition." true
        else
            match WordDictionary.tryFind word dictionary with
            | None ->
                showMessage (sprintf "\"%s\" was not found. Use Add for a new word." word) true
            | Some existing ->
                match WordDictionary.put existing.Word definition dictionary with
                | Ok newDictionary ->
                    dictionary <- newDictionary
                    refreshList ()
                    showMessage (sprintf "Updated \"%s\"." existing.Word) false
                | Error error ->
                    showMessage (sprintf "Could not update the word: %A" error) true)

    deleteButton.Click.Add(fun _ ->
        let word = wordBox.Text.Trim()

        if word = "" then
            showMessage "Select a word or type one to delete." true
        elif not (WordDictionary.contains word dictionary) then
            showMessage (sprintf "\"%s\" was not found." word) true
        else
            let answer =
                MessageBox.Show(
                    sprintf "Delete \"%s\"?" word,
                    "Delete word",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                )

            if answer = DialogResult.Yes then
                dictionary <- WordDictionary.remove word dictionary
                refreshList ()
                clearEditor ()
                showMessage (sprintf "Deleted \"%s\"." word) false)

    clearButton.Click.Add(fun _ ->
        clearEditor ()
        showMessage "Editor cleared." false)

    saveButton.Click.Add(fun _ ->
        match saveDictionary dictionary with
        | Ok () ->
            showMessage
                (sprintf "Saved %d word(s) to data/dictionary.json." (WordDictionary.count dictionary))
                false
        | Error message -> showMessage ("Could not save: " + message) true)

    reloadButton.Click.Add(fun _ ->
        dictionary <- loadDictionary ()
        refreshList ()
        clearEditor ()
        showMessage
            (sprintf "Reloaded %d word(s) from data/dictionary.json." (WordDictionary.count dictionary))
            false)

    // --- start ---------------------------------------------------------------

    refreshList ()
    showMessage
        (sprintf "Loaded %d word(s). Select a word to edit it." (WordDictionary.count dictionary))
        false

    Application.Run form
    0
