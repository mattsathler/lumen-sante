# Eclipse Hospital Navigation

**Status:** planejada. **Escopo confirmado pelo usuário em 19/12/2026.** A autoria da navmesh pode usar Blender, se o pipeline exportar um recurso que o GTA V Enhanced reconheça; outra ferramenta pode ser adotada se demonstrar melhor compatibilidade.

## Objetivo

Entregar um pacote `.OIV` completo do Eclipse Hospital para GTA V Enhanced, modo história, com colisão e recursos necessários para instalar o hospital e com navegação pedestre nativa conectada em toda a área acessível. O hospital será a unidade principal do Lumen Santé nesta fase. Um ped deve conseguir partir dos acessos externos ou do estacionamento, percorrer os pisos e escadarias e chegar a qualquer sala caminhável por pathfinding nativo do GTA.

O resultado inclui o instalador, os arquivos que ele instala, fontes editáveis do mapa/navmesh, uma matriz reproduzível de rotas e instruções específicas de instalação e remoção. O `.rpf` já existente no workspace é apenas um candidato de entrada até seu conteúdo, origem e compatibilidade serem inspecionados.

## Dependências

- GTA V Enhanced em modo história para validar streaming, colisão, instalação e pathfinding real.
- Ferramentas de inspeção/exportação compatíveis com os recursos de mapa do Enhanced. A decisão Blender/Sollumz ou alternativa será tomada por prova de exportação e carregamento.
- Inspeção de `eclipse_hosptial/dlc.rpf`, presente no workspace, para identificar o que pode ser aproveitado sem assumir que seja compatível com Enhanced.
- Um instalador OIV e loader de mods compatíveis com a edição Enhanced; requisitos externos inevitáveis precisam constar nas instruções do pacote.

## Escopo

- Distribuir a implementação completa do Eclipse Hospital em um `.OIV` instalável, incluindo todos os arquivos e dependências do próprio hospital.
- Cobrir navmesh pedestre em todos os pisos e espaços internos caminháveis, halls, salas acessíveis, entradas, escadarias, patamares, rampas e acessos externos.
- Cobrir as rotas caminháveis no estacionamento, inclusive ligações entre áreas de vagas/circulação, acesso do prédio e passeios externos. Isso não cria uma malha para navegação de veículos.
- Conectar as partes da navmesh com os links/portais próprios do formato quando necessário; sobrepor superfícies de pisos sem conexão não satisfaz a milestone.
- Registrar coordenadas de origem e de destino para cada acesso e sala caminhável. A matriz de rotas será usada para inspeção estática e para uma ferramenta de prova em jogo.
- Empacotar fontes editáveis, recursos exportados, versão do pipeline e notas para regenerar o pacote.
- Incluir instruções para instalação segura, requisitos de loader, edição suportada e remoção do pacote.

## Fora do escopo

- Camas, pontos de cama, pose de paciente deitado, reservas de leito ou cenas de pacientes.
- Fluxo de recepção, filas, triagem, atendimento, diagnósticos ou despacho de pacientes.
- Integração de produção entre o plugin e destinos de salas. A milestone prepara e valida os destinos e o recurso de navegação que uma milestone futura poderá consumir.
- Comportamento de elevadores, teleporte entre andares ou scripts que movam peds entre pisos. As ligações verticais desta entrega devem funcionar pelas escadarias/rampas caminháveis existentes.
- Rede de tráfego ou pathfinding de veículos.
- Compatibilidade com GTA V Legacy, FiveM, Online ou loaders diferentes dos explicitamente validados.

## Comportamento observável e critérios de aceite

