# Eclipse Hospital Navigation

**Concluída em 20/12/2026** para GTA V Legacy, modo história. O usuário confirmou a validação ingame da milestone. Consulte o [guia de instalação e regeneração](../../../tools/Eclipse/README.md).

## Objetivo

Entregar um pacote `.OIV` completo do Eclipse Hospital para GTA V Legacy, modo história, com colisão, recursos de instalação e duas redes de navegação pedestre nativa. O hospital será a unidade principal do Lumen Santé nesta fase. Um ped deve conseguir partir dos acessos externos ou do estacionamento e chegar a qualquer sala da rede principal pelas passagens e escadas existentes. Na cobertura, os percursos ligam o terraço ao hall nos dois sentidos.

O pacote usa o DLC fornecido. As fontes da malha e o processo de montagem ficam em `tools/Eclipse`. O OpenIV é um requisito externo.

## Dependências

- GTA V Legacy em modo história para validar streaming, colisão, instalação e pathfinding real.
- Ferramentas de inspeção/exportação compatíveis com os recursos de mapa do Legacy. CodeWalker 30 dev46 e Shapely permitem gerar a célula diretamente das colisões.
- Inspeção de `eclipse_hosptial/dlc.rpf`, presente no workspace, para identificar o que pode ser aproveitado sem assumir que seja compatível com Legacy.
- Um instalador OIV e loader de mods compatíveis com a edição Legacy; requisitos externos inevitáveis precisam constar nas instruções do pacote.

## Escopo

- Distribuir a implementação completa do Eclipse Hospital em um `.OIV` instalável, incluindo todos os arquivos e dependências do próprio hospital.
- Cobrir navmesh pedestre em todos os pisos e espaços internos caminháveis, halls, salas acessíveis, entradas, escadarias, patamares, rampas e acessos externos.
- Cobrir as rotas caminháveis no estacionamento, inclusive ligações entre áreas de vagas/circulação, acesso do prédio e passeios externos. Isso não cria uma malha para navegação de veículos.
- Conectar as partes da navmesh com os links/portais próprios do formato quando necessário; sobrepor superfícies de pisos sem conexão não satisfaz a milestone.
- Registrar coordenadas de origem e de destino para cada acesso e sala caminhável. A matriz de rotas será usada para inspeção estática e para uma ferramenta de prova em jogo.
- Disponibilizar no projeto fontes editáveis, recursos exportados, versão do pipeline e notas para regenerar o pacote.
- Incluir instruções para instalação segura, requisitos de loader, edição suportada e remoção do pacote.

## Fora do escopo

- Camas, pontos de cama, pose de paciente deitado, reservas de leito ou cenas de pacientes.
- Fluxo de recepção, filas, triagem, atendimento, diagnósticos ou despacho de pacientes.
- Integração de produção entre o plugin e destinos de salas. A milestone prepara e valida os destinos e o recurso de navegação que uma milestone futura poderá consumir.
- Comportamento de elevadores, teleporte entre andares ou scripts que movam peds entre pisos. As ligações verticais desta entrega devem funcionar pelas escadarias/rampas caminháveis existentes.
- Rede de tráfego ou pathfinding de veículos.
- Compatibilidade com GTA V Enhanced, FiveM, Online ou loaders diferentes dos explicitamente validados.

## Comportamento observável e critérios de aceite

1. O `.OIV` contém o hospital completo e todas as dependências requeridas, informa que é destinado ao GTA V Legacy modo história e pode ser instalado e removido pelas instruções declaradas sem exigir edição manual de arquivos do pacote.
2. Após instalar o pacote, o hospital é carregado no local previsto, seus modelos e texturas aparecem, e suas superfícies caminháveis têm colisão coerente; recursos ausentes ou falha de instalação são identificáveis pelo procedimento de diagnóstico.
3. A navmesh cobre cada piso interno caminhável, as salas acessíveis, acessos externos, escadarias, patamares, rampas e circulação do estacionamento, sem deixar buracos em portas, limiares ou fronteiras entre células de recurso.
4. Cada escadaria/rampa que liga dois pisos tem conexão efetiva entre os respectivos trechos de navmesh. Uma rota entre andares não depende de teleporte nem de elevador.
5. O planejador nativo do GTA encontra uma rota entre os pontos de entrada/estacionamento e cada destino da rede principal, da garagem ao terceiro piso. Na cobertura, encontra caminhos entre o hall e os dois acessos do terraço nos dois sentidos.
6. Rotas permanecem sobre superfícies caminháveis, não atravessam paredes/pisos nem terminam em geometrias sem colisão; entradas sem passagem física não são declaradas como conexões.
7. A matriz de rotas identifica em cada entrada, piso, escadaria e sala ao menos um ponto de teste, de modo que conectividade e rotas falhas possam ser reproduzidas.
8. A fonte editável e o pipeline documentado conseguem regenerar os recursos de mapa/navmesh e o `.OIV`, e o inventário do pacote corresponde aos arquivos instalados.
9. Instalação, remoção e reinstalação não alteram saves, DLLs do plugin ou arquivos fora dos destinos de instalação documentados.

