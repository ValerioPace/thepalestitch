# Ordine di lavoro M2.7 · Fuga dai tetti: il percorso, senza nemici

| | |
|---|---|
| Stato | **Approvato** il 26 dicembre 2026 dal committente con il [Design n. 6](../../design/06-fuga-dai-tetti.md) e il [Design n. 7](../../design/07-harrowmere.md) |
| Milestone | M2 · Il prologo completo — [piano dei task](../M2/PIANO.md) |
| Voci del backlog | CR-050, CR-063 (solo la fatica) |
| Decisioni applicate | D-47, D-48 (fatica), D-50, D-52; D-12, D-24, D-30, D-37, D-46; ADR-021, ADR-022, ADR-023, ADR-024 |
| Branch del task | `task/m2.7-fuga-dai-tetti`, creato dal PM dalla punta di `milestone/m2-prologo-completo` che contiene questo ordine |
| Corsia | **Livelli e contenuti** · Team Leader B |
| Branch dei passi | `sub/m2.7/<agente>-<passo>`, più `sub/m2.7/team-leader` per il rapporto |
| Tipo | **Livello nuovo; strada, casa, trappola e cortile identici seme per seme** |
| Modalità | Sequenziale, con il gruppo A in parallelo (passi 2 e 3, file disgiunti) |
| Stima | 4 giornate |

## 1. Obiettivo

Uscito dall'abbaino, il giocatore corre sui tetti di Woolgate fino alla bottega del candelaio: salta, evita le tegole ai bordi, sceglie le assi, amministra il fiato, cade e ricomincia subito. Niente frecce, arcieri, inseguitori, salute, grondaia: sono M2.14 e M2.15. Si gioca da solo perché **se il salto non è piacevole, le frecce non lo salvano**.

## 2. Che cosa vedrà il committente

| Per il committente | Come lo verifica |
|---|---|
| Dall'abbaino si passa ai tetti senza tornare al menu | Playtest |
| Dall'alto riconosce la strada: stesse case, stesso vicolo, stesse torce | Playtest |
| Spazio salta; di corsa si va più lontano; un'ombra a terra dice dove si atterra | Playtest |
| Tegole che fanno scivolare, assi marce e cedevoli riconoscibili a vista | Playtest |
| Dopo una lunga corsa compare un filo che si assottiglia; senza fiato non si corre | Playtest |
| Chi cade ricomincia dai tetti in meno di 2 s | Playtest, scenario |
| «Riprendi» dal menu riparte dai tetti | Playtest |

**Non cambia:** la strada, la casa, la trappola; in quei luoghi Spazio non fa nulla.

## 3. Prima di cominciare

Nessun banco: il «prima» è nel registro di `STATO.md` §5. `qualita` esegue il controllo rapido sulla punta del task e annota la durata massima di corsa continua nelle partite di riferimento di strada, casa e trappola: sotto 7 s la fatica non può cambiarle.

## 4. Passi

| # | Passo | Agente | Gruppo | Parte da | Branch | File |
|---|---|---|---|---|---|---|
| 1 | Contratti | `kit-di-livello` | — | task | `sub/m2.7/kit-di-livello-1` | `shared/level_kit/` (nuovi `IRoofWalker.cs`, `SlipEdge.cs`, `BreakablePlank.cs`, `FallZone.cs`; `LevelAttempt.cs`), `shared/level_kit/rules/` |
| 2 | Salto e fatica | `gameplay-ia` | A | `…-1` | `sub/m2.7/gameplay-ia-2` | `shared/player/**`, `shared/rules/` (nuovi `JumpRules.cs`, `StaminaRules.cs`), `shared/character/CharacterProfile.cs`, `shared/core/InputActions.cs`, `shared/core/GameEvents.cs`, `shared/ui/Hud.*`, `project.godot` (sola azione `jump`) |
| 3 | La scena dei tetti | `kit-di-livello` | A | `…-1` | `sub/m2.7/kit-di-livello-3` | `levels/prologue/rooftops.tscn`, `rooftops_visual.tscn`, `RooftopsLevel.cs` (nuovi) |
| 4 | Collegamento, salvataggio, testi | `kit-di-livello` | — | task con 1–3 uniti | `sub/m2.7/kit-di-livello-4` | `levels/prologue/PrologueLevel.cs`, `RooftopsLevel.cs`, `localization/strings.csv` e traduzioni |
| 5 | Scenari, test della mappa, verifica | `qualita` | — | `…-4` | `sub/m2.7/qualita-5` | `dev/RoofScenarios.cs` (nuovo), blocco `// M2.7` di `dev/Scenarios.cs`, `dev/HouseScenarios.cs`, `dev/SaveScenarios.cs`, `tests/` |

Il passo 2 tocca file fuori dal perimetro abituale di `gameplay-ia`: è autorizzato per questo passo.

