# Santa Drift

Prototip 3D en **C# per a Godot 4.7.2 .NET**. Art procedural i interfície en català.

## Prototip Unity per al navegador

**Juga sense instal·lar res: https://santa-drift-xavikai.netlify.app/**

La versió amb **Unity 6000.4.9f1 i URP 17.4** és a [`UnityPrototype/`](UnityPrototype/README.md). Incorpora els tres circuits, vuit trineus, garatge, rens i huskies, derrapatge de tres nivells, regals recuperables, caixes sorpresa, sons i elements nadalencs de la versió Godot. Pots jugar contra set rivals amb IA o en una sala online de 2 a 8 persones; les places lliures les ocupa la IA. Preparada per a ordinador amb teclat.

Per jugar online, entra a **Sala online**, crea una sala i comparteix el codi de sis caràcters. La resta hi entra amb el mateix codi. Tothom prem **Ja estic a punt** i l'amfitrió prem **Comença la cursa**. El circuit és aleatori. Cloudflare connecta les sales i l'amfitrió calcula la cursa: ha de mantenir el joc obert. Si l'amfitrió surt, es tanca la sala; si surt un convidat, la IA agafa el seu trineu.

Els fitxers publicats són a `web/`. Vegeu [`DEPLOYMENT.md`](DEPLOYMENT.md) per actualitzar el desplegament. El projecte Godot continua a l'arrel del repositori.

## Obrir i jugar

Importa `project.godot` a Godot .NET, compila i prem **F5**. Escull mode local o online. En local, tria circuit i equip al garatge; en online, crea una sala o entra a la d'un altre jugador.
Cal el .NET SDK 8 o posterior. El projecte s'ha compilat amb SDK 10 i runtime .NET 8.

| Tecla | Acció |
|---|---|
| W / amunt | Accelerar |
| S / avall | Frenar |
| A, D / esquerra, dreta | Girar |
| Espai + gir | Derrapar |
| Deixar anar Espai | Impuls de nivell 1, 2 o 3 en deixar anar Espai |
| E | Disparar un regal: costa un de la càrrega |
| F | Activar l'habilitat de la caixa sorpresa: no gasta regals |
| R | Recol·locar sense recuperar regals ni saltar punts de control |
| C | Canviar el color del trineu i els arnesos |
| V | Alternar entre una parella de rens i una parella de huskies |
| M | Silenciar / activar tots els sons |
| N | Activar / desactivar només la música |
| + / − | Pujar / baixar el volum |
| Esc | Pausar / continuar |
| Enter | Confirmar l'equip / tornar al garatge quan tots han acabat |

## Càrrega, combat i recuperació

- Tots vuit corredors surten amb **20 regals**. La càrrega també és la munició.
- Cada tret consumeix **1 regal**, encara que falli. No hi ha recàrrega automàtica.
- Un impacte atura el rival durant **1,1 segons** i li fa caure **fins a 3 regals**; si en porta menys, només cauen els que té.
- Els regals caiguts surten disparats, aterren i es poden recollir al cap de **0,7 segons**. Són compartits: els pots robar o recuperar els teus.
- Hi ha **2,7 segons de protecció** després d'un impacte per evitar atacs consecutius.
- Els paquets turquesa del circuit donen **+1 o +2**, indicat sobre el paquet. Són una reserva compartida d'un sol ús per cursa. Els caiguts desapareixen al cap de 28 segons.
- Els rivals gasten i recullen regals amb les mateixes regles. Busquen paquets, canvien de carril i disparen quan hi ha un objectiu davant seu.
- La pila al darrere del trineu reflecteix aproximadament la càrrega; el comptador de la pantalla mostra el nombre exacte.

## Qui guanya?

**Temps final = temps real d'arribada − regals entregats. Guanya el menor temps final.**

Exemple: arribar en 94 s amb 15 regals dona 79 s i guanya davant de 90 s amb 8 regals (82 s).

La càrrega queda fixada quan travesses la meta després de tres voltes. Ja no pots disparar ni recollir. Els rivals que encara corren continuen: els resultats són **provisionals** fins que arriben tots. En cas d'empat de temps ajustat, guanya qui havia arribat abans. El temps ajustat pot ser negatiu i es mostra amb signe.

