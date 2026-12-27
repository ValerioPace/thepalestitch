# Briefing M2.15 · passo 2 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.15/kit-di-livello-2` |
| Base | `task/m2.15-grondaia-e-chiusino` a `77863e6` |
| Passo dell'ordine | 2 · Contratti |
| Build e test | 0 avvisi · 792 test verdi (cloud, Linux) |
| Verifica di `qualita` | QUICK GREEN con `market_falls_kill`; partite di riferimento identiche. Stessa sessione, nessuna revisione indipendente |

## Che cosa ho fatto

Due componenti del kit, non ancora nella scena: si vedono all'opera dal passo 3.

| File | Modifica |
|---|---|
| `PickupItem` | Oggetto da prendere tenendo premuta l'azione; lasciando si ricomincia; con tenuta 0 si prende al tocco e le gambe non si fermano |
| `SlideDescent` | Discesa lenta: senza grasso rifiuta, con il grasso porta il corpo oltre il bordo e giù fino a terra |
| `FallZone.Spared` | Chi scende dalla grondaia non è un caduto |
| `HoldRules`, `DescentRules` | Regole pure |

**Chiusino:** `LockInteraction` basta com'è (`WorkSeconds` 3; il lavoro fatto resta se si lascia).

`PlayerController` non è toccato (è di M2.18): `SlideDescent` sposta il corpo dopo il suo passo fisico, con priorità 1.

## Test e scenari

`LevelKitDescentTests`, 16 casi: tenuta, quota di lavoro, durata della discesa (4,67 s per 5 m a 1,07 m/s), scavalcamento e poi discesa uniforme.

## Righe proposte per il Changelog

### Aggiunto
- Kit di livello: `PickupItem` e `SlideDescent`; `FallZone` può risparmiare chi si cala (M2.15, CR-050).

## Dubbi, scelte lasciate aperte, rischi

- Il fiato si riprende durante la discesa come da fermi (+14 al secondo): non ho aggiunto regole.
