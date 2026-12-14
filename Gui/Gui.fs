module DictionaryGui

open System
open System.Drawing
open System.IO
open System.Windows.Forms
open DigitalDictionary

// ---------------------------------------------------------------------------
// Paths and storage helpers
// ---------------------------------------------------------------------------

let rec private findProjectFolder (folder: string) =
    if File.Exists(Path.Combine(folder, "DictionaryCore.fs")) then
        folder
    else
        let parent = Directory.GetParent folder
        if isNull parent then folder else findProjectFolder parent.FullName

let private projectRoot = findProjectFolder AppContext.BaseDirectory

let private defaultDataPath =
    Path.Combine(projectRoot, "data", "dictionary.json")

let private explain (error: DictionaryError) =
    match error with
    | EmptyWord -> "Please enter a word."
    | EmptyDefinition -> "Please enter a definition."
    | WordAlreadyExists word -> sprintf "\"%s\" is already in the dictionary." word
    | WordNotFound word -> sprintf "\"%s\" was not found." word

let private loadDictionaryFrom (path: string) : Result<WordDictionary, string> =
    match JsonStorage.loadFromFile path with
    | Error msg -> Error msg
    | Ok words ->
        words
        |> Map.toList
        |> List.map (fun (word, definition) -> { Word = word; Definition = definition })
        |> WordDictionary.ofSeq
        |> Result.mapError explain

let private saveDictionaryTo (path: string) (dict: WordDictionary) : Result<unit, string> =
    dict
    |> WordDictionary.toList
    |> List.map (fun entry -> entry.Word, entry.Definition)
    |> Map.ofList
    |> JsonStorage.saveToFile path

let private displayPath (path: string) =
    try
        let rel = Path.GetRelativePath(projectRoot, path)
        if not (rel.StartsWith("..")) then rel else path
    with _ -> path

// ---------------------------------------------------------------------------
// UI palette & helpers
// ---------------------------------------------------------------------------

module private Theme =
    let appBg = Color.FromArgb(243, 246, 250)
    let cardBg = Color.White
    let border = Color.FromArgb(220, 226, 235)
    let textPrimary = Color.FromArgb(23, 30, 46)
    let textMuted = Color.FromArgb(100, 112, 130)

    let primaryBlue = Color.FromArgb(37, 99, 235)
    let primaryTeal = Color.FromArgb(13, 148, 136)
    let dangerRed = Color.FromArgb(220, 38, 38)
    let secondaryBg = Color.FromArgb(241, 245, 249)
    let disabledBg = Color.FromArgb(229, 233, 240)
    let disabledFg = Color.FromArgb(148, 158, 174)

    let savedBg = Color.FromArgb(220, 252, 231)
    let savedFg = Color.FromArgb(22, 101, 52)
    let unsavedBg = Color.FromArgb(254, 243, 199)
    let unsavedFg = Color.FromArgb(146, 64, 14)

    let selectionBg = Color.FromArgb(239, 246, 255)
    let exactBadgeBg = Color.FromArgb(219, 234, 254)
    let exactBadgeFg = Color.FromArgb(29, 78, 216)

    let modeNeutralBg = Color.FromArgb(241, 245, 249)
    let modeNewBg = Color.FromArgb(239, 246, 255)
    let modeNewFg = Color.FromArgb(30, 64, 175)
    let modeEditBg = Color.FromArgb(236, 253, 245)
    let modeEditFg = Color.FromArgb(6, 95, 70)

let private styleButton (btn: Button) (bg: Color) (fg: Color) (borderColor: Color option) =
    btn.FlatStyle <- FlatStyle.Flat
    btn.BackColor <- bg
    btn.ForeColor <- fg
    btn.Cursor <- Cursors.Hand
    btn.FlatAppearance.BorderSize <- if borderColor.IsSome then 1 else 0
    match borderColor with
    | Some c -> btn.FlatAppearance.BorderColor <- c
    | None -> ()

let private setButtonState (btn: Button) (enabled: bool) (activeBg: Color) (activeFg: Color) (borderColor: Color option) =
    btn.Enabled <- enabled
    if enabled then
        styleButton btn activeBg activeFg borderColor
    else
        styleButton btn Theme.disabledBg Theme.disabledFg (Some Theme.border)

let private createCardPanel () =
    let panel =
        new Panel(
            Dock = DockStyle.Fill,
            BackColor = Theme.cardBg,
            Padding = Padding(16)
        )
    panel.Paint.Add(fun e ->
        use pen = new Pen(Theme.border, 1.0f)
        e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1))
    panel

