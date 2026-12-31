# Briefing M2.19 · passo 1 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.19/kit-di-livello-1` |
| Base | `task/m2.19-la-diga` a `41910af` |
| Passo dell'ordine | 1 · Regole pure, `GrooveLock`, `TensionLine`, test |
| Build e test | 0 avvisi · 960 test verdi |

## Che cosa ho fatto

Saracinesca, corda e diga come componenti, con resa e suoni, in una scena di prova (`dev/scenes/DamYard.tscn`, si gioca con F6).

| Fuori | Vicino |
|---|---|
| ![](../img/1-fuori.jpg) | ![](../img/2-vicino.jpg) |
| **Dentro** | **Colpo in arrivo** |
| ![](../img/3-dentro.jpg) | ![](../img/4-colpo-in-arrivo.jpg) |

| File | Modifica |
|---|---|
| `shared/level_kit/rules/GrooveRules.cs`, `TensionRules.cs` | Regole pure, anche dei danni della diga |
| `shared/level_kit/dam/` | `HandWork` (ciò che i due lavori hanno in comune), `GrooveLock`, `TensionLine`, `Dam`, resa, numeri |
| `shared/audio/DamSounds.cs`, `dam_bank.tres`, tre generatori in `SoundSynth` | Undici suoni sintetizzati |
| `trade_traits` | Quattro tabelle nuove, in fondo |
| `dev/DamYard`, `DamScenarios`, `DamBench` | Prova, scenari, banco |

`LockInteraction`, `PlayerController`, `SoundBoard` e i file del Canale non sono toccati.

## Numeri

Tutti quelli dell'ordine, invariati. Quelli che l'ordine non dava, scelti io: il ferro gira a 28 gradi al secondo al tocco e 95 tenendo, in 0,6 s; dove morde rallenta del 45 %; due incanalature di seguito distano almeno 40°; la spinta lasciata a metà torna indietro in circa 1 s; il colpo di pressione sposta il ferro di 24°; le tavole si calmano in 1,3 s circa; tra corda e acqua passano 1,2 s.

## Righe proposte per il Changelog

### Aggiunto
- La diga (CR-065, D-62), per ora in una scena di prova: saracinesche da scassinare a mano in prima persona e una corda da allentare poco alla volta.

## Dubbi, scelte lasciate aperte, rischi

- **Il colpo di pressione** fa perdere la spinta e sposta il ferro, ma l'incanalatura resta dov'era: ritrovarla costa qualche secondo, non da capo.
- **La corda persa con tutti gli scarichi aperti** costa 25 di salute e si passa: per l'ordine è giusto, ma vuol dire che sbagliare la corda dopo aver fatto tutto pesa poco.
- **Tempo limite**: nel banco uso 60 s, provvisori. Quello vero sono gli inseguitori del passo 2.
- **Suoni mai ascoltati**: nel cloud verifico che partano, non come suonano.
- **Da che parte sta l'acqua.** Il Canale scende verso il fiume e il ladro cammina con la corrente: una diga davanti a lui terrebbe l'acqua dalla sua parte, non dietro le tavole. Per il passo 2 serve una ragione, per esempio un ramo laterale che si getta oltre la diga.

## Aggiunta del 31 dicembre 2026: il banco a 50 semi

Il banco completo **non conferma** i numeri parziali: 11 criteri passati, 5 no. Limite 60 s, provvisorio.

| | Tagliaborse | Strangolatore | Avvelenatore | Topo di Tetto |
|---|---|---|---|---|
| Attento, media (35–55 s) | **30,7 no** | **32,4 no** | **30,6 no** | **33,9 no** |
| Attento entro 60 s (≥ 90 %) | 100 % | 98 % | 98 % | 98 % |
| Impreciso (55–80 %) | **84 % no** | 60 % | 76 % | 78 % |
| Tiene premuto e basta (≤ 5 %) | 0/20 | 0/20 | 0/20 | 0/20 |

**Da dove veniva 38,1 s.** Non dai semi. Ho rifatto gli stessi 20 semi con lo Strangolatore:

| Numeri | Attento | Impreciso entro 60 s |
|---|---|---|
| Quelli consegnati | 31,2 s | 14/20 |
| `PushSeconds` 1,5 | 34,2 s | 15/20 |
| `PushSeconds` 1,5 e grimaldello lento (22 e 70 °/s) | 40,6 s | 16/20 |

Con i numeri consegnati 38,1 non esce. È un valore da prove di taratura, quando numeri e giocatore del banco cambiavano ancora: la combinazione esatta non l'ho conservata, quindi non posso indicarla. L'errore è stato riportarlo come misura del passo. Vale la tabella a 50 semi.

La ritaratura si fa al passo 2, con l'acqua dalla parte del ladro, giudicando sull'arrivo degli inseguitori (decisione del PM). La terza riga qui sopra è un buon punto di partenza.