La posició durant la cursa indica l'ordre **en pista**, no una predicció del guanyador.

## El circuit nou

Traçat amb setze punts de disseny, corbes en S, desnivells de més de 24 metres, peralts de fins a uns 23 graus, viaductes amb pilars i baranes, rectes, senyals i un gran avet de Nadal com a punt de referència.

- **5 acceleradors turquesa:** impuls d'1,2 s, amb fletxes al terra. No consumeixen regals.
- **3 zones de neu fonda:** limiten la velocitat a 12 m/s. Deixen una trajectòria lliure al costat.
- **2 plaques de gel blaves:** redueixen molt l'adherència. Anticipa la corba o frena abans d'entrar-hi.
- **2 boles de neu mòbils:** travessen la pista en passos senyalitzats amb franges grogues; aturen el trineu si hi topes.
- **3 ninots de neu:** formen un eslàlom a la zona del poble. Una topada atura el trineu durant 0,8 s.
- Els paquets dels laterals ofereixen més càrrega però exigeixen una trajectòria menys directa.
- Derrapar i deixar anar Espai continua donant impuls. La neu fonda pot limitar fins i tot un trineu amb turbo.
- Els obstacles i les boles de neu no fan perdre regals: aquesta conseqüència correspon als impactes de regals disparats.

## Fitxers principals

- `Scripts/Race.cs`: cursa, càrrega compartida a pista, projectils i classificació.
- `Scripts/Sleigh.cs`: conducció, inventari, IA, derrapatges i punts de control.
- `Scripts/LooseGift.cs`: animació i recollida de paquets.
- `Scripts/TrackFeature.cs`: acceleradors, superfícies i obstacles.
- `Scripts/SnowTrack.cs`: traçat, paisatge i senyals.
- `Scripts/Hud.cs`: càrrega, minimapa, instruccions i resultats.
- `Scripts/RaceChecks.cs`: proves d'integració opcionals.

## Comprovacions

Compila amb `dotnet build SantaDrift.sln`. Per a les proves, substitueix `godot` per l'executable .NET:

```text
godot --headless --path . --fixed-fps 60 -- --mechanics-test
godot --headless --path . --fixed-fps 60 -- --handling-test
godot --headless --path . --fixed-fps 60 -- --jumps-test
godot --headless --path . --fixed-fps 60 -- --contacts-test
godot --headless --path . --fixed-fps 60 -- --smoke-test
```

Cada prova acaba amb PASS i codi 0. La prova de cursa fa conducció automàtica del jugador i comprova vuit arribades; la de conducció utilitza entrades de teclat sintetitzades.

## Abast

Prototip de PC amb teclat, mode local i sales online per connexió directa. Hi ha garatge estètic i tres circuits. El comandament i el matchmaking automàtic continuen pendents. Els vehicles xoquen entre ells amb resposta arcade. No hi ha física de suspensions ni antigravetat. La conducció i l'equilibri estratègic necessiten proves jugant.



## Corbes elevades i salts — versió 03

- La pista té relleu real: puja fins a aproximadament 25 metres i torna a baixar a la meta. El peralt modifica l'alçada entre els dos costats de la corba.
- Tres rampes completes amb franges vermelles i daurades llancen el trineu quan hi arriba amb prou velocitat. No cal prémer una tecla per saltar.
- Durant el salt hi ha gravetat, control de direcció limitat i aterratge sobre la superfície real del circuit. Els rivals també salten.
- Prem **Espai mentre ets a l'aire** per fer un truc i obtenir **0,9 segons d'impuls en aterrar**. No costa regals.
- Hi ha **nou paquets aeris de +2** sobre les trajectòries dels salts, a més dels trenta paquets de la pista. No es regeneren.
- La càmera segueix el desnivell i obre el camp de visió durant el vol. El trineu s'inclina segons el pendent i el peralt.
- Les recollides, els obstacles i els projectils tenen en compte l'alçada. Passar per damunt d'una placa de neu o d'un regal no activa l'efecte del terra.
- R recol·loca el trineu sobre la pista elevada conservant la càrrega.

Captures reals: PreviewOverview.png (vista general) i PreviewJump.png (truc en vol).

Referències de disseny consultades: Mario Kart 8 Deluxe i els circuits Merry Mountain / muntanya i viaductes. S'han creat geometria i recorregut propis, amb art procedural nadalenc.


