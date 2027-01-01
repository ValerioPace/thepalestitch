# Rapporto M2.23 · I difetti visti nel video

| | |
|---|---|
| Stato | **In verifica** |
| Ordine | [ORDINE.md](ORDINE.md), dal video del committente |
| Branch del rapporto | `sub/m2.23/team-leader` |
| Base | `task/m2.23-difetti-dal-video` a `cbfe12f`, riallineato con M2.22 (`c4d0c60`) |
| Data | 31 dicembre 2026, cloud, Linux, con due interruzioni della sessione |
| Esito del verify | **VERIFY: GREEN** su Linux, `58f54af`, copia pulita: 956 test, 1693 controlli, 36 min 30 s a macchina condivisa. Dopo, solo documenti. `verify.ps1` su Windows non eseguito |

## 1. In breve

I sette difetti sono corretti. Le partite registrate restano identiche: non c'è niente da rigenerare. Nessuna decisione blocca la chiusura.

## 2. Branch uniti, nell'ordine

| # | Branch | Briefing | Controllo rapido | Merge |
|---|---|---|---|---|
| 1 | `sub/m2.23/kit-di-livello-1` | [1](sub/kit-di-livello-1.md) | GREEN, 921 test, 152 controlli | `c80bd02` |
| 1b | `sub/m2.23/kit-di-livello-1b` | [1b](sub/kit-di-livello-1.md#passo-1b) | GREEN, 87 controlli | `347fe53` |
| 2 | `sub/m2.23/qualita-2` | [2](sub/qualita-2.md) | solo documenti e immagini | `58f54af` |

**Verifica indipendente:** non c'è stata. Una sola sessione ha scritto correzioni, scenari e misure.

## 3. Criteri di accettazione

| # | Criterio | Esito | Prova |
|---|---|---|---|
| A1 | `verify` verde; strada e cortile identici | **Verificato** su Linux | verify completo; anche casa e trappola sono identiche |
| A2 | Riferimento della casa ≥ 80 % | **Verificato** | 30/30 prima e dopo |
| A2 | Chi corre in casa ≤ 10 % | **Non misurato** | nel banco nessuno corre in casa. Chi cammina al centro sveglia la serva 30 volte su 30, ma arriva lo stesso alla trappola |
| A2 | Trappola secondo il suo banco | **Verificato** | riferimento 30/30, negligenti 0/30 e 0/30 |
| A3 | Nessun segno da un piano all'altro, quattro rotazioni | **Verificato** | `signs_stay_on_their_storey` |
| A4 | Nessun testo dell'HUD sovrapposto, tre misure e due lingue | **Verificato** | `hud_lines_do_not_overlap`; con la disposizione vecchia fallisce in tutti e sei i casi |

## 4. Deviazioni dall'ordine

- **Uno scenario che prima fallisce:** provato solo per il difetto 4. Per 1, 2, 3, 5 e 6 il «prima» lo mostrano le immagini.
- **Difetto 7, il puntatore:** nessuna immagine possibile, il motore non lo registra. C'è lo scenario; va guardato sul PC.
- **Il `!` della serva** si spegne 3 s dopo che la campana la sveglia, non dopo il testo del grido, che arriva a 7 s.

## 5. Domande e blocchi

- **La lama di luna** nello studio illumina l'occhio ma non il sensore. Per decisione del PM diventa luce vera in M2.24.
- **Chi corre in casa:** serve un giocatore che corre nel banco della casa? Lo propongo per M2.24, che quelle partite le cambia comunque.

## 6. Checklist di playtest

1. Studio, dopo la candela: niente `!` sospesi; mercante, porta e imposta si vedono.
2. Tetti: le frecce piantate si riconoscono e spariscono.
3. Mercato: «Forza il chiusino» sta sopra i fili.
4. Il suggerimento della campana compare una volta sola.
5. Il puntatore non si vede in gioco e torna in pausa.

## 7. Tempi

Una sola sessione ha tenuto tutti i ruoli e la macchina era condivisa: tempi e token per ruolo non sono separabili. Banchi: 30 semi prima (`cbfe12f`) e dopo (`4d5725c`), grado normale.
