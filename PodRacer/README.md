# Santa Drift Racer

Versió de Santa Drift amb la sensació de velocitat dels jocs de curses de naus, mantenint tot l'ambient nadalenc (trineus, regals, tions, caganer, pessebre i circuits nevats).

## Vol i càmera de cursa

- **Trineus voladors.** Quan agafes velocitat, prem **W** o **↑** per pujar i **S** o **↓** per baixar. Al mòbil, arrossega la barra d'alçada. Pots pujar fins a 4,6 m. La resistència permet uns 6 segons de vol sostingut. Quan s'esgota, el trineu baixa i recupera la càrrega en 5 segons a terra. Els salts del circuit funcionen amb la seva pròpia física. Els rivals de la màquina volen automàticament amb la mateixa reserva.
- **Càmera de curses.** Càmera baixa i propera darrere del trineu, que s'allunya una mica amb la velocitat, puja quan els rens volen, s'inclina als revolts i vibra a tota velocitat (més a terra, menys en vol). El camp de visió s'eixampla amb la velocitat i el turbo.
- **Efectes de velocitat.** Línies de velocitat que passen a frec de la càmera a partir de mitja velocitat, més denses amb el turbo, i avís «ELS RENS S'ENLAIREN!».

Amb teclat, accelera amb **Espai** o **K**, gira amb **A/D** o **←/→**, frena amb **Q** o **J** i derrapa amb **Maj** o **L**.

Dins del joc, obre **Opcions › Controls** per consultar totes les tecles i **Opcions › Puntuació** per veure com els regals i les habilitats afecten el resultat.

Els paràmetres del vol són a `Assets/SantaDrift/Port/Core/Sleigh.cs` i els de la càmera a `Race.cs` i `Port/RuntimeSupport.cs` (`RacerCameraEffects`).

## Música

- **Wintry Quest**: menú, sala online, garatge, pausa i resultats.
- **Christmas Sprint**: compte enrere i cursa.

Les cançons són a `Assets/SantaDrift/Resources/Music/`, sonen en bucle i canvien amb una transició suau. Els controls de música, silenci i volum s'apliquen també a aquestes pistes. En tornar d'una pausa, la cançó de cursa continua des d'on era.

## Compilar

Els corredors agrupen les peces rígides del mateix material, respectant les articulacions dels animals i els models de l'alumnat. El recompte de renderitzadors depèn dels GLB actius. Les proves d’agrupació comparen la geometria i els materials abans i després del canvi. **Santa Drift → Validate racer batching and altitude** comprova geometria, animacions, canvis de regals, còpies del garatge i l'alçada remota.

Els convidats online suavitzen posició i rotació a cada imatge, amb una extrapolació màxima de 100 ms entre snapshots. Les recol·locacions grans continuen sent immediates. La recepció i l'enviament de xarxa es processen a `Update`, i la càmera dels convidats a `LateUpdate`, sense dependre del pas fix de física. L'amfitrió continua decidint el moviment i les col·lisions: el retard real de la connexió encara pot afectar la resposta dels convidats.

**Santa Drift → Validate online motion** comprova girs, passos per 360°, pauses en la recepció, recol·locacions, reinici de ronda i snapshots irregulars a 30/60/120 FPS. `SantaDrift.UnityDemo.EditorTools.OnlineMotionChecks.ValidateAndBuild` valida el moviment online i la música abans de compilar la versió web.

Obre aquesta carpeta a Unity Hub amb Unity **6000.6.10f1** i el mòdul WebGL. Per compilar i empaquetar el joc, tanca Unity i executa [`compila-tot.cmd`](../compila-tot.cmd) des de l'arrel. La versió web surt a [`santa-racer-web/`](../santa-racer-web/).

## Material per a l'alumnat

[Obre les instruccions de la pràctica](Assets/ALUMNAT/LLEGEIX-ME.txt).

