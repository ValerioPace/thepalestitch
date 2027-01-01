# Briefing M2.23 · passo 2 · qualita

| | |
|---|---|
| Branch | `sub/m2.23/qualita-2` |
| Passo dell'ordine | 2 · Misure del difetto 2 e immagini prima e dopo |
| Prima | `cbfe12f` |
| Dopo | `4d5725c` |

## Le assi al primo piano, 30 semi appaiati

| Percorso | Prima | Dopo |
|---|---|---|
| Strada, riferimento | 29/30 | 29/30 |
| Casa, riferimento | 30/30, 21,5 s | 30/30, 21,5 s |
| Trappola, riferimento | 30/30, 26,7 s | 30/30, 26,7 s |
| Trappola, chi resta nello studio | 0/30 | 0/30 |
| Trappola, chi si fa vedere | 0/30 | 0/30 |
| Serva: riferimento, svegliata | 0/30 | 0/30 |
| Serva: chi cammina al centro, svegliata | 30/30 | 30/30 |

Le due misure sono **identiche in ogni riga**, cause comprese. Che le assi ci siano lo prova `first_floor_is_boards`.

**Che cosa non dice questa misura.** Nel banco nessun giocatore *corre* in casa: il «chi corre ≤ 10 %» di A2 non è misurato. Quello che più gli somiglia è chi cammina al centro della cucina: sveglia la serva sempre, ma arriva lo stesso alla trappola 30 volte su 30.

## Immagini

A sinistra prima, a destra dopo; ogni metà è il fotogramma intero a 1280 × 720.

**Difetti 1, 2 e 5.** Spariscono i due `!` di chi sta su un altro piano, *Selciato* diventa *Assi*, lo studio si vede.
![](../img/1-segno.jpg)

**Difetto 3.** Frecce piantate: ora si vede l'asta. Dopo 6 s svaniscono.
![](../img/3-freccia.jpg)

**Difetto 4.** L'azione non sta più sui fili. I valori dell'HUD li mette lo scenario: per questo postura e superficie mostrano la chiave e non il testo.
![](../img/4-azione.jpg)

**Difetto 6.** Secondo rintocco: resta solo la nota in alto a destra.
![](../img/6-campana.jpg)

**Difetto 7.** Il puntatore non entra nei fotogrammi registrati dal motore: nessuna immagine possibile. Lo prova `pointer_is_hidden_in_play`; sul PC va guardato.
