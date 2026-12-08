# The Pale Stitch — Registro degli strumenti

| | |
|---|---|
| Versione del documento | 1.0 |
| Data | 28 novembre 2026 |
| Documenti collegati | [Roadmap](../ROADMAP.md) (guardrail G11) · [Architettura](ARCHITECTURE.md) · [Technical Guide](TECHNICAL_GUIDE.md) |

Ogni software usato per costruire, verificare o produrre il gioco è registrato qui, con il motivo per cui c'è. Un software che non compare in questo registro non fa parte del progetto.

## 1. La regola (guardrail G11)

> Ciò che si può fare con Godot si fa solo con Godot. Uno strumento in più si introduce solo se è **indispensabile** per un task preciso, preferibilmente **open source**, e documentato qui prima di usarlo.
> — committente, 28 novembre 2026

### 1.1 Scheda di adozione

Claude propone uno strumento nuovo compilando questa scheda nel registro (stato *Proposto*); il committente decide; solo allora lo strumento entra nel repository o nella pipeline.

| Campo | Domanda a cui risponde |
|---|---|
| Task | Quale voce del backlog non si può chiudere senza? |
| Perché non basta Godot | Che cosa è stato provato con Godot (o con il codice già presente) e perché non basta |
| Alternative | Almeno due, con licenza; l'open source è preferito, una licenza commerciale va motivata |
| Licenza e costi | Licenza, costi, vincoli sulla distribuzione del gioco |
| Integrazione | Dove si inserisce: editor, pipeline degli asset, verifica, CI; formati di scambio |
| Riproducibilità | Versione fissata; come lo installa una persona nuova; gira senza finestra in CI? |
| Uscita | Come lo si toglie se non serve più, senza perdere lavoro |
| Responsabile | Chi lo usa (committente, artista, Claude) |

### 1.2 Stati

*Proposto* → *Adottato* (decisione del committente, con data) → eventualmente *Dismesso* (con il motivo). Uno strumento *Rifiutato* resta nel registro con il motivo, perché non venga riproposto senza fatti nuovi.

## 2. Strumenti adottati

| Strumento | Versione | Licenza | Uso | Dal |
|---|---|---|---|---|
| Godot Engine, edizione .NET | 4.7.2 | MIT | Motore, editor, esecuzione senza finestra per scenari e banco | inizio progetto |
| .NET SDK | 10 (`global.json`) | MIT | Compilazione C#, test unitari | inizio progetto |
| git | — | GPL-2.0 | Versionamento | inizio progetto |
| Font IM Fell English | — | OFL | Tipografia dell'interfaccia | inizio progetto |

Il runner dei test, il banco di scenari, il banco di giocabilità, la mappa di raggiungibilità e il pannello F3 sono **codice del progetto** scritto in C# dentro Godot (ADR-011, ADR-012, ADR-017), non strumenti esterni.

## 3. Strumenti prevedibili

Valutazioni anticipate, per non arrivare impreparati. Nessuno è adottato: ciascuno richiede la sua scheda quando il task arriva.

| Bisogno | Quando | Candidato open source | Alternative | Note |
|---|---|---|---|---|
| Modellazione, rigging, animazione | M3 (CR-019, CR-033, CR-041…CR-045) | **Blender 5.2 LTS** (GPL; supportato fino a luglio 2028; i file prodotti non sono vincolati dalla licenza) | Maya, 3ds Max (commerciali) | Esportazione glTF 2.0; anche senza finestra (`blender -b -P`) per gli script di `asset-3d`. D-19; scheda all'avvio di M3 |
| Texture e pittura | M3 | **Krita** (GPL), Blender stesso | Substance Painter (commerciale) | Lo stile low-poly di D-19 riduce molto il bisogno di texture dipinte |
| Materiali procedurali, tratteggio, atlanti | M3 (CR-039, CR-044) | **Material Maker** (MIT, costruito con Godot) | Shader scritti a mano | Solo se lo shader a mano non basta |
| Asset di riempimento | M2–M3 | **Kenney, Quaternius, Poly Haven, ambientCG** (CC0) | — | Licenza verificata pacchetto per pacchetto, elenco in `art/CREDITS.md` |
| Animazioni di base | M3 (CR-045) | Librerie **CC0** | Mixamo (gratuito, proprietario, account Adobe) | D-25 |
| Camera a priorità | — | Codice C# del progetto | Phantom Camera (MIT, GDScript): non serve, G11 | D-27 |
| **Esclusi** per la regola sugli addebiti | — | — | Cascadeur (piani a pagamento), eseguibili di ArmorPaint, Git LFS (quote a pagamento) | Decisione del committente: nessuna possibilità di addebito |
| Audio: montaggio ed effetti | M2 (CR-007) | **Audacity** (GPL) o **ocenaudio** | Reaper (commerciale, economico) | Godot riproduce WAV/OGG; serve solo per preparare i file |
| Audio: musica | M2–M5 | **LMMS**, **Ardour** (GPL) | — | Dipende da chi compone (D-20) |
| Migliaia di partite automatiche | M1–M2 | **Nessuno strumento nuovo**: Godot senza finestra in più processi paralleli, con il banco attuale | — | Vedi §4.1 |
| Esplorazione automatica di exploit e scorciatoie | M2–M4, se il banco scritto non basta | **Godot RL Agents** (MIT) con Stable-Baselines3 (MIT, Python) | ML-Agents (solo Unity) | Vedi §4.2. Introdurrebbe Python nella verifica: va giustificato |
| CI | M5 (CR-011 parte 2) | **GitHub Actions** con l'immagine Godot headless | — | Il repository è già su GitHub |
| Agente beta-tester separato dallo sviluppo | Non prioritario; dopo CR-037 | Da valutare: agente decisionale basato su modelli contrastivi o JEPA, collegato con un protocollo di orchestrazione tipo A2A | Godot RL Agents (§4.2) | Vedi §5. Idea del committente, 28 novembre 2026 |

