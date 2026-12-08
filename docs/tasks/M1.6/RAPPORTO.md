# Rapporto M1.6 · Allerta a livelli e ronda estesa, parametriche su difficoltà e avanzamento

| | |
|---|---|
| Stato | **In verifica**: passo 9 completato (revisione 3); A4 con una riserva da guardare (§7.1) |
| Ordine | [ORDINE.md](ORDINE.md), approvato il 5 dicembre 2026 (revisione 2), revisione 3 l'8 dicembre 2026 |
| Branch del rapporto | `sub/m1.6/team-leader`, poi unito nel task |
| Base | `task/m1.6-allerta-e-ronda-estesa` a `cf223a9`; dopo i merge del Team Leader a `4647d6a` |
| Inizio · fine | 5 dicembre 2026, 14:40 · 8 dicembre 2026, 15:30 (pause: 5 dicembre 17:20 → 8 dicembre 12:25; 8 dicembre 13:55 → 14:30 per la revisione 3) |
| Esito del verify | Sulla punta di `qualita-9` (`3a76433`), due giri: **VERIFY: GREEN** e **GREEN**. 292 test, 162 controlli negli scenari, 1 avviso di Jolt tollerato per giro (eccezione della revisione 3) |

## 1. In breve

Il task è chiuso con il passo 9, come chiedeva la revisione 3. Il 9a ha riportato il contatto al guadagno base e ha corretto la Guida. Il 9b ha portato A4 sull'indugio, alzato la soglia del vicolo a 0,85 m e descritto nella Guida l'eccezione di Jolt. Ha anche rimisurato tutto a 50 semi e fatto la verifica indipendente del passo 6. A1–A13 sono verificati e le partite di riferimento non cambiano.

**Da guardare:** A4 a *difficile* con avanzamento 1 passa per tempo scaduto, non per cattura (§7.1). È lo stesso stallo già segnalato nel rapporto precedente (§7.3). Non blocca il task, ma il controllo oggi misura lo stallo.

**Novità di processo** (decisione del committente, 8 dicembre 2026): da questo passo il Team Leader unisce i `sub/…` nel task e ne fa il push (CLAUDE.md §1–§3, `9ffc65e`). I branch del passo 9 sono **già uniti**.

## 2. Branch uniti nel task, nell'ordine

I passi 1–6 li aveva già uniti il PM (`b72169e`); il task con i passi 1–6 è nella milestone (`7d12f7d`, poi `d65261e`). Il passo 9 l'ha unito il Team Leader:

| # | Branch | Ultimo commit | Briefing | Verifica di `qualita` | Merge nel task |
|---|---|---|---|---|---|
| 9a | `sub/m1.6/gameplay-ia-9` | `cc96096` (lavoro: `e2d086c`, `204d091`) | [sub/gameplay-ia-9.md](sub/gameplay-ia-9.md) | GREEN, dentro il 9b | `c930162` |
| 9b | `sub/m1.6/qualita-9` | `9e7a44e` | [sub/qualita-9.md](sub/qualita-9.md) | GREEN ×2, verifica indipendente in un worktree nuovo | `4647d6a` |
| — | `sub/m1.6/team-leader` | questo rapporto | — | — | unito subito dopo il push |

Il merge `4647d6a` differisce dalla punta verificata (`9e7a44e`) solo per `.claude/settings.json`, `CLAUDE.md` e `docs/BACKLOG.md`: nessun file del gioco, quindi i due `verify` valgono anche per il task integrato. Al PM resta il `verify` Linux sul task.

`sub/m1.6/gameplay-ia-9` contiene anche il merge della milestone fatto dal committente (`cc96096`): porta solo il commit dei permessi, nessun conflitto.

## 3. Criteri di accettazione

