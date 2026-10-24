# Validació de la migració Unity — 24/10/2026

- Unity 6000.4.9f1 / URP 17.4: compilació WebGL correcta.
- `MigrationBuild.Validate`: vuit corredors; tres curses completes de tres voltes; salts i aterratges de tots els corredors; classificació per temps menys regals; càrrega inicial, cost del tret i tres regals caiguts; cinc habilitats independents, carbó i escut; tions i caganer; serialització de vuit corredors i quinze caixes. PASS.
- `node online/protocol.test.mjs`: límit de places, preparació i càrrega de tots, circuit aleatori, identitats, límits d'entrada, snapshots només de l'amfitrió i desconnexions. PASS.
- `node online/live-check.mjs`: vuit clients WebSocket reals a Cloudflare, novè rebutjat, inici compartit, snapshots als set convidats i tancament. PASS. Aquesta prova no executa vuit jocs Unity.
- Dos jocs Unity oberts al navegador des del domini públic de Netlify: sala compartida, preparació, circuit aleatori Poble de Nadal, compte enrere i sincronització. El convidat rep centenars de snapshots, accelera fins a 27,5 m/s, recull regals i dispara gastant-ne un. Sense errors de consola. En tancar el convidat, l'amfitrió continua amb una persona i vuit corredors.
- Garatge al navegador: selecció de personatge i canvi de rens a huskies; canvi de circuit. Correcció de l'orientació del rètol i dels símbols dels botons.
- `dotnet build --no-restore`: projecte Godot correcte, zero errors; advertiment preexistent CS0108 de `CoalTrap.Owner`.
- Empaquetat gzip amb comprovació de descompressió byte a byte. Els fitxers publicats es comproven contra l'exportació local, inclosos tipus MIME i Content-Encoding.

Limitacions: validació multijugador de joc amb dues instàncies al mateix ordinador, encara pendent una sessió llarga amb persones en xarxes diferents. La simulació depèn de l'amfitrió; no hi ha migració d'amfitrió ni reconnexió. El navegador pot suspendre una pestanya oculta. No s'ha fet una prova de càrrega sostinguda ni una auditoria contra trampes.
