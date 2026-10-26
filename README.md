# Santa Drift

Joc de curses de trineus nadalencs. **Juga sense instal·lar res: https://santa-drift-xavikai.netlify.app/**

El repositori conté les versions del joc, cadascuna en una carpeta independent:

| Carpeta | Contingut |
|---|---|
| [`Godot/`](Godot/README.md) | Projecte original amb **Godot 4.7.2 .NET (C#)**. Obre `Godot/project.godot` a Godot. |
| [`Unity/`](Unity/README.md) | Versió per al navegador (ordinador i mòbil) amb **Unity 6000.4.9f1 i URP 17.4** i interfície UI Toolkit. Afegeix la carpeta `Unity/` a Unity Hub. |
| [`PodRacer/`](PodRacer/README.md) | **Dust Runners**: versió ambientada en un planeta desert, amb naus de dos motors. Mateixa base que `Unity/`. |

Carpetes compartides a l'arrel:

- `online/`: servidor de sales online (Cloudflare Workers) que fa servir la versió Unity.
- `web/`: exportació web de Santa Drift publicada a Netlify.
- `dust-runners-web/`: exportació web de Dust Runners (encara no publicada).
- `tools/`: scripts de migració (Godot → Unity) i d'empaquetat web.

Vegeu [`DEPLOYMENT.md`](DEPLOYMENT.md) per publicar el joc i [`VALIDATION.md`](VALIDATION.md) per a l'última validació.
