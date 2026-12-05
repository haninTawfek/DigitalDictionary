<div align="center">

![Digital Dictionary](banner.svg)

![F#](https://img.shields.io/badge/language-F%23-378BBA?style=for-the-badge)
![.NET](https://img.shields.io/badge/.NET-8.0%2B-512BD4?style=for-the-badge)
![Map](https://img.shields.io/badge/data-immutable%20Map-2EA44F?style=for-the-badge)
![JSON](https://img.shields.io/badge/storage-JSON-F59E0B?style=for-the-badge)
![Status](https://img.shields.io/badge/status-in%20progress-EAB308?style=for-the-badge)

**A console-based digital dictionary for managing and searching word definitions.**

[Features](#-features) •
[Architecture](#️-architecture) •
[Data Model](#-data-model) •
[API](#-api-reference) •
[Getting Started](#-getting-started) •
[Team](#-team) •
[Workflow](#-git-workflow)

</div>

---

## ✨ Features

| | Feature | Description | Status |
|:-:|---|---|:-:|
| 🗂️ | **Word storage** | Words and definitions stored in an F# `Map` | ✅ Done |
| ➕ | **Add** | Add a new word, rejecting duplicates | 🚧 In progress |
| ✏️ | **Update** | Change the definition of an existing word | 🚧 In progress |
| 🗑️ | **Delete** | Remove a word | 🚧 In progress |
| 🔍 | **Search** | Case-insensitive search by word or partial keyword | 🚧 In progress |
| 💾 | **Save / Load** | Save the dictionary to a JSON file and reload it | 🚧 In progress |
| 🖥️ | **Console menu** | Interactive menu that connects all features | 🚧 In progress |

---

## 🏗️ Architecture

Each feature lives in its own file, and all of them go through one core API.

```mermaid
flowchart TD
    U(["👤 User"]) --> P["🖥️ Program.fs<br/>Console menu"]
    P --> W["✏️ WordManagement.fs<br/>add · update · delete"]
    P --> S["🔍 Search.fs<br/>exact · partial"]
    P --> F["💾 Storage.fs<br/>save · load"]
    W --> C["⚙️ DictionaryCore.fs<br/>Core API"]
    S --> C
    F --> C
    C --> M[("🗂️ F# Map")]
    F <--> J[/"📄 JSON file"/]

    classDef user fill:#e5e7eb,stroke:#6b7280,color:#111827
    classDef ui fill:#6366f1,stroke:#4338ca,color:#ffffff
    classDef feature fill:#f59e0b,stroke:#b45309,color:#111827
    classDef core fill:#10b981,stroke:#047857,color:#ffffff
    classDef data fill:#0ea5e9,stroke:#0369a1,color:#ffffff
    class U user
    class P ui
    class W,S,F feature
    class C core
    class M,J data
```

---

## 🧩 Data Model

```fsharp
type Entry =
    { Word: string          // original casing, used for display
      Definition: string }

type DictionaryError =
    | EmptyWord
    | EmptyDefinition
    | WordAlreadyExists of word: string
    | WordNotFound of word: string

type WordDictionary = private { Entries: Map<string, Entry> }
```

### How words are stored

The **key** is the word after trimming and lower-casing, so `Apple`, `APPLE` and `  apple ` are the same word.

```mermaid
flowchart LR
    K1(["🔑 apple"]) --> V1["Word: Apple<br/>Definition: A round fruit"]
    K2(["🔑 book"]) --> V2["Word: Book<br/>Definition: Pages bound together"]

    classDef key fill:#8b5cf6,stroke:#6d28d9,color:#ffffff
    classDef value fill:#fef3c7,stroke:#d97706,color:#111827
    class K1,K2 key
    class V1,V2 value
```

### Immutability

A change never modifies a dictionary. It returns a **new** one, and the old one stays as it was.

```mermaid
flowchart LR
    A["📘 v1<br/>apple"] -- "put book" --> B["📗 v2<br/>apple, book"]
    B -- "remove apple" --> C["📙 v3<br/>book"]

    classDef v1 fill:#3b82f6,stroke:#1d4ed8,color:#ffffff
    classDef v2 fill:#22c55e,stroke:#15803d,color:#111827
    classDef v3 fill:#fb923c,stroke:#c2410c,color:#111827
    class A v1
    class B v2
    class C v3
```

### Design decisions

| Decision | Reason |
|---|---|
| **`Map`** | Immutable, sorted by key, with `O(log n)` lookup, insert and delete |
| **Private representation** | Other files cannot bypass word normalization or validation |
| **`Result` instead of exceptions** | The caller can see that an operation may fail and handle it |
| **Normalized keys** | Makes lookups case-insensitive |

---

## 📚 API Reference

### ⚙️ Core: `WordDictionary` ✅

| Function | Returns | Description |
|---|---|---|
| `empty` | `WordDictionary` | A dictionary with no words |
| `count dict` | `int` | Number of words |
| `normalize word` | `string` | Trimmed, lower-case form of a word |
| `contains word dict` | `bool` | Whether the word exists |
| `tryFind word dict` | `Entry option` | Exact lookup, ignoring case |
| `put word definition dict` | `Result<WordDictionary, DictionaryError>` | Inserts or replaces a word |
| `remove word dict` | `WordDictionary` | Removes a word if present |
| `toList dict` | `Entry list` | All entries, ordered by key |
| `ofSeq entries` | `Result<WordDictionary, DictionaryError>` | Builds a dictionary from entries |

### Feature modules 🚧

> [!NOTE]
> The signatures below are defined, and their implementation is in progress.

| Module | Function | Returns |
|---|---|---|
| `WordManagement` | `add word definition dict` | `Result<WordDictionary, DictionaryError>` |
| `WordManagement` | `update word definition dict` | `Result<WordDictionary, DictionaryError>` |
| `WordManagement` | `delete word dict` | `Result<WordDictionary, DictionaryError>` |
| `Search` | `byWord word dict` | `Entry option` |
| `Search` | `byKeyword keyword dict` | `Entry list` |
| `Storage` | `save path dict` | `Result<unit, string>` |
| `Storage` | `load path` | `Result<WordDictionary, string>` |

### Validation flow for adding a word

```mermaid
flowchart TD
    A(["➕ add word"]) --> B{"Already exists?"}
    B -- Yes --> E1["⚠️ WordAlreadyExists"]
    B -- No --> C{"Word empty?"}
    C -- Yes --> E2["⚠️ EmptyWord"]
    C -- No --> D{"Definition empty?"}
    D -- Yes --> E3["⚠️ EmptyDefinition"]
    D -- No --> OK["✅ Ok: new dictionary"]

    classDef start fill:#6366f1,stroke:#4338ca,color:#ffffff
    classDef check fill:#fde68a,stroke:#d97706,color:#111827
    classDef bad fill:#ef4444,stroke:#b91c1c,color:#ffffff
    classDef good fill:#22c55e,stroke:#15803d,color:#111827
    class A start
    class B,C,D check
    class E1,E2,E3 bad
    class OK good
```

---

## 💡 Usage Example

```fsharp
open DigitalDictionary

let result =
    WordDictionary.empty
    |> WordDictionary.put "Apple" "A round fruit"
    |> Result.bind (WordDictionary.put "Book" "Pages bound together")

match result with
| Ok dict ->
    printfn "Words: %d" (WordDictionary.count dict)                  // Words: 2
    match WordDictionary.tryFind "APPLE" dict with
    | Some entry -> printfn "%s: %s" entry.Word entry.Definition     // Apple: A round fruit
    | None -> printfn "Not found"
| Error error ->
    printfn "Rejected: %A" error
```

---

## 🚀 Getting Started

### Prerequisites

- [.NET SDK](https://dotnet.microsoft.com/download) 8.0 or newer
- [Git](https://git-scm.com/downloads)

### Run

```bash
git clone https://github.com/haninTawfek/DigitalDictionary.git
cd DigitalDictionary
dotnet run
```

---

## 📁 Project Structure

```text
DigitalDictionary/
├── 📄 DigitalDictionary.fsproj   # project file
├── ⚙️ DictionaryCore.fs          # types, Map and core API
├── ✏️ WordManagement.fs          # add, update, delete
├── 🔍 Search.fs                  # exact and partial search
├── 💾 Storage.fs                 # save and load JSON
├── 🖥️ Program.fs                 # entry point and menu
├── 🎨 banner.svg                 # README banner
└── 📘 README.md
```

> [!IMPORTANT]
> File order matters in F#. A file can only use code from files listed **above** it in `DigitalDictionary.fsproj`.

---

## 👥 Team

| Member | Responsibility | File | Status |
|---|---|---|:-:|
| **1** · [@haninTawfek](https://github.com/haninTawfek) | F# Map & core model | `DictionaryCore.fs` | ✅ |
| **2** · _add name_ | Word management | `WordManagement.fs` | 🚧 |
| **3** · _add name_ | Search | `Search.fs` | 🚧 |
| **4** · _add name_ | Save and load | `Storage.fs` | 🚧 |
| **5** · _add name_ | Console menu and integration | `Program.fs` | 🚧 |

---

## 🌿 Git Workflow

Each member works on a separate branch, opens a Pull Request, and merges it into `main`.

```mermaid
gitGraph
    commit id: "core + skeleton"
    branch word-management
    commit id: "add-update-delete"
    checkout main
    merge word-management
    branch search
    commit id: "search"
    checkout main
    merge search
    branch storage
    commit id: "save-load"
    checkout main
    merge storage
    branch menu
    commit id: "console-menu"
    checkout main
    merge menu
```

> [!TIP]
> Run `dotnet build` before pushing, and `git pull` before starting new work.
