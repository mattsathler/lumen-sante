# LS Real Estate

**Status:** planejada. Direção de produto informada pelo usuário em 17/12/2026. Forma de pagamento, regra de residência principal, efeitos de móveis e detalhe do avanço de tempo ao dormir são propostas a confirmar. O editor ingame de residências pelo menu developer F7 e a exportação de dados/fachadas para o diretório do plugin foram adicionados ao escopo em 17/12/2026.

## Objetivo

Adicionar o app imobiliário LS Real Estate para que cada médico possa consultar imóveis à venda, comprar e vender propriedades e gerir seu portfólio. Cada imóvel próprio deve ter interior acessível no jogo, teleporte pela porta, interações com móveis (principalmente cama e chuveiro) e blip de mapa/minimapa enquanto seu dono estiver ativo. Dormir é um rabbit hole e o jogador escolhe o horário para acordar.

## Dependências

- Character Selection: ID estável do médico ativo e invalidação de contexto ao trocar/excluir perfil.
- player-cellphone: Home, registro modular, renderização, mouse, navegação e ciclo de vida de apps.
- Carteira/Maze Bank: serviço financeiro por médico se a proposta de cobrança for aprovada.
- `StoryBlipVisibility`: cadastrar e remover blips próprios sem disputar com marcadores de missões.
- API v3 Enhanced e runtime de câmera/relógio: teleporte, streaming/colisão do interior, interações de móveis, entrada/saída e sequência de sono.

## Piloto residencial do repositório antigo — inspeção realizada

Referência lida: `lspdfr-lumensante/lumen-sante/Gameplay/NativeResidence.cs`, `Gameplay/DoctorProfiles.cs` e `Docs/milestones/ideas/vida-fora-do-hospital.md`.

- `DoctorProfiles` guardava um `ResidenceId` por perfil.
- `NativeResidence` contém quatro endereços candidatos (Sandy Shores, Grapeseed, Paleto Bay e Los Santos), usando duas coordenadas/interiores de apartamento compartilhados.
- O fluxo tenta localizar/carregar o interior, carregar cena e colisão, pin/ativação do interior, teleportar pela porta com fade, voltar à posição externa e restaurar foco/recursos após falha. Há um blip residencial e uma rotina de início em casa.
- A rotina doméstica existente é somente uma cena curta em pé (celular ou bebida). A inspeção não encontrou interação residencial funcional com cama/chuveiro, escolha de horário para acordar, compra/venda ou portfólio de casas.
- O arquivo marca os pontos como candidatos sem calibração. O piloto depende de RAGE Plugin Hook e sua validação ingame era incompleta. O catálogo histórico distingue interiores e endereços; é referência de pesquisa, não prova de disponibilidade no Enhanced.

**Conclusão:** reutilizar as regras e os dados apenas como referência; redesenhar contratos, persistência e chamadas nativas no runtime v3. As residências, teleports e móveis precisam de qualificação própria no GTA V Enhanced. Não copiar diretamente a classe RPH nem considerar pontos do piloto como validados.

## Escopo confirmado

- Registrar LS Real Estate como app próprio do celular do médico.
- Mostrar imóveis disponíveis para compra; permitir comprar e vender imóveis próprios e gerir o portfólio pelo app.
- Permitir acesso ingame a cada propriedade por teleport na porta de entrada e saída segura.
- Permitir interagir com móveis, com cama e chuveiro como prioridades.
- Fazer dormir como rabbit hole e permitir que o jogador escolha o horário para acordar.
- Mostrar blips das casas/imóveis próprios do médico ativo no mapa e minimapa.
- Abrir um menu developer pelo F7 e cadastrar residências dentro do jogo.
- Para cada residência cadastrada, gerar dados reutilizáveis contendo somente nome, coordenadas da porta, ID do interior e foto da fachada.
- Salvar a definição e a foto na pasta de dados do plugin para reaproveitamento em novas releases.
- Compartilhar o mesmo interior/layout entre várias residências para que os pontos internos, interações de móveis e configuração do interior sejam definidos uma vez e referenciados pelo ID do interior.

