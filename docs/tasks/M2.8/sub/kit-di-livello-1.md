# Briefing M2.8 · passo 1 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.8/kit-di-livello-1` |
| Base | `task/m2.8-la-serva` a `6636680` |
| Passo dell'ordine | 1 · Misura e giaciglio |
| Build e test | 0 avvisi · 801 test verdi |
| Controllo rapido | **QUICK GREEN**, 75 controlli, 2 min 10 s: partite di strada, cortile e casa identiche |

Lo stesso Team Leader ha scritto e verificato: nel cloud non ci sono subagenti.

## Che cosa ho fatto

La tabella del §2 torna nel motore, quindi si prosegue. Il giaciglio è un segnaposto nella scena di gioco e un pagliericcio in quella visiva, senza collisore: i percorsi delle guardie non cambiano.

| File | Modifica |
|---|---|
| `thepalestitch_prologue.tscn` | `House/MaidBed` a (19,3; 0; −11,2) |
| `prologue_visual.tscn` | `Pallet` in cucina, testa al segnaposto, piedi a nord verso il focolare |
| `dev/SleeperScenarios.cs`, `dev/Scenarios.cs` | Scenario `sleeper_bed_hears` |

## Misure, campana ferma, 16 abbinamenti

| Passo | Raggio | Distanza | Sentito |
|---|---|---|---|
| Cammino sui gradini consumati | 6,43–11,77 m | 6,36 m | 16/16 |
| Cammino ai piedi della scala | 5,02–9,20 m | 6,34 m | 11/16 |
| Cammino contro il muro | 2,81–5,15 m | 6,91 m | 0/16 |
| Furtivo sui gradini consumati | 2,14–3,92 m | 6,36 m | 0/16 |
| Cammino sulla lana | 1,81–3,31 m | 3,74 m | 0/16 |

Con `--negative` (letto 0,3 m più a nord) i gradini consumati passano a 0/16 e lo scenario fallisce.

**Differenza dall'ordine:** la riga del muro dava 7,10 m, a x 26,35. Il corpo non va oltre 26,15. L'esito è lo stesso.

**Passi sentiti in una salita al centro**, otto partenze a 0,18 m l'una dall'altra: 2 o 3 con undici abbinamenti, compreso quello predefinito. Con il becchino (ogni mestiere) e con Tagliaborse/frate da 1 a 2: in quei casi una sola salita può soltanto agitarla.

## Righe proposte per il Changelog

### Aggiunto
- Prologo: il giaciglio della serva in cucina, in linea con la porta, con lo scenario che ne misura l'udito per ogni mestiere e veste (M2.8, CR-003)

## Dubbi

A3 dice «la sveglia sempre»: con il becchino non è vero a ogni salita. Domanda inviata al PM.
