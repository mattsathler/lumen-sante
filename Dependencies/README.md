# Dependências de compilação

Coloque aqui `ScriptHookVDotNet3.dll` da mesma distribuição SHVDNE escolhida para compilar o plugin. O arquivo local é ignorado pelo Git e não é incluído no pacote de distribuição.

O projeto usa a API Enhanced v3, versão 3.9 ou posterior. Para usar outro arquivo, informe `-ApiReferencePath` a `scripts/Build-Plugin.ps1` ou configure `ScriptHookVDotNetApiPath` no MSBuild.
