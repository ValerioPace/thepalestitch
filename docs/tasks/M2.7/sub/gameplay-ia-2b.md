# Briefing M2.7 · passo 2b · gameplay-ia

| | |
|---|---|
| Branch | `sub/m2.7/gameplay-ia-2b` · solo questo briefing, **nessuna correzione di codice** (causa fuori dal mio perimetro) |
| Base | `origin/task/m2.7-fuga-dai-tetti` a `1d159e5` |
| Passo dell'ordine | 2b · diagnosi dell'`ObjectDisposedException` del verify completo (`playability_sections`, `trap_reference`) |
| Build e test | 0 avvisi · 727 test verdi · nessun test cambiato |
| Esito | **Bloccato per perimetro**: la causa non è nel passo 2 né nel kit dei tetti, ma nel passo 4 (`levels/prologue/PrologueLevel.cs`) insieme al banco in `dev/`. Correzione proposta e provata in locale, non committata |

## Riproduzione

`--scenario=playability_sections,trap_reference` da soli, sulla punta `1d159e5`: entrambi RED con
`ObjectDisposedException … 'ThePaleStitch.Player.PlayerController'` al seme 8919, come nel verify completo. Non serve la sequenza intera.

Traccia (stampa temporanea in `ScenarioRunner`, tolta):

```
at Godot.Node3D.get_GlobalPosition()
at ThePaleStitch.Dev.Scenarios.TrapBot.Result(Int32 seed)        dev/SectionBench.cs:283
at ThePaleStitch.Dev.Scenarios.TrapReferenceRoute(...)            dev/SectionBench.cs:367
at ThePaleStitch.Dev.Scenarios.Play(...)                          dev/PlayabilityBench.cs:109
```

Stato al momento di `Result` (stampa temporanea, tolta):

```
[run] seed 1000
TMPRESULT out=True  over=True  phase=dormer             t=26,70 valid=True   (seme 1000: fuori dall'abbaino)
[run] seed 8919      <- il banco carica la trappola per il seme 8919
[run] seed 8919      <- il router carica i tetti, in ritardo, con lo stesso seme forzato
TMPRESULT out=False over=False phase=waiting in the study t=150,05 valid=False
```

## È nuovo? Bisezione