## Col·lisions entre trineus

Els trineus ja no es travessen: tenen un volum de contacte allargat que cobreix els animals, el cos i els patins. Les topades laterals empenyen i les topades per darrere frenen el vehicle que arriba més ràpid i transmeten part de l'impuls al de davant. La IA conserva el desplaçament causat pel xoc.

Les col·lisions tenen en compte l'alçada: pots passar per damunt d'un rival durant un salt. Els trineus que ja han acabat deixen de bloquejar els que encara corren. Les topades de carrosseria no consumeixen ni fan caure regals.

La simulació fa passos curts per detectar també els impactes amb turbo i separar acumulacions de diversos vehicles. La resposta és arcade, sense bolcades ni danys permanents.


## Animals que estiren els trineus

Cada trineu porta una parella d'animals amb arnesos, tirants i regnes. El jugador comença amb rens; **V** alterna entre rens i gossos de trineu tipus husky, sense gastar ni restaurar regals. Els rivals alternen els dos tipus d'equip.

Els rens tenen banyes ramificades, peülles, pit clar i un nas vermell al primer animal. Els huskies tenen pelatge gris o marró, musell clar, orelles punxegudes i cua alçada. Les potes s'animen segons la velocitat; a l'aire es recullen i, si el trineu està aturat o atordit, deixen de córrer. Els dos tipus tenen el mateix rendiment.

Els arnesos canvien de color juntament amb el trineu amb C. Les col·lisions cobreixen el conjunt dels animals i el trineu. La graella de sortida deixa més espai entre files, i els projectils apareixen davant de l'equip per evitar que surtin de dins dels animals.

Captures reals: PreviewReindeer.png i PreviewHuskies.png. Els models són geometria procedural amb articulacions simples; no són una simulació física independent de cada animal.

## Via més ampla i conducció més accessible

- Amplada útil: **24 metres**, abans 15 (60% més ampla).
- Traçat obert i allargat: aproximadament **792 m en planta**, abans 557 m (42% més recorregut). Les entrades més brusques s'han convertit en corbes obertes i els trams entre corbes són més llargs.
- La comprovació geomètrica del nou traçat dona un radi mínim d'uns 25 m, superior a la semiamplada de 12 m: la vora interior no es plega en les corbes.
- Meta, baranes, pilars, marques de rampa, passos de boles de neu i minimapa adaptats a les dimensions noves. Els senyals dels obstacles s'han mogut fora de la calçada.
- Gir progressiu, velocitat de gir reduïda i més adherència durant el derrapatge. La frenada en sortir a la neu ara entra progressivament.
- Càmera una mica més alta i llunyana, amb la mirada més avançada per anticipar les corbes.

Captures actualitzades: PreviewWide.png i PreviewOverview.png.


## Derrapatge de tres nivells, neu i sons

Mantén Espai mentre gires per carregar el derrapatge. Les espurnes, les tres seccions de la barra i el senyal sonor indiquen el nivell. Deixa anar Espai per obtenir l'impuls.

| Nivell | Color | Càrrega | Durada de l'impuls | Velocitat màxima amb impuls |
|---|---|---|---|---|
| 1 | Blau | 0,85 s | 0,75 s | 34 m/s |
| 2 | Daurat | 1,65 s | 1,3 s | 39 m/s |
| 3 | Vermell | 2,6 s | 2 s | 43 m/s |

Deixar anar Espai abans del primer nivell no dona impuls. Un impacte, una aturada o un enlairament cancel·len la càrrega; no l'activen automàticament. Els acceleradors i els trucs de salt conserven els seus impulsos independents. Els nivells de derrapatge actualment corresponen al controlador del jugador; els rivals continuen usant els acceleradors i els trucs de salt.

La neu surt dels patins segons la velocitat, augmenta durant el derrapatge i forma una petita explosió en aterrar. Les esteles de neu i espurnes queden en l'espai del circuit. El sistema té una reserva fixa de 768 partícules per limitar el cost i s'atura durant la pausa.

Àudio original sintetitzat dins del projecte: campanetes que s'acceleren amb el trineu, lliscament sobre neu, tres senyals de càrrega, impuls, aterratge, tret, recollida, impacte, compte enrere i arribada. Una melodia original de campanes sona de fons. No cal descarregar fitxers d'àudio i no s'han utilitzat enregistraments de Nintendo.

