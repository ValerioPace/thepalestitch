# Briefing M2.14 · passi 3, 4 e 5 · gameplay-ia (con il banco di `qualita`)

| | |
|---|---|
| Branch | `sub/m2.14/gameplay-ia-3` |
| Base | `task/m2.14-frecce-e-inseguitori` a `e851aeb`, poi milestone a `9488c91` |
| Passo dell'ordine | 3 · Frecce e arcieri, 4 · Salute, barcollamento, HUD, 5 · Inseguitori |
| Build e test | 0 avvisi · 776 test verdi (cloud, Linux) |
| Verifica di `qualita` | QUICK GREEN — 776 test, 451 controlli, 3 min 39 s; partite di riferimento identiche; un avviso noto di Jolt tollerato |

I tre passi stanno in un branch solo: una freccia senza salute non si può provare, e le scelte sul tiro sono uscite dal banco, che ha bisogno anche degli inseguitori.

## Che cosa ho fatto

Quattro arcieri, uno per tetto, tirano dove il giocatore sarà; la prima freccia ferisce e fa barcollare, la seconda uccide; due lanterne escono dall'abbaino dopo 12 s; due guardie corrono in strada.

| File | Modifica |
|---|---|
| `shared/level_kit/arrows/` | `ArrowPool` (24 frecce fisse, segno a terra, scia), `ArcherPost`, `ArcherScoreDef`, `ArrowDef`, `IArrowTarget`, `arrow.tres`, rese |
| `shared/level_kit/pursuit/` | `RoofPursuit`, `LanternBearer`, `RouteRunner`, `WrittenRoute`, `PursuitDef`, `pursuit.tres` |
| `shared/player/` | `HealthDef`, `health.tres`, `Wound`, barcollamento, `StaggerScale` per mestiere |
| `Hud`, `GameEvents` | Seconda cucitura che si strappa, `HealthChanged` |
| `shared/core/difficulty/`, `DifficultyRules` | `ArrowReloadScale`, `ArrowDamageScale`, `PursuitDelayScale` |
| `rooftops.tscn`, `RooftopsLevel.cs`, `archer_*.tres` | Postazioni, spartiti, percorsi; morte e cattura finiscono il tentativo |
| `SlipEdge.cs` | `Covers`: gli inseguitori non salgono sulle tegole |
| `dev/ThreatScenarios.cs`, `dev/RoofFlightBench.cs` | Scenari e banco di G; gli scenari del solo percorso (M2.7) tengono la strada ferma |
| Guida §18.8, §22.8, §26.21, §29.2; Architettura §13.8 | Come funziona |

## Postazioni (decisione del PM, 26 dicembre)

Misura nel motore con `roofs_cover --sweep`: postazioni libere a nord delle case (Z −14…−18) e quelle in scena, voli di 0,8 · 1,0 · 1,2 s.

| Tetto | Valide | Scelta | Volo | Percorso battuto | Riparo, area entro 3 m dal percorso |
|---|---|---|---|---|---|
| G1 | 1 su 207 | strada est (11; 1,5) | 1,2 s | 69 % | argano 8,2 m² |
| G2 | 26 su 297 | nord (3; −18) | 1,2 s | 93 % | comignolo 3, 4,3 m² (i comignoli 1 e 2 sotto 1,5) |
| G3 | 53 su 198 | strada (−1; 2) | 0,8 s | 66 % | colmo crollato 6,0 m² |
| G4 | 3 su 138 | vicolo (−24; −25) | 0,8 s | 65 % | colombaia 5,4 m² |

La postazione (−16; 2) dell'ordine non serve più.

## Leve del tiro (decisione del PM), misurate a 10 semi per mestiere

«Corsa dritta» = corre, non usa ripari, ignora i segni, respira allo scoperto.

| Configurazione | Riferimento (Topo · Tagliaborse · Strangolatore · Avvelenatore) | Corsa dritta (stesso ordine) |
|---|---|---|
| Numeri dell'ordine | 100 · 98 · 100 · 98 % (50 semi) | arriva quasi sempre: le frecce non bastavano |
| (a) corda sulla via del tetto | 90 · 100 · 100 · 100 % | 0 · 0 · 0 · **100 %** |
| (a) + (b) prima freccia a 2 s | 90 · 100 · 100 · 100 % | 0 · 0 · 0 · **100 %** |
| **(a) + (b) + (c) ricarica 2,5 s — scelta** | 90 · 100 · 100 · 100 % | 0 · 0 · 0 · 0 % |
| (a) + (c), senza (b) | 100 · 100 · 100 · 100 % | 0 · 0 · 0 · 0 % |

