# Briefing M2.16 · passo 1 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.16/kit-di-livello-1` |
| Base | `task/m2.16-il-canale` a `313dcad` |
| Passo dell'ordine | 1 · Pianta, con la **revisione 1** (D-62: la diga al posto della paratoia, niente segni incisi) |
| Build e test | 0 avvisi · 802 test verdi (cloud, Linux) |
| Verifica di `qualita` | QUICK GREEN: 194 controlli, 2 min; partite di riferimento identiche. Stessa sessione, nessuna revisione indipendente |

## Che cosa ho fatto

Il chiusino non chiude più il gioco: si scende nel Canale, si cammina fino alla diga, la si apre con la serratura provvisoria, fine. Nessun rischio ancora.

| File | Modifica |
|---|---|
| `canal.tscn`, `canal_visual.tscn` | Scena nuova: 83 muri, 9 grate sul canale e 8 nei rami, acqua, marciapiedi, diga, marcatori |
| `CanalLevel.cs` | Sezioni `canal`, `basin`, `sluice`; diga; fine provvisoria |
| `RooftopsLevel.cs` | Il chiusino chiama `LeaveTo` verso il Canale; il vecchio finale è tolto |
| `SurfaceZone` | Superficie `Water`, ×1,5 |
| `CanalScenarios.cs` | Cinque scenari; `market_drain` e `save_cleared_at_end` seguono il nuovo finale |

![Bivio dell'Infermeria, quattro rotazioni](../immagini/bivio-infermeria.jpg)

![La diga, quattro rotazioni](../immagini/la-diga.jpg)

## Numeri introdotti o cambiati

| Risorsa | Campo | Valore | Origine |
|---|---|---|---|
| `SurfaceZone` | `Water` | ×1,5 | Ordine §2 |
| `canal.tscn` | Larghezza dei rami | 1,6 m | Mia: l'ordine non la dice |
| `canal.tscn` | Distanza tra le grate del canale | 5–8 m, in media 6,6 | Mia: una per nodo e una tra due nodi; con 8–10 m un nodo o un tratto restava al buio |
| `canal.tscn` | Lavoro sulla diga | 4 s fissi | Mia: provvisorio fino a M2.19 |
| `canal.tscn` | Scarichi | 4,9 m l'uno dall'altro | Revisione 1: 4–5 m |

## Test e scenari

- `canal_is_closed`: 350 m² percorribili; ogni ramo si raggiunge e se ne torna; con la vasca chiusa la diga non si raggiunge; 112 spinte contro i muri, nessuna esce.
- `canal_man_is_seen` (A2): 18 luoghi, 4 rotazioni, 5 posti, 3 altezze: mai coperto. Guardato anche nelle immagini del gioco vero.
- `canal_water`, `canal_dam`, `canal_resume` (ripartenza 0,77 s simulati).
- Con `--negative` ogni scenario fallisce.

## Righe proposte per il Changelog

### Aggiunto
- Il Canale dell'Abbazia: dal chiusino del mercato alla diga, con tre punti di controllo (M2.16, CR-065).
- Superficie «Acqua», ×1,5.

### Modificato
- Il chiusino porta al Canale invece di chiudere il graybox.

## Dubbi, scelte lasciate aperte, rischi

- Dalla scena dei tetti non passano né ferite né fiato: nel Canale si arriva interi, come già dall'abbaino ai tetti.
- Il collider della diga la rende un muro alto 2,2 m; ciò che sta dietro non si raggiunge ancora.
- Un controllo di `save_ignored_when_invalid` è fallito una volta su quattro. Sospetto, non provato: i worktree della stessa macchina scrivono nella stessa cartella `user://saves-scenarios/`. Con una cartella dati separata (`XDG_DATA_HOME`) è verde.
