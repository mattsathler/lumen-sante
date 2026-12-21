# Eclipse Hospital · GTA V Legacy

O hospital Eclipse e a navegação pedestre foram validados no modo história do GTA V Legacy. A versão 1.5 foi validada no jogo. A versão 1.6 inclui os ajustes de consultórios e população aceitos no encerramento de Hospital Anchors. Ela cobre a garagem, os acessos externos, os pisos até o terceiro andar e uma rede independente na cobertura. A integração do elevador com a cobertura ficou para uma milestone futura.

## Instalação

Use o OpenIV com ASI Loader e OpenIV.asi ativos, com o jogo fechado. Escolha um dos pacotes em `artifacts/Eclipse`.

| Situação | Pacote | Conteúdo |
|---|---|---|
| Eclipse já registrado como `eclipse_hosptial` com o mesmo interior | `EclipseNavLegacy.oiv` 1.6 | Célula de navegação |
| Instalação inicial ou atualização de versões anteriores | `EclipseLegacy.oiv` 1.6 | Célula, DLC de modo história e registro em dlclist.xml |

1. Guarde cópias dos arquivos existentes em `mods/x64f.rpf` e, para o pacote completo, `mods/update/update.rpf` e `mods/update/x64/dlcpacks/eclipse_hosptial/dlc.rpf`. Anote quais estavam ausentes.
2. No OpenIV, use **Copy to mods folder** para os RPF acima que faltarem. Em **Tools → Package Installer**, abra o OIV e selecione **mods folder**. A célula substituída fica em `x64f.rpf/levels/gta5/navmeshes0.rpf/navmesh[105][126].ynv`. Outras alterações nessa célula precisam ser conciliadas antes da instalação.
3. No pacote completo, confira uma única entrada `dlcpacks:/eclipse_hosptial/` em `mods/update/update.rpf/common/data/dlclist.xml`.
4. Abra o modo história e vá a **(-681.37, 312.39, 82.09)**. Se faltar o hospital, confira o carregador, o registro e o DLC.
5. Para remover, feche o jogo. Restaure os RPF salvos ou retire de mods as cópias criadas só para esta instalação. No pacote completo, retire também a pasta do DLC criada. Se houver alterações posteriores em outros mods, restaure apenas a célula do backup e retire só a entrada adicionada.

## Hospital Anchors 1.6

Para atualizar da 1.5, instale **EclipseLegacy.oiv** completo. A atualização move oito cadeiras nas quatro salas e recalcula a malha. Com o jogo fechado, copie LumenSante.dll e a pasta LumenSante/assets de artifacts/Legacy para scripts. Preserve os perfis existentes.

Para esta revisão da população basta atualizar a DLL se o Eclipse 1.6 completo já estiver instalado. Carregue um perfil salvo na recepção. A abertura pode reservar até 4,5 segundos para ocupar os lugares sob tela preta. Confira os pés nos bancos da recepção e da espera superior. Observe uma troca por pelo menos três minutos, acompanhe uma saída até a porta principal e confirme que o ped continua como pedestre comum. Afaste-se do hospital e volte. Trocar de médico no local deve preservar a população. Ao iniciar longe, aproxime-se pela rua para observar as entradas.

Em scripts/LumenSante/startup.log, procure Eclipse initial occupancy, street entry e street handoff. O registro periódico lista reservas e IDs ocupados. A população acompanha o carregamento do mapa num raio de 245 m. Além desse raio o plugin libera a população ao jogo.

O build executa consulting.py sobre uma cópia do DLC restaurado e anchors.py sobre o YTYP e a malha relida. Gere o mapa antes do build do plugin para incorporar o catálogo atualizado. O parâmetro -Libraries permite informar outra pasta de dependências Python relativa à raiz.

O catálogo de 95 posições fica embutido na DLL. Com o mapa da milestone Hospital Anchors já instalado, a expansão dos três andares exige apenas atualizar a DLL. Confira no log os grupos de atendimento (FrontDesk, HallDesk, ClinicDesk e WardDesk), médicos (Doctor e Exam), macas (Couch) e leitos (Ward, Recovery, UpperWard e Room). Room também inclui cadeiras de acompanhantes.

## Regeneração

Na versão 1.5, a malha contorna as sete estantes `shmann_ehos_pharma3` com base na colisão do YDR e desvia das mesas e da coluna junto ao café. Os percursos ingame confirmaram as chegadas dos NPCs.

Desde a versão 1.3, `Catalog.ps1` lê pelo CodeWalker os YTYP externos do manifesto e mantém uma cópia XML em `artifacts/EclipseCatalog`. Para mudar a versão do GTA, use uma pasta de cache vazia.

Na raiz, em Windows PowerShell, com .NET SDK, targeting pack 4.8, CodeWalker 30 dev46 e Python 3.12, ajuste os caminhos e execute:

```powershell
python -m pip install --target artifacts/geometry numpy==2.3.5 shapely==2.1.2
powershell.exe -NoProfile -ExecutionPolicy Bypass -File tools/Eclipse/Build.ps1 -Game 'E:/SteamLibrary/steamapps/common/Grand Theft Auto V' -CodeWalker artifacts/CW46/CodeWalker30_dev46 -Python python
```

O build lê o DLC versionado e o x64f original do Legacy. O CodeWalker extrai XML de colisão e arquétipos. `geometry.py` transforma os vértices para os eixos do prédio, desconta obstáculos e estima o espaço livre pelos limites dos móveis do DLC. `navigation.py` monta e conecta as superfícies. O XML editável fica em `artifacts/Eclipse.ynv.xml`. O CodeWalker compila e relê o YNV antes de `package.py` verificar a topologia e montar os pacotes. A matriz de rotas é gerada de forma reproduzível junto aos pacotes. Consulte `inventory.csv` e `SHA256.txt` em `artifacts/Eclipse`.

As portas móveis e os objetos do jogo base continuam sujeitos à versão do Legacy e de outros mods instalados. A escada chega a Z 91,744 e a cobertura fica em Z 139,120. O DLC oferece circulação local pelo terraço e pelo hall. A ligação entre esses níveis por elevador permanece fora desta milestone.
