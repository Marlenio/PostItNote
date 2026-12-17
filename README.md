# Post-it per desktop (v1.16.6)

Piccola applicazione Windows: icona a forma di post-it nella tray bar;
con un **doppio clic sull'icona** appare un post-it sul desktop.

## Funzionalità attuali
- Icona nella tray bar disegnata a runtime (quadratino giallo con angolo piegato).
- Doppio clic sinistro sull'icona → nuovo post-it (260×260 px), posizionato
  AL CENTRO dello schermo (su PC con piu' monitor, quello dove c'e' il
  puntatore) e messo davanti a tutte le altre finestre aperte in quel momento
  (poi si puo' ancora coprire, non resta inchiodato in primo piano).
- Post-it senza bordi: si trascina dalla striscia superiore (quella del
  titolo) o dal bordo esterno; si ridimensiona dal bordo destro, dal bordo
  inferiore o dall'angolo in basso a destra (dimensione minima 140x44).
  Trascinando, il post-it si aggancia ai bordi dello schermo e ai lati degli
  altri post-it (opzione "Finestre magnetiche" nel menu tray).
- Pergamena sulla striscia (in alto a sinistra): un clic **arrotola** il post-it
  (resta visibile solo la striscia del titolo) e l'icona passa da pergamena
  aperta a pergamena arrotolata; un secondo clic lo **riapre** alle dimensioni
  originali e l'icona torna aperta (vedi Novita' v1.16.4).