| Punta | `trap_reference` |
|---|---|
| `0f10d9e` (passi 1–3 uniti, salto e fatica compresi) | verde, anche `playability_sections` (5/5) |
| `72973f6` (passo 4, revisione 1.2) | verde |
| `eadb355` (passo 4, «dall'abbaino ai tetti») | **RED**, stessa eccezione |

Il difetto nasce in **`eadb355`** (kit-di-livello, passo 4). Il passo 2 è innocente; prima di M2.7 non esiste.

## Causa

`levels/prologue/PrologueLevel.cs`, `OnDormerUsed` (riga ~437 dopo `eadb355`): l'abbaino non mostra più il cartello finale con il timer figlio del livello (`After(7.0, GoHome)`, FIX-014, che moriva con il livello), ma chiama `LevelAttempt.LeaveTo(RooftopsLevel.ScenePath, "roofs", RoofsFade = 0.7)`, cioè `SceneRouter.GoTo` con una dissolvenza di 0,7 s. Il `SceneRouter` è un **autoload**: la transizione sopravvive al livello.

Il banco (`dev/SectionBench.cs`, `TrapBot.Leave`) aspetta 2 frame dopo l'abbaino e restituisce l'esito; `Play` passa al seme successivo e `ScenarioContext.LoadScene` (`dev/ScenarioContext.cs:76–90`) carica la trappola con `SceneRouter.ChangeScene` diretto, **fuori dalla coda del router**. Finita la dissolvenza, il router esegue la sua `ChangeScene` verso i tetti e libera la scena della trappola appena caricata (e consuma `RunSeed.Forced`: il secondo «seed 8919»). Il `TrapBot` del seme 8919 tiene ancora il `PlayerController` di quella scena: `Walk`/`WaitUntil` non trovano mai `Caught` (l'`Attempt` vecchio non è più nell'albero), il bot gira fino al limite di 150 s e `Result` legge `B.Player.GlobalPosition` su un oggetto liberato.

Non è un evento statico, un globale con oggetti di scena né una risorsa residente: è una **transizione del router in volo** mentre il banco carica una scena da sé. Nel gioco vero non c'è nessun altro caricamento in quei 0,7 s (comandi bloccati) e, se il giocatore lasciasse dal menu di pausa, la coda del router (FIX-008) farebbe tetti → menu senza eccezioni: il difetto è del banco, emerso dal nuovo uso di `LeaveTo`.

Il passo 5 lo sapeva per i suoi scenari: `dev/RoofScenarios.cs:208` ha `SettleRouter`, «a passage from the dormer must not replace a scene the scenario loads itself», ma solo per i tetti; i banchi della trappola (`SectionBench`) non lo usano.

## Correzione proposta (non committata: `dev/` è del perimetro di `qualita`)

Una guardia generale all'inizio di `ScenarioContext.Load` e `ScenarioContext.LoadAtSection` (`dev/ScenarioContext.cs`, righe 55 e 68): nessuno scenario carica una scena mentre il router è in transizione. Va messa **prima** di `Checkpoints.Clear/Reach` e di `LevelAttempt.RequestedSection`, non in `LoadScene`: alla prima prova l'avevo messa in `LoadScene` e la scena dei tetti, caricata dal router durante l'attesa, consumava la richiesta della sezione `trap` (`ERROR: LevelAttempt: no section 'trap'`, riferimento 5/10).

```diff
     public async Task Load(string path, int seed = DefaultSeed)
     {
+        while (Core.SceneRouter.Instance is { Busy: true })
+            await _host.ToSignal(Tree, SceneTree.SignalName.PhysicsFrame);
         Core.Checkpoints.Clear();
         await LoadScene(path, seed);
     }
 ...
     public async Task LoadAtSection(string path, string sectionId, int order, int seed = DefaultSeed)
     {
+        while (Core.SceneRouter.Instance is { Busy: true })
+            await _host.ToSignal(Tree, SceneTree.SignalName.PhysicsFrame);
         Core.Checkpoints.Clear();
```

Provata nel mio worktree su `1d159e5`, poi tolta:

- `--scenario=playability_sections,trap_reference`: 5 passati, 0 falliti, nessuna riga ERROR/WARNING; F `trap_reference` 10/10, `trap_careless_stays` 0/10, `trap_careless_in_sight` 0/10; `trap_reference` 100 % come il riferimento;
- `tools\verify.ps1 -Quick` (senza scenari aggiuntivi): QUICK GREEN, 727 test, partite di riferimento identiche (16/16), 2 min 12 s.

Non ho lanciato `-Quick -Scenarios playability_sections,trap_reference,roofs_,house` (oltre 5 minuti, turno del PC, e la correzione non è mia da committare): va fatto da chi la applica. L'allineamento ai 12 frame (CR-028) resta dopo l'attesa, quindi ogni partita dipende ancora solo dal seme.

Regola che impedisca il ripetersi: la guardia in `Load`/`LoadAtSection` copre tutti i banchi presenti e futuri (rende superfluo `SettleRouter` prima dei caricamenti). Un test unitario non può provarla (serve il motore); la prova sono `trap_reference` e `playability_sections` stessi, che oggi girano solo nel verify completo: proporrei di aggiungere `trap_reference` agli scenari del controllo rapido dei passi che toccano uscite di livello o il router.

## Righe proposte per il Changelog

### Corretto
- I banchi della trappola (`trap_reference`, `playability_sections`) non cadono più con `ObjectDisposedException` dopo un'uscita dall'abbaino: gli scenari aspettano la fine della transizione del `SceneRouter` prima di caricare una scena da sé, così il passaggio ai tetti non sostituisce la scena del seme successivo (M2.7, CR-050).

## Dubbi, scelte lasciate aperte, rischi

- **Chi corregge:** la riga va in `dev/ScenarioContext.cs` (perimetro `qualita`). In alternativa, più stretta, `TrapBot.Leave` in `dev/SectionBench.cs` potrebbe aspettare `SceneRouter.Busy == false` come `SettleRouter`. Non ho toccato né `dev/` né `levels/`, come da ordine del passo.
- **Nel gioco**: nessun difetto osservato; se si volesse anche una difesa nel router (una `ChangeScene` diretta che annulla una transizione in volo), sarebbe una scelta di architettura di `shared/core/SceneRouter.cs`, da decidere.
