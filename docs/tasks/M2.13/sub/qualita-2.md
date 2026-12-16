# Briefing M2.13 · passo 2 · qualita

| | |
|---|---|
| Branch | `sub/m2.13/qualita-2` |
| Base | `sub/m2.13/resa-grafica-1` (`630fa57`) |
| Passo dell'ordine | 2 · `prologue_facades_cut` aggiornato, ombre invariate, partite identiche, `--negative` rosso |
| Build e test | 0 avvisi · 576 test verdi |
| Verifica | Controllo rapido di `resa-grafica-1` su `630fa57`: QUICK GREEN (576 test, 53 controlli, partite identiche, 2 min 15 s). Controllo rapido di questo passo: vedi rapporto. Eseguita dal Team Leader in un worktree separato (`m2.13-qualita`), sessione senza strumento Agent |

## Che cosa ho fatto

`prologue_facades_cut` misura il pavimento nascosto in tre case ricostruite dalla stessa scena (muri interi, facciate a 1 m di M2.11, zoccoli di M2.13) e controlla A2: zoccolo 0,3 m, 4 + 9 muri interni tagliati in ogni stanza e dopo il quarto di giro, perimetrali sul fondo interi, porte che seguono il loro muro con lo zoccolo figlio della porta, casa intera in strada. Per le stanze sopra il 20 % la nota nomina le mesh che nascondono di più.

| File | Modifica |
|---|---|
| `dev/RevealScenarios.cs` | `FloorCovered` con `CoverMode` (`Drawn`, `Whole`, `FacadesAtOneMetre`) al posto del «what-if» a 1 m; controlli nuovi di `prologue_facades_cut` |

## Numeri introdotti o cambiati

Nessun numero di gioco. Soglia indicativa del 20 % solo nella nota.

## Test e scenari

Pavimento nascosto alla camera (imbardata 45°, beccheggio −35°, griglia di 25 cm):

| Stanza | Muri interi | M2.11 (facciate a 1 m) | M2.13 (zoccoli 0,3 m) | Chi nasconde di più dopo |
|---|---|---|---|---|
| cucina | 97 % | 92 % | **19 %** | — |
| fondaco | 79 % | 63 % | **56 %** | rampa della scala 21 %, muro del cortile est (fuori casa) 15 %, balle 9 % |
| camera | 100 % | 96 % | **32 %** | scaffale dello studio 13 %, letto 7 %, zoccolo 2 % |
| studio | 96 % | 93 % | **31 %** | scrittoio 10 %, sedia 7 %, zoccolo 3 % |
| corridoio | 99 % | 70 % | **5 %** | — |
| media | 94 % | 83 % | **28,5 %** | |

I valori di M2.11 ricostruiti coincidono con il rapporto M2.11 §4. Sopra il 20 % restano fondaco, camera e studio, per arredi alti e per la rampa (non per i muri): ammesso dall'ordine. `--negative`: rosso (le stanze non sono tagliate e il pavimento resta nascosto al 100 %). Ombre e sensore: `prologue_house_reveal` verde (sensore uguale in tre punti con il tetto al suo posto e tolto, scarto 0,000; 125/125 copie solo ombra).

## Righe proposte per il Changelog

### Modificato
- `prologue_facades_cut` misura il pavimento nascosto per stanza con i muri interi, con le facciate a 1 m e con gli zoccoli, e controlla muri interni, porte e zoccolo di 0,3 m (CR-001, M2.13).

## Dubbi, scelte lasciate aperte, rischi

- Il muro del cortile `YardWallEast` (3,5 m, fuori dalla casa) nasconde il 15 % del fondaco: fuori dal perimetro dell'ordine.