// ---------------------------------------------------------------------------
// Main Window
// ---------------------------------------------------------------------------

[<STAThread; EntryPoint>]
let main _ =
    Application.SetHighDpiMode(HighDpiMode.SystemAware) |> ignore
    Application.EnableVisualStyles()
    Application.SetCompatibleTextRenderingDefault(false)

    let baseFont = new Font("Segoe UI", 10.0f)
    let boldFont = new Font("Segoe UI", 10.0f, FontStyle.Bold)
    let titleFont = new Font("Segoe UI", 14.0f, FontStyle.Bold)
    let sectionFont = new Font("Segoe UI", 11.5f, FontStyle.Bold)
    let smallFont = new Font("Segoe UI", 9.0f)
    let smallBoldFont = new Font("Segoe UI", 9.0f, FontStyle.Bold)
    let exactBadgeFont = new Font("Segoe UI", 7.5f, FontStyle.Bold)

    let mutable currentPath = defaultDataPath
    let mutable dictionary = WordDictionary.empty
    let mutable shown: Entry list = []
    let mutable exactMatchKey: string option = None
    let mutable hasUnsavedChanges = false
    let mutable suppressListSelection = false

    // --- Form ----------------------------------------------------------------
    let form =
        new Form(
            Text = "Digital Dictionary",
            Size = new Size(1020, 660),
            MinimumSize = new Size(840, 540),
            StartPosition = FormStartPosition.CenterScreen,
            BackColor = Theme.appBg,
            Font = baseFont,
            KeyPreview = true
        )

    // --- Top Header Bar ------------------------------------------------------
    let headerPanel =
        new Panel(
            Dock = DockStyle.Top,
            Height = 68,
            BackColor = Theme.cardBg,
            Padding = Padding(18, 10, 18, 10)
        )
    headerPanel.Paint.Add(fun e ->
        use pen = new Pen(Theme.border, 1.0f)
        e.Graphics.DrawLine(pen, 0, headerPanel.Height - 1, headerPanel.Width, headerPanel.Height - 1))

    let titleBox =
        new TableLayoutPanel(
            Dock = DockStyle.Left,
            Width = 480,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent
        )
    titleBox.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100.0f)) |> ignore
    titleBox.RowStyles.Add(new RowStyle(SizeType.AutoSize)) |> ignore
    titleBox.RowStyles.Add(new RowStyle(SizeType.AutoSize)) |> ignore

    let titleTopRow =
        new FlowLayoutPanel(
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding(0),
            BackColor = Color.Transparent
        )

    let appTitleLabel =
        new Label(
            Text = "Digital Dictionary",
            Font = titleFont,
            ForeColor = Theme.textPrimary,
            AutoSize = true,
            Margin = Padding(0, 0, 10, 0)
        )

    let filePathLabel =
        new Label(
            Text = "",
            Font = smallFont,
            ForeColor = Theme.textMuted,
            AutoSize = true,
            Margin = Padding(2, 1, 0, 0)
        )

    let saveStatePill =
        new Label(
            Text = "Saved",
            Font = smallBoldFont,
            AutoSize = true,
            Padding = Padding(8, 2, 8, 2),
            Margin = Padding(0, 4, 0, 0)
        )

    titleTopRow.Controls.AddRange([| appTitleLabel; saveStatePill |])
    titleBox.Controls.Add(titleTopRow, 0, 0)
    titleBox.Controls.Add(filePathLabel, 0, 1)

    let fileButtonsFlow =
        new FlowLayoutPanel(
            Dock = DockStyle.Right,
            Width = 460,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = Padding(0, 6, 0, 0),
            BackColor = Color.Transparent
        )

    let openFileButton = new Button(Text = "Open File...", Size = Size(102, 34), Margin = Padding(6, 0, 0, 0))
    let saveAsButton = new Button(Text = "Save As...", Size = Size(96, 34), Margin = Padding(6, 0, 0, 0))
    let reloadButton = new Button(Text = "Reload", Size = Size(86, 34), Margin = Padding(6, 0, 0, 0))
    let saveButton = new Button(Text = "Save (Ctrl+S)", Size = Size(116, 34), Margin = Padding(6, 0, 0, 0), Font = boldFont)

    styleButton openFileButton Theme.secondaryBg Theme.textPrimary (Some Theme.border)
    styleButton saveAsButton Theme.secondaryBg Theme.textPrimary (Some Theme.border)
    styleButton reloadButton Theme.secondaryBg Theme.textPrimary (Some Theme.border)
    styleButton saveButton Theme.primaryBlue Color.White None

    fileButtonsFlow.Controls.AddRange([| openFileButton; saveAsButton; reloadButton; saveButton |])
    headerPanel.Controls.AddRange([| titleBox; fileButtonsFlow |])

    // --- Status Bar (Bottom) -------------------------------------------------
    let statusPanel =
        new Panel(
            Dock = DockStyle.Bottom,
            Height = 36,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = Padding(18, 7, 18, 7)
        )
    statusPanel.Paint.Add(fun e ->
        use pen = new Pen(Theme.border, 1.0f)
        e.Graphics.DrawLine(pen, 0, 0, statusPanel.Width, 0))

    let statusLabel =
        new Label(
            Dock = DockStyle.Fill,
            Font = smallFont,
            ForeColor = Theme.textMuted,
            TextAlign = ContentAlignment.MiddleLeft
        )
    statusPanel.Controls.Add(statusLabel)

    // --- Main Split Layout ---------------------------------------------------
    let mainGrid =
        new TableLayoutPanel(
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = Padding(14),
            BackColor = Theme.appBg
        )
    mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45.0f)) |> ignore
    mainGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55.0f)) |> ignore
    mainGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100.0f)) |> ignore

    // =========================================================================
    // LEFT CARD: Browse & Search
    // =========================================================================
    let leftCard = createCardPanel ()
    leftCard.Margin <- Padding(0, 0, 8, 0)

    let leftLayout =
        new TableLayoutPanel(
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5
        )
    leftLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100.0f)) |> ignore
    leftLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)) |> ignore       // Header + count
    leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36.0f)) |> ignore // Search box
    leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34.0f)) |> ignore // Search scope
    leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100.0f)) |> ignore // Word list
    leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44.0f)) |> ignore // + New Word button

    // Row 0: Browse header + count
    let browseHeader = new Panel(Dock = DockStyle.Fill, Height = 28, Margin = Padding(0, 0, 0, 6))
    let wordsTitleLabel =
        new Label(
            Text = "Browse Words",
            Font = sectionFont,
            ForeColor = Theme.textPrimary,
            AutoSize = true,
            Dock = DockStyle.Left
        )
    let countLabel =
        new Label(
            Text = "0 words",
            Font = smallFont,
            ForeColor = Theme.textMuted,
            AutoSize = true,
            Dock = DockStyle.Right,
            TextAlign = ContentAlignment.MiddleRight
        )
    browseHeader.Controls.AddRange([| wordsTitleLabel; countLabel |])

    // Row 1: Search Box + Clear Search button
    let searchRow =
        new TableLayoutPanel(
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding(0, 0, 0, 6)
        )
    searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100.0f)) |> ignore
    searchRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 34.0f)) |> ignore
    searchRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100.0f)) |> ignore

    let searchBox =
        new TextBox(
            Dock = DockStyle.Fill,
            PlaceholderText = "Search word or partial keyword (Ctrl+F)...",
            Font = baseFont,
            Margin = Padding(0, 2, 6, 0)
        )

    let clearSearchButton =
        new Button(
            Text = "X",
            Dock = DockStyle.Fill,
            Font = smallBoldFont,
            Margin = Padding(0)
        )
    styleButton clearSearchButton Theme.secondaryBg Theme.textMuted (Some Theme.border)

    searchRow.Controls.Add(searchBox, 0, 0)
    searchRow.Controls.Add(clearSearchButton, 1, 0)

    // Row 2: Search Scope
    let scopeRow =
        new FlowLayoutPanel(
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = Padding(0, 0, 0, 6)
        )
    let scopeLabel =
        new Label(
            Text = "Search in:",
            Font = smallFont,
            ForeColor = Theme.textMuted,
            AutoSize = true,
            Margin = Padding(0, 5, 8, 0)
        )
    let searchScopeBox =
        new ComboBox(
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = smallFont,
            Width = 220,
            Margin = Padding(0, 1, 0, 0)
        )
    searchScopeBox.Items.AddRange(
        [| "Word (Exact & Partial)" :> obj
           "Exact Word Only" :> obj
           "Words & Definitions" :> obj |]
    )
    searchScopeBox.SelectedIndex <- 0
    scopeRow.Controls.AddRange([| scopeLabel; searchScopeBox |])

    // Row 3: Word List + Empty overlay
    let listContainer = new Panel(Dock = DockStyle.Fill, Margin = Padding(0, 2, 0, 8), BackColor = Color.White)
    listContainer.Paint.Add(fun e ->
        use pen = new Pen(Theme.border, 1.0f)
        e.Graphics.DrawRectangle(pen, 0, 0, listContainer.Width - 1, listContainer.Height - 1))

    let listBox =
        new ListBox(
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            DrawMode = DrawMode.OwnerDrawFixed,
            ItemHeight = 52,
            IntegralHeight = false
        )

    let emptyListLabel =
        new Label(
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Theme.textMuted,
            Font = baseFont,
            BackColor = Color.White,
            Visible = false,
            Padding = Padding(20)
        )

    listContainer.Controls.AddRange([| listBox; emptyListLabel |])
    emptyListLabel.BringToFront()

    // Row 4: New Word Button
    let newWordButton =
        new Button(
            Text = "+ New Word  (Ctrl+N)",
            Dock = DockStyle.Fill,
            Font = boldFont,
            Margin = Padding(0, 4, 0, 0)
        )
    styleButton newWordButton Theme.secondaryBg Theme.primaryBlue (Some Theme.primaryBlue)

    leftLayout.Controls.Add(browseHeader, 0, 0)
    leftLayout.Controls.Add(searchRow, 0, 1)
    leftLayout.Controls.Add(scopeRow, 0, 2)
    leftLayout.Controls.Add(listContainer, 0, 3)
    leftLayout.Controls.Add(newWordButton, 0, 4)
    leftCard.Controls.Add(leftLayout)

    // =========================================================================
    // RIGHT CARD: Word Editor & Details
    // =========================================================================
    let rightCard = createCardPanel ()
    rightCard.Margin <- Padding(8, 0, 0, 0)

    let rightLayout =
        new TableLayoutPanel(
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 6
        )
    rightLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100.0f)) |> ignore
    rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64.0f)) |> ignore // Mode banner
    rightLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)) |> ignore       // Word label
    rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54.0f)) |> ignore // Word textbox + hint
    rightLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize)) |> ignore       // Definition label
    rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100.0f)) |> ignore // Definition box
    rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46.0f)) |> ignore // Action buttons

    // Row 0: Mode Banner
    let modeBanner =
        new Panel(
            Dock = DockStyle.Fill,
            BackColor = Theme.modeNeutralBg,
            Padding = Padding(12, 8, 12, 8),
            Margin = Padding(0, 0, 0, 12)
        )
    let modeTitleLabel =
        new Label(
            Text = "Add a New Word",
            Font = boldFont,
            ForeColor = Theme.textPrimary,
            AutoSize = true,
            Location = Point(12, 8)
        )
    let modeSubtitleLabel =
        new Label(
            Text = "Type a word and definition below, or select a word on the left to edit.",
            Font = smallFont,
            ForeColor = Theme.textMuted,
            AutoSize = true,
            Location = Point(12, 30)
        )
    modeBanner.Controls.AddRange([| modeTitleLabel; modeSubtitleLabel |])

    // Row 1: Word Label
    let wordLabel =
        new Label(
            Text = "Word",
            Font = boldFont,
            ForeColor = Theme.textPrimary,
            AutoSize = true,
            Margin = Padding(0, 0, 0, 4)
        )

    // Row 2: Word Input + Hint
    let wordSection = new Panel(Dock = DockStyle.Fill, Margin = Padding(0, 0, 0, 8))
    let wordBox =
        new TextBox(
            Dock = DockStyle.Top,
            PlaceholderText = "e.g., Algorithm",
            Font = new Font("Segoe UI", 11.0f)
        )
    let wordHintLabel =
        new Label(
            Dock = DockStyle.Bottom,
            Height = 20,
            Font = smallFont,
            ForeColor = Theme.textMuted,
            Text = "Lookup is case-insensitive (e.g., \"apple\" matches \"Apple\")."
        )
    wordSection.Controls.AddRange([| wordBox; wordHintLabel |])

    // Row 3: Definition Label
    let definitionLabel =
        new Label(
            Text = "Definition",
            Font = boldFont,
            ForeColor = Theme.textPrimary,
            AutoSize = true,
            Margin = Padding(0, 4, 0, 4)
        )

    // Row 4: Definition TextBox
    let definitionBox =
        new TextBox(
            Dock = DockStyle.Fill,
            Multiline = true,
            AcceptsReturn = true,
            WordWrap = true,
            ScrollBars = ScrollBars.Vertical,
            PlaceholderText = "Write a clear definition for this word...",
            Font = new Font("Segoe UI", 10.5f),
            Margin = Padding(0, 0, 0, 12)
        )

    // Row 5: Action Buttons
    let actionPanel =
        new TableLayoutPanel(
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Margin = Padding(0, 4, 0, 0)
        )
    actionPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28.0f)) |> ignore
    actionPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32.0f)) |> ignore
    actionPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 22.0f)) |> ignore
    actionPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18.0f)) |> ignore
    actionPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100.0f)) |> ignore

    let addButton = new Button(Text = "Add Word", Dock = DockStyle.Fill, Font = boldFont, Margin = Padding(0, 0, 8, 0))
    let updateButton = new Button(Text = "Update Definition", Dock = DockStyle.Fill, Font = boldFont, Margin = Padding(0, 0, 8, 0))
    let deleteButton = new Button(Text = "Delete", Dock = DockStyle.Fill, Font = boldFont, Margin = Padding(0, 0, 8, 0))
    let clearButton = new Button(Text = "Clear", Dock = DockStyle.Fill, Font = baseFont, Margin = Padding(0))

    actionPanel.Controls.Add(addButton, 0, 0)
    actionPanel.Controls.Add(updateButton, 1, 0)
    actionPanel.Controls.Add(deleteButton, 2, 0)
    actionPanel.Controls.Add(clearButton, 3, 0)

    rightLayout.Controls.Add(modeBanner, 0, 0)
    rightLayout.Controls.Add(wordLabel, 0, 1)
    rightLayout.Controls.Add(wordSection, 0, 2)
    rightLayout.Controls.Add(definitionLabel, 0, 3)
    rightLayout.Controls.Add(definitionBox, 0, 4)
    rightLayout.Controls.Add(actionPanel, 0, 5)
    rightCard.Controls.Add(rightLayout)

    mainGrid.Controls.Add(leftCard, 0, 0)
    mainGrid.Controls.Add(rightCard, 1, 0)

    form.Controls.Add(mainGrid)
    form.Controls.Add(headerPanel)
    form.Controls.Add(statusPanel)

    // -----------------------------------------------------------------------
    // UI State & Helper Logic
    // -----------------------------------------------------------------------

    let showStatus (message: string) (isError: bool) =
        statusLabel.Text <- message
        statusLabel.ForeColor <-
            if isError then Theme.dangerRed
            elif hasUnsavedChanges then Theme.unsavedFg
            else Theme.savedFg

    let refreshHeader () =
        let fileName = displayPath currentPath
        filePathLabel.Text <- sprintf "File: %s" fileName
        if hasUnsavedChanges then
            form.Text <- sprintf "* Digital Dictionary - %s" (Path.GetFileName currentPath)
            saveStatePill.Text <- "Unsaved changes"
            saveStatePill.BackColor <- Theme.unsavedBg
            saveStatePill.ForeColor <- Theme.unsavedFg
            styleButton saveButton Theme.primaryBlue Color.White None
        else
            form.Text <- sprintf "Digital Dictionary - %s" (Path.GetFileName currentPath)
            saveStatePill.Text <- "Saved"
            saveStatePill.BackColor <- Theme.savedBg
            saveStatePill.ForeColor <- Theme.savedFg
            styleButton saveButton Theme.secondaryBg Theme.textPrimary (Some Theme.border)

    let setUnsaved (dirty: bool) =
        hasUnsavedChanges <- dirty
        refreshHeader ()

    /// Updates the mode banner and Add/Update/Delete button availability
    /// based on whether the word currently typed in wordBox exists in dictionary.
    let updateEditorMode () =
        let typed = wordBox.Text.Trim()

        if String.IsNullOrWhiteSpace typed then
            modeBanner.BackColor <- Theme.modeNeutralBg
            modeTitleLabel.Text <- "Add a New Word"
            modeTitleLabel.ForeColor <- Theme.textPrimary
            modeSubtitleLabel.Text <- "Type a word and definition below, or select a word on the left to edit."
            wordHintLabel.Text <- "Lookup is case-insensitive (e.g., \"apple\" matches \"Apple\")."
            wordHintLabel.ForeColor <- Theme.textMuted

            setButtonState addButton false Theme.primaryBlue Color.White None
            setButtonState updateButton false Theme.primaryTeal Color.White None
            setButtonState deleteButton false Theme.dangerRed Color.White None
        else
            match WordDictionary.tryFind typed dictionary with
            | Some existing ->
                modeBanner.BackColor <- Theme.modeEditBg
                modeTitleLabel.Text <- sprintf "Editing Existing Word: \"%s\"" existing.Word
                modeTitleLabel.ForeColor <- Theme.modeEditFg
                modeSubtitleLabel.Text <- "Change the definition and click Update, or click Delete to remove this word."

                if existing.Word <> typed then
                    wordHintLabel.Text <- sprintf "Matched stored entry \"%s\" (case-insensitive)." existing.Word
                    wordHintLabel.ForeColor <- Theme.modeEditFg
                else
                    wordHintLabel.Text <- "Word exists in dictionary — ready to update or delete."
                    wordHintLabel.ForeColor <- Theme.modeEditFg

                setButtonState addButton false Theme.primaryBlue Color.White None
                setButtonState updateButton true Theme.primaryTeal Color.White None
                setButtonState deleteButton true Theme.dangerRed Color.White None
            | None ->
                modeBanner.BackColor <- Theme.modeNewBg
                modeTitleLabel.Text <- sprintf "New Word: \"%s\"" typed
                modeTitleLabel.ForeColor <- Theme.modeNewFg
                modeSubtitleLabel.Text <- "This word is not in the dictionary yet. Enter a definition and click Add Word."
                wordHintLabel.Text <- "New entry — click Add Word to add it to the dictionary."
                wordHintLabel.ForeColor <- Theme.modeNewFg

                setButtonState addButton true Theme.primaryBlue Color.White None
                setButtonState updateButton false Theme.primaryTeal Color.White None
                setButtonState deleteButton false Theme.dangerRed Color.White None

    let clearEditor (focusWord: bool) =
        suppressListSelection <- true
        listBox.ClearSelected()
        suppressListSelection <- false
        wordBox.Clear()
        definitionBox.Clear()
        updateEditorMode ()
        if focusWord then
            wordBox.Focus() |> ignore

    let computeSearchResults (keyword: string) =
        let clean = WordDictionary.normalize keyword
        if clean = "" then
            exactMatchKey <- None
            WordDictionary.toList dictionary
        else
            let exactOpt = Search.byWord keyword dictionary
            exactMatchKey <- exactOpt |> Option.map (fun e -> WordDictionary.normalize e.Word)

            match searchScopeBox.SelectedIndex with
            | 1 -> // Exact Word Only
                match exactOpt with
                | Some entry -> [ entry ]
                | None -> []
            | 2 -> // Words & Definitions
                let allMatches =
                    WordDictionary.toList dictionary
                    |> List.filter (fun entry ->
                        (WordDictionary.normalize entry.Word).Contains(clean) ||
                        entry.Definition.Trim().ToLowerInvariant().Contains(clean))
                match exactOpt with
                | Some exact ->
                    exact :: (allMatches |> List.filter (fun e -> WordDictionary.normalize e.Word <> WordDictionary.normalize exact.Word))
                | None -> allMatches
            | _ -> // Word (Exact & Partial)
                let partialMatches = Search.byKeyword keyword dictionary
                match exactOpt with
                | Some exact ->
                    exact :: (partialMatches |> List.filter (fun e -> WordDictionary.normalize e.Word <> WordDictionary.normalize exact.Word))
                | None -> partialMatches

    let refreshList (wordToSelect: string option) =
        let keyword = searchBox.Text
        let hasQuery = not (String.IsNullOrWhiteSpace keyword)
        clearSearchButton.Enabled <- hasQuery

        shown <- computeSearchResults keyword

        suppressListSelection <- true
        listBox.BeginUpdate()
        listBox.Items.Clear()
        for entry in shown do
            listBox.Items.Add(entry.Word) |> ignore

        match wordToSelect with
        | Some target ->
            let targetKey = WordDictionary.normalize target
            let idx =
                shown
                |> List.tryFindIndex (fun e -> WordDictionary.normalize e.Word = targetKey)
            match idx with
            | Some i -> listBox.SelectedIndex <- i
            | None -> ()
        | None -> ()

        listBox.EndUpdate()
        suppressListSelection <- false

        let total = WordDictionary.count dictionary
        countLabel.Text <-
            if hasQuery then sprintf "%d of %d words" shown.Length total
            elif total = 1 then "1 word"
            else sprintf "%d words" total

        if List.isEmpty shown then
            emptyListLabel.Visible <- true
            emptyListLabel.Text <-
                if total = 0 then
                    "Your dictionary is empty.\n\nEnter a word on the right and click \"Add Word\" to begin."
                else
                    sprintf "No words match \"%s\".\n\nTry a different keyword or click X to clear the search." (keyword.Trim())
        else
            emptyListLabel.Visible <- false

        updateEditorMode ()

    // --- Custom List Item Rendering (Word + Definition preview) --------------
    listBox.DrawItem.Add(fun e ->
        if e.Index < 0 || e.Index >= shown.Length then () else

        let entry = shown.[e.Index]
        let isSelected = (e.State &&& DrawItemState.Selected) = DrawItemState.Selected
        let isExact =
            match exactMatchKey with
            | Some k -> k = WordDictionary.normalize entry.Word
            | None -> false

        let bg = if isSelected then Theme.selectionBg else Color.White
        use bgBrush = new SolidBrush(bg)
        e.Graphics.FillRectangle(bgBrush, e.Bounds)

        if isSelected then
            use accentBrush = new SolidBrush(Theme.primaryBlue)
            e.Graphics.FillRectangle(accentBrush, e.Bounds.Left, e.Bounds.Top, 4, e.Bounds.Height)

        // Bottom divider
        use dividerPen = new Pen(Color.FromArgb(240, 243, 248), 1.0f)
        e.Graphics.DrawLine(dividerPen, e.Bounds.Left + 10, e.Bounds.Bottom - 1, e.Bounds.Right - 10, e.Bounds.Bottom - 1)

        let leftPad = e.Bounds.Left + 14
        let rightPad = e.Bounds.Right - 12
        let textWidth = max 40 (rightPad - leftPad)

        let wordRect =
            if isExact then Rectangle(leftPad, e.Bounds.Top + 6, max 40 (textWidth - 62), 22)
            else Rectangle(leftPad, e.Bounds.Top + 6, textWidth, 22)

        TextRenderer.DrawText(
            e.Graphics,
            entry.Word,
            boldFont,
            wordRect,
            (if isSelected then Theme.primaryBlue else Theme.textPrimary),
            TextFormatFlags.Left ||| TextFormatFlags.EndEllipsis ||| TextFormatFlags.NoPrefix ||| TextFormatFlags.SingleLine
        )

        if isExact then
            let badgeRect = Rectangle(rightPad - 56, e.Bounds.Top + 7, 54, 18)
            use badgeBrush = new SolidBrush(Theme.exactBadgeBg)
            e.Graphics.FillRectangle(badgeBrush, badgeRect)
            TextRenderer.DrawText(
                e.Graphics,
                "EXACT",
                exactBadgeFont,
                badgeRect,
                Theme.exactBadgeFg,
                TextFormatFlags.HorizontalCenter ||| TextFormatFlags.VerticalCenter ||| TextFormatFlags.NoPrefix
            )

        let preview = entry.Definition.Replace("\r\n", " ").Replace("\n", " ")
        let defRect = Rectangle(leftPad, e.Bounds.Top + 28, textWidth, 18)
        TextRenderer.DrawText(
            e.Graphics,
            preview,
            smallFont,
            defRect,
            Theme.textMuted,
            TextFormatFlags.Left ||| TextFormatFlags.EndEllipsis ||| TextFormatFlags.NoPrefix ||| TextFormatFlags.SingleLine
        )
    )

    // --- File Save / Load Actions --------------------------------------------
    let saveToCurrentPath () =
        match saveDictionaryTo currentPath dictionary with
        | Ok () ->
            setUnsaved false
            showStatus (sprintf "Saved %d word(s) to %s." (WordDictionary.count dictionary) (displayPath currentPath)) false
            true
        | Error msg ->
            showStatus (sprintf "Could not save: %s" msg) true
            false

    let confirmDiscardUnsaved (actionDescription: string) =
        if not hasUnsavedChanges then
            true
        else
            let result =
                MessageBox.Show(
                    sprintf "You have unsaved changes. Save before %s?" actionDescription,
                    "Unsaved Changes",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Warning
                )
            match result with
            | DialogResult.Yes -> saveToCurrentPath ()
            | DialogResult.No -> true
            | _ -> false

    let loadFrom (path: string) (actionWord: string) =
        match loadDictionaryFrom path with
        | Ok loaded ->
            currentPath <- path
            dictionary <- loaded
            setUnsaved false
            clearEditor false
            refreshList None
            showStatus
                (sprintf "%s %d word(s) from %s." actionWord (WordDictionary.count dictionary) (displayPath currentPath))
                false
        | Error msg ->
            showStatus (sprintf "Failed to load %s: %s" (displayPath path) msg) true

    // --- Event Handlers ------------------------------------------------------
    searchBox.TextChanged.Add(fun _ -> refreshList None)
    searchScopeBox.SelectedIndexChanged.Add(fun _ -> refreshList None)

    clearSearchButton.Click.Add(fun _ ->
        searchBox.Clear()
        searchBox.Focus() |> ignore)

    listBox.SelectedIndexChanged.Add(fun _ ->
        if not suppressListSelection && listBox.SelectedIndex >= 0 && listBox.SelectedIndex < shown.Length then
            let entry = shown.[listBox.SelectedIndex]
            wordBox.Text <- entry.Word
            definitionBox.Text <- entry.Definition
            updateEditorMode ())

    wordBox.TextChanged.Add(fun _ -> updateEditorMode ())

    newWordButton.Click.Add(fun _ ->
        clearEditor true
        showStatus "Ready to add a new word." false)

    clearButton.Click.Add(fun _ ->
        clearEditor true
        showStatus "Editor cleared." false)

    addButton.Click.Add(fun _ ->
        let word = wordBox.Text.Trim()
        let definition = definitionBox.Text.Trim()

        match WordManagement.add word definition dictionary with
        | Ok newDict ->
            dictionary <- newDict
            setUnsaved true
            refreshList None
            clearEditor true
            showStatus (sprintf "Added \"%s\". Remember to Save (Ctrl+S) to persist to disk." word) false
        | Error err ->
            showStatus (explain err) true)

    updateButton.Click.Add(fun _ ->
        let word = wordBox.Text.Trim()
        let definition = definitionBox.Text.Trim()

        let storedName =
            match WordDictionary.tryFind word dictionary with
            | Some existing -> existing.Word
            | None -> word

        match WordManagement.update storedName definition dictionary with
        | Ok newDict ->
            dictionary <- newDict
            setUnsaved true
            refreshList (Some storedName)
            showStatus (sprintf "Updated \"%s\". Remember to Save (Ctrl+S) to persist to disk." storedName) false
        | Error err ->
            showStatus (explain err) true)

    let performDelete () =
        let word = wordBox.Text.Trim()
        let displayName =
            match WordDictionary.tryFind word dictionary with
            | Some existing -> existing.Word
            | None -> word

        match WordManagement.delete displayName dictionary with
        | Error err -> showStatus (explain err) true
        | Ok newDict ->
            let answer =
                MessageBox.Show(
                    sprintf "Are you sure you want to delete \"%s\"?" displayName,
                    "Delete Word",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question
                )
            if answer = DialogResult.Yes then
                dictionary <- newDict
                setUnsaved true
                clearEditor false
                refreshList None
                showStatus (sprintf "Deleted \"%s\". Remember to Save (Ctrl+S) to persist to disk." displayName) false

    deleteButton.Click.Add(fun _ -> performDelete ())

    saveButton.Click.Add(fun _ -> saveToCurrentPath () |> ignore)

    reloadButton.Click.Add(fun _ ->
        if confirmDiscardUnsaved "reloading from disk" then
            loadFrom currentPath "Reloaded")

    saveAsButton.Click.Add(fun _ ->
        use dlg =
            new SaveFileDialog(
                Title = "Save Dictionary As",
                Filter = "JSON dictionary (*.json)|*.json|XML dictionary (*.xml)|*.xml|All files (*.*)|*.*",
                FileName = Path.GetFileName(currentPath),
                InitialDirectory = Path.GetDirectoryName(currentPath)
            )
        if dlg.ShowDialog() = DialogResult.OK then
            currentPath <- dlg.FileName
            saveToCurrentPath () |> ignore)

    openFileButton.Click.Add(fun _ ->
        if confirmDiscardUnsaved "opening another file" then
            use dlg =
                new OpenFileDialog(
                    Title = "Open Dictionary File",
                    Filter = "Dictionary files (*.json;*.xml)|*.json;*.xml|JSON dictionary (*.json)|*.json|XML dictionary (*.xml)|*.xml|All files (*.*)|*.*",
                    InitialDirectory = Path.GetDirectoryName(currentPath)
                )
            if dlg.ShowDialog() = DialogResult.OK then
                loadFrom dlg.FileName "Loaded")

    form.KeyDown.Add(fun e ->
        if e.Control && e.KeyCode = Keys.S then
            e.SuppressKeyPress <- true
            saveToCurrentPath () |> ignore
        elif e.Control && e.KeyCode = Keys.N then
            e.SuppressKeyPress <- true
            clearEditor true
            showStatus "Ready to add a new word." false
        elif e.Control && e.KeyCode = Keys.F then
            e.SuppressKeyPress <- true
            searchBox.Focus() |> ignore
            searchBox.SelectAll()
        elif e.KeyCode = Keys.Escape then
            if searchBox.Focused && not (String.IsNullOrWhiteSpace searchBox.Text) then
                e.SuppressKeyPress <- true
                searchBox.Clear()
        elif e.KeyCode = Keys.Delete && listBox.Focused && deleteButton.Enabled then
            e.SuppressKeyPress <- true
            performDelete ())

    form.FormClosing.Add(fun e ->
        if not (confirmDiscardUnsaved "closing") then
            e.Cancel <- true)

    // --- Startup -------------------------------------------------------------
    loadFrom defaultDataPath "Loaded"
    Application.Run(form)
    0
