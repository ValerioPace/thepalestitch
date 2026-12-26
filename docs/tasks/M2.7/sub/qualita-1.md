# Briefing M2.7 · passo 1 · qualita

| | |
|---|---|
| Branch | `sub/m2.7/qualita-1` |
| Base | `sub/m2.7/kit-di-livello-1` (`e117024`) |
| Passo dell'ordine | 1 · controllo rapido del kit di livello (tetti) |
| Build e test | 0 avvisi · 662 test verdi |
| Verifica di `qualita` | GREEN — 662 test, 119 controlli; criteri del passo: verificati sotto |

## Che cosa ho fatto

Controllo rapido (`tools\verify.ps1 -Quick -Scenarios checkpoint,save_,dormer,caught`) e revisione del diff contro il task. Nessun codice toccato.

## Esito

| Controllo | Esito |
|---|---|
| Build `-warnaserror` | OK, 0 avvisi |
| Test unitari | 662 passati, 0 falliti |
| Partite di riferimento + scenari (reference, careless, group, checkpoint, save_, dormer, caught) | 119 controlli verdi, 0 falliti; partite identiche |
| Righe ERROR/WARNING | nessuna (esito `QUICK: GREEN`) |
| Durata | 1 min 43 s (primo lancio nel worktree, senza ripetizioni) |

## Revisione del diff

- `OnAlarm` ora chiama `Lose(actor)`: stessa logica di prima (`Over`, `Caught`, timer); `Restart(RestartFade)` con 0,7 = default di `SceneRouter.Restart`. Nessun cambio per i livelli esistenti.
- G4: `RestartFade` 0,7 uguale al vecchio default; `SlipEdge.MaxSpeed/RampSeconds`, `Outward`, `BreakablePlank.HoldSeconds` (-1) neutri; numeri nelle scene.
- G5: il kit usa `IRoofWalker`, non il giocatore. G8: nessuna casualità; i tempi si sommano in `_PhysicsProcess`; nessun `Random`.
- Iscrizioni agli eventi in `_EnterTree`/`_ExitTree`; nessun `Dispose`/`using` su risorse condivise.
- Test: `LevelKitRoofTests`, `LevelAttemptContractTests`, `CheckpointsTests` coprono regole pure e contratto.

## Osservazioni

- Non ho verificato a mano le allocazioni per passo fisico in `SlipEdge._PhysicsProcess` (lista `_inside`): controllo a vista, nessuna `new` nel ciclo; da riguardare nel playtest se serve.
- `LeaveTo` non c'è ancora in scenari dedicati: attesi nei passi successivi.

## Righe proposte per il Changelog

Nessuna.
