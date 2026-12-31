# Briefing M2.25 · passo 1 · kit-di-livello

| | |
|---|---|
| Branch | `sub/m2.25/kit-di-livello-1` |
| Base | `task/m2.25-tetti-e-mercato` a `19aa63e`, riallineato con la milestone (`166bd07`) |
| Passo dell'ordine | Parte 1 · Suoni, corpo, sguardi. Nessuna partita cambia |
| Build e test | 0 avvisi · 957 test verdi |
| Verifica | @VERIFICA@ |

## Che cosa ho fatto

**Suoni.** In `rooftops.tscn` mancava il nodo del suono: ora c'è, con una banca sua di 19 suoni generati e `RoofSounds`, che ascolta ciò che già succede. Piombo e tegole suonano diversi. L'arciere si sente tendere, la freccia partire, passare e piantarsi.

**Corpo.** Il manichino ha braccia e gambe, che si vedono solo in posa: slancio e braccia larghe nel salto, ginocchia all'atterraggio; sulle tegole ginocchia piegate, busto verso monte, braccia fuori in equilibrio, e tegole che rotolano giù.

**Guardie.** Finché lo vedono, corpo e lanterna disegnati sono girati verso di lui, anche se corrono altrove. La posa di chi cerca (lanterna alta, testa che gira) solo quando sono ferme davvero.

## Prove

| Che cosa | Esito |
|---|---|
| Audio registrato dal motore | Prima: silenzio assoluto (−∞ dB) per tutta la parte sui tetti. Ora: fra −34 e −23 dB nei secondi in cui succede qualcosa |
| Occhi sul ladro | 243 passi su 243 (scarto sotto 18°) |
| Posa di chi cerca mentre corrono | 0 passi su 179 |
| Sintesi della banca | 53 ms, come quella del prologo (54). Il tetto di S2 è 50: superato di poco da entrambe, in questo ambiente |
| Partite | @PARTITE@ |

## Immagini (intere, 1280 × 720)

| Cammina | Salta |
|---|---|
| ![](../img/1-cammina.jpg) | ![](../img/2-salta.jpg) |

| Scivola | Lo guardano |
|---|---|
| ![](../img/3-scivola.jpg) | ![](../img/4-lo-guardano.jpg) |

**A2, a occhio mio.** Le quattro sagome si distinguono, soprattutto per le mani chiare. Ma il ladro resta scuro su un tetto scuro: nei fotogrammi interi si vede che *fa qualcosa di diverso*, non sempre che cosa. In movimento dovrebbe aiutare. Lo giudica il playtest.

## Righe proposte per il Changelog

### Aggiunto
- CR-069: i suoni dei tetti e del mercato.
- CR-072 (parte 1): pose del corpo in salto e sulle tegole, tegole che rotolano, guardie che guardano il ladro.

### Corretto
- I puntini della sagoma non compaiono più sul corpo del ladro per colpa delle sue stesse vesti.

## Dubbi, scelte lasciate aperte, rischi

- **Nessuno ha ascoltato i suoni.** Ho misurato che ci sono, non che siano belli. Servono le cuffie del committente.
- **Da fermi il silenzio resta.** Suona solo ciò che succede. Un fondo di vento e città lo toglierebbe, ma l'ordine non lo elenca: lo propongo, non l'ho aggiunto.
- **La sagoma attraverso i muri** (`silhouette.gdshader`) cambia in tutto il gioco: chi sta a meno di 0,6 m dietro qualcosa di sottile può non mostrare il tratteggio. File non elencato nell'ordine; senza, le braccia riempivano il corpo di puntini.
- **La luce della lanterna non si gira** con la guardia: è quella che conta per il sensore, e girarla cambierebbe le partite. Fra lanterna disegnata e centro della luce ci può essere fino a circa un metro.
- **Gli arcieri** si girano come prima, solo quando tendono: ruotarli sposterebbe l'arco, quindi le frecce.
- **M2.19** usa ancora i numeri di generatore 8–10, ora presi dal Canale: li rinumero quando riallineo la diga.