**M** silencia tot, **N** activa/desactiva només la música i **+ / −** ajusta el volum entre 0 i 100%. Es conserva l'ajust durant la sessió, també en repetir una cursa. La pausa congela la reproducció i els efectes. El volum inicial és del 60%.

Fitxers: Scripts/WinterSounds.cs (síntesi PCM), Scripts/FestiveAudio.cs (mescla i esdeveniments), Scripts/SnowEffects.cs (neu i espurnes). La prova `--feedback-test` verifica els controls reals del derrapatge, els tres impulsos, la interrupció per impacte, les partícules i el so. També genera PreviewWinterMusic.wav com a mostra de la melodia. PreviewDrift.png és una captura del nivell vermell.

## Caixes sorpresa nadalenques

Hi ha **15 caixes liles amb un interrogant**, en cinc grups de tres al llarg del circuit. Travessar-ne una dona una habilitat aleatòria, amb la mateixa probabilitat per als tres tipus. Reapareix al cap de **8 segons**. El minimapa mostra les caixes disponibles en lila.

Cada corredor té **una ranura independent** dels regals d'entrega. Si ja hi portes una habilitat, la caixa queda disponible per als altres. Prem **F** per activar-la; **E** continua disparant un regal de la càrrega.

| Habilitat | Efecte |
|---|---|
| Bola de neu | Projectil cap endavant: atura el rival 1,1 s, sense fer caure regals. Comparteix la protecció de 2,7 s després d'un impacte. |
| Escut de gel | Bombolla al voltant de l'equip: absorbeix un regal o una bola de neu i desapareix. Caduca als 6 s. No evita topades amb vehicles ni obstacles. |
| Galetes turbo | Acceleren rens i huskies durant 2,5 s, fins a 43 m/s en pista neta; augmenta el ritme de les potes. La neu fonda continua frenant i un impacte interromp el turbo. |

Funcionen fins i tot amb **0 regals** i no compten per a la classificació. La interfície mostra l'habilitat guardada i el temps dels efectes actius. Pausar congela els efectes. Recol·locar conserva l'habilitat guardada; repetir la cursa buida la ranura i restaura les caixes.

Els rivals també busquen caixes, disparen neu a objectius que tenen davant, activen l'escut quan s'apropa un projectil i mengen galetes en trams oberts. Fitxers: Scripts/HolidayAbility.cs i Scripts/RaceAbilityChecks.cs. `--abilities-test` comprova recollida, ranura, consum, efectes, temporitzadors i independència de la càrrega. `--abilities-preview` genera una vista de les caixes i l'escut amb `--capture=...`.

## Garatge: personatge i personalització

Des de la selecció de mode local o des del botó Personalitza de la sala online pots obrir el garatge. Utilitza els botons de fletxa amb el ratolí, o **↑ / ↓** per triar una opció i **← / →** per canviar-la. També serveixen WASD. La previsualització 3D mostra el personatge, el trineu, els animals i els regals; arrossega-la amb el botó esquerre per girar el conjunt.

- **7 personatges:** Pare Noel, Mare Noel, elf del bosc, ninot de neu, caganer, tió i Rei Melcior, amb models propis.
- **6 colors:** vermell, verd, blau, lila, daurat i rosa.
- **3 models:** clàssic, esportiu amb frontal i aleró, i bastó de caramel amb laterals de ratlles.
- **3 acabats de patins:** or, plata i vermell cirera.
- **4 adorns:** sense adorns, campanetes, estrelles o bastons de caramel.
- **2 equips d'animals:** parella de rens o de huskies.

Totes les combinacions tenen les mateixes prestacions i col·lisions. Personatge, pintura i adorns són opcions independents. Els rivals també tenen personatges i models diferents.

Prem **Enter** o el botó de confirmació: les sis opcions es guarden a `user://garage.cfg` i es recuperen en obrir el joc. En local vas a la graella; en online tornes a la sala i l'equip s'envia a l'amfitrió. En acabar una cursa local, **Enter** torna al garatge i restaura els 20 regals. En local, C i V continuen canviant pintura i animals durant la cursa; en online es personalitza a la sala. **Esc** o Modes torna a la selecció de modes o a la sala.