| Carpeta | Què s'hi pot editar |
| --- | --- |
| `Assets/ALUMNAT/UI` | Imatges del menú, sales, garatge, HUD, controls tàctils, pausa i resultats, full d'estil i tipografies. |
| `Assets/ALUMNAT/MODELS` | Trineus, ornaments i paleta. |
| `Assets/ALUMNAT/PERSONATGES` | Els vuit GLB de partida dels personatges. |
| `Assets/ALUMNAT/ANIMALS` | Els tres animals de partida i els GLB o glTF dels animals nous. |
| `Assets/ALUMNAT/OBJECTES` | Regals, obstacles i decorat independent. |

Obre el QR de la teva carta per consultar les teves peces. Afegeix el GLB amb el nom `curs-cognom-nom-peça.glb` a la carpeta del model de partida. A `UI`, substitueix els PNG assignats mantenint-ne el nom i les dimensions. Unity incorpora els fitxers al catàleg quan els detecta. Torna a prémer **Play** després de cada canvi.


El garatge té tres selectors, **Personatge**, **Trineu** i **Animal**. Hi ha deu conductors disponibles i a la graella sempre hi ha vuit trineus. El circuit local es tria al menú principal. Les peces de pista, els prefabs del mapa i els traçats són recursos interns a `Assets/SantaDrift/Circuits`.

Per afegir un animal, desa un GLB o glTF amb un nom propi a `Assets/ALUMNAT/ANIMALS`, per exemple `animal-guineu.glb`. Unity l’incorpora al selector **Animal** amb el nom del fitxer. En una partida en línia veuràs el teu animal nou i els altres jugadors el veuran com una parella de rens.

Exporta el trineu complet, amb la carrosseria, els patins i els ornaments, en un sol GLB. Fes servir el sufix `trineu-classic`, `trineu-esportiu` o `trineu-caramel` i desa'l a `Assets/ALUMNAT/MODELS/Trineus`. El joc conserva la geometria i els colors dels lliuraments amb prefix. Els trineus de partida fan servir els colors del corredor a les caselles reservades de la paleta.

Per triar el nom d'un personatge, desa un `.txt` amb el mateix nom base que el seu `.glb` a `Assets/ALUMNAT/PERSONATGES`. Escriu el nom en una sola línia, fins a 32 caràcters. El sufix del GLB determina quin lloc ocupa el model al garatge. La [guia de l'alumnat](https://santa-drift-racer.pages.dev/guia/) pot generar el TXT.

Per provar la interfície, executa **Santa Drift › Alumnat › Proves de la interfície**. Unity obre l'escena `ProvesUI`. Prem **Play**, selecciona una pantalla a la finestra de proves i comprova el resultat a **Game**. Si modifiques un PNG, surt de Play i torna-hi a entrar.

A **Cursa · HUD**, usa el selector **Resistència de vol** per revisar els estats **Plena**, **Mitja**, **Esgotada** i **Recarregant**. Els PNG de la barra són `resistencia-vol-fons.png`, `resistencia-vol-carrega.png` i `resistencia-vol-carrega-recarregant.png`, tots de 448 × 12 px. Tria **En joc** per tornar als valors de la cursa.

Activa **Redistribueix els botons** i arrossega'ls directament a **Game**. Desactiva l'edició per comprovar que continuen funcionant al lloc nou. Amb **Mostra els controls tàctils** pots editar la distribució mòbil per separat. **Desa la distribució** crea `Assets/ALUMNAT/UI/distribucio-ui.json`, que el joc aplica quan torna a carregar la interfície. Lliura'l amb els PNG.

Descomprimeix el [paquet de l'aula](../carpeta-alumnat-santa-drift.zip) i obre `COMENCA-AQUI.md`. La plantilla de Blender proporciona vuit referències de personatge i tres d'animal. Les referències d'interfície són a `plantilla-ui/guia-ui-menu.png` i `plantilla-ui/guia-ui-cursa.png`.
