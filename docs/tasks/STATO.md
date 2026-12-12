# Stato della milestone e ordini di sincronizzazione

Questo file vive **solo sulla milestone** e lo scrivono solo il Project Manager e il committente. È il punto unico da cui ogni Team Leader, in ogni worktree, preleva lo stato della milestone, gli ordini di sincronizzazione e gli ordini di chiusura (principio del committente, 8 dicembre 2026: ognuno si occupa della sua corsia, conosce l'esistenza degli altri e lo stato della milestone).

Si legge sempre dalla milestone remota, mai dalla copia del proprio task, che può essere vecchia:

```bash
git fetch origin
git show origin/milestone/m1-fondamenta-modulari:docs/tasks/STATO.md
```

## 1. Milestone M1 · Fondamenta modulari

| Task | Corsia | Team Leader | Branch | Stato | Note |
|---|---|---|---|---|---|
| M1.1–M1.5 | — | — | uniti | Chiusi | 28 novembre 2026 |
| M1.6 | Gameplay | A | `task/m1.6-allerta-e-ronda-estesa` | **Chiuso**, unito nella milestone l'8 dicembre 2026 | Il branch resta come storia; non ci si scrive più |
| M1.7 | Gameplay | A | `task/m1.7-due-guardie-e-sentinella` | **In corso** (passo 1, fase A consegnata su `sub/m1.7/qualita-1`; fase B in turno dal 12 dicembre) | Ordine in `docs/tasks/M1.7/ORDINE.md`, revisione 2 compresa |
| M1.8 | Livelli e contenuti | B | `task/m1.8-kit-di-livello` | **In corso** (passi 1, 1b, 2–6 uniti e verificati da `qualita-6v`; passo 7 consegnato su `sub/m1.8/kit-di-livello-7`, in attesa della verifica di `qualita`; poi 8 e 9) | Ordine in `docs/tasks/M1.8/ORDINE.md`; revisioni in `docs/tasks/M1.8/REVISIONI.md` |
| M2.1 | Resa | C | nessuno (i branch creati per errore il 12 dicembre sono stati cancellati; si ricreano all'apertura di M2) | **Sospeso** fino alla chiusura di M1 ([ciclo di vita](../MILESTONES.md)) | Ordine approvato in `docs/tasks/M2.1/ORDINE.md`; parte quando M2 si apre |

Task aperti in parallelo, da guardare per i turni del PC: **M1.7, M1.8**. Una sola milestone di codice è aperta alla volta ([ciclo di vita](../MILESTONES.md)): M2 si apre quando M1 è chiusa o mergiabile, dopo la verifica congiunta di PM e committente. Pre-produzione di M2 (nessun branch, nessun lavoro dei Team Leader): [piano dei task](M2/PIANO.md) **approvato** il 12 dicembre 2026 (prima casa e trappola con A e B: M2.4, M2.6, M2.5; poi la resa con C: M2.1 → M2.2 → M2.3, insieme a M2.7 e M2.8); ordini M2.2 e M2.3 in bozza; revisione 2 di M2.1 proposta.

## 2. Ordini di sincronizzazione

Ogni ordine ha un numero, un destinatario e un modo di confermarlo. Il Team Leader li esegue **all'inizio di ogni passo** (e comunque prima di unire passi nel task), nell'ordine, e conferma nel rapporto, con l'hash del merge.

| # | Data | Per | Che cosa fare | Conferma |
|---|---|---|---|---|
| S-1 | 8 dic 2026, sera | Team Leader B (M1.8) | Unire la milestone nel task: `git merge --no-ff origin/milestone/m1-fondamenta-modulari`, poi push del task. Porta M1.6 chiuso (sblocca il passo 8), il nuovo `CLAUDE.md` §3, questo file, i turni e `docs/tasks/M1.8/REVISIONI.md`. Conflitto atteso al più in `dev/Scenarios.cs` (blocchi `// M1.x`): tenere entrambi i blocchi | **Eseguito** l'8 dicembre (`402b91d`) |
| S-2 | 8 dic 2026, sera | Team Leader A (M1.7) | Avviare M1.7 da `task/m1.7-due-guardie-e-sentinella`, che nasce già dalla milestone con M1.6 | Rapporto del passo 1 |
| S-4 | 12 dic 2026 | Team Leader C (M2.1) | **Annullato** lo stesso giorno: M2.1 non parte finché M1 non è chiusa. Non scrivere su `task/m2.1-lookdev-procedurale` | — |
| S-3 | 12 dic 2026 | Team Leader B (M1.8) | Riprendere da dove si è fermato: verifica indipendente del passo 6 da parte di `qualita`, poi passi 7, 8 (sbloccato: M1.6 è nella milestone), 9. Turni del PC con `docs/tasks/turni/m1.8.md`, non più `PC.md` | Rapporto del task |

Il comando `git merge --no-ff origin/milestone/…` in Bash non è ancora nella lista dei permessi di `.claude/settings.json`: Claude Code chiede conferma al committente. In PowerShell `git merge` è negato: si usa Bash.

## 3. Ordini di chiusura

Un task si chiude quando il PM lo unisce nella milestone; da quel momento il suo branch non riceve più commit e il Team Leader passa all'ordine successivo della sua corsia.

| Task | Chiuso il | Merge nella milestone |
|---|---|---|
| M1.6 | 8 dicembre 2026 | `7c12100` |

## 4. Turni del PC

Banchi a 50 semi, `verify` completi e scenari di carico non girano mai insieme. Ogni corsia tiene il suo registro **sul proprio task**, in `docs/tasks/turni/<task>.md` (`m1.7.md`, `m1.8.md`, `m2.1.md`), e ne fa il push. Prima di avviare un lavoro pesante il Team Leader:

1. `git fetch origin` e legge questo file dalla milestone per sapere quali task sono aperti;
2. legge l'ultima riga di ogni altro registro dal **task remoto** dell'altro: `git show origin/task/m1.7-due-guardie-e-sentinella:docs/tasks/turni/m1.7.md`;
3. se l'ultima riga dell'altro ha la fine vuota, aspetta e riprova; altrimenti aggiunge la propria riga (chi, cosa, inizio), la committa **direttamente sul proprio task** e ne fa il push;
4. a lavoro finito compila la fine, committa e fa il push.

`docs/tasks/PC.md` è superato da questi registri: non si scrive più. Resta sulla milestone senza modifiche, così il merge di M1.8 non va in conflitto, e il PM lo toglie alla chiusura di M1.8.

Lo scenario di carico di M1.7 richiede che gli altri registri restino chiusi per tutta la sua durata. Ogni registro tocca solo il proprio file: al merge nella milestone non ci sono conflitti.
