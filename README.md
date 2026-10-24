# Santa Drift

Joc de curses de trineus nadalencs. **Juga sense instal·lar res: https://santa-drift-xavikai.netlify.app/**

El repositori conté dues versions del joc, cadascuna en una carpeta independent:

| Carpeta | Contingut |
|---|---|
| [`Godot/`](Godot/README.md) | Projecte original amb **Godot 4.7.2 .NET (C#)**. Obre `Godot/project.godot` a Godot. |
| [`Unity/`](Unity/README.md) | Versió per al navegador amb **Unity 6000.4.9f1 i URP 17.4**. Afegeix la carpeta `Unity/` a Unity Hub. |

Carpetes compartides a l'arrel:

- `online/`: servidor de sales online (Cloudflare Workers) que fa servir la versió Unity.
- `web/`: exportació web publicada a Netlify.
- `tools/`: scripts de migració (Godot → Unity) i d'empaquetat web.

Vegeu [`DEPLOYMENT.md`](DEPLOYMENT.md) per publicar el joc i [`VALIDATION.md`](VALIDATION.md) per a l'última validació.
