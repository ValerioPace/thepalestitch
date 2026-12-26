# Revisioni dell'ordine M2.7 in corso

Prevalgono sull'ordine (`CLAUDE.md` §1).

## Revisione 1 · 26 dicembre 2026 · risposte del PM ai dubbi del passo 1

Rivisti `sub/m2.7/qualita-0` (`ea77f34`) e `sub/m2.7/kit-di-livello-1` (`dcb0a01`): **contratti accettati** dal PM, da unire nel task dopo il controllo rapido di `qualita`.

1. **L'asse di esempio di G0 crolla senza contatto** (dubbio 1). È una dimostrazione: il giocatore la vede cedere prima di dover scegliere. `BreakablePlank` riceve un metodo pubblico `Break()`, che la rompe nel passo fisico successivo con lo stesso evento `Broke`; `RooftopsLevel` lo chiama 1 s dopo l'avvio della sezione `roofs`, contato nel passo fisico, a ogni tentativo. Se il giocatore la tocca prima, cede subito (`HoldSeconds` 0). Il metodo si aggiunge nel **passo 3**.
2. **`RequestedSection` vale solo per la scena chiesta** (dubbio 2). `LeaveTo` ricorda anche la scena di destinazione; all'avvio `LevelAttempt` usa la richiesta solo se la scena coincide, e in ogni caso la azzera. Chi imposta solo `RequestedSection` (scenari, banchi) resta come oggi. Si fa in `LevelAttempt.cs` nel **passo 4**, con un test: `LeaveTo`, poi ritorno al menu, poi un altro livello parte dall'inizio senza errori nel log. `SceneRouter` e `Core` non si toccano.
3. **Angoli dei tetti** (dubbio 3): fasce non sovrapposte, come proposto.
4. **Nessun `AlarmRaised` per una caduta** (dubbio 4): confermato.
