# Briefing M2.5 · passo 3 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.5/kit-di-livello-3` · ultimo commit: vedi il branch |
| Base | `task/m2.5-la-trappola` a `38db585` (passi 0, 1, 2 e la milestone con M2.1 e M2.10) |
| Passo dell'ordine | 3 · La trappola nel prologo: stato di inizio della sezione `trap` |
| Build e test | 0 avvisi |
| Verifica di `qualita` | nel rapporto del Team Leader |

Eseguito dal Team Leader A nel ruolo di `kit-di-livello` (strumento Agent non disponibile), nel worktree `/home/claude/wt/m2.5-kit-di-livello-3`.

## Che cosa ho fatto

All'inizio della sezione `trap` (dal vivo e dal punto di controllo) la campana va a martello e parte il conto dell'arrivo; 5 s prima dell'ingresso il sottotitolo delle grida alla porta, all'ingresso le due guardie nascono fuori dalla porta del mercante, già in caccia sui nascondigli della casa.

| File | Modifica |
|---|---|
| `levels/prologue/trap_guards.tscn` (nuova) | `TrapGuards` con `TrapGuardA` (21,25; 0,05; −6,3) e `TrapGuardB` (22,75; 0,05; −6,3), `watchman.tres`, `StartsHunting`, `SearchPath` `../../../HuntPoints`, ronda vuota |
| `levels/prologue/thepalestitch_prologue.tscn` | ext_resource di `TimedArrival.cs` e `trap_guards.tscn`; sul nodo radice `TrapArrivalPath`, `ShoutSeconds`; nodo `Trap` prima di `Visual` con `Arrival` (`TimedArrival`, priorità 1, `Seconds` 20, `WarnBefore` 5) e `HuntPoints` (8 `Marker3D`) |
| `levels/prologue/PrologueLevel.cs` | `SpringTheTrap()` (campana a martello, `Arrive(ScriptedGraceScale)`) dal vivo e alla ripartenza; `Warned` → `Hud.Notify(TRAP_SHOUT_DOOR, ShoutSeconds)`; `EndMatch` ferma anche l'arrivo |
| `localization/strings.csv` e `.translation` | `TRAP_SHOUT_DOOR` subito dopo il blocco di M2.4 (inglese, italiano); `.translation` rigenerati dall'importazione |
| Guida §23, §26.3 | La trappola e la tabella dei nascondigli; guardia che entra in caccia, guardie create dopo l'avvio |

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `Trap/Arrival` | `Seconds`, `WarnBefore` | 20 s, 5 s | S2 |
| `Trap/Arrival` | `process_physics_priority` | 1 (dopo gli attori: le guardie nascono a fine passo, il loro primo passo è il successivo) | scelta mia |
| `Prologue` | `ShoutSeconds` | 4 s | scelta mia (durata del sottotitolo) |
| `trap_guards.tscn` | posizioni | x 21,25 e 22,75, z −6,3 (1,5 m tra loro, davanti alla porta) | §4.3 |
| `Trap/HuntPoints` | 8 nascondigli | tabella nella Guida §23 (fondaco tra le balle, fondaco dietro la porta, cucina, piede e cima della scala, corridoio, studio davanti allo scrittoio, camera) | §4.3; posizioni mie sulla mesh di navigazione del passo 0 |

## Schizzo dei nascondigli

```
PRIMO PIANO (y 3)                         PIANO TERRA (y 0)
z      19       22  23,6 25,75             19       22,5   24,4 25,5
−14,75          ·   Corridor  StairHead    −13,8              Bales
−14,6           · ·  ●                     −13      Kitchen ●
−11,6  Chamber ●                           −10                StoreroomDoor ●
−10             StudyDesk ●                −9,8                           StairFoot ●
```

## Test e scenari

Controllo del produttore (scenario temporaneo, non committato), dalla sezione `trap` a *normale*, giocatore fermo in piedi sul marcatore dello studio: avviso a 15,0 s, ingresso a 20,0 s, maschera a 1,00 da 5 s in poi; le due guardie gridano e sentono una volta ciascuna, entrano, salgono la rampa (y 3,0 a 45 s) e catturano il giocatore nello studio a 47 s. Gli scenari della trappola sono del passo 4.

## Righe proposte per il Changelog

### Aggiunto
- La trappola (momento F): spenta la candela la campana suona a martello; 5 s dopo l'avviso, «All'assassino! Il mercante!», due guardie della ronda entrano dalla porta del mercante e cercano stanza per stanza con le lanterne, senza sapere dove sei; ripartenza dal punto di controllo `trap` con lo stesso stato (M2.5, CR-034, Design n. 4 §3 F).

## Dubbi, scelte lasciate aperte, rischi

1. **Le due guardie camminano in coppia.** Partono a 1,5 m, si chiamano a vicenda (ognuna va prima al punto dell'altra) e poi fanno lo stesso giro dal più vicino: arrivano insieme. Il giro della caccia va in pianta (`ReconRules.HuntCycle`), quindi dal fondaco lo studio è «il più vicino» e ci vanno subito. È il comportamento dell'ordine; per il banco (passo 5) le leve sono del PM (ordine e numero dei nascondigli, tempo, `WarnBefore`).
2. `SpringTheTrap` usa 1 come fattore se manca il profilo di difficoltà (non succede in gioco: `GameState` lo carica all'avvio); gli attori, nello stesso caso, si fermano con un errore.
3. `SearchPath` è `../../../HuntPoints` (le guardie sono figlie della radice `TrapGuards`, figlia di `Arrival`), non `../../HuntPoints` come scritto nell'ordine.
