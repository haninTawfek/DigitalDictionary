open DigitalDictionary

// Member 5: console menu (add / update / delete / search / save / load / exit).
// The dictionary is immutable: pass it as a parameter of a recursive loop,
// and continue the loop with the new dictionary after every change.

[<EntryPoint>]
let main _ =
    printfn "Digital Dictionary - words: %d" (WordDictionary.count WordDictionary.empty)
    0
