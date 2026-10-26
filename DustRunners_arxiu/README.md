# Dust Runners

Versió de **Santa Drift** ambientada en un planeta desert: curses de naus remolcades per dos motors, en canyons de sorra, amb turbos, habilitats i cèl·lules d'energia. És un disseny original: no fa servir noms, personatges ni naus de cap franquícia.

Projecte Unity **6000.4.9f1** (URP 17.4) amb la mateixa base que `../Unity`: interfície UI Toolkit, controls tàctils per al mòbil i sales online de 2 a 8 persones.

## Què canvia respecte de Santa Drift

| Santa Drift | Dust Runners |
|---|---|
| Trineu amb rens o huskies | Nau amb dos motors: turbines bessones o reactors de plasma |
| Pare Noel, Mare Noel, elf… | Set pilots originals: Rex Corva, Nia Sol, Bram Tokk, Unitat K-7, Zix Ollo, Mara Vent i Gorran |
| Regals (càrrega i munició) | Cèl·lules d'energia |
| Tió | Contenidor de subministrament: si hi topes, deixa anar 3 cèl·lules |
| Caganer amagat prop del pessebre | Relíquia amagada prop de les ruïnes antigues (+2) |
| Bola de neu, escut, galetes, carbó, Regal dels Reis | Pols iònic, escut deflector, postcombustió, mina, paquet de cèl·lules |
| Neu fonda, gel, boles de neu, ninots | Sorra tova, salinar, roques rodants, pilars de roca |
| Viaducte Polar, Bosc dels Rens, Poble de Nadal | Canyó Roig, Mar de Dunes, Port de Sal |
| Cel de capvespre i neu | Cel del desert, altiplans, cactus, cases de tova i pols al vent |
| Campanetes i melodia nadalenca | Brunzit dels motors i música de sintetitzador |

Les regles, el circuit, la física i el protocol online són els mateixos. Les opcions del hangar tenen el mateix nombre de valors que el garatge de Santa Drift perquè el servidor de sales les accepti. El codi intern conserva els noms de classe de Santa Drift (`Sleigh`, `TioStation`…) per poder compartir millores entre les dues versions.

## Compilar

Tanca Unity i executa `work/build-web.cmd`. Valida, compila la versió web i l'empaqueta a `../dust-runners-web`. El resultat queda a `work/build-status.txt` i el registre a `work/unity-build.log`.

Per jugar online des d'un domini nou cal afegir-lo als orígens permesos a `../online/worker.mjs` i tornar a desplegar el servidor (vegeu `../DEPLOYMENT.md`).