Hi ha tres circuits disponibles. En local es trien al menú inicial; en online l'amfitrió en sorteja un per a tota la sala.

Fitxers: Scripts/GarageConfig.cs (opcions i desament), Scripts/GarageMenu.cs (interfície i vista 3D), Scripts/Art.cs i Scripts/NadalArt.cs (models), Scripts/RaceGarageChecks.cs (proves). `--garage-test` verifica els controls, desament, restauració i transicions. `--garage-preview --capture=...png` genera set captures, amb sufixos del -0 al -6.

## Mode local i circuits

Un jugador contra set rivals de la màquina, sense connexió. Escull circuit, personalitza l'equip i confirma la sortida.

| Circuit | Traçat | Llargada aproximada en 3D |
|---|---|---|
| Viaducte Polar | Desnivells de més de 24 m, viaductes i peralts | 799 m |
| Bosc dels Rens | Volta més llarga, revolts oberts, turons baixos i més arbres | 872 m |
| Poble de Nadal | Corbes en S, cases al costat del circuit i salts curts | 821 m |

Els tres mantenen 24 m d'amplada, tres rampes, acceleradors, gel, neu fonda, obstacles, regals i caixes sorpresa. Les formes i les alçades són diferents; no es limita a canviar el color. El minimapa, les superfícies, la física, els punts de recollida i els obstacles es reconstrueixen segons el circuit.

## Online: crear o entrar en una sala

Sales per a **2–8 jugadors humans**, amb bots a les places restants fins a vuit corredors. Tots necessiten aquesta mateixa versió del projecte.

1. L'amfitrió posa el seu nom i prem **Crea una sala**. El port inicial és **24565 UDP**, editable si està ocupat.
2. La sala mostra les IP locals de l'amfitrió i el port. Comparteix l'adreça adequada amb els altres participants.
3. Els convidats escriuen el nom, l'**adreça de l'amfitrió** i el mateix port, i premen **Uneix-t'hi**. En dues instàncies al mateix ordinador es pot posar `127.0.0.1`.
4. Cadascú pot entrar a **Personalitza** i confirmar el seu equip. Després prem **Estic preparat**.
5. Amb almenys dos jugadors i tots preparats, l'amfitrió prem **Inicia la cursa**. La sortida espera la confirmació de càrrega dels altres equips.

El circuit es **sorteja una sola vegada a l'amfitrió en crear la sala** i s'envia a tots els participants. En tornar dels resultats a la sala es fa un altre sorteig, que pot repetir circuit; també es neteja l'estat preparat. L'amfitrió gestiona el retorn des dels resultats amb Enter.

