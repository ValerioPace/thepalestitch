# Revisioni dell'ordine M2.7 in corso

Prevalgono sull'ordine (`CLAUDE.md` §1).

## Revisione 1 · 26 dicembre 2026 · risposte del PM ai dubbi del passo 1

Rivisti `sub/m2.7/qualita-0` (`ea77f34`) e `sub/m2.7/kit-di-livello-1` (`dcb0a01`): **contratti accettati** dal PM, da unire nel task dopo il controllo rapido di `qualita`.

1. **L'asse di esempio di G0 crolla senza contatto** (dubbio 1). È una dimostrazione: il giocatore la vede cedere prima di dover scegliere. `BreakablePlank` riceve un metodo pubblico `Break()`, che la rompe nel passo fisico successivo con lo stesso evento `Broke`; `RooftopsLevel` lo chiama 1 s dopo l'avvio della sezione `roofs`, contato nel passo fisico, a ogni tentativo. Se il giocatore la tocca prima, cede subito (`HoldSeconds` 0). Il metodo si aggiunge nel **passo 3**.
2. **`RequestedSection` vale solo per la scena chiesta** (dubbio 2). `LeaveTo` ricorda anche la scena di destinazione; all'avvio `LevelAttempt` usa la richiesta solo se la scena coincide, e in ogni caso la azzera. Chi imposta solo `RequestedSection` (scenari, banchi) resta come oggi. Si fa in `LevelAttempt.cs` nel **passo 4**, con un test: `LeaveTo`, poi ritorno al menu, poi un altro livello parte dall'inizio senza errori nel log. `SceneRouter` e `Core` non si toccano.
3. **Angoli dei tetti** (dubbio 3): fasce non sovrapposte, come proposto.
4. **Nessun `AlarmRaised` per una caduta** (dubbio 4): confermato.

## Revisione 2 · 26 dicembre 2026 · il mestiere si sente sui tetti (D-54)

**Scelta del committente:** il Topo di Tetto è «un pochino più avvantaggiato», ma per lui la fuga non è banale; gli altri mestieri riescono «con più fatica ed ingegno». Vale per i passi 2, 3 e 5.

| Mestiere | Fatica massima | Scivolo delle tegole | Tenuta delle assi cedevoli | Rumore d'atterraggio | Secondo fiato |
|---|---|---|---|---|---|
| Topo di Tetto | 105 | ×0,75 | ×1 | ×0,6 | — |
| Tagliaborse | 95 | ×1 | ×1,2 | ×0,85 | — |
| Strangolatore | 100 | ×1 | ×1 | ×1 | — |
| Avvelenatore | 95 | ×1 | ×1 | ×1 | 40, una volta per tentativo |

- La fatica massima resta la formula dell'ordine (85 + 5 × Nerbo): nessun numero a parte.
- **Secondo fiato:** la prima volta che la fatica arriva a zero, torna subito a 40 invece di lasciare senza fiato.
- **Uguali per tutti:** spinta e portata del salto, velocità, posizione di tetti e assi. Un salto più lungo aprirebbe scorciatoie.

**Passo 2.** I quattro numeri per mestiere stanno in una sola risorsa in `shared/player/` (residente, ADR-022), con l'Id del mestiere come chiave; un Id mancante è un errore. Il giocatore applica il proprio fattore alla velocità ricevuta in `SetSlip` e al rumore d'atterraggio; il secondo fiato è nella regola pura della fatica, con test. `IRoofWalker` riceve `float PlankHoldFactor { get; }`, e `BreakablePlank` moltiplica `HoldSeconds` per il fattore di chi la tocca per primo (solo se `HoldSeconds` > 0): autorizzato a toccare quei due file in questo passo. Il profilo predefinito delle partite è il Tagliaborse: la strada deve restare identica.

**Passo 3.** Se il gruppo A è già partito, la modifica a `BreakablePlank.cs` e `IRoofWalker.cs` la fa solo il passo 2; il metodo `Break()` è già nel task.

**Passo 5.** `roofs_reference` si esegue con **tutti e quattro i mestieri**, 10 semi ciascuno: riescono tutti. Scenario nuovo `roofs_trades`: con lo stesso ritardo di 0,70 s sulle tegole il Topo di Tetto si salva e lo Strangolatore cade; l'asse cedevole cede al passo per tutti; al primo esaurimento l'Avvelenatore continua a correre, gli altri no. `roofs_no_shortcut` vale per tutti senza eccezioni.

Se il passo 2 è già stato consegnato senza questa revisione, si fa come passo 2b, stesso agente. Valori di partenza: si propongono diversi nel rapporto, non si cambiano.
