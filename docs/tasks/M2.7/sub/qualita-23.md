# Briefing M2.7 · passo 2-3 · qualita

| | |
|---|---|
| Branch | `sub/m2.7/qualita-23` |
| Base | `origin/task/m2.7-fuga-dai-tetti` (328cb30) |
| Passo dell'ordine | controllo rapido dei passi 2 (`aa53ad8`) e 3 (`e2473d4`) |
| Build e test | 0 avvisi · A 716 test verdi · B 662 test verdi |
| Verifica di `qualita` | A GREEN · B GREEN |

## Esito

| Branch | Comando | Esito | Durata |
|---|---|---|---|
| `gameplay-ia-2` (`aa53ad8`) | `verify.ps1 -Quick -Scenarios house,trap,interior,checkpoint` | codice 0; 716 test; 198 controlli verdi; partite identiche (playability_reference, careless, group); nessun ERROR/WARNING | 3 min 14 s |
| `kit-di-livello-3` (`e2473d4`) | `verify.ps1 -Quick` | codice 0; 662 test; 16 controlli verdi; partite identiche | 1 min 36 s |

## Revisione del diff

A: G4 rispettato (numeri in `jump.tres`, `stamina.tres`, `trade_traits.tres`, nel C# solo `ShadowLift` visivo); avanzamento in `_PhysicsProcess` del giocatore, nessuna casualità, `GroundRay` riusato (`ForceRaycastUpdate`, spento se `JumpEnabled` è falso), nessuna allocazione per tick evidente; `JumpEnabled` falso per difetto; evento `Stamina` emesso solo al cambio; nessun `Dispose`/`using`; `project.godot` con la sola azione `jump`; `.tscn` modificati puntualmente. Test nuovi: JumpRules, StaminaRules, PlayerData.
B: solo i file nuovi (scena, scena visiva, `RooftopsLevel.cs`, Guida, briefing); `Attempt` primo figlio della radice; sezione `roofs` entrata nel ready; `Break()` del gatto nel passo fisico (`_PhysicsProcess`); nessuno shader nella scena visiva; nessun `Dispose`.

## Osservazioni

- Non ho riletto riga per riga le tabelle di §4.2 e della revisione 2 contro i test di A, né aperto la scena dei tetti nell'editor: da playtest.
- `ResidentResources.Keep` (ADR-022) non risulta usato per le tre nuove risorse del giocatore: sono assegnate dalla scena `Player.tscn`, non da globali; nessun globale nuovo trovato.
- Nessun difetto riprodotto.

## Righe proposte per il Changelog

Nessuna.

## Dubbi, scelte lasciate aperte, rischi

Nessuno.
