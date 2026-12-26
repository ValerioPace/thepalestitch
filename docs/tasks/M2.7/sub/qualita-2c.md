# Briefing — qualita, passo 2c (M2.7)

Correzione del banco in `dev/ScenarioContext.cs`, approvata dal committente fuori dal §4 dell'ordine. Base: `1d159e5`.

## Che cosa ho fatto
- Aggiunto `ScenarioContext.SettleRouter()` (privato): attende `SceneRouter.Instance.Busy == false` a passi di fisica. Chiamato all'inizio di `Load` e di `LoadAtSection`, prima di `Checkpoints.Clear/Reach` e di `RequestedSection`; non in `LoadScene`, perché i tetti caricati durante l'attesa consumerebbero la richiesta di sezione.
- Perché: l'abbaino esce con `LevelAttempt.LeaveTo` (dissolvenza 0,7 s nel router, autoload). Il banco caricava il seme dopo con `ChangeScene` diretta; a fine dissolvenza il router caricava i tetti e liberava la scena del banco: `ObjectDisposedException` in `TrapBot.Result`.
- Scelta: non ho riusato `SettleRouter` di `RoofScenarios.cs` (statico, privato, con tetto di 20 s e dipendente da `c.Frames`): `ScenarioContext` non può dipendere da uno scenario. Le due attese restano coerenti; se si preferisce, `RoofScenarios` può poi chiamare quella del contesto (non toccato qui).

## Numeri
- `playability_sections,trap_reference`: 5 scenari verdi, riferimento trappola 10/10, negligenti 0/10 e 0/10, 0 righe ERROR/WARNING. Durata 178 s.
- `verify.ps1 -Quick -Scenarios roofs_,dormer,save_`: GREEN, 727 test, 286 controlli, partite identiche, 0 ERROR/WARNING. Durata 2 min 56 s.

## Righe per il Changelog
- Corretto: gli scenari del banco aspettano la fine della transizione del router prima di caricare un livello (`ObjectDisposedException` nel banco della trappola dopo l'uscita dall'abbaino).

## Proposta per il PM
Mettere `trap_reference` nel controllo rapido dei passi che toccano uscite di livello o router: è lo scenario che esercita la transizione dopo l'uscita.

## Dubbi
Nessuno.