## Checklist de implementação

- [x] Criar uma ferramenta de desenvolvimento que lança rotas em paralelo e acompanha os NPCs até chegada, falha ou cancelamento.

- [x] Inventariar `eclipse_hosptial/dlc.rpf`: listar conteúdo, hashes, referências, destino do pacote, origem conhecida e sinais de dependência de Legacy/Enhanced.
- [x] Registrar o estado inicial do arquivo de entrada e preservar intacto o artefato fornecido antes de qualquer conversão ou edição.
- [x] Inspecionar modelos, colisões, mapa, streaming e recursos de navegação do hospital candidato; identificar assets ausentes ou incompatíveis.
- [x] Escolher a ferramenta após exportação e releitura binária. Confirmar o carregamento e o pathfinding no checklist ingame.
- [x] Documentar versões das ferramentas, configurações de coordenadas/unidades, formatos intermediários e comandos de exportação.
- [x] Mapear os pisos e todos os espaços internos/externos caminháveis, incluindo portas, limiares, escadas, patamares, rampas e estacionamento.
- [x] Criar a matriz versionada de pontos de origem/destino com pelo menos cada acesso externo, cada conexão vertical e cada sala caminhável.
- [x] Construir recursos de navmesh para todos os pisos e células necessárias, com polígonos que sigam as superfícies caminháveis e suas inclinações/limites.
- [x] Conectar escadarias, patamares, rampas, portas e limites de células usando a estrutura nativa de conexões do formato exportado.
- [x] Verificar estaticamente a continuidade entre polígonos, conexões, alturas de piso, fronteiras de células e destinos da matriz.
- [x] Gerar os recursos finais de mapa, colisão e navmesh no formato esperado pela edição Legacy, mantendo identificadores e dependências coerentes.
- [x] Criar uma ferramenta de prova de navegação de desenvolvimento, fora do fluxo de produção do plugin, para ordenar a um ped usar navegação nativa entre pontos da matriz e registrar sucesso, destino final e falhas.
- [x] Montar o `.OIV` com metadados da edição suportada, caminhos de instalação, todos os arquivos necessários e lógica de remoção compatível com o instalador escolhido.
- [x] Confirmar que o pacote não depende de arquivos locais fora do `.OIV`, exceto loader/instalador declarados nas instruções.
- [x] Criar instruções de instalação, diagnóstico, atualização e remoção para GTA V Legacy modo história.
- [x] Versionar fontes e gerar saídas reproduzíveis em `artifacts/Eclipse`, sem renomear, mover ou sobrescrever o `eclipse_hosptial/dlc.rpf` original sem necessidade comprovada.
- [x] Atualizar o README do projeto com o hospital principal, o `.OIV`, os requisitos e o procedimento de instalação.

## Validação pelo agente, sem GTA

- [x] Simular a matriz completa com uma parada de 12 s e verificar intervalo, resultados independentes e limpeza ao cancelar.

- [x] Conferir inventário, hashes e dependências do arquivo de entrada e dos artefatos gerados.
- [x] Validar sintaxe e caminhos do manifesto `.OIV`, versão/edição declarada, ausência de destinos fora do escopo e correspondência de cada destino com um arquivo empacotado.
- [x] Verificar em cópias locais que simular a instalação, remoção e reinstalação do pacote não altera arquivos fora da lista documentada e preserva os arquivos originais referenciados no projeto.
- [x] Conferir extração do RPF, referências internas do manifesto e presença do conteúdo do DLC no OIV. A resolução de assets do jogo depende da validação ingame.
- [x] Verificar a topologia estática da navmesh: polígonos válidos, ligações entre pisos, limiares, escadarias/rampas, células vizinhas e todos os pontos da matriz conectados.
- [x] Conferir que cada sala caminhável cadastrada possui destino dentro de uma superfície de navmesh e que todos os acessos/estacionamento têm ponto de origem válido.
- [x] Regenerar os recursos e o `.OIV` a partir das fontes editáveis e comparar inventário/hashes ou diferenças explicadas com os artefatos entregues.
- [x] Verificar que a ferramenta de prova usa a navegação pedestre nativa e não teleporte, rotas gravadas ou movimento direto.
- [x] Validar instruções de instalação e remoção contra o `.OIV` final e registrar os loaders/instaladores necessários.
- [x] Não declarar carregamento, aparência, colisão ou pathfinding do Legacy como aprovado com base apenas em inspeção, simulador ou compilação de recursos.

