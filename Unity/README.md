# Santa Drift amb Unity

Unity **6000.4.9f1**, C# i **Universal Render Pipeline 17.4**. Joc públic: **https://santa-drift-xavikai.netlify.app/**. Es juga des de l'ordinador (teclat) i des del mòbil o la tauleta (pantalla tàctil, en horitzontal). Cal un navegador amb WebGL 2.

## Jugar

En local, tria un dels tres circuits al menú o al garatge i personalitza personatge, color, trineu, acabat, adorn i animals. La vista 3D del garatge es gira arrossegant-la. Hi ha set rivals amb IA.

En online, crea una sala i prem **Comparteix el codi**: al mòbil s'obre el menú de compartir del sistema i a l'ordinador es copia un enllaç del tipus `…/?sala=CODI`, que porta directament a la sala. Els altres jugadors entren amb el codi, tothom marca **Estic preparat** i l'amfitrió comença. De 2 a 8 humans, amb IA a les places lliures. El circuit és aleatori i la cursa espera que tots l'hagin carregat. L'amfitrió simula la cursa i ha de mantenir el joc obert. Si surt un convidat, el substitueix la IA; si surt l'amfitrió, la sala es tanca. No hi ha migració d'amfitrió ni reconnexió a mitja cursa.

| Teclat | Mòbil | Acció |
|---|---|---|
| W / amunt | GAS (dreta) | Accelerar |
| S / avall | FRENA | Frenar |
| A, D / fletxes | inclinar el mòbil com un volant, o fletxes a l'esquerra | Girar |
| Espai + gir | DERRAPA (mantenir) + gir; derrapar també accelera | Derrapar; deixar anar activa l'impuls |
| Espai en vol | DERRAPA a l'aire | Truc amb impuls en aterrar |
| E | botó del regal (mostra la càrrega) | Disparar un regal |
| F | botó de la caixa sorpresa | Usar l'habilitat |
| R | botó de recol·locar | Recol·locar |
| M / N / + / − | botons del menú i de la pausa | So, música i volum |
| Esc | botó de pausa | Pausa local o menú online |

### Mòbil