## Ferramenta developer e formato de conteúdo

- O F7 passa a abrir o menu developer. A leitura atual de coordenadas/heading da ULSA deve continuar disponível como ferramenta/ação dentro do menu, sem sobrepor o cadastro.
- O formulário de residência tem quatro campos de conteúdo: **Nome**, **Coordenadas da porta**, **ID do interior** e **Foto da fachada**. A coordenada capturada na porta inclui XYZ e orientação, usando a posição/heading do jogador como valor inicial.
- Uma ficha residencial referencia um layout de interior compartilhado por ID. O layout compartilhado guarda uma vez as coordenadas internas de chegada/saída e os pontos de cama/chuveiro; adicionar outra residência ao mesmo interior não pede novamente esses dados.
- A ferramenta grava um pacote portável com JSON validado e foto em formato de imagem no diretório da instalação, separado dos saves dos médicos. Conteúdo deve ter versão de esquema e caminhos relativos, sem IDs de médico nem caminhos absolutos da máquina.
- O pacote exportado precisa poder ser revisado e incorporado ao catálogo empacotado em uma release futura. A instalação developer que gerou o pacote não pode ser requisito para os saves do jogador.

## Propostas para fechar antes da implementação

## Propostas para fechar antes da implementação

| Tema | Proposta inicial | Questão em aberto |
|---|---|---|
| Portfólio | Permitir múltiplas residências por médico e uma marcada como principal para rotina/início; mostrar e manter blip de todo imóvel próprio do médico ativo. | Quantos imóveis cada médico pode possuir? Deve existir residência principal ou todas têm o mesmo papel? |
| Catálogo inicial | Requalificar os quatro endereços do piloto como candidatos e selecionar apenas interiores/portas testados no Enhanced; não incluir propriedades dependentes de Online/mods externos até prova. | Quais residências devem entrar na primeira versão e quantas ofertas devem existir? |
| Pagamento | Proposta: compra debita e venda credita a carteira própria do médico no Maze Bank, com confirmação e transação idempotente. | Confirmar fonte do dinheiro, faixa de preços e se condição/tamanho/local afetam o valor de venda. |
| Endereço e acesso | Interação contextual E a pé na porta externa; fade, preparar interior e colisão, teleportar com heading validado e oferecer saída dentro do imóvel. | Algum imóvel deve exigir acesso diferente? Como tratar portas/bloqueios do jogo? |
| Móveis | Cadastrar pontos de interação por interior. Cama inicia sono; chuveiro executa cena apropriada com cancelamento e retorno seguro. | O chuveiro terá apenas animação/limpeza visual ou efeito de gameplay? Quais outros móveis entram agora? |
| Sono e calendário | Pedir hora de despertar em 24 h; escolher a próxima ocorrência futura do horário no relógio do jogo e avançar o tempo em timelapse dentro de um rabbit hole cancelável. Se a hora escolhida já passou, acordar no dia seguinte. | Confirmar se sono sempre avança para a próxima ocorrência do horário e se pode durar vários dias. |
| Cena do sono | No início, usar cama/ponto calibrado com o personagem deitado e levantar na hora definida, preservando posição da casa e restaurando controles/câmera. | Preferência por timelapse visível como aula ou tela escura/fade durante o sono? |
| Início do médico | Não alterar automaticamente o spawn atual; permitir que imóvel principal seja usado futuramente após decisão separada. | A compra/seleção de principal deve mudar o local inicial do médico nesta milestone? |
| Migração | Migrar ResidenceId antigo para uma casa possuída/principal com ID estável e preço de aquisição não inventado. | Como tratar perfis existentes cuja casa atual não esteja na lista final? |
| ID do interior | Interpretar o campo como ID estável do layout compartilhado do plugin; no cadastro, ler/validar o interior corrente se a API permitir e associá-lo ao layout já aprovado. | O campo deve registrar ID lógico do layout ou inteiro de runtime retornado pelo jogo? IDs nativos precisam ser qualificados no Enhanced antes de serem tratados como portáveis. |
| Foto da fachada | Usar captura direta da cena de jogo no momento do cadastro, salvar PNG nomeado pelo ID da residência e exibir na listagem de venda. | Confirmar enquadramento/câmera da foto e validar qual API/método de captura funciona no Enhanced sem janela externa. |
| Preço da oferta | Manter preço fora dos quatro campos residenciais, herdado de uma tabela de oferta/preço associada ao layout ou aplicado pelo catálogo do produto. | Como definir o preço de compra e revenda se a ficha gerada deve conter exatamente aqueles quatro dados? |
| Acesso ao developer menu | F7 abre o menu developer com cadastro de residência; exigir confirmação antes de gravar/exportar pacote. | O menu deve ficar sempre habilitado no plugin instalado ou depender de flag de modo developer? |

