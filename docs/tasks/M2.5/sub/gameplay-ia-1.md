# Briefing M2.5 · passo 1 · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.5/gameplay-ia-1` · ultimo commit: vedi il branch |
| Base | `task/m2.5-la-trappola` a `35d76f6` (passo 0 unito) |
| Passo dell'ordine | 1 · Guardia che entra in caccia; tempo dei momenti scritti per difficoltà |
| Build e test | 0 avvisi · 521 test verdi (nel worktree) |
| Verifica di `qualita` | nel rapporto del Team Leader |

Eseguito dal Team Leader A nel ruolo di `gameplay-ia` (strumento Agent non disponibile), nel worktree `/home/claude/wt/m2.5-gameplay-ia-1`.

## Che cosa ho fatto

Una guardia con `StartsHunting` entra nella caccia al primo passo, con il livello portato in cima alla caccia da un metodo di gioco (`Rouse`) che poi si spegne come ogni spavento. Un fattore nuovo della difficoltà, `ScriptedGraceScale`, moltiplica i tempi scritti dei livelli (lo userà la trappola). Nessuna guardia esistente ha `StartsHunting`: il gioco di oggi non cambia.

| File | Modifica |
|---|---|
| `shared/rules/AwarenessRules.cs` | `Rouse(eventUnrest, timeUnrest, level)` = `ToTopOf` (cima del livello, mai più in basso) |
| `shared/actors/components/AwarenessComponent.cs` | `Rouse(AlertLevel)`, metodo di gioco |
| `shared/actors/Watchman.cs` | `[Export] bool StartsHunting`; in `_Ready`, dopo `base._Ready()`, `Awareness.Rouse(AlertLevel.Hunting)` |
| `shared/rules/DifficultyRules.cs` | `DifficultyFactors.ScriptedGraceScale` (in fondo), interpolato in `Resolve` |
| `shared/core/difficulty/DifficultyDef.cs` | gruppo «Scripted moments»: `ScriptedGraceScaleStart`/`End`, controllo `> 0` |
| `difficulty_novice/normal/hard.tres` | i due campi (eccezione del PM) |
| Test | `AwarenessRulesTests` (3 nuovi), `DifficultyRulesTests` (1 nuovo, costruttori aggiornati), `DifficultyTests` (righe nuove del fattore) |
| Guida §22.7, §22.8, §22.9 | `Rouse` e `StartsHunting`; riga del fattore; grida dentro la casa |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `difficulty_novice.tres` | `ScriptedGraceScaleStart` / `End` | 1,5 / 1,5 | S2 |
| `difficulty_normal.tres` | `ScriptedGraceScaleStart` / `End` | 1,0 / 1,0 | S2 |
| `difficulty_hard.tres` | `ScriptedGraceScaleStart` / `End` | 1,0 / 1,0 | S2 |

## Test e scenari

- `Rouse_brings_the_unrest_into_the_hunt` (4 casi, anche con una parte del tempo alta): il livello risultante è la caccia, mai oltre `MaxUnrest`.
- `Rouse_never_lowers_the_unrest` (3 casi): il risultato non è mai più basso, il livello mai sotto quello chiesto.
- `A_roused_hunt_holds_for_a_whole_fade_then_drops_one_step`: a *normale* nel prologo resta in caccia 1/fade − 0,5 s e scende a *sospettoso* dopo 1/fade + 0,5 s.
- `The_scripted_moments_take_half_as_long_again_for_a_novice`: 20 s × 1,5 = 30 s a *principiante*, 20 s a *normale*; uguale a ogni avanzamento.
- `DifficultyTests`: i tre profili hanno il fattore con i valori di S2; la definizione esporta tutte e solo le coppie.

## Righe proposte per il Changelog

### Aggiunto
- Una guardia può entrare in scena già in caccia (`StartsHunting`): cerca i nascondigli dal più vicino senza sapere dove sia il giocatore e la sua allerta si spegne come dopo uno spavento (M2.5, CR-034).
- Fattore di difficoltà `ScriptedGraceScale` per i tempi dei momenti scritti: ×1,5 a *principiante* (M2.5, S2, D-22).

## Dubbi, scelte lasciate aperte, rischi

1. **Firma di `AwarenessRules.Rouse`.** L'ordine scrive `Rouse(eventUnrest, threshold)` con la soglia `HuntAt`; ma `HuntAt` è una soglia del **sospetto** (il picco di un'indagine), non dell'inquietudine, e perché il livello «resti per `1/EventFade` e scenda di un gradino alla volta» la parte degli eventi deve andare alla **cima** del livello, tenendo conto della parte del tempo. Ho quindi scritto `Rouse(eventUnrest, timeUnrest, level)` = `ToTopOf`, la stessa regola dello spavento serio (`AfterInvestigation`). Effetto identico a quello descritto dall'ordine.
2. Il tempo di caccia nel prologo è 80 s a *normale* (`EventFade` 1/120 × `EventFadeScale` 1,5), non 120 s come dice l'ordine (che è il valore di fine gioco). Nessun numero cambiato.
