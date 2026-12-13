# Briefing M2.1 · passo 1 · team-leader

| | |
|---|---|
| Branch | `sub/m2.1/team-leader-1` |
| Base | `task/m2.1-lookdev-procedurale` (`b9870ae`) |
| Passo dell'ordine | 1 · Subagente `resa-grafica` e scena vuota di lookdev |
| Build e test | 0 avvisi; la scena si apre senza finestra senza righe `ERROR`/`WARNING` (300 frame) |
| Verifica di `qualita` | controllo rapido nel worktree `m2.1-qualita` (vedi rapporto) |

## Che cosa ho fatto

Creato il subagente `resa-grafica` dalla bozza del PM (§7 dell'ordine) e la scena `dev/scenes/LookdevAlley.tscn` in graybox: il vicolo, la luna del prologo, una torcia con `TorchFlicker` (valori della `TorchAlley` del prologo), una guardia con la lanterna in ronda, il muro `Cover` per la sagoma, una cassa, il giocatore con la luce `Presence` spenta (revisione 3) e la `CameraRig` del prologo. Ancora nessuna resa: arriva con i passi 2 e 4.

| File | Modifica |
|---|---|
| `.claude/agents/resa-grafica.md` | Nuovo: perimetro `shared/render/`, `*_visual.tscn`, `dev/scenes/Lookdev*`; R1–R8, Design n. 3, nessuna luce decorativa, nessun numero di gioco, costo di ogni effetto |
| `thepalestitch_project/dev/scenes/LookdevAlley.tscn` | Nuova scena di lookdev (graybox) |

## Numeri introdotti o cambiati

Nessun numero di gioco. Le luci ripetono i valori del prologo (luna 0,6; torcia 2,2, raggio 7, `Depth` 0,25).

## Test e scenari

Nessuno nuovo in questo passo (gli scenari della scena arrivano al passo 5).

## Righe proposte per il Changelog

### Aggiunto
- Subagente `resa-grafica` della corsia Resa e scena di lookdev `dev/scenes/LookdevAlley.tscn` (M2.1, CR-039).

## Dubbi, scelte lasciate aperte, rischi

Il passo 1 dell'ordine chiede una scena «vuota»: l'ho fatta già con il graybox del vicolo (geometria, luci di gioco, guardia, giocatore), così i passi 2 e 4 aggiungono solo la resa. Dichiarato come deviazione minore.