- Area di scrittura: la barra di scorrimento verticale compare da sola quando il
  testo non entra, e sparisce quando il testo torna a entrare (vedi Novita' v1.5).
- Menu tray: "Nuovo post-it", "Proprieta" (impostazioni per le NUOVE finestre),
  "Finestre magnetiche (aggancio ai bordi)", "Mostra i post-it su tutti i
  desktop" (resta grigia se sul PC c'e' un solo desktop virtuale),
  "Registro di debug" (accende/spegne la diagnostica scritta in debug.log),
  "Note cancellate (storico: N)", **"Informazioni (versione 1.16.6)"** (numero di
  release, cartella dei dati e conteggi: vedi Novita' v1.6), "Esci". La punta
  dell'icona riporta il numero di versione ("Post-it v1.16.6 - doppio clic per un
  nuovo biglietto").
- Finestra Proprieta (dalla tray): colore pastello (giallo, verde, celeste, viola)
  scelto cliccando il pallino **o il riquadro colorato accanto**,
  trasparenza a cursore, nome/dimensione del carattere, grassetto/corsivo,
  anteprima live, checkbox "Mantieni la trasparenza al riavvio" (vedi Novita'
  v1.16.3) e checkbox "Esegui automaticamente all'avvio di Windows".
- Tasto destro su un post-it → menu con "Proprieta..." (impostazioni di quel
  biglietto, titolo compreso - il titolo appare disegnato nella striscia
  superiore, centrato, con la checkbox "Grassetto" nelle Proprieta'),
  "Adatta altezza automaticamente" (spuntata: la finestra segue il testo, e se
  il testo e' piu' alto dello schermo appare la barra verticale) e
  "Adatta altezza al testo" (scatto singolo), "Sempre in primo piano"
   (spuntato: il biglietto non viene coperto da nessuna finestra) e
   "Chiudi post-it".
- Tasto destro SUL TESTO SELEZIONATO (il clic deve cadere sopra la selezione) →
  menu con i comandi del caso: "Taglia", "Copia", "Incolla" (grigio se negli
  appunti non c'e' testo), "Elimina" (cancella la selezione), "Seleziona tutto";
  sotto la solita formattazione della sola selezione: "Font" (tipo di carattere),
  "Misura" (dimensione), "Stile" (grassetto, corsivo, sottolineato), "Colore
  testo" e "Colore sfondo" (tabelle di colori + "Altri colori..."), "Inserisci
  URL" (trasforma la selezione in un link a un indirizzo web, mail o file).
- Sul testo linkato il cursore del mouse diventa una "manina"; il link si
  apre con CTRL+clic (un clic normale serve ancora a posizionarsi per
  modificare il testo).
- Note persistenti: ogni modifica (testo, formattazione, spostamento,
  ridimensionamento, chiusura nota, uscita, logoff/spegnimento) salva in
  %APPDATA%\PostItNote\notes.xml; al riavvio dell'app o del PC le note
  ricompaiono dove erano (testo con formati e link, posizione, dimensione,
  colore, trasparenza, carattere, titolo, "sempre in primo piano").
- Backup automatico: ogni DUE minuti notes.xml viene copiato in tre file nella
  stessa cartella (%APPDATA%\PostItNote), che scivolano come una pila (LIFO):
  `notes_1_bck.xml` e' l'ultimo creato (il piu' recente), `notes_2_bck.xml` la
  copia di 2 minuti fa, `notes_3_bck.xml` quella di 4 minuti fa (la piu'
  vecchia). Ad ogni giro la 3 si elimina, la 2 diventa 3, la 1 diventa 2 e la
  nuova copia prende il numero 1. All'avvio, se la copia 1 non esiste, viene
  creata subito con il file appena letto.
- Appena nasce un post-it, `notes.xml` e `notes_1_bck.xml` vengono riscritti
  ALL'ISTANTE, senza aspettare il salvataggio periodico: la copia piu' recente
  contiene sempre l'ultimo biglietto, anche se il PC si spegne di colpo. Se la
  copia 1 ha meno di due minuti viene aggiornata senza far scorrere le altre:
  creando tre biglietti di seguito non si buttano via le copie vecchie e la
  distanza fra le copie resta di due minuti.
- `notes.xml` non viene mai scritto "sul posto": prima si scrive `notes.xml.tmp`,
  si forza il contenuto sul disco e solo allora il file nuovo sostituisce il
  vecchio in un colpo solo. Se il PC si spegne di colpo mentre salva, il file che
  c'era resta leggibile e non restano file `.tmp` in mezzo.
- Archivio giornaliero: una volta al giorno (alla prima scrittura utile) viene messa
  da parte una copia di `notes.xml` col nome `notes_giorno-AAAAMMGG.xml`; se ne
  conservano le ultime 14, le piu' vecchie si eliminano da sole. Serve per guardare
  indietro di giorni, non solo di minuti, ed e' l'ultima spiaggia quando `notes.xml`
  e le tre copie di backup non si leggono.
- Storico delle note cancellate: chiudendo un biglietto (la X della finestra o
  "Chiudi post-it") il suo contenuto passa in `notes_cestino.xml` e non sparisce.
  Dal menu tray **"Note cancellate (storico: N)"** si apre l'elenco (data di
  cancellazione, titolo, contenuto): da li' la nota si puo' riaprire, togliere
  dallo storico, oppure **eliminare tutto lo storico in un colpo** (con conferma).
  Il numero nel menu e nella finestra e' sempre quello dell'elenco, aggiornato al
  volo (vedi Novita' v1.2). Si conservano al massimo 300 note cancellate e
  comunque non piu' vecchie di 60 giorni; le note vuote non vengono registrate.
- Avvio singolo: una seconda copia dell'exe non viene avviata
  (`PostItNote.exe --esci` chiede pero' all'istanza in esecuzione di
  chiudersi correttamente, salvando: comodo per gli aggiornamenti).

## Novita' v1.16.6 (14/12/2026) - la pergamena diventa un'immagine vera: due icone a colori incorporate

### Cosa c'e' di nuovo

L'icona della striscia non e' piu' un disegno fatto a mano con GDI+: ora sono
due **immagini a colori** vere, incorporate nell'exe come risorse. La pergamena
**srotolata** (i rocchetti di legno col nastro rosso) si vede quando il post-it e'
**aperto**; il **rotolo arrotolato** col nastro e il sigillo quando e' **chiuso**.
Il gesto resta lo stesso: un clic arrotola, un altro riapre.

Le immagini hanno il fondo trasparente e vengono adattate alla striscia
mantenendo le proporzioni, senza deformazioni. Se una risorsa non si caricasse,
tornerebbe il vecchio disegno a tratteggio: la striscia resta sempre leggibile.

### Misure prese (copia di prova con cartella dati isolata)

| Cosa si voleva verificare | Come | Risultato |
|---|---|---|
| Le due immagini si vedono bene e hanno il fondo trasparente | anteprima delle icone renderizzate come nella striscia, a zoom | pergamena aperta e rotolo chiusi nitidi, nessun alone |
| Il toggle arrotola/srotola cambia icona | copia di prova con `--stripshot` | le due strisce usano l'icona giusta |
| Le immagini sono davvero dentro l'exe | ispezione delle risorse del file compilato | `scroll_aperta.png` e `scroll_chiusa.png` presenti |

## Novita' v1.16.5 (14/12/2026) - la pergamena aperta, piu' leggera: aste sottili e foglio ondulato

### Cosa c'e' di nuovo

L'icona della pergamena aperta e' stata alleggerita (variante scelta tra
proposte grafiche): al posto delle barre piatte in alto e in basso ci sono ora
due **aste sottilissime**, e il foglio ha i **bordi superiore e inferiore
curvi** (ondulato), come una pergamena stesa. Lo stato arrotolato non cambia.

### Misure prese (copia di prova con cartella dati isolata)

| Cosa si voleva verificare | Come | Risultato |
|---|---|---|
| La nuova icona aperta si disegna correttamente | rendering delle due pergamene su png (`--iconshot`) | foglio ondulato + aste sottili corretti |
| Lo stato arrotolato non cambia | stesso rendering | identico alla v1.16.4 |

## Novita' v1.16.4 (14/12/2026) - la pergamena sulla striscia: un clic arrotola il post-it, un altro lo riapre

### Cosa c'e' di nuovo

Sulla striscia del titolo, in alto a sinistra, c'e' ora una piccola **icona a
forma di pergamena**:

- **pergamena aperta** (il foglio disteso con i rocchetti in alto e in basso):
  il post-it e' aperto. Cliccandoci sopra il post-it **si arrotola**: resta
  visibile solo la striscia del titolo, come un biglietto arrotolato su se
  stesso;
- **pergamena arrotolata** (il tubo visto di lato con la spirale
  all'estremita'): il post-it e' arrotolato. Cliccandoci di nuovo il post-it
  **si riapre** alle sue dimensioni originali.

L'icona cambia forma da sola quando si arrotola o si srotola, e il suo colore
di sfondo segue la striscia del post-it (quindi il colore scelto nelle
Proprieta'). Da arrotolato si puo' trascinare il post-it da tutta la striscia
(tranne che dall'icona, che resta cliccabile per riaprirlo).

Arrotolando non si perde nulla: il post-it resta aperto (non viene chiuso ne'
cancellato) e, se lo si salva da arrotolato, viene memorizzata la sua altezza
piena, cosi' al riavvio riappare aperto com'era.

### Misure prese (copia di prova con cartella dati isolata)

| Cosa si voleva verificare | Come | Risultato |
|---|---|---|
| L'icona si disegna nelle due forme | rendering del codice di disegno su png ingrandito 10x | pergamena aperta (foglio + rocchetti) e arrotolata (tubo + spirale) corrette |
| Un clic arrotola: resta solo la striscia | interruptore di prova che invoca arrotola/srotola | altezza 53 -> 18 px (solo la striscia), dimensione minima 140x18 |
| Un altro clic riapre alle dimensioni originali | idem | altezza tornata a 53 px |
| Da arrotolato il salvataggio memorizza l'altezza piena | salvataggio da arrotolato e lettura del file | notes.xml contiene height=53 (non 18) |
| L'icona e' cliccabile anche da arrotolata | ordine dei controlli nel hit-test | l'icona e' la prima condizione: cliccabile in entrambi gli stati |
| Il titolo non finisce sotto l'icona | offset del rettangolo di disegno del titolo | il titolo parte da x=20, l'icona occupa x=2..18 |

## Novita' v1.16.3 (08/12/2026) - la trasparenza si sceglie solo dalla finestra Proprieta, e la casella decide se vale anche al riavvio

### Cosa c'e' di nuovo

Lo **slider della trasparenza e' stato tolto dal menu della tray bar** (era la
novita' della v1.16.2): la trasparenza delle nuove finestre si sceglie ora solo
dalla finestra **Proprieta** (dalla tray), dove il cursore c'e' gia'.

Nella finestra Proprieta (contesto dell'app, non del singolo post-it) e'
comparsa la casella **"Mantieni la trasparenza al riavvio"**:

- **accesa** (impostazione di default): il valore di trasparenza scelto viene
  salvato e resta valido anche al riavvio dell'app;
- **spenta**: il valore vale solo per la sessione in corso; al riavvio le nuove
  finestre tornano alla trasparenza predefinita (100% opaca).

La scelta della casella viene salvata in `notes.xml` (attributo `trasppersist`
della radice). I post-it gia' aperti non cambiano: ognuno mantiene la
trasparenza che aveva.

### Misure prese (copia di prova con cartella dati isolata)

| Cosa si voleva verificare | Come | Risultato |
|---|---|---|
| Lo slider non c'e' piu' nel menu tray | ricerca nel sorgente | nessuna occorrenza: slider rimosso da menu, campi e metodi |
| La casella c'e' solo nelle Proprieta' dell'app | finestra Proprieta costruita nei due contesti | presente solo in contesto app, assente in quello del post-it |
| Casella spenta: al riavvio la trasparenza torna al default | salvataggio con opacity 0.6 e casella spenta, poi rilettura dal file | opacity 1.0 ripristinata |
| Casella accesa: al riavvio il valore resta | salvataggio con opacity 0.6 e casella accesa, poi rilettura dal file | opacity 0.6 mantenuta |

## Novita' v1.16.2 (08/12/2026) - la trasparenza si sceglie dal menu della tray bar e vale per tutte le nuove finestre

### Cosa c'e' di nuovo

Nel menu della tray bar, subito sotto "Proprieta", c'e' ora lo **slider della
trasparenza** ("Trasparenza per le nuove finestre"). Si trascina e il valore:

- viene **salvato subito** nel file delle note;
- diventa la trasparenza di **tutte le nuove finestre** create da quel momento
  in poi (doppio clic sull'icona, "Nuovo post-it", ecc.);
- **resta valido anche al riavvio** dell'app.

I post-it gia' aperti non cambiano: ognuno mantiene la trasparenza che aveva.
Lo slider si riallinea da solo al valore salvato ogni volta che si apre il menu,
e resta coerente con la finestra "Proprieta" (che mostra e modifica lo stesso
valore).

### Misure prese (copia di prova con cartella dati isolata in `%LOCALAPPDATA%\Temp`)

| Cosa si voleva verificare | Come | Risultato |
|---|---|---|
| Il valore dello slider viene salvato | slider portato a 40%, poi salvataggio | il file delle note contiene opacity 0.6 |
| Le nuove finestre nascono con quel valore | creata una finestra dopo aver mosso lo slider | la nuova finestra ha Opacity 0.6 |
| Il valore resiste al riavvio | impostazioni azzerate e rilette dal file | il valore 0.6 viene ripristinato |

## Novita' v1.16.1 (07/12/2026) - Annulla e Ripeti funzionano anche dopo aver cancellato del testo

### Il problema

Selezionando una porzione di testo e cancellandola (tasto CANC, CTRL+X oppure
"Elimina" dal menu del tasto destro), **CTRL+Z non la riportava indietro**: il
testo eliminato restava perso.

### La causa

L'applicazione non aveva nessuna gestione propria dell'annullamento: si
affidava solo alla memoria interna del controllo di testo (RichEdit). Quella
memoria e' fragile e si azzera ogni volta che il contenuto viene riassegnato
(caricamento di una nota, cambio di formattazione, ecc.): quando succedeva,
CTRL+Z non trovava piu' nessuno stato da ripristinare.

### La correzione

Ora e' l'applicazione a tenere la memoria, con uno stack dedicato per ogni
biglietto:

- ogni modifica al testo (scrittura, cancellazione, taglio, incollaggio,
  formattazione) mette da parte lo **stato completo in RTF** del biglietto;
- **CTRL+Z** torna allo stato precedente, **CTRL+Y** riesegue quello annullato;
- i tasti vengono intercettati a livello della finestra del post-it, cosi'
  funzionano anche con il focus sulla casella di testo;
- per ogni biglietto si conservano le ultime **120 condizioni**; se dopo un
  annullamento si scrive di nuovo, la coda dei passi annullati si azzera
  (come in un editor normale).

La memoria e' indipendente per biglietto: annullare su un post-it non tocca
gli altri.

### Misure prese (copia di prova con cartella dati isolata in `%LOCALAPPDATA%\Temp`)

| Cosa si voleva verificare | Come | Risultato |
|---|---|---|
| CTRL+Z riporta indietro una cancellazione | scritto del testo, una parola selezionata e cancellata, poi CTRL+Z | la parola torna al suo posto |
| CTRL+Y riesegue cio' che si e' annullato | dopo CTRL+Z si preme CTRL+Y | la cancellazione viene rieseguita |
| La memoria non si contamina fra i biglietti | due post-it aperti, annullamento su uno solo | l'altro resta invariato |

## Novita' v1.6 (03/12/2026) - la voce "Informazioni" col numero di release

Nel menu della tray bar, subito sopra "Esci", compare **"Informazioni (versione
1.6)"**: il numero di release si legge gia' dall'etichetta della voce, e il clic
apre una finestra con:

- titolo dell'app e **versione con la data** ("Versione 1.6 del 03/12/2026");
- i numeri di quello che c'e' in questo momento: biglietti aperti, note
  cancellate nello storico, copie di backup presenti nella cartella (massimo 3),
  archivi giornalieri (massimo 14), registro di debug acceso o spento, numero di
  desktop virtuali;
- **cartella dei dati** e percorso del programma, in due campi in sola lettura
  (doppio clic sul campo = tutto selezionato, cosi' si puo' copiare con CTRL+C);
- pulsante **"Apri la cartella"**, che apre in Esplora Risorse la cartella dove
  stanno `notes.xml`, le copie di backup, gli archivi e `debug.log`.

La finestra non e' ridimensionabile e si chiude con "Chiudi" o con Esc.

Il numero di release sta in **un unico punto** del sorgente, la costante
`Program.Versione`, e viene usata nel titolo della voce del menu, nella punta
dell'icona nella tray bar e nel registro: la prima riga che `debug.log` scrive
all'avvio riporta versione e percorso dell'exe, cosi' dai log si capisce subito
quale release stava girando su quel PC.

### Misure prese (copia di prova con cartella dati isolata in `%LOCALAPPDATA%\Temp`)

| Cosa si voleva verificare | Come | Risultato |
|---|---|---|
| La voce c'e' ed e' al posto giusto | il test stampa le voci del menu della tray bar | `Nuovo post-it \| -- \| Proprieta \| Finestre magnetiche (aggancio ai bordi) \| -- \| Mostra i post-it su tutti i desktop \| Registro di debug \| -- \| Note cancellate (storico: 0) \| -- \| Informazioni (versione 1.6) \| Esci` |
| Il numero di release si legge anche sull'icona | il test stampa il testo della punta dell'icona | `Post-it v1.6 - doppio clic per un nuovo biglietto` |
| I conteggi della finestra sono veri | creati due biglietti, uno chiuso dopo aver scritto del testo | `biglietti aperti 1, cestino 1, backup 1, archivi 1` (la finestra mostra gli stessi numeri) |
| Una nota vuota non deve ingannare i conteggi | chiusura di un biglietto rimasto vuoto | `cestino: nota vuota chiusa, non registrata` -> "note cancellate" resta 0 |
| La versione finisce nel registro | prima riga di `debug.log` dopo l'avvio | `avvio Post-it versione 1.6  exe: ...\PostItNote-test24.exe` |

La finestra e' stata anche fotografata (menu della tray bar e finestra
Informazioni): i campi dei percorsi sono leggibili per intero a 440 pixel di
larghezza, il pulsante "Apri la cartella" non finisce fuori dalla finestra.

## Novita' v1.5 (03/12/2026) - i comandi per copiare nel menu, e la barra verticale quando il testo non entra

### 1) Nel menu del testo sono arrivati "Taglia", "Copia", "Incolla", "Elimina", "Seleziona tutto"

Prima, per lavorare su una parte di testo, restavano solo le combinazioni da
tastiera (CTRL+A, CTRL+C, CTRL+V, CTRL+X): con il tasto destro compariva soltanto
il menu di formattazione. Adesso, selezionando del testo e premendo il tasto
destro **sopra la selezione**, in cima al menu compaiono cinque voci, separate
dalle altre da una riga:

- **Taglia**: la selezione sparisce dal testo e finisce negli appunti;
- **Copia**: la selezione finisce negli appunti e resta selezionata;
- **Incolla**: mette il testo degli appunti dove c'e' il cursore (se c'era una
  selezione la sostituisce, come fanno tutti i programmi); la voce e' **grigia**
  quando negli appunti non c'e' testo da incollare;
- **Elimina**: cancella la selezione senza toccare gli appunti (comodo per non
  riempire gli appunti di quello che si vuole solo buttare via);
- **Seleziona tutto**: seleziona tutto il testo del biglietto.

Il testo cambiato con questi comandi viene salvato come qualsiasi altra modifica.

**Attenzione a dove capita il clic destro**: il menu del testo compare solo se il
clic cade sopra la selezione; cliccando col tasto destro fuori dalla selezione
(oppure senza nulla selezionato) compare il menu del biglietto, cioe'
"Proprieta...", "Adatta altezza...", "Sempre in primo piano", "Chiudi post-it".

Prove fatte con una copia di prova (biglietto di prova, dati in una cartella a
parte, nulla dei biglietti veri toccato):

| comando | risultato verificato |
|---|---|
| Copia | negli appunti e' andato `Beta Gamma`, il testo e' rimasto uguale e la selezione (10 caratteri) e' rimasta attiva |
| Taglia | testo diventato `Alpha  Delta`, negli appunti `Beta Gamma` |
| Incolla | il testo e' tornato `Alpha Beta Gamma Delta` (il cursore era rimasto dove stava il taglio) |
| Seleziona tutto | selezionati 22 caratteri su una prova di 22 |
| Elimina | dopo "Seleziona tutto" il biglietto e' rimasto vuoto, e nel `notes.xml` di prova risulta davvero vuoto |

### 2) Se il testo non entra nella finestra, compare la barra di scorrimento verticale

L'opzione "Adatta altezza automaticamente" (gia' presente) fa crescere la finestra
insieme al testo e la porta gia' fino al bordo inferiore dello schermo; pero' oltre
quel limite il testo in piu' non si vedeva e non c'era modo di leggerlo, e con
l'opzione spenta il testo in eccesso era semplicemente fuori dalla vista.

Adesso il riquadro di scrittura decide da solo:

- opzione **accesa**: la finestra continua a crescere col testo finche' puo';
  quando il testo e' piu' alto dello spazio disponibile sullo schermo (o la
  finestra ha toccato il bordo) appare la **barra verticale**, che fa leggere
  tutto il resto;
- opzione **spenta**: la finestra resta della dimensione scelta (o di quella
  impostata a mano) e la barra verticale compare da sola appena il testo non ci
  sta, e si spegne da sola quando il testo torna a entrare.

Le misure finiscono nel registro di debug (`debug.log`, voce "Registro di debug"
del menu tray) con righe tipo

```
nota#7 barra verticale accesa: servono=2214 boxH=1360 finestra=1392
nota#7 barra verticale spenta: servono=21 boxH=20 finestra=52
```

dove `servono` sono i pixel di altezza che il testo richiede, `boxH` l'altezza del
riquadro di scrittura e `finestra` l'altezza del post-it.

Riscontri misurati nelle prove (schermo 3440x1440, post-it di larghezza 320):

| situazione | cosa si e' visto |
|---|---|
| 30 righe di testo, adattamento acceso | finestra cresciuta 52 -> 546 -> 1073 px, barra **spenta**: il testo stava tutto nella finestra |
| 130 righe, adattamento acceso | finestra cresciuta fino a 1392 px (il bordo inferiore dello schermo) e barra **accesa** per il resto: servivano 2214 px, poi 2741 con il secondo incolla |
| adattamento **spento**, finestra alta 53 px | finestra ferma a 53 px, barra **accesa** (servivano 208 px di testo) |
| stesso biglietto, testo ridotto a una riga | barra **spenta** da sola (servivano 21 px) |

La barra porta via circa 17 px di larghezza al riquadro: l'altezza necessaria
viene ricalcolata dopo la variazione, e nei log non si vedono oscillazioni
(la barra non si accende e spegne di continuo).

## Novita' v1.4 (01/12/2026) - registro di debug accendibile, e il colore si sceglie anche cliccando il riquadro

- Nel menu della tray bar c'e' la voce **"Registro di debug"**: la spunta
  accende e spegne la diagnostica che l'app scrive in
  `%APPDATA%\PostItNote\debug.log` (passando col mouse sulla voce si legge il
  percorso del file). Lo spegnimento viene annotato nel file stesso, cosi' si
  capisce perche' da quel punto in poi non compaiono piu' righe. La scelta e'
  salvata nel file delle note (attributo `debuglog`) e viene ritrovata al
  riavvio.
- **Bug trovato e corretto**: le voci spuntate del menu venivano create prima
  di leggere il file delle note, quindi dopo il riavvio mostravano la spunta
  di default e non quella scelta (valeva per "Finestre magnetiche", "Mostra i
  post-it su tutti i desktop" e per la nuova "Registro di debug"): il primo
  clic faceva il contrario di quello che sembrava. Ora, prima di creare il
  menu, le impostazioni globali vengono lette dal file (`Store.PeekSettings`).
- Nelle Proprieta il **riquadro colorato** si puo' cliccare: fa lo stesso
  lavoro del pallino, non serve piu' mirare il radio button.
- Collaudi (copia di prova con dati isolati in `_tmp\v21\run2`, mutex ed
  evento separati: nulla dell'app installata viene toccato):
  - voce presente nel menu: `voce trovata, spuntata=True attiva=True`;
    primo clic -> `impostazione=False` e la riga di prova `MARKER-NO...`
    NON compare nel log; secondo clic -> `impostazione=True` e
    `MARKER-SI...` compare;
  - il file viene scritto con `debuglog="0"` e al riavvio successivo la voce
    risulta `spuntata=False`: l'impostazione e' davvero ricordata;
  - finestra Proprieta aperta in prova: `pallini=4 riquadri=4`; clic veri
    (messaggi del mouse, non chiamate dirette) sul riquadro n.3 ->
    `scelta=Celeste`, n.4 -> `Viola`, n.1 -> `Giallo`, quindi il pallino
    precedente si deseleziona da solo.
- Da verificare a occhio: il puntatore "a manina" sopra il riquadro colorato
  (nel codice c'e', ma non e' stato misurato) e il fatto che, a registro
  spento, `debug.log` smetta di crescere anche nell'uso normale.

## Novita' v1.3 (01/12/2026) - il biglietto nuovo sta davanti a tutto, e su ogni desktop

- **Il post-it nuovo si vede subito**: oltre a comparire al centro dello schermo
  viene portato sopra tutte le altre finestre aperte. Si alza nella fascia
  "sempre in primo piano" (`HWND_TOPMOST`) e un attimo dopo si rimette nella
  fascia normale (`HWND_NOTOPMOST`): resta davanti a tutto quello che c'era, ma
  non resta inchiodato in primo piano e si puo' ancora coprire con un'altra
  finestra. La voce "Sempre in primo piano" del menu del singolo biglietto non
  viene toccata e non viene accesa.
- **I post-it non compaiono piu' nella barra delle applicazioni, nell'elenco di
  ALT+TAB e neanche nella schermata dei desktop virtuali (WIN+TAB)**: le loro
  finestre nascono marcate come "finestra strumento" (`WS_EX_TOOLWINDOW`, messo in
  `CreateParams`) e il marchio viene rifatto ogni volta che Windows ricrea la
  finestra. Prima del marchio ogni biglietto finiva in barra come finestra a se',
  e per questo sembrava comparire due volte (l'icona dell'app con le finestre
  accanto). Misura: prima la barra delle applicazioni conteneva
  "PostItNote - 5 finestre in esecuzione"; dopo, la copia di prova con 6 biglietti
  aperti non compare nella barra e le sue finestre risultano `TOOLWINDOW=True`,
  visibili e sempre agganciate a Progman (`owner = 65872`).
- Correzione collegata: l'aggancio al desktop va rifatto **dopo** che la finestra
  e' stata mostrata (evento `Shown`), perche' quando mostra un modulo Windows gli
  rimette dietro il proprio "proprietario" nascosto (la finestra di parcheggio che
  serve a `ShowInTaskbar = false`). Senza questo rifacimento i biglietti
  ripristinati all'avvio risultavano agganciati solo nel log, non davvero.
- **Nuova voce del menu tray "Mostra i post-it su tutti i desktop"** (globale,
  attiva gia' all'inizio): ogni post-it viene agganciato alla finestra del
  desktop, Progman, e cosi' compare su ognuno dei desktop virtuali invece di
  restare sul desktop dove era stato aperto. Disattivandola i biglietti si
  staccano e tornano finestre normali. L'impostazione si salva in `notes.xml`
  come attributo `alldesktops` (se manca si intende attiva) e vale anche per i
  biglietti ripristinati all'avvio e per le finestre che Windows ricrea da sole.
- **La voce e' grigia quando di desktop virtuali non ce n'e' piu' d'uno**: il
  numero si legge dal registro di Windows, chiave
  `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops`,
  valore `VirtualDesktopIDs` (un GUID da 16 byte per ogni desktop attivo); viene
  riletto ogni volta che il menu si apre, al massimo una volta ogni 2 secondi.
  Da grigia spiega anche col suggerimento "su questo PC c'e' un solo desktop:
  l'opzione non serve"; da attiva dice su quanti desktop compariranno i
  biglietti.
- Perche' il trucco di Progman e non le funzioni di Windows: le interfacce COM
  dei desktop virtuali (`IVirtualDesktopManager`, CLSID
  `{A5CD9280-2E76-483A-9F12-2F1586331F03}`, e `ImmersiveShell`, CLSID
  `{2D4DE5B8-79D2-4BC4-8184-18B9B98A1EC2}`) su questa build (Windows 11 26H2,
  10.0.26300) risultano **non registrate**: `CoCreateInstance` restituisce
  `REGDB_E_CLASSNOTREG` (0x80040154) anche provando fuori dalla sandbox. Non e'
  quindi possibile spostare una nota da un desktop all'altro, mentre agganciarla
  al desktop la fa comparire su tutti.
- Nuovo interruttore di prova `PostItNote.exe --desktest`: scrive nel log quanti
  desktop virtuali ci sono, se Progman e' stato trovato, se un biglietto si
  aggancia e si stacca davvero e come cambia l'ordine di sovrapposizione.
- Da verificare a occhio (da qui non e' misurabile): che un biglietto agganciato
  segua davvero l'utente quando cambia desktop con WIN+CTRL+D o WIN+TAB, perche'
  dipende da come il desktop virtuale tratta le finestre agganciate a Progman.
- Da sapere: con l'opzione attiva i biglietti diventano "figli" della finestra del
  desktop. Se si riavvia Explorer (Task manager → Riavvia Explorer) le loro
  finestre si chiudono insieme a Progman e finiscono nello storico "Note
  cancellate", da cui si possono riaprire come le altre. Con WIN+D invece si
  nascondono e ricompaiono insieme al desktop, esattamente come tutte le altre
  finestre.
- Da verificare a occhio: che il marchio "finestra strumento" non tolga niente
  all'uso normale (clic per scrivere, trascinamento, ridimensionamento) e che un
  biglietto agganciato e marcato come strumento compaia comunque su ogni desktop.

Collaudi (copia di prova in `_tmp\v18`, mutex ed evento rinominati `*_TEST`,
cartella dati isolata con `POSTIT_DATA` e numero di desktop virtuali forzato con
`POSTIT_FAKEDESKTOPS`: le note vere di `%APPDATA%\PostItNote` non sono state
toccate):

- `--desktest`, un solo desktop reale: `desktop virtuali nel registro = 1`,
  poi `attacco a Progman riuscito = True  proprietario adesso = 65872` e
  `attacco tolto, riuscito = True  proprietario adesso = 0`.
- `--traymenu` (il menu della tray bar viene aperto davvero e le sue voci sono
  scritte nel log): con `POSTIT_FAKEDESKTOPS=1` la voce esce
  `traymenu: [GRIGIA][spuntata] Mostra i post-it su tutti i desktop`; con `=4`
  esce `[attiva][spuntata]` e i biglietti aperti risultano agganciati
  (`attaccata a Progman (65872) verificato=True`).
- `--deskoff` con 4 desktop: la voce viene cliccata due volte. Dopo il primo
  clic `spuntata=False proprietario = 0` (biglietti staccati, `staccata a
  Progman (0) verificato=True`), dopo il secondo `spuntata=True proprietario =
  65872` (riagganciati). Nel file compare `alldesktops="1"`.
- `probe-zorder2.exe` (sonda separata): la finestra di prova, prima di essere
  alzata, ha 5 finestre visibili sopra di sé, di cui una reale (il terminale,
  classe `CASCADIA_HOSTING_WINDOW_CLASS`); dopo l'alzata ne ha 4, e sono tutte
  finestre di servizio di Explorer gia' marcate topmost (`Shell_TrayWnd`,
  `ThumbnailDeviceHelperWnd` x2, `XamlExplorerHostIslandWindow_WASDK`). Con la
  finestra agganciata a Progman l'ordine non cambia (4 sopra prima e dopo
  l'alzata), quindi l'aggancio non peggiora la sovrapposizione; una prova simile
  aveva gia' confermato che editing, focus e trascinamento restano normali.
- Nota vera creata dalla copia di prova con 4 desktop finti:
  `nota#2 su tutti i desktop: voluto=True verificato=True (desktop virtuali: 4)`
  e `nota#2 aperta davanti a tutto: finestre visibili sopra di essa 5 -> 4`.
- Sorgente `Program.cs` 3261 righe compilato senza errori ne' warning; exe da
  456.704 byte.

## Novita' v1.2 (01/12/2026) - "Note cancellate", e il conteggio ora dice la verita'

- La voce del menu della tray bar si chiama **"Note cancellate (storico: N)"**
  (prima "Biglietti chiusi"); la finestra si chiama
  **"Note cancellate - storico (N)"** e porta lo stesso numero della voce del menu.
- **Corretto il conteggio che restava vecchio**: il numero fra parentesi veniva
  calcolato una volta sola all'avvio dell'app, quindi dopo avere chiuso (o
  riaperto) un biglietto restava fermo e non coincideva con l'elenco mostrato
  dalla finestra. Ora l'etichetta si ricalcola a ogni cancellazione, recupero,
  eliminazione singola o purge (evento `TrashChanged`) e di nuovo nell'attimo in
  cui il menu viene aperto (`menu.Opening`).
- Anche la finestra dello storico si aggiorna da sola se nel frattempo viene
  chiuso un biglietto: elenco, titolo e contatore restano allineati.
- Le note oltre i 60 giorni escono dallo storico **anche quando lo si legge**, non
  solo quando se ne cancella una nuova: il numero che si legge nel menu e' sempre
  quello che si vedra' nell'elenco.
- Nella finestra la colonna "Chiuso il" diventa "Cancellata il" e il pulsante
  "Riapri il biglietto" diventa "Riapri la nota"; coerenti anche messaggi,
  conferme e righe di log (`cestino: nota cancellata registrata ...`).

Collaudi (copia di prova con mutex, evento di uscita e cartella dati separati via
`POSTIT_DATA`, in `_tmp\v16test`: le note vere non sono state toccate):

- `--counttest`, storico partito dalle 2 note reali: 3 e 4 dopo due
  cancellazioni; una nota vuota non registrata (resta 4); recupero -> 3;
  eliminazione singola -> 2; purge totale -> 0. A ogni passo l'etichetta del menu
  riporta lo stesso numero (`Note cancellate (storico: 3)`, `(storico: 4)`,
  `(storico: 2)`, `(storico: 0)`): menu ed elenco non possono divergere.
- `--wincounttest` (copia di prova in `_tmp\v17`, stesso sorgente installato): la
  finestra dello storico viene aperta e letta davvero (titolo e righe reali
  dell'elenco). Partendo dalle 2 note cancellate vere, a ogni passo i tre numeri
  coincidono: menu `Note cancellate (storico: n)` = titolo
  `Note cancellate - storico (n)` = righe dell'elenco, per n = 2, 3, 4, 4 (nota
  vuota scartata), 3, 2, 0.
- Due note con `closed="20260901-101010"` (oltre 60 giorni): allo start
  `cestino: note chiuse da oltre 60 giorni, eliminate = 2` e conteggio 0.
- Sorgente `Program.cs` 3035 righe compilato senza errori ne' warning con
  `csc /warnaserror+`; exe da 450.560 byte (.NET Framework 4) in cui la stringa
  "Biglietti chiusi" non compare piu' nessuna volta.

## Novita' v1.1 (30/11/2026) - indietro di giorni, e quello che chiudi non e' perso

Le tre copie di backup coprivano solo gli ultimi quattro minuti: un errore
scoperto la sera dopo non era recuperabile. E un biglietto chiuso con la X
spariva dal file senza lasciare traccia.

- **Archivio giornaliero** `notes_giorno-AAAAMMGG.xml`: alla prima scrittura del
  giorno viene copiata la `notes.xml` di quel momento ( cosi' si vede com'erano le
  note quella mattina), una copia per giorno, le ultime **14** conservate
  (`DayArchiveKeep`); le piu' vecchie si eliminano da sole e nel log compare
  `archivio: notes_giorno-20261130.xml = la copia di oggi`.
- **Ultima spiaggia in avvio**: se `notes.xml` e le tre copie di backup non si
  leggono, l'app prova le copie dell'archivio giornaliero dalla piu' recente alla
  piu' vecchia e riparte dalla prima integra, spiegando da quale ha preso i
  biglietti.
- **Storico dei biglietti chiusi** `notes_cestino.xml`: la finestra che si chiude
  per volonta' dell'utente (X o "Chiudi post-it") registra il contenuto con la
  data di chiusura; quando l'app esce o il PC si spegne i biglietti RESTANO nel
  file, quindi non finiscono per errore nello storico. Si registrano solo
  biglietti non vuoti; ritenzione 300 biglietti / 60 giorni.
- **Finestra "Biglietti chiusi - storico"** (menu tray, con il conteggio nel
  nome): elenco dal piu' recente al piu' vecchio, "Riapri il biglietto" (torna
  sullo schermo con colore, posizione, formato e link di quando fu chiuso),
  "Togli dallo storico" (uno alla volta, con conferma) e "Elimina TUTTO lo
  storico" (il purge completo, con conferma: i biglietti aperti sullo schermo
  non vengono toccati).
- Lo storico usa lo stesso formato XML dei biglietti aperti e viene scritto con
  la stessa scrittura atomica di `notes.xml`; se `notes_cestino.xml` fosse
  danneggiato viene messo da parte con il nome `.corrotto-...` e lo storico
  riparte vuoto, senza trascinarsi dietro il file marcio.

Collaudi (build di prova con mutex, evento di uscita e cartella dati separati
via `POSTIT_DATA`, in `_tmp\v11test` e `_tmp\v12test`: le note vere non sono
state toccate):

- `--selftest`: 3 chiusure di cui una vuota -> 2 registrati (il vuoto scartato);
  ripristino -> 1 restante; eliminazione singola -> 0; **purge totale -> 0 e file
  `notes_cestino.xml` eliminato**; 305 chiusure di fila -> 300 nello storico
  (poda in atto); due biglietti lasciati nello storico vengono riletti dal file
  al secondo avvio (`cestino: biglietti nello storico = 2`).
- `--closeone` (biglietto creato, testo scritto e finestra chiusa come farebbe
  l'utente): `notes.xml` scende a 0 biglietti e `notes_cestino.xml` contiene
  `[biglietto da cestinare]`, testo decodificato corretto; alla prima scrittura
  compare `notes_giorno-20261130.xml`; tre esecuzioni di fila portano lo storico
  a 1, 2, 3 voci (lo storico si accumula fra un avvio e l'altro).
- `--trashdlg`: la finestra dello storico si apre e il processo resta vivo senza
  eccezioni nel log; l'elenco caricato dal file (`cestino: biglietti nello
  storico = 3`).
- L'exe definitivo (449.536 byte, .NET Framework 4) contiene entrambe le
  funzionalita'; sorgente `Program.cs` 2986 righe, compilato senza errori ne'
  warning con il `csc.exe` di Windows.

Vedi anche: `## Novita' v1.0` qui sotto per la scrittura atomica, che e' cio' che
impedisce al nuovo archivio di riempirsi di file marci.

## Novita' v1.0 (29/11/2026) - le note non si perdono piu'

Il 29/11 il PC e' andato in crash mentre l'app stava salvando. Al riavvio
`notes.xml` aveva la lunghezza giusta (4013 byte) ma il contenuto era **tutto
byte zero** (per questo nel log compariva "Il carattere '.', con valore
esadecimale 0x00, non e' valido. Riga 1, posizione 1"), e anche le tre copie di
backup contenevano lo stesso file marcio: la rotazione l'aveva copiato dentro
nel giro di sei minuti. Non riuscendo a leggere nulla, l'app si era avviata
senza biglietti e dopo pochi secondi aveva riscritto `notes.xml` vuoto.

- **Scrittura atomica**: si scrive `notes.xml.tmp`, si forza il contenuto sul
  disco e solo allora il file nuovo sostituisce il vecchio in un colpo solo. Un
  crash a meta' scrittura lascia il file precedente integro, invece di un file
  a meta' (o pieno di zeri), e non restano `.tmp` in mezzo.
- **Niente copie marce nella pila**: prima di copiare, `notes.xml` viene
  controllato (`IsSaneXml`: nessun byte zero e XML parsabile). Se non e' integro
  il giro di backup viene saltato (nel log `backup: saltato, notes.xml non
  integra`), cosi' un file danneggiato non contamina piu' le tre copie.
- **Ripartenza dalle copie**: all'avvio, se `notes.xml` non e' leggibile l'app
  prova `notes_1_bck.xml`, poi `notes_2_bck.xml`, poi `notes_3_bck.xml` e
  riparte dalla prima integra; il file marcio viene messo da parte con il nome
  `notes.xml.corrotto-AAAAMMGG-HHMMSS` invece di essere sovrascritto.
- **Non si scrive un archivio vuoto**: se il file non si poteva leggere e in
  memoria non c'e' nessun biglietto, i salvataggi periodici sono bloccati (nel
  log `SaveAll: bloccato (file non letto e nessun biglietto aperto)`). In quel
  caso `notes.xml` resta dov'e' e si puo' ancora provare a recuperarlo a mano.
- **Avviso a video**: in tutti questi casi compare una finestra che dice cosa e'
  successo, da quale copia sono state prese le note e dove sta il file messo da
  parte. Se non e' successo niente, la finestra non compare.

Collaudi (exe di prova con mutex e cartella dati separati, in `_tmp\v10test`,
quindi senza toccare le note vere):

- 12 avvii con il processo ammazzato di forza (`Stop-Process -Force`) a
  intervalli casuali fra 0,2 e 1,6 secondi, quasi sempre quindi durante la
  scrittura: `notes.xml` sempre parsabile, nessun `.tmp` orfano, nessun
  biglietto perso oltre l'ultimo salvataggio (conta cresciuta 1, 2, ... 10).
- `notes.xml` riempito di zeri, copie integre: recuperata 1 nota da
  `notes_1_bck.xml`, file marcio messo da parte in `notes.xml.corrotto-...`,
  avviso a video, primo giro di backup saltato perche' il file non era integro.
- `notes.xml` + tre copie tutte piene di zeri: quarantena, `notes.xml` **non**
  riscritto per 136 secondi (16 tentativi di salvataggio bloccati), copie
  rimaste identiche (stesso SHA1), `backup: saltato, notes.xml non integra`.
- Dopo un recupero l'app torna a lavorare normalmente: biglietto nuovo salvato,
  `notes.xml` e `notes_1_bck.xml` rinnovati subito (2 note, 579 byte).

## Novita' v0.9
- **Il post-it nuovo nasce al centro dello schermo**: prima compariva in alto
  (centrato in orizzontale ma a 40 px dal bordo superiore). Ora il centro della
  finestra coincide col centro dell'area di lavoro (taskbar esclusa); con piu'
  monitor si usa lo schermo dove c'e' il puntatore. Dettaglio non ovvio: un
  biglietto nuovo si "stringe" subito alla prima riga di scrittura perche'
  l'adattamento automatico e' attivo, quindi viene prima adattato e POI
  ricentrato, altrimenti resterebbe circa 100 px piu' in alto del centro.
  Vale anche quando la posizione salvata di una nota non e' piu' sullo schermo
  (monitor staccato): anche in quel caso la nota viene centralizzata.
- **Backup a tre copie che scivolano (LIFO), ogni 2 minuti**: al posto del
  singolo `notes.xml.bak` (rinnovato ogni minuto) ci sono `notes_1_bck.xml`
  (l'ultimo creato), `notes_2_bck.xml` (2 minuti fa) e `notes_3_bck.xml`
  (4 minuti fa, il piu' vecchio). Ad ogni giro il 3 viene eliminato, il 2
  diventa 3, l'1 diventa 2 e la copia appena fatta prende il numero 1: si puo'
  risalire indietro di due minuti per passo. La vecchia `notes.xml.bak` trovata
  all'avvio viene recuperata come copia 1 (rinominata), non perduta.
  Per recuperare una nota persa: chiudere l'app (`PostItNote.exe --esci`),
  cancellare notes.xml e rinominare una delle tre copie in notes.xml.
- **Appena nasce un biglietto, file e copia 1 scritti all'istante**: `NewNote`
  chiama `Store.SaveNow()` (niente mezzo secondo di calma, niente salvataggio
  periodico da 8 s) e poi `Store.BackupNow()`. Se la copia 1 ha gia' due minuti
  si fa il giro completo della pila; se e' piu' recente si aggiorna solo lei e
  il conto del timer riparte da li', cosi' la distanza fra le copie resta di
  due minuti anche creando tre biglietti di seguito.
- Prova automatica eseguita (script `_tmp\test-center.ps1`,
  `_tmp\test-backup-rotate.ps1`, `_tmp\fix-pos-prova.ps1`):
  - geometria della finestra nuova letta dall'esterno su schermo 3440x1440
    (area di lavoro 3440x1392): finestra 260x52 in 1590,670 -> centro 1720,696
    = centro esatto dello schermo, scostamento 0,0 (prima: scostamento 0,-104);
  - cartella %APPDATA%\PostItNote osservata per oltre 4 minuti di esecuzione
    continua, spostando una nota di 37 px a meta' prova per cambiare il
    contenuto del file: alle 10:57:51 nasce `notes_1` (md5 885DF407), alle
    10:59:51 (120 s esatti) `notes_1` diventa `notes_2` (md5 885DF407, data
    vecchia conservata) e `notes_1` contiene il file aggiornato (md5 A64B9A7E);
    alle 11:01:51 (altri 120 s) `notes_3` = 885DF407, `notes_2` = A64B9A7E,
    `notes_1` = la copia nuova. Distanze fra le tre copie: 120 s esatti.
  - scritta immediata alla nascita del biglietto (script `test-immediate.ps1`,
    biglietto nuovo creato con `--new`): 1,2 secondi dopo l'avvio notes.xml
    conteneva gia' il biglietto (5 note invece di 4, md5 6916E1E4, ore
    12:11:14) e `notes_1_bck.xml` aveva LO STESSO md5 e la stessa ora, mentre
    `notes_2` e `notes_3` restavano alle loro date precedenti (nessuno
    scorrimento inutile); i giri successivi sono scattati alle 12:13:14 e
    12:15:14, due minuti dopo la copia appena aggiornata, e le tre copie
    risultavano distanziate di 120 s esatti l'una dall'altra.

## Novita' v0.8
- **"Sempre in primo piano" col tasto destro**: nuova voce nel menu del
  singolo post-it. Spuntata, la finestra resta sopra tutte le altre (stile
  Windows `WS_EX_TOPMOST`); togliendo la spunta torna una finestra normale,
  che si puo' coprire e sopra la quale si puo' lavorare. La scelta viene
  salvata nel file XML (attributo `topmost`) e ripristinata all'avvio; vale
  solo per il biglietto su cui si spunta, non per gli altri. Aprendo le
  Proprieta' del biglietto la scelta non viene annullata.
- **Backup del file delle note ogni minuto**: ogni 60 secondi notes.xml viene
  copiato in `notes.xml.bak` nella stessa cartella (%APPDATA%\PostItNote).
  Prima di ogni scrittura, se l'ultimo backup ha gia' piu' di un minuto,
  viene salvata comunque la versione che sta per essere sostituita. Per
  recuperare: chiudere l'app (`PostItNote.exe --esci`), cancellare notes.xml
  e rinominare notes.xml.bak in notes.xml.
- **Misura di default del carattere: 10 punti** (prima le impostazioni
  generali salvate partite da 14 facevano nascere i nuovi biglietti a 14).
  Le note gia' esistenti tengono la loro misura; per cambiarla: selezione del
  testo → tasto destro → "Misura", oppure Proprieta' del biglietto.
- Prova automatica eseguita (script `_tmp\test-top.ps1`, `_tmp\probe-top.ps1`
  e interruttori `--top 1|0` e `--dumpmenu`): il menu col tasto destro di un
  biglietto risulta "Proprieta... | Adatta altezza automaticamente | Adatta
  altezza al testo | -- | Sempre in primo piano | Chiudi post-it"; simulato il
  clic sulla voce, la finestra passa a `TopMost=True` e al secondo clic torna
  `False`; letta dall'esterno, la finestra del post-it ha lo stile
  `WS_EX_TOPMOST=True`, le altre `False`; chiuso e riavviato l'app, il
  biglietto salvato con `topmost="1"` ritorna `TOPMOST=True`; il file `.bak`
  viene creato all'avvio e rinnovato ogni 60 secondi esatti (avvio 13:50:08,
  backup 13:51:08; prima ancora 13:39:52 e 13:40:52).

## Novita' v0.7
- **Adattamento altezza ora anche in riduzione e automatico**: mentre scrivi
  la finestra cresce *e* si restringe da sola, senza passare dal menu. Le righe
  vuote in fondo non contano, quindi con una riga sola il post-it si stringe
  fino a quella riga (misurato: 159 px con tre righe, 59 px con una riga,
  spazio morto sotto l'ultima riga ~15 px). La voce "Adatta altezza
  automaticamente" nel menu del biglietto permette di spegnerlo solo su una
  nota (ad esempio su una nota che vuoi tenere piu' alta del testo).
- **Si puo' scendere molto**: il limite minimo di altezza e' passato da 100 a
  44 px e il margine interno in basso da 10 a 8 px; prima la finestra non
  scendeva mai sotto i 100 px e sotto l'ultima riga restava una fascia vuota.
- **Manuale contro automatico**: mentre trascini un bordo o un angolo
  l'adattamento automatico sta fermo, quindi la misura che scegli resta tua
  (la nota puo' restare piu' alta del testo). Al rilascio del mouse interviene
  solo se il testo non avrebbe spazio: in quel caso la finestra cresce quel
  tanto che basta. Misurato: finto trascinamento +80x+80 → 400x189 (nessun
  rimbalzo), +120 di altezza → 309 mantenuti, trascinamento verso l'alto di
  400 px → la finestra risale a 109 px per mostrare le tre righe.
- **Finestre magnetiche (Edge Snapping)**: trascinando un post-it, se un suo
  lato arriva entro 14 px dal bordo dello schermo (area di lavoro, quindi il
  bordo superiore/laterale o la taskbar) oppure dal lato di un altro post-it,
  il lato si aggancia e la finestra si allinea da sola. Funziona in orizzontale
  e in verticale; si disattiva dal menu tray ("Finestre magnetiche") e la
  scelta resta nel file XML (attributo `snap` radice).
- **Uscita dell'app**: quando l'app viene chiusa (menu tray, logoff,
  spegnimento) le note restano nel file; prima, chiudendo l'app da una finestra
  aperta, quella nota veniva rimossa dal registro.
- Prova automatica eseguita (script `_tmp\test-fit.ps1` e `_tmp\test-snap.ps1`):
  scrivendo 3 righe a 320 px altezza 159; restringendo a 200 px cresce a 209;
  allargando di nuovo torna a 159; sostituendo il testo con una riga sola
  scende a 59 senza comandi manuali. Trascinando un post-it verso il bordo
  sinistro si e' fermato a L=0 (bordo), trascinandolo vicino a un altro
  post-it si e' fermato a L=600,T=200 (lato destro e lato alto dell'altro).

## Novita' v0.6
- **La finestra segue il testo**: se quello che scrivi supera l'altezza
  disponibile il post-it cresce da solo; vale anche quando restringi la
  larghezza e il testo si spezza su piu' righe (la crescita automatica
  riguarda solo testo e larghezza, quindi non "respinge" il ridimensionamento
  verticale fatto a mano).
- **Ridurre a filo del testo**: trascinando il bordo inferiore (o l'angolo)
  la finestra puo' scendere fino all'ultima riga scritta; per stringerla
  automaticamente a filo c'e' la voce di menu "Adatta altezza al testo"
  (misura le righe reali del testo, cosi' funziona anche con caratteri di
  dimensioni diverse nella stessa nota).
- **Titolo sempre centrato**: il titolo nella striscia superiore viene
  ridisegnato, e quindi ricentrato, a ogni cambio di larghezza.
- **Titolo in grassetto**: nelle Proprieta' del singolo biglietto, accanto al
  campo "Titolo" c'e' la checkbox "Grassetto" (spuntato = grassetto,
  vuoto = normale). Il valore resta nel file XML (attributo `titlebold`) e
  viene ripristinato all'avvio.
- Prova automatica eseguita: altezza 140 -> 211 scrivendo 7 righe;
  211 -> 286 restringendo a 200 px; "Adatta altezza al testo" 286 -> 211;
  titolo centrato a 1 px dal centro reale sia a 320 sia a 200 px;
  `titlebold="1"` salvato nel file.

## Novita' v0.5
- Menu di formattazione col tasto destro quando c'e' testo selezionato:
  Font, Misura, Stile, Colore testo, Colore sfondo, Inserisci URL.
- Il campo di scrittura e' ora una RichTextBox: ogni pezzo di testo puo'
  avere carattere, dimensione, stile, colore e sfondo propri.
- Formattazione e link salvati nel file XML (attributo `rtf` in Base64 +
  elementi `<link start len url>`); le note senza formattazione restano
  esattamente come prima (retrocompatibilita' verificata).
- Cursore "manina" quando il mouse passa sopra un testo linkato.
- Attenzione: cambiare il carattere "di base" nelle Proprieta' del
  biglietto riformatta tutta la nota, sovrascrivendo i formati locali.

## Novita' v0.4.4
- Corretto il bug che cancellava il testo delle note dal file XML quando si
  chiudeva l'app: durante l'uscita il salvataggio rileggeva il testo dalla
  finestra del box di scrittura (gia' in demolizione, quindi vuota) e
  sovrascriveva il file senza testo. Ora il salvataggio usa la copia in
  memoria del testo, aggiornata a ogni tasto.

## Compilare (dopo modifiche al sorgente)
Nessun SDK necessario: usa il compilatore .NET Framework incluso in Windows.

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" `
  /nologo /codepage:65001 /target:winexe /optimize+ /out:PostItNote.exe `
  /win32icon:postit.ico `
  /resource:icons\scroll_aperta.png,PostItNote.scroll_aperta.png `
  /resource:icons\scroll_chiusa.png,PostItNote.scroll_chiusa.png `
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll `
  /r:System.Xml.dll /r:System.Xml.Linq.dll `
  Program.cs
```

`postit.ico` e' l'icona incorporata nell'eseguibile (identica a quella della
tray bar). Se manca, si rigenera con:

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /out:MakeIcon.exe /r:System.Drawing.dll MakeIcon.cs
.\MakeIcon.exe postit.ico
```

Le due icone della pergamena (`icons\scroll_aperta.png` e `icons\scroll_chiusa.png`)
vengono incorporate con i flag `/resource` qui sopra: sono immagini a colori con
fondo trasparente (vedi Novita' v1.16.6). Se mancano, la striscia torna al disegno
a tratteggio di riserva.

## Esecuzione
Doppio clic su `PostItNote.exe` (l'app resta nella tray bar).

## Possibili passi successivi
- Promemoria con data/ora e barra di completamento dei task.
- **Ripristinare una copia giornaliera dal menu**, scegliendo la data da una
  lista: oggi si fa a mano (chiudere l'app con `PostItNote.exe --esci`,
  rinominare `notes_giorno-AAAAMMGG.xml` in `notes.xml`, riavviare).
- Esportazione dei biglietti in testo semplice (o stampa), per avere un archivio
  fuori dalla cartella di `%APPDATA%`.