Verifica indipendente di `qualita` (9b), contro il codice e le misure a 50 semi:

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde, Jolt tollerato solo nel testo esatto e contato | Verificato | Due giri GREEN (483 s e 481 s), 1 avviso di Jolt tollerato per giro |
| A2 | Partite rigenerate in `windows/`; Linux ±5 punti al merge | Verificato (Windows) | Il contatto del 9a non cambia nessuna partita: «50 games identical» nei quattro percorsi; `--update-golden` ha riscritto file identici, quindi non c'è commit. Linux: PM |
| A3 | D-09 a *normale* nel prologo; negligenti ≤ 10 % anche a *principiante* | Verificato | Riferimento 46/50 (92 %); negligenti 0/50 ciascuno a *normale* e a *principiante* |
| A4 | Gradualità sull'indugio di 180 s | Verificato, con riserva (§7.1) | *principiante* 98 % ≥ *normale* 82 % ≥ *difficile* 0 %; *difficile* con avanzamento 1: 0 %, tutti per tempo scaduto |
| A5 | Il preavviso segue difficoltà e avanzamento | Verificato | `reaction_time_follows_difficulty`, `DifficultyRulesTests` |
| A6 | CR-025, l'indugio costa | Verificato | *normale*: 92 / 96 / 82 / 54 % a 0 / 90 / 180 / 270 s |
| A7 | Gradini con tempo ed eventi, tetto, discesa lenta | Verificato | Scenari dell'allerta, `AwarenessRulesTests` |
| A8 | CR-026: caccia fino in fondo, calma mai nel vicolo, tappe per difficoltà | Verificato | 0,782 m da `AlleyDeep` contro la soglia di 0,85 (margine 0,068 m) a ogni grado; luce in fondo al vicolo fino a 0,525 |
| A9 | D-06 | Verificato | `PerceptionRulesTests` |
| A10 | L'HUD non ascolta allerta, difficoltà, avanzamento | Verificato | `ArchitectureTests` |
| A11 | `Core` non dipende da `Actors`; numeri solo nei `.tres` | Verificato | `ArchitectureTests`, `ArchetypeTests`, `DifficultyTests`, `archetypes_are_valid` |
| A12 | FIX-013 | Verificato | `RetargetDistance` 0,5; ora lo dice anche la Guida §22.6 |
| A13 | Guida e Architettura aggiornate | Verificato dai subagenti; resta la revisione del PM | Le quattro correzioni del rapporto precedente (§8), la tabella della §22.8 sul contatto, §29 sull'eccezione di Jolt, §29.2 e §29.3 |

## 4. Numeri prima e dopo

50 semi per configurazione, una sessione di Godot per configurazione.

| Misura | Prima (`0971c45`, passo 1) | Passo 6 (`9b3523a`) | Dopo (`3a76433`, passo 9) |
|---|---|---|---|
| Riferimento, *normale* nel prologo | 46/50 (92 %), 55,4 s | 46/50 (92 %), 55,8 s | 46/50 (92 %), 55,8 s; catture identiche |
| Negligenti (fermo · dritto · torcia), *normale* e *principiante* | 0 · 0 · 0 | 0 · 0 · 0 | 0 · 0 · 0 |
| Indugio 0 / 90 / 180 / 270 s, *normale* | 92 / 94 / 90 / 92 % | 92 / 96 / 82 / 54 % | 92 / 96 / 82 / 54 % |
| Indugio 180 s: *principiante* · *normale* · *difficile* nel prologo | — | — · 82 · 0 % | 98 · 82 · 0 % |
| Indugio 180 s, *difficile* con avanzamento 1 | — | — | 0 % (50 su 50 per tempo scaduto) |
| Contatto, tempo all'allarme a *normale* nel prologo | 0,63 s | 0,74 s | 0,63 s a ogni grado (a *principiante* era 0,89 s) |
| Partite di riferimento Windows | — | nate, 50 semi | identiche |
| Durata del `verify` | ~197 s | 368–378 s | 481–483 s (tre indugi di 180 s in più) |

Nessun numero nuovo negli archetipi o nei profili. Unica costante nuova, negli scenari: `GradualnessDelay` = 180 s, il ritardo indicato da A4.

## 5. Che cosa è cambiato nel passo 9

| Passo | File principali | Modifica |
|---|---|---|
| 9a | `AwarenessComponent.cs`, `AwarenessRules.cs` (`BumpSuspicion`), `AwarenessRulesTests.cs`, Guida | Il contatto usa `Profile.VisionGain`, senza `SuspicionGainScale` né fattore del gradino; test della regola pura; Guida §22.1, §22.6, §22.8, §27.2, §29 |
| 9b | `dev/PlayabilityBench.cs`, `dev/AlertScenarios.cs`, Guida | `playability_dawdling` controlla A4 a 180 s nella corsa senza parametri; soglia del vicolo a 0,85 m; Guida §29, §29.2, §29.3 |

Per i passi 1–6 vale la tabella del rapporto precedente (commit `623c472`, branch `sub/m1.6/team-leader`).

## 6. Deviazioni dall'ordine

1. **Controlli di gradualità sul percorso di riferimento diventati nota** in `playability_by_difficulty` (scelta di `qualita`). La revisione 3 ritira quel criterio: «il percorso di riferimento serve solo a D-09». A 50 semi il controllo di fine gioco era rosso, a 10 semi verde solo per caso. I controlli dei negligenti a *principiante* restano. Il Team Leader la ritiene coerente con la revisione 3; se il PM li rivuole sono tre righe.
2. **Il contatto non prende più neanche il fattore del gradino d'allerta**, coerente con «guadagno base» (decisione 3 della revisione 3).
3. **Partite di riferimento non committate:** la rigenerazione chiesta dal 9b ha prodotto file identici.
4. **Alternanza del PC:** il secondo `verify` del 9b (15:21–15:29) si è sovrapposto al banco di M1.8 (dalle 15:18). È registrato in `docs/tasks/PC.md`. L'esito non cambia (GREEN, 1 avviso di Jolt, partite identiche).

