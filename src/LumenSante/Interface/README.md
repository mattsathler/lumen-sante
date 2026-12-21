# Interface

Os arquivos continuam no namespace `LumenSante.Interface`. As subpastas organizam a responsabilidade visual e não alteram nomes públicos nem o contrato do plugin.

- `CharacterSelection/`: editor de médicos, ícones de campos e layout do menu.
- `Development/`: menus e ferramentas de diagnóstico para desenvolvimento.
- `Hud/`: HUDs de estado do médico.
- `Phone/Core/`: moldura, shell, renderer e elementos comuns aos apps.
- `Phone/Agenda/`, `Phone/Lshp/`, `Phone/MazeBank/`, `Phone/Ride4u/` e `Phone/Ulsa/`: arte específica de cada app.
- `Shared/`: rasterização, preparo de texturas e componentes visuais reutilizados.

O SDK inclui os arquivos C# recursivamente pelo projeto `LumenSante.csproj`. `scripts/Preview-CharacterHud.ps1` lê diretamente os arquivos de `CharacterSelection/` e `Shared/` para gerar a prévia fora do jogo.
