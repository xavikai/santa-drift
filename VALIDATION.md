# Validació de la migració Unity — 24/10/2026

- Unity 6000.4.9f1 / URP 17.4: compilació WebGL correcta.
- `MigrationBuild.Validate`: vuit corredors; tres curses completes de tres voltes; salts i aterratges de tots els corredors; classificació per temps menys regals; càrrega inicial, cost del tret i tres regals caiguts; cinc habilitats independents, carbó i escut; tions i caganer; serialització de vuit corredors i quinze caixes. PASS.
- `node online/protocol.test.mjs`: límit de places, preparació i càrrega de tots, circuit aleatori, identitats, límits d'entrada, snapshots només de l'amfitrió i desconnexions. PASS.
- `node online/live-check.mjs`: vuit clients WebSocket reals a Cloudflare, novè rebutjat, inici compartit, snapshots als set convidats i tancament. PASS. Aquesta prova no executa vuit jocs Unity.
- Dos jocs Unity oberts al navegador des del domini públic de Netlify: sala compartida, preparació, circuit aleatori Poble de Nadal, compte enrere i sincronització. El convidat rep centenars de snapshots, accelera fins a 27,5 m/s, recull regals i dispara gastant-ne un. Sense errors de consola. En tancar el convidat, l'amfitrió continua amb una persona i vuit corredors.
- Garatge al navegador: selecció de personatge i canvi de rens a huskies; canvi de circuit. Correcció de l'orientació del rètol i dels símbols dels botons.
- `dotnet build --no-restore`: projecte Godot correcte, zero errors; advertiment preexistent CS0108 de `CoalTrap.Owner`.
- Empaquetat gzip amb comprovació de descompressió byte a byte. Els fitxers publicats es comproven contra l'exportació local, inclosos tipus MIME i Content-Encoding.

Correcció posterior dels controls: comprovació de gir esquerra/dreta respecte del vector dret de la càmera Unity, tant amb conducció normal com amb derrapatge i amb les entrades remotes que usa l'online. El teclat i els convidats comparteixen el mateix mapatge. El garatge disposa d'una càmera de presentació independent del circuit, amb vista giratòria de personatge, trineu i animals a la dreta dels controls.

Limitacions: validació multijugador de joc amb dues instàncies al mateix ordinador, encara pendent una sessió llarga amb persones en xarxes diferents. La simulació depèn de l'amfitrió; no hi ha migració d'amfitrió ni reconnexió. El navegador pot suspendre una pestanya oculta. No s'ha fet una prova de càrrega sostinguda ni una auditoria contra trampes.

# Interfície UI Toolkit i mòbil — 24/10/2026

- La interfície IMGUI (`OnGUI`) s'ha substituït per UI Toolkit: menú, sala online, garatge amb vista 3D giratòria, HUD, pausa, opcions online i resultats.
- Recuperat de la versió Godot: cel de capvespre, més neu, minimapa amb acceleradors, salts, caixes, tions, carbó i pessebre, comptador del caganer, icones d'habilitat, taula de resultats per columnes, missatges i compte enrere, i tria de circuit al menú.
- `MigrationBuild.Validate`: totes les comprovacions anteriors, més full d'estils, tema, fonts, cel i entrada tàctil (gir, accelerador automàtic, fre i derrapatge). PASS. Compilació WebGL correcta.
- Proves al navegador amb Chromium (emulació de mòbil 844×390 en horitzontal amb tacte real i d'ordinador 1280×720): menú, garatge, cursa amb tacte multitoc (gir + derrapatge simultanis, impuls, tret de regal), pausa i sala online. Dos mòbils en una mateixa sala amb el protocol de sales real executat localment: creació, entrada amb codi pel teclat del mòbil, preparats, inici, snapshots al convidat i controls tàctils del convidat.
- Pendent: prova en telèfons reals (iOS Safari i Android Chrome) i amb persones en xarxes diferents.