## Fora do escopo

- Reprodução direta de código RPH, cópia de DLLs de terceiros ou dependência de interiores/mods externos.
- Compra automática de IPLs/ativos de GTA Online, expansões ou propriedades que não funcionem no modo história sem aprovação.
- Gestão de aluguel, contas de serviços, hipoteca, empréstimos, decoração livre, editor de planta ou posicionamento arbitrário de móveis.
- Mudança automática do spawn inicial do médico, se não for aprovada separadamente.
- Rotinas, buffs, necessidades ou efeitos financeiros de dormir/chuveiro além do comportamento aprovado.

## Comportamento observável e critérios de aceite

1. LS Real Estate aparece uma vez na Home do celular e navega sem alterar Maze Bank/ULSA.
2. O app lista ofertas de imóveis com nome, tipo, região, descrição, preço e informação de disponibilidade; oferece compra com confirmação.
3. Compra/venda confirma alteração de propriedade e financeiro sem duplicação, saldo negativo ou perda parcial se uma gravação falhar.
4. Portfólio e imóvel principal ficam isolados por médico e persistem após reload/reinício; venda remove somente propriedade daquele médico.
5. Todo imóvel possuído pelo médico ativo apresenta blip no mapa e minimapa; trocar médico mostra somente os bens corretos e unload limpa blips próprios.
6. Com o médico a pé na porta de imóvel próprio, a interação prepara interior/colisão e transporta-o à entrada interna; falha de streaming preserva/restaura a posição externa.
7. O jogador pode sair de cada interior pela porta correspondente, sem prender ped, câmera, foco ou controles.
8. Cama e chuveiro possuem interações próprias por interior e não iniciam fora do ponto/estado válido.
9. Interagir com a cama permite selecionar hora de despertar e iniciar sono rabbit hole; o relógio do jogo chega ao horário definido e o médico volta ao controle/posição interna com estado limpo.
10. Cancelar ou interromper o acesso/sono por morte, pausa, cutscene, troca de médico, unload ou falha nativa termina com limpeza segura e sem teleport inesperado.
11. Imóvel não disponível, saldo insuficiente, arquivo de dados inválido, falha de teleport ou coordenadas não calibradas geram estado/aviso seguro e não destroem dados existentes.
12. F7 abre o menu developer, onde uma residência pode ser cadastrada com nome, coordenada de porta, ID de interior e foto de fachada.
13. O cadastro salvo gera dados versionados e uma foto portável no diretório do plugin, que podem ser incorporados a uma release futura sem informações específicas do médico.
14. Mais de uma ficha pode referenciar o mesmo interior compartilhado sem duplicar configuração interna de chegada/saída ou pontos de móveis.

## Checklist de implementação