### 4.1 Passo 1 · Contratti

- **`IRoofWalker`**: ciò che tegole e zone vedono del giocatore. `void SetSlip(Vector3 velocity)` (velocità esterna, sommata dal giocatore nel suo passo fisico; zero = nessuna).
- **`SlipEdge`** (`Area3D`): direzione verso fuori come vettore dell'editor; la deriva cresce da 0 a `MaxSpeed` in `RampSeconds`, si azzera uscendo. Valori nella scena: 3 m/s, 1 s, fascia di 0,8 m.
- **`BreakablePlank`** (`StaticBody3D`): `HoldSeconds` dal primo contatto; negativo = solida, 0 = marcia. Crolla nel passo fisico togliendo il collider; evento C# `Broke`. Nessuna casualità.
- **`FallZone`** (`Area3D`): evento `Fallen`, una volta.
- **`LevelAttempt`**, aggiunte che non cambiano i livelli esistenti: `Fail()` (fine del tentativo senza attore, stesso evento e stessa ripartenza dell'allarme, `Caught` con `null`); `[Export] RestartFade` (difetto: la dissolvenza di oggi); `LeaveTo(scena, sezione, dissolvenza)`, che chiude il tentativo **senza cancellare il salvataggio**, imposta `RequestedSection` e passa da `SceneRouter`. Oggi `End()` cancella il file: tra la cancellazione e la nuova scrittura, chi chiude il gioco perderebbe tutto.

### 4.2 Passo 2 · Salto e fatica

**Salto.** Azione `jump`, tasto Spazio. `PlayerController.JumpEnabled`, **spento per difetto**: lo accende il livello. Spinta 4,2 m/s; tolleranza 0,12 s dopo il bordo e 0,12 s prima di toccare terra; controllo in aria con l'accelerazione attuale; niente salto con `InputLocked`. L'atterraggio emette un rumore `Impact` di 6 m. Numeri in una risorsa, non nel codice (G4).

**Ombra d'atterraggio**: disco sul primo corpo sotto i piedi, visibile solo con il salto acceso.

**Fatica.** Regola pura in `StaminaRules`, avanzata dal giocatore nel suo passo fisico, numeri in `shared/player/stamina.tres` (residente, ADR-022):

| Voce | Valore |
|---|---|
| Massimo | 85 + 5 × Nerbo |
| Corsa in movimento | −14 al secondo |
| Salto | −8 |
| Passo | +5 al secondo |
| Furtivo o fermo | +14 al secondo |
| A zero | Niente corsa finché non torna a 30; con Shift tenuto si va al passo |

Evento nuovo `GameEvents.StaminaChanged(valore, massimo)`; `PlayerStatus` resta com'è. L'HUD mostra un filo che si assottiglia, solo quando non è pieno (`StitchLine` se si adatta).

**La fatica vale ovunque, anche in strada.** Se una partita di riferimento cambia: fermarsi (§8).

### 4.3 Passo 3 · La scena

Coordinate del prologo. Misure in X · Z, quota del piano calpestabile.

| Tetto | Pianta | Quota | Contenuto |
|---|---|---|---|
| G0 Tettoia delle balle | 12…17 · −17…−12 | 4,4 | Sezione `roofs`. Accanto al varco un'asse marcia crolla da sola dopo 1 s: è l'esempio |
| G1 Drappiere (`HouseEast`) | 5…15 · −11…−3 | 5 | Argano come riparo, circa (9; −5) |
| G2 Locanda (`HouseMid`) | −7…3 · −11…−3 | 6 | Cornicione di 0,6 m sul lato est, aperto solo alle due assi; tre comignoli sfalsati |
| G3 Rigattiere (`HouseWest`) | −19…−10 · −11…−3 | 5 | Colmo crollato come riparo |
| G4 Granaio della Decima | −19…−14 · −22…−15 | 5 | Colombaia come riparo |
| G5 Bottega del Candelaio | −35…−26 · −23…−15 | 5 | Fine provvisoria del graybox |

| Varco | Distanza | Come si passa |
|---|---|---|
| G0 → G1 | 1 m, +0,6 | Salto facile |
| G1 → G2 | 2 m, +1 | **Solo dalle assi**: solida a Z ≈ −10, marcia a Z ≈ −4 |
| G2 → G3 | 3 m, −1 | Salto del vicolo |
| G3 → G4 | 4 m, pari | Salto di corsa, verso nord |
| G4 → G5 | 7 m, pari | Asse cedevole, `HoldSeconds` 1,5: di corsa 1,25 s |

- `SlipEdge` su ogni bordo, interrotto dove poggiano le assi.
- `FallZone` a quota 4,2 ovunque: chi scende sotto è preso, anche se cade su un tetto basso.
- **Tacche dei ladri** (tre segni chiari) accanto al passaggio giusto, D-50.
- Case, vicolo, strada e torce visibili dall'alto **con gli stessi nomi, posizioni e misure** di `thepalestitch_prologue.tscn`. La casa del mercante è un solo blocco con il suo ingombro. Luna e ambiente come nella strada.
- Scena visiva separata, blocchi grigi, tegole e assi di colore diverso (ADR-021). Nessuno shader nuovo.
- `LevelAttempt` con ripartenza a 0,5 s e dissolvenza breve. Nessuna guardia.

### 4.4 Passo 4 · Collegamento

L'abbaino usa `LeaveTo` verso i tetti, sezione `roofs`, al posto del cartello finale. Raggiungere G5 mostra il cartello di fine graybox e torna al menu. La caduta chiama `Fail()` senza il cartello «preso». Testi in inglese e italiano: obiettivo, suggerimento del salto e del fiato, `SAVE_PLACE_ROOFS`, fine provvisoria.

### 4.5 Passo 5 · Scenari

- `roofs_reference`: un giocatore automatico percorre G0–G5, su 10 semi.
- `roofs_careless`: asse marcia, asse cedevole al passo, sosta sulle tegole, salto di 4 m al passo. Tutti cadono.
- `roofs_no_shortcut`: per ogni coppia di tetti non collegata in avanti la distanza supera la portata massima del salto; un giocatore automatico prova G1 → G2 fuori dalle assi e fallisce.
- `roofs_restart_time`: dalla caduta al controllo meno di 2 s.
- `roofs_resume`: chiusura e «Riprendi» dai tetti; il salvataggio non manca mai durante il passaggio dall'abbaino.
- `jump_is_off_in_the_street`.
- `HarrowmereMapTests`: case e torce uguali nelle due scene; con una casa spostata per prova, fallisce.
- `dormer_ends_the_prologue` e `save_cleared_at_end` si riallineano al nuovo finale.

## 5. Perimetro e dividendo

| Si possono modificare | Non si toccano |
|---|---|
| I file del §4; Guida e Architettura (§7) | `thepalestitch_prologue.tscn`, `prologue_visual.tscn`, `shared/actors/`, `shared/senses/`, `shared/render/`, `SceneRouter.cs`, `dev/golden/` |

**Dividendo.** Salto, tegole, assi e fatica per i livelli del capitolo 1; `Fail` e `LeaveTo` per ogni livello in più parti; una pista vuota su cui M2.14 mette le frecce.

**Partite di riferimento.** Identiche. Le partite dei tetti si registrano in M2.14, quando ci sono i nemici.

## 6. Criteri di accettazione

| # | Criterio | Prova |
|---|---|---|
| A1 | `verify` verde, nessuna riga `ERROR`/`WARNING` | `verify` |
| A2 | Strada, casa, trappola e cortile identici seme per seme | `verify` |
| A3 | Percorso riuscito 10 su 10; ogni negligente cade | `roofs_reference`, `roofs_careless` |
| A4 | Nessuna scorciatoia | `roofs_no_shortcut` |
| A5 | Ripartenza sotto 2 s | `roofs_restart_time` |
| A6 | «Riprendi» riparte dai tetti, mai senza salvataggio | `roofs_resume` |
| A7 | Stesse case e torce nelle due scene | `HarrowmereMapTests` |
| A8 | Spazio inerte fuori dai tetti | `jump_is_off_in_the_street` |

## 7. Documentazione

Guida: comandi (Spazio), fatica, ricetta di un tetto (passi 2–4), scenari §29 (passo 5). Architettura: contratti nuovi e aggiunte a `LevelAttempt`, con una nota ad ADR-023. Righe del Changelog nei briefing.

## 8. Quando fermarsi

Oltre ai casi di [CLAUDE.md §3](../../../CLAUDE.md#3-come-si-esegue-un-ordine):
- la fatica cambia una partita di riferimento: si consegna la misura, decide il committente (D-48);
- il personaggio sale un gradino che la regola del salto esclude (la capsula può scavalcare uno spigolo): si riporta il caso, non si ritocca la spinta;
- la ripartenza non scende sotto 2 s: si riporta dove va il tempo.

I numeri di salto, tegole e assi si possono proporre diversi nel rapporto, non cambiare.

## 9. Consegna

Branch, briefing e rapporto come da `CLAUDE.md`. Checklist di playtest: tutto il percorso tre volte; ogni salto al passo e di corsa; cadere apposta da ogni tetto; restare senza fiato; ruotare la visuale con Q e R durante un salto; chiudere il gioco sui tetti e riprendere. **Domanda per il committente: il salto è piacevole?** Da questa risposta dipende l'avvio di M2.14.

---

## Revisioni

| Data | Che cosa cambia | Approvata |
|---|---|---|
