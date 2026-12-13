# Lumen Santé

Recomeço do Lumen Santé para GTA V Enhanced, sem RAGE Plugin Hook. O primeiro recorte contém apenas o início e o encerramento do plantão.

A organização do planejamento está em [Docs/README.md](Docs/README.md). A primeira milestone definida é [Plugin Start](Docs/milestones/planejadas/plugin-start.md); o código existente continua sendo apenas um protótipo anterior de início do plantão.

## Estrutura e build

O código fica dividido em `src/LumenSante/Plugin.cs` (entrada) e `src/LumenSante/ShiftStart.cs` (interação). O build produz uma DLL única; o código-fonte não precisa ser monolítico.

1. Instale o SDK do .NET com suporte a projetos `net48` e o .NET Framework 4.8 Developer Pack.
2. Coloque `ScriptHookVDotNet3.dll` da versão instalada do ScriptHookVDotNet Enhanced em `Dependencies/`.
3. Execute `dotnet build src/LumenSante/LumenSante.csproj -c Release`.
4. Copie `src/LumenSante/bin/Release/net48/LumenSante.dll` para a pasta `scripts` do GTA V Enhanced.

No jogo, instale versões compatíveis do Script Hook V e ScriptHookVDotNet Enhanced. Use a DLL de API e o runtime da mesma distribuição.

## Primeiro recorte

No modo história, vá ao ponto `(354, -1397, 32)` do hospital usado no projeto anterior. Pressione **E** a até 1,25 m para iniciar ou encerrar o plantão.

O ponto fica no interior customizado do projeto anterior. A instalação e a compatibilidade desse mapa com o Enhanced ainda precisam ser verificadas. Sem o mapa, o ponto pode estar inacessível.

Não há persistência, equipe ou pacientes nesta etapa. O estado do plantão volta a `fora de serviço` ao recarregar o script.

## Origem da coordenada

`lspdfr-lumensante/lumen-sante/Gameplay/HospitalShift.cs`: `ShiftPoint = (354, -1397, 32)` e `ShiftInteractionDistanceSquared = 1.25²`.