## Limite físico registrado em 20/12/2026

A escada existente liga garagem, térreo, segundo e terceiro pisos. A cobertura só comunica com o interior pelo elevador. O usuário aprovou validar a cobertura como rede independente. A ligação por elevador fica para [uma milestone futura](../../roadmap/pontos-em-aberto.md#acesso-à-cobertura-do-eclipse-hospital) e não impede concluir esta entrega. As rotas locais 19 a 22 continuam obrigatórias.

## Validação ingame, dependente do GTA V Legacy do usuário

- [x] Confirmar a saída da garagem pela rampa leste na rota 16.
- [x] Confirmar a chegada de FarmaciaRua à rampa oeste na rota 205.

- [x] Repetir isoladamente as três rotas da farmácia e confirmar as chegadas depois de corrigir a colisão das estantes.

- [x] Conferir os spawns espaçados e cancelar a prova com vários NPCs ativos para verificar a remoção.
- [x] Executar o lote de 563 rotas e investigar as paradas nos móveis com os retestes isolados do probe.

- [x] Com o jogo fechado, instalar o `.OIV` conforme as instruções e abrir o modo história; confirmar que o jogo inicia e que o hospital aparece no local correto sem arquivos ausentes.
- [x] Percorrer a área externa, estacionamentos, entradas, cada piso e cada sala registrada; confirmar superfícies visíveis, colisão, passagens e ausência de quedas/áreas inacessíveis.
- [x] Executar a ferramenta de prova de navegação com ped no acesso principal e conferir uma rota a pé para cada destino de sala da rede principal.
- [x] Repetir rotas a partir dos acessos de estacionamento e dos pontos de origem externos cadastrados, cobrindo destinos da garagem ao terceiro piso.
- [x] Testar individualmente cada escadaria/rampa nos dois sentidos e confirmar que o ped sobe/desce sem travar ou tentar atravessar pisos.
- [x] Conferir rotas que cruzam entradas, portas, limiares e fronteiras de células; anotar coordenadas e capturas de falhas para correção.
- [x] Confirmar que os percursos da rede principal chegam aos pisos superiores pelas escadas, sem elevador, teleporte ou movimentação forçada.
- [x] Remover o pacote pelo procedimento documentado, confirmar que o hospital volta ao estado anterior e reinstalar para verificar repetibilidade.

- [x] Na cobertura, executar os percursos 19 a 22 entre terraço e hall e conferir as duas portas.

## Critério de conclusão

Todos os itens de implementação e validação, incluindo os testes ingame confirmados pelo usuário, estão concluídos. A navegação da cobertura funciona como rede independente. A conexão vertical pelo elevador permanece em uma milestone futura.

## Evidências de 20/12/2026

- O usuário confirmou a conclusão positiva dos testes ingame e autorizou encerrar a milestone. Todas as 563 rotas têm pelo menos uma chegada nos logs do lote inicial e dos retestes.
- Os retestes confirmaram as chegadas nas rotas 100, 220 e 338 depois da correção das estantes da farmácia.
- O pacote 1.5 corrigiu a passagem junto à cafeteria. A rota 16 chegou à rampa leste em 57,267 s e a rota 205 chegou à rampa oeste em 22,358 s.
- Build completo da versão 1.5, releitura binária, topologia, matriz e pacotes OIV passaram. Após retirar o probe, a repetição do build foi bloqueada pela falta de leitura em `artifacts/geometry/shapely/__init__.py`. O hash da matriz rastreada coincide com o artefato já validado. A cobertura foi validada como rede independente. A navegação pelo elevador permanece fora desta entrega.
- A ferramenta de teste foi usada para validação e removida da distribuição final após o encerramento.