Restano valide le deviazioni 1 e 4 del rapporto precedente, confermate dalla revisione 3. Le 2, 3 e 5 sono superate.

## 7. Domande e blocchi

Nessun blocco. Restano due punti aperti.

### 7.1 A4 a *difficile* con avanzamento 1: stallo, non cattura

La caccia comincia a circa 180,35 s. Il percorso dell'indugio aspetta in `Den` una ronda diretta a est, che in caccia non arriva mai, e tutti e 50 i tentativi finiscono per tempo scaduto. Il controllo «almeno 20 punti sotto» passa, ma misura lo stallo del giocatore automatico, non la difficoltà. Lo stesso vale a *difficile* nel prologo (0 %, in maggioranza catture `Shape`).

Opzioni (decide il PM):
1. accettarlo così: a *difficile* fermarsi 3 minuti porta alla caccia, ed è ciò che D-22 vuole;
2. adattare il percorso dell'indugio alla caccia, con un ordine apposito, perché misuri la cattura.

### 7.2 Durata del `verify`

Il `verify` è passato da ~370 a ~480 s per i tre indugi di 180 s di A4, a 10 semi. Se il PM vuole un `verify` più corto, quei tre indugi si possono spostare in uno scenario di misura fuori dal `verify`.

## 8. Proposte per i documenti del Project Manager

- **Changelog:** le righe sono nei briefing, compresi `gameplay-ia-9` e `qualita-9`.
- **Backlog:**
  - CR-025 e CR-026 (resto): *In verifica*, in attesa del playtest;
  - FIX-013: chiudibile;
  - NTH-003: ridotta al solo menu;
  - la voce sull'avviso di Jolt: aperta finché Godot #110724 non è corretto (eccezione nel `verify`).
- **Piano:** la nota a D-22 sullo spavento che tiene il gradino (decisione 6 della revisione 3); la nuova catena di comando sui task (CLAUDE.md, `9ffc65e`).
- **Modello del rapporto:** con il Team Leader che unisce nel task, la sezione 2 diventa «Branch uniti nel task», con l'hash del merge. Il modello in `docs/tasks/_modelli/` è del PM.
- **Processo, richiesta del committente dell'8 dicembre 2026:** stime di durata a ogni passo e salvataggi intermedi pushati per fase (codice, misure, partite di riferimento, `verify`), per riprendere dopo un'interruzione. Da valutare anche nel modello `BRIEFING.md`.
- **Partite di riferimento:** `--update-golden` scrive in CRLF su Windows. Il `.gitattributes` normalizza, ma un'opzione nel runner eviterebbe il rumore.

## 9. Checklist di playtest proposta

1. Il percorso di riferimento a *normale*: dev'essere un po' più accomodante di prima (preavviso 0,78 s), senza diventare banale.
2. **Contatto:** urtare la guardia a *principiante*, *normale* e *difficile* (F3, poi F4). L'allarme deve arrivare subito, circa 0,6 s, uguale a ogni grado.
3. Fermi 4–5 minuti nel buio a ovest a *normale*, poi il percorso:
   - attorno ai 3 minuti la guardia è più nervosa;
   - dopo 4 minuti e 30 secondi fa tappe ai nascondigli.
4. Farsi intravedere e poi nascondersi nel vicolo:
   - dopo un'indagine seria la guardia resta sospettosa per circa 80 s;
   - con uno spavento più forte va in caccia e la lanterna arriva in fondo al vicolo.
5. Fermi 3 minuti a *difficile* (F4) e a *normale* con avanzamento 1 (F5): a *difficile* la guardia deve entrare in caccia. Dire se il passaggio dai gradi più morbidi a *difficile* si sente come una gradualità o come un salto.
6. Pannello F3 leggibile. Una guardia calma non entra mai nel vicolo. Il segno `?`/`!` e l'HUD sono invariati.

## 10. Tempi e costi

| Agente | Passi | Durata | Token |
|---|---|---|---|
| Team Leader | coordinamento, revisione dei diff, merge, rapporto | — | dal comando `/cost` |
| `gameplay-ia` (Sonnet) | 2 | 2 min | 34 k |
| `gameplay-ia` (Opus) | 3 | 7 min | 131 k |
| `gameplay-ia` (Opus) | 4, con la correzione dello spavento | 17 min | 227 k |
| `gameplay-ia` (Opus) | 5 | 78 min | 225 k |
| `qualita` (Sonnet) | 1 e verifiche dei passi 2, 3, 4 | 53 min | 157 k |
| `qualita` (Opus) | 6 | 81 min | 298 k |
| `gameplay-ia` (Sonnet) | 9a | 2 min | 49 k |
| `qualita` (Opus) | 9b, verifica indipendente compresa | 54 min (di cui ~28 per l'indugio a 50 semi e ~16 per i due `verify`) | 157 k |
| **Totale subagenti** | | ~5 h 34 min | ~1,28 M |