Per jugar a la mateixa xarxa, utilitza la IP local de l'amfitrió. Per jugar entre xarxes diferents cal que la IP i el port UDP de l'amfitrió siguin accessibles; habitualment requereix redirigir el port al router i permetre Godot al tallafoc. Amb CGNAT pot caldre un servidor accessible o un relay, que aquest prototip no inclou. Això correspon al transport ENet de Godot: [documentació oficial de xarxa i allotjament](https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html#hosting-considerations). No s'han modificat automàticament el router ni el tallafoc.

La sala és de connexió directa per adreça: no hi ha directori públic, comptes d'usuari ni codis de sala amb matchmaking. La connexió real s'ha provat entre dos processos independents al mateix ordinador; queda pendent provar-la entre ordinadors i per Internet.

### Regles compartides i desconnexió

L'amfitrió simula conducció, topades, salts, trets, habilitats, regals, recollides i classificació. Els clients envien controls i peticions d'acció; no poden indicar posicions, inventari ni puntuació al servidor. El servidor associa cada petició al participant que l'ha enviat i valida l'estat de la cursa.

Els controls s'envien amb una freqüència objectiu de 30 Hz i l'estat de 20 Hz. Els estats es comprimeixen i es divideixen en fragments de fins a 1000 bytes per evitar datagrames grans. La versió inclou número de ronda i seqüència per descartar estats antics. Les accions, la sala, la confirmació de càrrega del circuit i els resultats finals utilitzen enviaments fiables. Els clients interpolen el moviment; encara no hi ha predicció ni compensació de latència per a connexions llunyanes.

En online, **Esc** obre opcions; la cursa continua i el teu trineu frena mentre tens el menú obert. Pots continuar o sortir de la sala. Si marxa un convidat durant la cursa, un bot continua amb el seu trineu i càrrega. Si marxa l'amfitrió, els convidats tornen al menú de modes amb un avís. No hi ha migració automàtica d'amfitrió ni entrada a mitja cursa. Una connexió que no respon té un temps d'espera de 8 segons.

Fitxers principals: Scripts/OnlineSession.cs (sala, transport i autoritat), Scripts/NetworkState.cs (estat i rèpliques), Scripts/DriveInput.cs (controls), Scripts/SessionMenu.cs (modes i sala). `--circuits-test` comprova els tres traçats; `--smoke-test --circuit=0`, `1` o `2` prova curses completes. `--online-host-test` i `--online-client-test`, executats simultàniament amb `--test-port=24676 --max-fps 60`, comproven una connexió real. Les proves de xarxa necessiten accés de xarxa local, sense l'aïllament del sandbox.

## Nadal català — tió, caganer, Reis i pessebre

Aquesta versió afegeix símbols del Nadal català amb conseqüències reals a la cursa, no només decoració.

### Tió de Nadal (a la pista)

- Hi ha **2 tions** a cada circuit, a mig carril, amb barretina, manta i un bastó clavat a la neu. El minimapa els mostra en marró amb barretina vermella.
- Si hi topes a més de 5 m/s: **"CAGA, TIÓ!"**. Deixa anar **3 regals** que surten volant cap endavant. Qui l'ha picat va a bon lloc per recollir-los, però són de tothom.
- La topada et frena (perds aproximadament la meitat de la velocitat). Decideix si val la pena.
- Després el tió **dorm 14 segons** (ulls tancats i "Zzz…") i no dona res. Alguns rivals també van a picar-lo.

### Caganer amagat

- Cada circuit té un **pessebre** a la banda exterior de la recta final: establia nevada, Maria i Josep, el nen, el bou i la mula, el riu de paper de plata, un pastor amb barretina i ovelles, i els **tres Reis d'Orient amb camells** de camí cap a l'estrella.
- Ajupit a la vora de la pista, prop del pessebre, hi ha el **caganer**. Passa-hi a tocar: **+2 regals**, un sol cop per cursa. El panell superior indica si ja l'has trobat. A la classificació, una barretina marca qui l'ha trobat.
- Els rivals de la màquina no el busquen: és un secret per als jugadors atents.

### Caixes sorpresa noves

| Habilitat | Efecte |
|---|---|
| Carbó | Deixa una trampa de carbó al darrere. Qui la trepitja s'atura 1,1 s i perd 1 regal, que queda a la pista. L'escut de gel en protegeix. Dura 30 s. |
| Regal dels Reis | Or, encens i mirra: **+3 regals** a l'instant. És molt més probable per a qui va **últim** i poc probable per al primer, per mantenir les curses ajustades. |

Les tres habilitats anteriors (bola de neu, escut i galetes) continuen igual. Els rivals deixen carbó quan tenen algú al darrere i fan servir el Regal dels Reis de seguida.

### Garatge

Tres personatges nous: **Caganer** (camisa blanca, faixa i barretina), **Tió** (amb cara, barretina i manta) i **Rei Melcior** (corona, capa i barba blanca). Els rivals porten Mare Noel, el Rei Melcior, el Tió i el Caganer. Totes les opcions tenen les mateixes prestacions.

### Estètica

- Cel de capvespre amb degradat, boira suau i resplendor (*glow*) a les llums.
- Neu que cau al voltant de la càmera.
- Garlandes de bombetes de colors que parpellegen entre els pals de la vora, a l'arc de sortida i als avets propers a la pista.
- HUD més compacte: el panell inferior ja no tapa el trineu. La caixa sorpresa mostra una icona per a cada habilitat i el so passa a la barra de controls.
- Sons sintetitzats nous: cops de bastó al tió, fanfara del caganer, carbó i Reis.

### Fitxers nous

- `Scripts/NadalArt.cs`: models del tió, caganer, Reis, camells, pessebre, barretina, estrelles i bombetes.
- `Scripts/NadalFeatures.cs`: el tió de la pista (`TioStation`) i la trampa de carbó (`CoalTrap`).
- `Scripts/RaceNadal.cs`: regles (cagar regals, carbó, caganer, sorteig ponderat de caixes).
- `Scripts/Atmosphere.cs`: cel, llum i neu que cau.
- `Scripts/RaceNadalChecks.cs`: proves i captures.

```text
godot --headless --path . --fixed-fps 60 -- --nadal-test
godot --path . --fixed-fps 60 -- --nadal-preview=0 --capture=PreviewPessebre.png   (0 pessebre, 1 tió, 2 caganer, 3 cursa)
```

`--nadal-test` comprova el tió, el caganer, el carbó, el Regal dels Reis, els pesos de les caixes, el reinici, la transmissió online d'aquests estats i la posició del pessebre als tres circuits.

El protocol online passa a la **versió 2**: tots els participants han de tenir aquesta versió. Les proves de connexió real entre dos processos (`--online-host-test` / `--online-client-test`) no s'han pogut executar en l'entorn on s'ha fet la millora; la versió anterior hi fallava igual. Cal tornar-les a passar en un ordinador normal.

Captures: PreviewPessebre.png, PreviewTio.png, PreviewCaganer.png, PreviewNadal.png i PreviewGarage-4/5/6.png.

## Sortida de pista i vores

Abans, en sortir de la calçada el trineu xocava contra un mur invisible: s'hi quedava enganxat mirant cap a fora, la velocitat queia de cop i, als viaductes, travessava les baranes.

- **A terra** hi ha un **marge de neu continu** a cada costat. Entre la calçada i el marge hi ha un **voral de neu tova**: la velocitat baixa *progressivament* fins a uns 19 m/s, hi ha una mica menys d'adherència, surt més neu dels patins i el HUD indica "FORA DE PISTA · NEU TOVA". El trineu enfila lleugerament el marge.
- **Als viaductes** el límit és la barana: el trineu ja no la travessa.
- **Topada amb la vora:** el rebot depèn de l'angle. De refilada gairebé no perds velocitat. De cara perds aproximadament la meitat, però el trineu es redreça paral·lel a la pista i se separa del marge, en lloc de quedar-hi enganxat. Hi ha esquitxada de neu, so, una petita sacsejada de càmera i, en topades fortes, l'avís "COMPTE AMB LA VORA!".
- Superar el límit de velocitat (voral, neu fonda, final d'un turbo) ara frena de manera progressiva i no d'un fotograma a l'altre.
- Els pals de llums, l'arc de sortida, els rètols i el caganer s'han mogut fora de la zona on es pot conduir, perquè el trineu no els travessi.

Fitxers: `Scripts/SleighEdge.cs` (xoc i rebot), `Scripts/SnowTrack.cs` (`EdgeLimit`, `Berm`, `BuildBerms`) i `Scripts/RaceEdgeChecks.cs`. Prova: `--edge-test`. Captura: `--edge-preview --capture=PreviewVora.png`.

## Vuit trineus a la pista

Ara sempre corren **8 trineus**: en local, tu contra 7 rivals; online, de **2 a 8 jugadors humans**, i la màquina ocupa les places lliures.

- La constant `Race.MaxRacers` (a `Scripts/Race.cs`) controla el nombre de corredors. La sala online, la graella, l'estat de xarxa, el HUD i la classificació se'n deriven.
- Graella de dues columnes i quatre files. El jugador local surt a la segona fila.
- Nous rivals: Gebre, Estel, Pastoret i Llum.
- La sala mostra les vuit places en dues columnes. La classificació final mostra les vuit files i ressalta la teva.
- L'estat de la cursa amb 8 trineus ocupa uns 9 KB de JSON, que comprimits queden en uns 2,3 KB (3 fragments de xarxa). És molt per sota dels límits del joc.
- El protocol online passa a la **versió 3**: tots els jugadors han de tenir aquesta versió.

La sala està configurada per a vuit corredors. L'amfitrió simula tota la cursa i distribueix l'estat amb una freqüència objectiu de 20 Hz. El rendiment depèn de l'ordinador i de la connexió de l'amfitrió; queda pendent validar vuit connexions reals simultànies, tant en xarxa local com per Internet.
