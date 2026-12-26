# Dependências de compilação

Coloque aqui `ScriptHookVDotNet3.dll` da mesma distribuição SHVDNE escolhida para compilar o plugin. O arquivo local é ignorado pelo Git e não é incluído no pacote de distribuição.

O projeto usa a API Enhanced v3, versão 3.9 ou posterior. Para usar outro arquivo, informe `-ApiReferencePath` a `scripts/Build-Plugin.ps1` ou configure `ScriptHookVDotNetApiPath` no MSBuild.


## LemonUI

LemonUI.SHVDN3 2.2.0 e uma dependencia NuGet fixada para os menus do plugin. Build-Plugin baixa o pacote para .nuget/packages e inclui a DLL de runtime e a licenca MIT em cada artefato. Instale LemonUI.SHVDN3.dll ao lado de LumenSante.dll na pasta scripts do jogo.