(b) da sola non cambia l'esito: anche senza, a 10 semi, (a) + (c) basta. Ho tenuto la sequenza approvata. Con la prima freccia a 3 s, però, 3 ferite su 10 partite del Tagliaborse che corre dritto venivano da una freccia partita subito prima del salto, senza il tempo di vederla.

L'arciere trattiene la freccia finché il giocatore è in volo: senza, su G3 l'arrivo cadeva a circa 0,3 s dall'atterraggio.

## Banco a 50 semi, *normale*, configurazione scelta

| Partita | Topo di Tetto | Tagliaborse | Strangolatore | Avvelenatore |
|---|---|---|---|---|
| Riferimento | 48/50 (96 %) | 49/50 (98 %) | 49/50 (98 %) | 49/50 (98 %) |
| Corsa dritta senza ripari | 0/50 | 0/50 | 0/50 | 0/50 |
| Fermo allo scoperto | 0/50 | 0/50 | 0/50 | 0/50 |
| Corsa senza riprendere fiato | 0/50 | 0/50 | 0/50 | 0/50 |

- Riferimento: 25,9 s, 0,96 ferite in media, 0,1 cambi d'andatura per un segno a terra; sosta dietro tutti e quattro i ripari. Le partite perse finiscono con la cattura.
- **Prova di controllo:** la stessa corsa dritta senza arcieri arriva 4 volte su 4 con ogni mestiere. Sono le frecce a fermarla.
- «Senza riprendere fiato» cade al salto di 4 m o sull'asse: la ferma il fiato, non le frecce.
- Frecce inevitabili (partite meno di 0,25 s prima dello stacco, a segno in volo o entro 0,3 s dall'atterraggio): zero su 800 partite.

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `arrow.tres` | Colpo · imprecisione · corda · danno · barcollamento | 0,45 m · 0,15 m · 0,5 s · 60 · 0,5 s | Ordine §5 |
| `arrow.tres` | Prima freccia · ricarica | 2 s · 2,5 s (ordine: 3 · 3) | PM, leve (b) e (c) |
| `archer_*.tres` | Volo | 1,2 · 1,2 · 0,8 · 0,8 s | PM, postazioni |
| `pursuit.tres` | Attesa · corsa · ricerca · vista persa · presa | 12 s · 4 · 2 m/s · 1 s · 1,2 m | Ordine §5 |
| `pursuit.tres` | Distanza tra i due | 1,5 m | **Mia**: l'ordine non la dice |
| `difficulty_novice.tres` | Ricarica · danno · attesa | × 1,4 · × 0,667 · × 1,333 | Ordine §5 e PM (1 s in più) |
| `rooftops.tscn` | Frecce nell'insieme | 24 | **Mia** |
| `rooftops.tscn` | Guardie in strada | 2, a 4 m/s | **Mia**: velocità degli inseguitori |

## Righe proposte per il Changelog

### Aggiunto
- Tetti: arcieri della ronda, frecce con scia e segno a terra, salute che si strappa, barcollamento (M2.14, CR-064, CR-063).
- Tetti: due inseguitori con la lanterna, che rallentano se ti perdono e ti vengono incontro se ti vedono; guardie che corrono in strada (M2.14, CR-064).
- Frecce riusate da un insieme fisso, zero memoria per passo (CR-059).

## Dubbi, scelte lasciate aperte, rischi

- **Comandi ridotti** durante il barcollamento: ho tolto solo la corsa. L'ordine non dice quali.
- **In ombra** guarda solo la luce sul petto, non costume o andatura; la soglia è quella delle guardie (0,30).
- Il percorso degli inseguitori finisce all'asse di G4: oggi G5 chiude il livello. In M2.15 va allungato.
- Nessun suono per corda, freccia e grida: la scena dei tetti non ha un `SoundBoard`.
- `ArrowWatch` e il banco conoscono il tempo di volo: una persona lo impara, non lo sa la prima volta.