1. O `.OIV` contém o hospital completo e todas as dependências requeridas, informa que é destinado ao GTA V Enhanced modo história e pode ser instalado e removido pelas instruções declaradas sem exigir edição manual de arquivos do pacote.
2. Após instalar o pacote, o hospital é carregado no local previsto, seus modelos e texturas aparecem, e suas superfícies caminháveis têm colisão coerente; recursos ausentes ou falha de instalação são identificáveis pelo procedimento de diagnóstico.
3. A navmesh cobre cada piso interno caminhável, as salas acessíveis, acessos externos, escadarias, patamares, rampas e circulação do estacionamento, sem deixar buracos em portas, limiares ou fronteiras entre células de recurso.
4. Cada escadaria/rampa que liga dois pisos tem conexão efetiva entre os respectivos trechos de navmesh. Uma rota entre andares não depende de teleporte nem de elevador.
5. O planejador nativo do GTA encontra uma rota entre os pontos de entrada/estacionamento e cada destino de sala registrado, inclusive destinos nos pisos superiores.
6. Rotas permanecem sobre superfícies caminháveis, não atravessam paredes/pisos nem terminam em geometrias sem colisão; entradas sem passagem física não são declaradas como conexões.
7. A matriz de rotas identifica em cada entrada, piso, escadaria e sala ao menos um ponto de teste, de modo que conectividade e rotas falhas possam ser reproduzidas.
8. A fonte editável e o pipeline documentado conseguem regenerar os recursos de mapa/navmesh e o `.OIV`, e o inventário do pacote corresponde aos arquivos instalados.
9. Instalação, remoção e reinstalação não alteram saves, DLLs do plugin ou arquivos fora dos destinos de instalação documentados.

## Checklist de implementação

- [ ] Inventariar `eclipse_hosptial/dlc.rpf`: listar conteúdo, hashes, referências, destino do pacote, origem conhecida e sinais de dependência de Legacy/Enhanced.
- [ ] Registrar o estado inicial do arquivo de entrada e preservar intacto o artefato fornecido antes de qualquer conversão ou edição.
- [ ] Inspecionar modelos, colisões, mapa, streaming e recursos de navegação do hospital candidato; identificar assets ausentes ou incompatíveis.
- [ ] Escolher a ferramenta de autoria/exportação por uma prova curta que gere um recurso de navmesh carregável e utilizável pelo pathfinding em Enhanced; usar Blender/Sollumz ou registrar a alternativa com sua justificativa.
- [ ] Documentar versões das ferramentas, configurações de coordenadas/unidades, formatos intermediários e comandos de exportação.
- [ ] Mapear os pisos e todos os espaços internos/externos caminháveis, incluindo portas, limiares, escadas, patamares, rampas e estacionamento.
- [ ] Criar a matriz versionada de pontos de origem/destino com pelo menos cada acesso externo, cada conexão vertical e cada sala caminhável.
- [ ] Construir recursos de navmesh para todos os pisos e células necessárias, com polígonos que sigam as superfícies caminháveis e suas inclinações/limites.
- [ ] Conectar escadarias, patamares, rampas, portas e limites de células usando a estrutura nativa de conexões do formato exportado.
- [ ] Verificar estaticamente a continuidade entre polígonos, conexões, alturas de piso, fronteiras de células e destinos da matriz.
- [ ] Gerar os recursos finais de mapa, colisão e navmesh no formato esperado pela edição Enhanced, mantendo identificadores e dependências coerentes.
- [ ] Criar uma ferramenta de prova de navegação de desenvolvimento, fora do fluxo de produção do plugin, para ordenar a um ped usar navegação nativa entre pontos da matriz e registrar sucesso, destino final e falhas.
- [ ] Montar o `.OIV` com metadados da edição suportada, caminhos de instalação, todos os arquivos necessários e lógica de remoção compatível com o instalador escolhido.
- [ ] Confirmar que o pacote não depende de arquivos locais fora do `.OIV`, exceto loader/instalador declarados nas instruções.
- [ ] Criar instruções de instalação, diagnóstico, atualização e remoção para GTA V Enhanced modo história.
- [ ] Guardar fontes e saídas reproduzíveis em diretório versionado do projeto, sem renomear, mover ou sobrescrever o `eclipse_hosptial/dlc.rpf` original sem necessidade comprovada.
- [ ] Atualizar o README do projeto com o hospital principal, o `.OIV`, os requisitos e o procedimento de instalação.

## Validação pelo agente, sem GTA

