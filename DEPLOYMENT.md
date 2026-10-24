# Santa Drift web

- Joc públic: **https://santa-drift-xavikai.netlify.app/**
- Projecte de Netlify: `santa-drift-xavikai`
- ID del lloc: `295a9c01-f75a-488c-a2b0-5368073d1176`
- Repositori privat: https://github.com/xavikai/santa-drift
- Projecte Godot (versió original): `Godot/`
- Codi Unity: `Unity/` (Unity 6000.4.9f1, URP 17.4).
- Directori publicat: `web/`. Conté només el joc per navegador; el codi font no es publica al lloc web.

## Actualitzar el joc

1. Obre la carpeta `Unity/` a Unity. Executa **Santa Drift → Prepare full game**, **Validate migrated game** i **Build Web**. Això genera `Unity/Builds/Web`. En batch, `SantaDrift.UnityDemo.EditorTools.MigrationBuild.ValidateAndBuild` fa els tres passos. També pots tancar Unity i executar `Unity/work/build-web.cmd`, que fa els tres passos i el pas 2.
2. Des de l'arrel del repositori, executa `node tools/package-web.mjs`. També pots indicar una altra carpeta d'exportació com a primer argument.
3. Revisa i puja els canvis de codi i `web/` a GitHub.
4. Amb el compte de Netlify autenticat, executa:

   ```powershell
   npx.cmd --yes netlify-cli@latest deploy --prod --no-build --dir web --site 295a9c01-f75a-488c-a2b0-5368073d1176
   ```

El desplegament actual és manual des de la CLI; pujar un commit a GitHub no recompila Unity ni publica automàticament el joc.

## Fitxers i càrrega

El preparador comprimeix amb gzip les dades, el codi JavaScript del motor i el WebAssembly, i comprova que es puguin descomprimir sense modificar-ne cap byte. La primera exportació passa d'uns 40,2 MB a 11,9 MB per a aquests tres fitxers.

`web/_headers` declara `Content-Encoding: gzip` i els tipus MIME corresponents, inclòs `application/wasm`. Cal conservar aquests encapçalaments; els fitxers `.gz` no funcionen correctament servits amb un servidor que els ignori. La configuració permet revalidar els fitxers quan es publica una versió nova.

El joc inclou cursa local amb set rivals i sales online de 2 a 8 humans. Cal un navegador amb WebGL 2. Es juga amb teclat a l'ordinador i amb controls tàctils al mòbil o la tauleta (en horitzontal).

## Sales online a Cloudflare

El servidor WebSocket funciona a **https://santa-drift-rooms.carrotrevoltstudio.workers.dev**. `/health` comprova el servei. El client connecta amb `wss://santa-drift-rooms.carrotrevoltstudio.workers.dev/room/CODI`.

`online/worker.mjs` usa un Durable Object SQLite per sala. `online/room-protocol.mjs` aplica identitats, límit de vuit places, preparació, càrrega, circuit aleatori, inici, missatges i desconnexions. L'amfitrió executa la simulació; el servei retransmet entrades i snapshots. No és un servidor autoritatiu independent i no evita que un amfitrió manipuli la simulació.

Amb Wrangler autenticat al compte existent:

```powershell
node online/protocol.test.mjs
node online/live-check.mjs
npx.cmd --yes wrangler@latest deploy --config online/wrangler.jsonc
```

La prova live crea una sala temporal amb vuit connexions reals i la tanca. El servei accepta l'origen de Netlify i localhost per desenvolupament. Si canvies de domini, actualitza els orígens a `worker.mjs`. Si canvies de servei, modifica `online/endpoint.txt` i recompila Unity.

L'amfitrió ha de mantenir la pestanya oberta. Unity permet executar-se en segon pla, però el navegador encara pot alentir o suspendre pestanyes ocultes. No hi ha migració d'amfitrió ni reconnexió. Les quotes i els costos del compte de Cloudflare continuen aplicant-se; no s'ha canviat de pla.
