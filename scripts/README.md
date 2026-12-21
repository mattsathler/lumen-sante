# Scripts

- `Build-Plugin.ps1`: compila Enhanced ou Legacy e atualiza `artifacts/<Edition>` com DLL, assets, instruções e manifest. Aceita `-DotNet` e `-ApiReferencePath`.
- `Validate-Startup.ps1`: compila e executa as verificações gerenciadas em `tests/LumenSante.StartupChecks`. Aceita `-DotNet`.
- `Export-PhoneArtwork.ps1`: exporta camadas PNG estáticas a partir de `Assets/phone/`.
- `Preview-CharacterHud.ps1`: gera uma prévia do editor sem iniciar o GTA. Aceita `-View` e `-Output`.

Os resultados gerados ficam em `artifacts/`, ignorado pelo Git. Esses comandos não validam o comportamento de natives no GTA.