- [ ] Conferir inventário, hashes e dependências do arquivo de entrada e dos artefatos gerados.
- [ ] Validar sintaxe e caminhos do manifesto `.OIV`, versão/edição declarada, ausência de destinos fora do escopo e correspondência de cada destino com um arquivo empacotado.
- [ ] Verificar que instalar/remover/reinstalar o pacote não altera arquivos fora da lista documentada e preserva os arquivos originais referenciados no projeto.
- [ ] Verificar integridade dos arquivos RPF e recursos de mapa exportados e confirmar que não há referências quebradas ou dependências não incluídas.
- [ ] Verificar a topologia estática da navmesh: polígonos válidos, ligações entre pisos, limiares, escadarias/rampas, células vizinhas e todos os pontos da matriz conectados.
- [ ] Conferir que cada sala caminhável cadastrada possui destino dentro de uma superfície de navmesh e que todos os acessos/estacionamento têm ponto de origem válido.
- [ ] Regenerar os recursos e o `.OIV` a partir das fontes editáveis e comparar inventário/hashes ou diferenças explicadas com os artefatos entregues.
- [ ] Verificar que a ferramenta de prova usa a navegação pedestre nativa e não teleporte, rotas gravadas ou movimento direto.
- [ ] Validar instruções de instalação e remoção contra o `.OIV` final e registrar os loaders/instaladores necessários.
- [ ] Não declarar carregamento, aparência, colisão ou pathfinding do Enhanced como aprovado com base apenas em inspeção, simulador ou compilação de recursos.

## Validação ingame, dependente do GTA V Enhanced do usuário

- [ ] Com o jogo fechado, instalar o `.OIV` conforme as instruções e abrir o modo história; confirmar que o jogo inicia e que o hospital aparece no local correto sem arquivos ausentes.
- [ ] Percorrer a área externa, estacionamentos, entradas, cada piso e cada sala registrada; confirmar superfícies visíveis, colisão, passagens e ausência de quedas/áreas inacessíveis.
- [ ] Executar a ferramenta de prova de navegação com ped no acesso principal e conferir uma rota a pé para cada destino de sala na matriz.
- [ ] Repetir rotas a partir dos acessos de estacionamento e dos pontos de origem externos cadastrados, cobrindo destinos em todos os pisos.
- [ ] Testar individualmente cada escadaria/rampa nos dois sentidos e confirmar que o ped sobe/desce sem travar ou tentar atravessar pisos.
- [ ] Conferir rotas que cruzam entradas, portas, limiares e fronteiras de células; anotar coordenadas e capturas de falhas para correção.
- [ ] Confirmar que nenhum percurso exige elevador, teleport ou movimentação forçada para chegar aos andares superiores.
- [ ] Remover o pacote pelo procedimento documentado, confirmar que o hospital volta ao estado anterior e reinstalar para verificar repetibilidade.

## Critério de conclusão

Todos os itens de implementação e validação sem GTA devem ter evidência registrada, o `.OIV` final precisa instalar/remover conforme documentado, e o build Enhanced do projeto deve passar se a alteração incluir arquivos de plugin/documentação que o exijam. A milestone permanece aguardando validação até que o usuário confirme no GTA Enhanced o carregamento, colisão e as rotas nativas da matriz. Não inferir o comportamento do pathfinding ou da compatibilidade de mapa no Enhanced a partir de ferramenta, formato estático ou simulador.

## Evidências e notas técnicas

- O workspace contém `eclipse_hosptial/dlc.rpf` com 61.395.456 bytes e SHA-256 `A9793BCE0DEDDBD578E2D9216D85075BF48F210492D8594960F6119B2AB4E998`; seu conteúdo e compatibilidade ainda não foram inspecionados. O nome da pasta é preservado como encontrado.
- Uma consulta inicial a comandos no `PATH` não encontrou Blender, CodeWalker, OpenIV ou 7-Zip; isso não descarta instalações acessíveis por outros caminhos.
- A implementação de YNV no [CodeWalker](https://github.com/dexyfex/CodeWalker/blob/master/CodeWalker.Core/GameFiles/FileTypes/YnvFile.cs) e o suporte a tipos NavMesh no [Sollumz](https://github.com/Sollumz/Sollumz/blob/main/sollumz_properties.py) apontam para um formato nativo de navegação que pode ser trabalhado em pipeline Blender/CodeWalker. O fluxo do Sollumz importa YNV em XML e indica que recursos binários precisam ser convertidos para XML pelo CodeWalker antes da importação, conforme os [operadores de importação](https://github.com/Sollumz/Sollumz/blob/main/sollumz_operators.py); por isso, a prova de exportação e o teste no Enhanced são etapas obrigatórias.
- Há instaladores OIV recentes que declaram suporte ao Enhanced; a compatibilidade efetiva depende do formato e do loader da instalação do usuário e precisa ser validada com o pacote final. Referência de ferramenta: [OIV Package Installer](https://www.gta5-mods.com/tools/oiv-package-installer).
- Build, inspeção de arquivo, pacote e validação ingame: pendentes.
