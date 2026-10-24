# Santa Drift amb Unity

Unity **6000.4.9f1**, C# i **Universal Render Pipeline 17.4**. Joc públic: **https://santa-drift-xavikai.netlify.app/**. Ordinador amb teclat i navegador amb WebGL 2.

## Jugar

En local, tria un dels tres circuits i personalitza personatge, color, trineu, acabat, adorn i animals. Hi ha set rivals amb IA.

En online, crea una sala i comparteix el codi. Els altres jugadors entren amb el codi, tothom marca **Ja estic a punt** i l'amfitrió comença. De 2 a 8 humans, amb IA a les places lliures. El circuit és aleatori i la cursa espera que tots l'hagin carregat. L'amfitrió simula la cursa i ha de mantenir el joc obert. Si surt un convidat, el substitueix la IA; si surt l'amfitrió, la sala es tanca. No hi ha migració d'amfitrió ni reconnexió a mitja cursa.

| Tecla | Acció |
|---|---|
| WASD / fletxes | Accelerar, frenar i girar |
| Espai + gir | Derrapar; deixar anar activa l'impuls |
| Espai en vol | Truc amb impuls en aterrar |
| E | Disparar un regal de la càrrega |
| F | Usar l'habilitat independent de la caixa sorpresa |
| R | Recol·locar |
| M / N / + / − | So, música i volum |
| Esc | Pausa local o menú online |

Comences amb **20 regals**, cada tret en gasta un i un impacte fa caure fins a tres regals recuperables. Guanya el menor **temps d'arribada − regals entregats**, després de tres voltes. Inclou contactes entre trineus, tres nivells de derrapatge, salts, peralts, gel, neu fonda, acceleradors, obstacles, boles de neu, escuts, galetes, carbó, regals dels Reis, tions i caganer. Art procedural i sons originals; sense recursos de Nintendo.

## Desenvolupar i compilar

Afegeix aquesta carpeta a Unity Hub. L'escena és `Assets/SantaDrift/Scenes/PolarSprint.unity`. El menú **Santa Drift → Prepare full game** regenera l'escena completa; **Validate migrated game** comprova les mecàniques i simula els tres circuits amb vuit corredors. **Build Web** genera `Builds/Web`.

Per validar i compilar en mode batch, executa el mètode `SantaDrift.UnityDemo.EditorTools.MigrationBuild.ValidateAndBuild`. El resum de validació queda a `work/migration-validation.txt`.

`python serve.py --port 5198` serveix l'exportació a `http://127.0.0.1:5198/`. `?qa=1` mostra l'estat de diagnòstic; `?autoplay=1&circuit=2` activa conducció automàtica per provar un circuit (0–2).

## Codi migrat i xarxa

`Port/Core` conserva les regles i l'art procedural de vint fitxers del projecte original. `Port/EngineMath`, `EngineNodes` i `EngineMeshes` adapten aquest codi a Unity. El namespace `Godot` d'aquesta capa és vocabulari de compatibilitat: el joc publicat executa Unity, sense carregar el motor ni l'SDK de Godot. `tools/migrate-core.mjs` regenera les còpies; revisa els canvis abans de tornar-lo a executar.

`FullRaceBootstrap` proporciona l'entrada, interfície i HUD. `OnlineSession` usa WebSocket segur, el connector JavaScript del navegador i snapshots de la simulació de l'amfitrió. El servei és a `../online` i l'adreça s'incorpora a l'escena des d'`../online/endpoint.txt`. No hi ha claus privades al client.

Les antigues classes `DemoRace` i les comprovacions de quatre corredors es conserven com a referència de la primera prova. Per preparar i validar el joc actual fes servir els menús de migració completa.

Vegeu [`../DEPLOYMENT.md`](../DEPLOYMENT.md) per publicar a Netlify i Cloudflare.