## 4. Valutazioni di fondo

### 4.1 Diecimila partite: basta Godot

Il banco di giocabilità gira già senza finestra e in tempo simulato: una partita del prologo dura circa 50 secondi di gioco e se ne eseguono parecchie al secondo reale. Per arrivare a 10.000 partite servono solo:

- **processi paralleli**: più istanze di Godot con intervalli di semi diversi, e un riassunto unico;
- **più verifiche per partita**: oggi si registra l'esito; si aggiungono controlli automatici sugli errori tipici, scritti in C#.

| Errore da cercare | Controllo deterministico in Godot |
|---|---|
| Attore incastrato | Posizione ferma per N secondi mentre vuole muoversi |
| Compenetrazione di poligoni | Interrogazioni di sovrapposizione della fisica (`IntersectShape`) a ogni passo, per attori e oggetti mobili |
| Attore fuori dalla mesh di navigazione o dal perimetro | Mappa di raggiungibilità (già presente) confrontata con le posizioni |
| Caduta nel vuoto | Quota sotto il pavimento |
| Stato dell'IA bloccato | Stesso stato oltre un tempo massimo (per esempio indagine infinita, come FIX-015) |
| Eccezioni ed errori del motore | Il log, come già fa `verify` |

Ogni partita che fallisce un controllo viene salvata con il suo seme e si riproduce identica (D-10). Questo copre la gran parte dei bug di collisione e di comportamento **senza alcun modello appreso**, ed è deterministico, quindi ogni bug trovato diventa un test.

### 4.2 Agenti appresi (rinforzo, JEPA, modelli contrastivi, LLM locali)

Sono strumenti potenti per problemi diversi da quelli di oggi, e vanno introdotti solo quando quel problema si presenta.

| Tecnologia | A che cosa servirebbe qui | Quando avrebbe senso | Oggi |
|---|---|---|---|
| **Apprendimento per rinforzo** (Godot RL Agents) | Un agente che *impara* a finire il livello e trova strategie che nessuno ha scritto: scorciatoie, exploit, punti ciechi della guardia | Quando i livelli saranno abbastanza grandi che il percorso di riferimento scritto a mano non basta più a coprire le strade possibili (M2–M4) | Non serve: il prologo ha poche strade e il banco scritto le copre |
| **Modelli predittivi a embedding congiunti (JEPA) e modelli contrastivi** | Riconoscere "situazioni" di gioco o confrontare stati visivi; in ricerca sono usati per modelli del mondo | Solo se servisse giudicare l'aspetto visivo (per esempio "la spalla illuminata si vede davvero a schermo?") su larga scala | Non serve: la percezione di gioco è calcolata, non visiva (ADR-004) |
| **LLM locali** (per esempio tramite Ollama) | Generare varianti di dialoghi o descrizioni, assistere il testing esplorativo descrivendo partite fallite | Con la sceneggiatura dei capitoli, se serve produrre molte varianti di testo | Non serve |
| **Architetture multi-agente e protocolli A2A** | Coordinare più agenti specializzati (uno che gioca, uno che analizza, uno che corregge) | Quando esisteranno almeno due agenti diversi da coordinare | Non serve: il coordinamento oggi è il `verify` |

Se uno di questi diventa indispensabile, Claude lo propone con la scheda del §1.1, partendo dal task che lo richiede.

## 5. Agente beta-tester (idea del committente, non prioritaria)

| | |
|---|---|
| Stato | *Idea registrata* (28 novembre 2026). Non prioritaria: si riprende dopo CR-037 |
| Obiettivo | Separare il **testing automatico delle partite** dallo **sviluppo**: un agente decisionale dedicato esplora percorsi e azioni possibili, segnala bug, compenetrazioni, incastri e fallimenti di gameplay; lo sviluppo (Claude) riceve rapporti e casi riproducibili invece di farsi carico dell'esplorazione |
| Architettura immaginata | Agente beta-tester con un modello decisionale proprio (modello contrastivo o JEPA; alcune varianti potrebbero essere a pagamento: da verificare al momento della scheda) che gioca il gioco senza finestra; protocollo di orchestrazione tipo **A2A** tra agente beta-tester e agente sviluppatore: richiesta di campagna di test, avanzamento, rapporto con semi e posizioni |
| Interfacce già pronte nel progetto | Esecuzione senza finestra; seme della partita (D-10); input simulato con i tasti veri; controlli d'integrità di CR-037; rapporti degli scenari |
| Prerequisiti | CR-037 (controlli d'integrità in Godot); un formato di rapporto stabile (JSON) e un comando per lanciare campagne di semi; livelli abbastanza grandi da rendere l'esplorazione scritta a mano insufficiente |
| Quando proporre la scheda | Con la milestone M2 o M4, se il banco scritto e CR-037 non bastano più a coprire le strade possibili |