- **Inclinació (per defecte).** Es gira inclinant el mòbil com un volant. Amb el polze esquerre es derrapa i es frena; amb el dret s'accelera i es llancen regals. La barra petita sobre el velocímetre mostra el gir. Al menú i a la pausa hi ha **CONTROLS** (inclinació o botons), **SENSIBILITAT** (baixa, mitjana o alta) i, a la pausa, **CENTRA EL VOLANT** per fixar com a recta la posició actual del mòbil. Si el mòbil no dona la inclinació, el joc passa sol a les fletxes.
- **Botons.** Fletxes a l'esquerra; GAS, DERRAPA, FRENA, regal i habilitat a la dreta.
- **Pantalla completa.** Al primer toc el joc es posa a pantalla completa i en horitzontal (Android i navegadors compatibles). A l'iPhone, Safari no ho permet: s'ha d'afegir a la pantalla d'inici (Comparteix › Afegeix a la pantalla d'inici) i obrir-lo des de la icona. El `manifest.webmanifest` fa que també s'obri a pantalla completa si s'instal·la a Android.
- A l'iPhone, el primer toc demana permís per llegir el moviment del mòbil; cal acceptar-lo per girar inclinant.

Comences amb **20 regals**, cada tret en gasta un i un impacte fa caure fins a tres regals recuperables. Guanya el menor **temps d'arribada − regals entregats**, després de tres voltes. Cada circuit té **dues bifurcacions** (com al Mario Kart): la calçada s'eixampla i una illa de roca la divideix en el **camí alt** (pont amb barana, dos turbos i un salt al final on es pot fer truc) i el **camí baix** (vall o gorja entre parets, amb més regals per recollir i neu fonda). La pista fa 40 m d'ample (60 m a les bifurcacions). Inclou contactes entre trineus, tres nivells de derrapatge, salts, peralts, gel, neu fonda, acceleradors, obstacles, boles de neu, escuts, galetes, carbó, regals dels Reis, tions i caganer. Art procedural, sons originals i fonts lliures (Lilita One i Atkinson Hyperlegible, llicència OFL).

## Interfície (UI Toolkit)

Tota la interfície fa servir **UI Toolkit** en temps d'execució; no hi ha `OnGUI` ni Canvas.

- `Assets/SantaDrift/Scripts/UI/GameUI.cs`: menú, sala online, garatge, HUD, pausa, resultats i controls tàctils. Crea el `UIDocument` i el `PanelSettings` per codi.
- `Assets/SantaDrift/Scripts/UI/UiIcons.cs`: icones, minimapa i barra de derrapatge dibuixats amb `Painter2D`.
- `Assets/SantaDrift/Resources/UI/SantaDrift.uss`: estils. La classe `.touch` a l'arrel adapta mides i disposició a la pantalla tàctil.
- `Assets/SantaDrift/Scripts/UI/WebPlatform.cs` i `Assets/Plugins/WebGL/SantaDriftPlatform.jslib`: teclat del mòbil (diàleg del navegador), compartir, detecció del tacte i pantalla completa.

La referència del panell és 1280×720 amb teclat i 960×540 amb pantalla tàctil (mode *Expand*). Els controls tàctils llegeixen tots els dits a la vegada i alimenten `Godot.Input.Virtual`, de manera que el codi del joc els rep igual que les tecles. La inclinació arriba com a gir analògic per `Godot.Input.VirtualSteer` (de −1 a 1), que el joc fa servir quan no es prem cap tecla de gir.

Paràmetres útils a l'adreça: `?touch=1` força els controls tàctils a l'ordinador (es poden provar amb el ratolí), `?buttons=1` comença amb les fletxes en lloc de la inclinació, `?keyboard=1` els amaga, `?sala=CODI` obre la sala amb el codi, `?qa=1` mostra l'estat de diagnòstic i `?autoplay=1&circuit=2` activa la conducció automàtica (0–2).

## Desenvolupar i compilar

Afegeix aquesta carpeta a Unity Hub. L'escena és `Assets/SantaDrift/Scenes/PolarSprint.unity`. El menú **Santa Drift → Prepare full game** regenera l'escena completa; **Validate migrated game** comprova les mecàniques, els recursos de la interfície i els controls tàctils, i simula els tres circuits amb vuit corredors. **Build Web** genera `Builds/Web`.

Per compilar sense obrir l'editor, tanca Unity i executa `work/build-web.cmd`: valida, compila la versió web i, si hi ha Node, l'empaqueta a `../web`. El resultat queda a `work/build-status.txt` i el registre a `work/unity-build.log`.

`python serve.py --port 5198` serveix l'exportació a `http://127.0.0.1:5198/`.

## Codi migrat i xarxa

`Port/Core` conserva les regles i l'art procedural de vint fitxers del projecte Godot (`../Godot/Scripts`). `Port/EngineMath`, `EngineNodes` i `EngineMeshes` adapten aquest codi a Unity. El namespace `Godot` d'aquesta capa és vocabulari de compatibilitat: el joc publicat executa Unity, sense carregar el motor ni l'SDK de Godot. `Port/RuntimeSupport.cs` conté l'ambientació (cel de capvespre `Resources/Sky/WinterSky.shader`, boira, llum i neu). `../tools/migrate-core.mjs` regenera les còpies; revisa els canvis abans de tornar-lo a executar.

`OnlineSession` usa WebSocket segur, el connector JavaScript del navegador i snapshots de la simulació de l'amfitrió. El servei és a `../online` i l'adreça s'incorpora a l'escena des d'`../online/endpoint.txt`. No hi ha claus privades al client.

Les antigues classes `DemoRace` i `RaceHud` es conserven com a referència de la primera prova. Per preparar i validar el joc actual fes servir els menús de migració completa.

Vegeu [`../DEPLOYMENT.md`](../DEPLOYMENT.md) per publicar a Netlify i Cloudflare.
