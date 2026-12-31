# Briefing M2.20 · passo 3b · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.20/gameplay-ia-3b` |
| Base | `task/m2.20-bastone-ratti-spada` a `24a7707` |
| Passo | 3b · Due colpi ben assestati (D-63) |
| Build e test | 0 avvisi · 866 test verdi |
| Verifica di `qualita` | controllo rapido su una copia pulita del commit: esito nel rapporto |

## Che cosa ho fatto

Chi è colpito sa se era scoperto: dopo un suo fendente a vuoto, o se il colpo arriva da oltre 100° da dove guarda. Allora il colpo pesa 1,5 per lo Strangolatore e 1 per gli altri; ogni altro colpo pesa 1 per tutti, su una soglia di 3. La regola è una sola (`MeleeRules.Open`, `Weight`), con test.

## Numeri

| Risorsa | Campo | Prima | Ora |
|---|---|---|---|
| `trade_traits` | `ManBlowWeight`, Strangolatore | 1,5 | 1 |
| `trade_traits` | `OpenBlowWeight` | — | 1,5 Strangolatore, 1 gli altri |
| `swordsman.tres` | `OpenBeyondDegrees` | — | 100 |

## Misure, Strangolatore

| | Prima (60 semi) | Ora (100 semi) | Tetto |
|---|---|---|---|
| Una guardia, attento | 100 % | 87 % | ≥ 70 % |
| Una guardia, a caso | 38 % | 6 % | ≤ 15 % |
| Due guardie, attento | 63 % | 12 % | ≤ 40 % (D-63) |
| Tre guardie, attento | 0 % | 0 % | ≤ 10 % (D-63) |

## Righe proposte per il Changelog

### Aggiunto
- Lo Strangolatore abbatte una guardia con due colpi ben assestati (D-63): dopo un fendente a vuoto, o alle spalle.

## Dubbi, scelte lasciate aperte, rischi

- Con il fendente che ha **colpito** il giocatore, la guardia non è scoperta: serve averlo evitato.
- Se lascia passare 4 s la guardia recupera 1, quindi due colpi buoni lontani nel tempo non bastano.
- Nessun segno a schermo dice che il colpo era ben assestato: lo si capisce dalla caduta.