- [ ] Inspecionar `CharacterProvider`, contratos de personagem, `StoryBlipVisibility`, `PhoneAppRegistry`, serviço da carteira e padrão de rabbit hole da ULSA antes de integrar.
- [ ] Qualificar no Enhanced os candidatos históricos e escolher endereço, ponto de interior, entrada/saída, heading, colisão, modelos e móveis de cada imóvel de produção.
- [ ] Confirmar e registrar portfólio, pagamento, catálogo inicial, casa principal, migração, efeitos de móveis e avanço/cancelamento do sono.
- [ ] Definir contrato de dados portátil para `Name`, coordenadas/heading de porta, `InteriorId` e caminho de foto; separar ficha residencial do layout compartilhado.
- [ ] Integrar o F7 atual (exibição simples de coordenadas) a um menu developer, preservando a ação de diagnóstico de posição como item do menu.
- [ ] Implementar fluxo developer de cadastro: nome, captura/edição da posição da porta, seleção/leitura do ID de interior e captura da foto da fachada.
- [ ] Validar método de captura de imagem disponível no Enhanced; salvar PNG no diretório do plugin e tratar imagem ausente/corrompida sem gravar ficha incompleta.
- [ ] Gravar ficha e imagem como pacote durável versionado sob diretório do plugin, sem misturar com dados persistentes de médicos.
- [ ] Validar importação/empacotamento dos dados gerados para catálogo de release; garantir caminhos relativos e ausência de dependência da instalação developer.
- [ ] Garantir que múltiplas residências possam referenciar um layout de interior comum e consumam os mesmos pontos internos e configuração de streaming.
- [ ] Criar catálogo data-driven de imóveis com ID estável, tipo, preço, estado/oferta, endereços, dados de interior/streaming e pontos de interação.
- [ ] Implementar estado persistido de propriedade por ID do médico, propriedade ativa/principal opcional, ofertas compradas/vendidas e IDs de transação.
- [ ] Validar esquema, IDs, preços, limites, imóveis duplicados, ofertas e referências de interior; preservar dados antigos e versões futuras.
- [ ] Migrar ResidenceId antigo para o modelo aprovado sem cobrar novamente, inventar preço pago ou perder perfil se o endereço não existir no novo catálogo.
- [ ] Implementar compra e venda confirmadas com commits financeiros duráveis/idempotentes e recuperação de estado parcial.
- [ ] Registrar LS Real Estate no registro modular do telefone com DTOs/serviços de leitura e ações revogáveis por sessão do médico.
- [ ] Implementar catálogo, detalhe do imóvel, compra, portfólio, seleção de principal e venda no layout do celular.
- [ ] Implementar blips próprios de mapa e minimapa para todas as casas do médico ativo e limpeza na troca/unload.
- [ ] Implementar o coordenador de entrada/saída com validação de ped, estado, porta, foco/câmera, streaming, IPL/interior, colisão, timeout e rollback.
- [ ] Liberar apenas streaming/interior/cena obtidos pelo próprio módulo; não desfazer flags ou cenas pertencentes ao jogo/outros mods.
- [ ] Implementar pontos de interação calibrados de cama e chuveiro e atividades canceláveis com animações e cleanup.
- [ ] Implementar seletor de horário de despertar, regra de próxima ocorrência e rabbit hole de sono baseado no relógio de jogo.
- [ ] Restaurar câmera, posição segura, controles, foco e tarefas em interrupção, exceção, troca de médico ou unload.
- [ ] Atualizar README e diagnósticos com catálogo de produção, controles, estado residencial e limitações do Enhanced.

## Validação pelo agente, sem GTA

- [ ] Verificar IDs únicos e validação de ofertas, propriedades, coordenadas, pontos e faixas de preço.
- [ ] Verificar isolamento de carteiras/portfólios entre médicos, migração de ResidenceId e persistência após recriar os stores.
- [ ] Verificar compra/venda, confirmação, saldo insuficiente, falha de gravação, backups, idempotência e ausência de duplicatas.
- [ ] Verificar que vender imóvel desconhecido/de outro médico não altera propriedade ou financeiro.
- [ ] Verificar que só imóveis do médico ativo geram entradas/blips e que troca/unload os remove.
- [ ] Verificar estados e rollback de entrada/saída: ped ausente/morto, contexto revogado, falha de streaming, timeout, colisão não carregada e exceção.
- [ ] Verificar horários de despertar iguais, anteriores e posteriores ao horário atual, incluindo passagem de data e limites de 24 h.
- [ ] Verificar início, cancelamento e interrupção do sono sem conceder hora incorreta, duplicar avanço ou deixar tarefas/controles presos.
- [ ] Verificar cadastro developer com os quatro campos obrigatórios, validação de entrada e cancelamento sem gravação parcial.
- [ ] Verificar que F7 abre o menu developer e que a ação anterior de coordenadas/heading permanece acessível.
- [ ] Verificar exportação de JSON/foto, esquema versionado, referências relativas, recarga e reutilização do pacote em um catálogo de release.
- [ ] Verificar duas ou mais residências ligadas ao mesmo layout compartilhado sem duplicar dados internos.
- [ ] Verificar que falha em streaming/interação não altera portfólio, propriedade nem dados de outros módulos.
- [ ] Confirmar build Release Enhanced e executar `scripts/Validate-Startup.ps1` após a implementação.

## Validação ingame, dependente do GTA do usuário

- [ ] Abrir LS Real Estate e conferir catálogo, ofertas disponíveis, detalhes, compra e portfólio pelo telefone.
- [ ] Comprar uma casa e confirmar mudança de saldo pela fonte aprovada; reiniciar/recarregar e conferir que a propriedade continua no médico correto.
- [ ] Visitar cada interior candidato: chegar a pé à porta, interagir, observar fade/teleport e conferir piso, colisão, iluminação, saída e ausência de câmera/foco presos.
- [ ] Entrar e sair repetidamente, inclusive após trocar de médico e voltar ao mesmo perfil, confirmando que o interior correto continua carregado.
- [ ] Confirmar blip de cada imóvel próprio no mapa e minimapa e a troca/limpeza ao alternar médicos.
- [ ] Interagir com cama e chuveiro em cada interior; verificar animação, cancelamento, colisão e retorno ao controle.
- [ ] Na cama, escolher horário futuro e conferir rabbit hole, avanço do relógio, horário real de despertar, posição e estado do personagem.
- [ ] Escolher horário que já passou e testar passagem de meia-noite/dia seguinte conforme a regra aprovada.
- [ ] Vender imóvel, conferir confirmação, saldo e remoção do portfólio/blip; testar cancelamento e saldo insuficiente.
- [ ] Interromper entrada/sono em condições seguras (pause, morte, cutscene ou unload); confirmar cleanup e ausência de teleport incorreto.
- [ ] Pressionar F7 no mundo, cadastrar uma residência de teste usando nome, coordenadas da porta, ID do interior e foto da fachada; reiniciar plugin e confirmar os arquivos na pasta do plugin.
- [ ] Registrar uma segunda residência para o mesmo interior; confirmar que ambas usam o layout/pontos de móveis compartilhados, mas mantêm porta, nome e foto próprios.
- [ ] Exportar/importar o pacote gerado numa build/release de teste e conferir que a ficha não contém caminho absoluto nem ID de médico.

## Critério de conclusão

Todos os itens de implementação e validação sem GTA devem ter evidência registrada e o build Enhanced deve passar. Os imóveis, interiores, teleportes, cenas de cama/chuveiro, animação/horário do sono e blips só podem ser validados no GTA V Enhanced do usuário. Nenhum resultado de simulador comprova natives ou disponibilidade de interior no jogo.

## Evidências

- Referência antiga inspecionada: `lspdfr-lumensante/lumen-sante/Gameplay/NativeResidence.cs` e `DoctorProfiles.cs`; achados e limites registrados acima.
- F7 atual: `Plugin.OnKeyDown` chama `UniversityRuntime.ShowLocation()` apenas para exibir/logar posição e heading. Ainda não existe menu developer nem recurso de captura de imagem de fachada no código do plugin.
- Estado novo: a decisão [residência e carro por médico](../../decisoes/residencia-e-carro-por-medico.md) guarda a direção histórica; a nova [decisão LS Real Estate](../../decisoes/ls-real-estate.md) detalha esta extensão.
- Build, checks sem GTA e validação ingame: pendentes de implementação.
