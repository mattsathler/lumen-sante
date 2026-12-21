# Los Santos Health Program (LSHP)

**Status:** planejada em 20/12/2026, a partir da direção informada pelo usuário. Esta milestone introduz um app de configurações de hospital e saúde no celular próprio.

## Objetivo

Adicionar ao celular próprio o app **Los Santos Health Program (LSHP)**, uma central moderna para configurar os sistemas de hospital e saúde do Lumen Santé. O app reúne as opções em uma interface no telefone, sem exigir menus externos ou atalhos memorizados.

## Escopo

- Registrar LSHP como app do catálogo modular do telefone, com ícone e navegação coerentes com a interface existente.
- Organizar as configurações de saúde e hospital que já existam e as definidas nesta milestone.
- Permitir configurar uniformes de Enfermeiros, Médicos e Cirurgiões.
- Usar para esses uniformes o mesmo menu de roupas e acessórios da edição de personagem, incluindo a mesma prévia.
- Incluir uniformes padrão para cada categoria nos arquivos distribuídos com o plugin.
- Salvar permanentemente as alterações de uniforme em arquivos de dados do jogador, separados dos padrões distribuídos e dos perfis dos médicos jogáveis.
- Permitir configurar um limite máximo de pacientes.
- Permitir escolher a frequência de callouts entre Nenhuma, Baixa, Média e Alta.
- Armazenar essas preferências de forma durável e disponibilizá-las por contratos de leitura para os sistemas do plugin.
- Inventariar opções existentes relacionadas a hospital e saúde e decidir sua inclusão. Não trazer ferramentas de diagnóstico ou configuração exclusivamente developer para o app.

## Premissas e pontos a definir

- A configuração será global para a instalação do plugin e compartilhada entre médicos. Confirmar se o usuário pretende algum valor individual por médico antes de fechar a persistência.
- O código atual não contém um sistema de população de pacientes nem um despachante de callouts. Esta milestone entrega valores configuráveis e contratos de leitura. Ela não cria pacientes, leitos ou callouts.
- O valor máximo de pacientes precisa de intervalo, padrão inicial e escopo definidos. Ainda é preciso decidir se limita pacientes ativos no hospital, pacientes esperando na recepção ou outra contagem.
- Nenhuma desativa novos callouts. Os intervalos concretos de Baixa, Média e Alta devem ser definidos junto ao despachante de callouts.
- Cada categoria terá pelo menos um uniforme padrão fornecido com o plugin. A quantidade de presets adicionais ainda será definida após verificar componentes e modelos compatíveis com a API Enhanced.
- O mesmo editor visual será reutilizado para editar um rascunho de uniforme da equipe. Salvar esse rascunho não altera a aparência do médico ativo.
- Arquivos de padrões distribuídos com o plugin são separados dos dados graváveis pelo jogador. Atualizar o plugin deve preservar uniformes personalizados; a recuperação usa os padrões quando os dados editáveis estão ausentes ou inválidos.
- O app ficará disponível no contexto atual do telefone, durante uma sessão válida de médico. A necessidade de configurar o plugin sem um médico ativo permanece a confirmar.

## Dependências

- [player-cellphone](../concluidas/player-cellphone.md) fornece o shell, a Home, renderização, navegação e catálogo modular do telefone.
- [Personalização de roupas dos médicos](../../decisoes/personalizacao-de-roupas.md) fornece a decisão existente sobre roupas e uniformes, sem exigir copiar código do protótipo antigo.
- As APIs Enhanced de aparência e roupa de modelos compatíveis precisam ser inspecionadas antes de definir controles e prévia.
- Os futuros sistemas de pacientes e callouts deverão consumir os contratos de LSHP para que as opções persistidas controlem seu comportamento.

## Fora do escopo

- Implementar geração, chegada, fila, leitos, triagem, atendimento ou desfecho de pacientes.
- Implementar geração, seleção, agenda ou execução de callouts.
- Definir toda a cadência de callouts e o comportamento de concorrência, aceitação ou recusa.
- Substituir a customização das roupas do médico jogável por perfil.
- Migrar outfits do projeto antigo sem uma decisão específica.
- Acessar configurações pela HUD, por menus fora do telefone ou por atalhos developer.
- Incluir preferências sem relação com hospital, equipe clínica ou sistemas de saúde.

## Comportamento observável e critérios de aceite

1. LSHP aparece na Home do telefone e abre pelo fluxo padrão de apps.
2. A interface reúne as configurações aprovadas de hospital e saúde em seções claras, adaptadas à escala do telefone e controladas pela navegação existente.
3. O jogador abre pela LSHP o mesmo menu de roupas e acessórios usado na edição de personagem. O editor mostra uma prévia do uniforme em edição sem modificar o médico ativo.
4. O pacote do plugin instala pelo menos um uniforme padrão para cada categoria de equipe, e LSHP permite escolhê-lo ou personalizá-lo.
5. Uniformes personalizados são gravados em arquivos duráveis e continuam disponíveis após fechar o jogo, recarregar o plugin e atualizar os arquivos distribuídos.
6. O jogador consegue ajustar o limite de pacientes dentro do intervalo acordado. Valores fora do intervalo ou inválidos não corrompem a configuração.
7. O jogador consegue selecionar e salvar cada uma das quatro opções de frequência. Nenhuma representa o estado sem callouts. As três cadências restantes usam valores definidos antes da integração ao despachante.
8. As preferências persistem após reiniciar o jogo e os contratos retornam o valor salvo aos sistemas consumidores. Se o escopo aprovado for global, a configuração não é duplicada por médico.
9. Salvar uma opção não altera as demais. Reduzir o limite de pacientes não remove pacientes existentes como efeito colateral da tela de configuração.
10. Falha, ausência ou corrupção de arquivos resulta em padrões válidos, aviso legível e possibilidade de recuperação pelo app.
11. Fechar LSHP, trocar de médico, encerrar o telefone ou descarregar o plugin libera foco, controles e qualquer recurso temporário da prévia.
12. As configurações de saúde incluídas no app não precisam de menus ou comandos externos para serem encontradas e alteradas.

## Checklist de implementação

- [ ] Inventariar configurações atuais de hospital e saúde no código e mapear cada uma para o app ou justificar sua exclusão.
- [ ] Definir o padrão, o intervalo permitido e o significado do limite de pacientes.
- [ ] Definir os valores de cadência para Baixa, Média e Alta junto às regras futuras de callout.
- [ ] Confirmar se as configurações são globais por instalação ou se algum dado deve variar por médico.
- [ ] Inspecionar modelos, componentes, texturas e limites da API Enhanced para as três categorias de uniforme.
- [ ] Preparar pelo menos um arquivo de uniforme padrão por categoria e incluí-los nos arquivos distribuídos com o plugin.
- [ ] Definir a quantidade de presets padrão/adicionais de cada categoria depois da inspeção dos modelos.
- [ ] Registrar LSHP no catálogo de apps com nome, ID, ícone e fábrica únicos.
- [ ] Integrar o fluxo LSHP à mesma página de roupas e acessórios usada na edição de personagem.
- [ ] Implementar o editor para um rascunho de uniforme de equipe, sem alterar o perfil ou a aparência do médico ativo.
- [ ] Implementar prévia dos uniformes, restauração da aparência anterior e limpeza em todos os caminhos de saída.
- [ ] Definir locais e esquemas versionados distintos para padrões distribuídos e uniformes editáveis pelo jogador.
- [ ] Criar persistência durável das configurações, preservando os arquivos do jogador durante atualização do plugin.
- [ ] Validar limites, valores desconhecidos, campos ausentes, corrupção, versões futuras e recuperação segura dos padrões.
- [ ] Expor contratos tipados para leitura da capacidade, frequência de callouts e uniformes sem dar acesso direto ao JSON pelo app consumidor.
- [ ] Integrar qualquer consumidor de configuração que exista no escopo aprovado e documentar os sistemas futuros dependentes.
- [ ] Remover opções de saúde duplicadas em menus externos de jogador, mantendo ferramentas developer separadas.
- [ ] Atualizar documentação de uso, esquema, padrões, dependências e limites das opções.

## Validação pelo agente, sem GTA

- [ ] Verificar que os quatro estados de frequência são serializados e lidos sem conversões ambíguas.
- [ ] Verificar que os limites do máximo de pacientes são impostos no contrato, na persistência e na interface.
- [ ] Verificar isolamento dos dados de LSHP em relação às carteiras, aparências e dados acadêmicos por médico.
- [ ] Verificar que os arquivos padrão são instalados e carregados para cada categoria sem substituir arquivos personalizados existentes.
- [ ] Verificar que edição e salvamento de uniforme preservam os valores das roupas e acessórios do médico ativo.
- [ ] Verificar que atualizar a versão dos presets mantém os uniformes personalizados e que dados inválidos podem ser recuperados pelos padrões.
- [ ] Verificar que consumidores de teste recebem alterações salvas sem manter valores antigos em cache.
- [ ] Verificar que um erro de persistência não apaga os demais sistemas nem impede abrir o telefone.
- [ ] Verificar que criação, abertura, retorno, erro e descarte do app seguem o ciclo de vida de IPhoneApp.
- [ ] Verificar que os contratos permanecem legíveis pelos sistemas consumidores sem dependência do shell ou acesso direto ao armazenamento.
- [ ] Executar build Enhanced e scripts/Validate-Startup.ps1 após a implementação.

## Validação ingame, dependente do GTA V Enhanced do usuário

- [ ] Abrir LSHP pela Home e confirmar hierarquia, rótulos, ícones, legibilidade e navegação.
- [ ] Abrir a edição de uniforme pelo LSHP e confirmar que o mesmo menu de roupas e acessórios da edição de personagem abre com uma prévia da categoria escolhida.
- [ ] Escolher os uniformes padrão instalados para cada categoria e confirmar o resultado visual.
- [ ] Personalizar, salvar, fechar e reabrir cada uniforme; confirmar que permanece salvo após reiniciar o jogo e que a aparência do médico ativo não mudou.
- [ ] Testar valores no mínimo, no máximo e fora do intervalo do limite de pacientes; confirmar rejeição ou correção indicada na tela.
- [ ] Selecionar cada frequência, fechar e reabrir o app e confirmar que a escolha permanece visível.
- [ ] Após recarregar o plugin, confirmar que os valores persistidos aparecem novamente no app sem executar ações do sistema de pacientes ou de callouts.
- [ ] Fechar o telefone, trocar de médico, descarregar e recarregar o plugin; confirmar foco, controles, prévia e configurações recuperados corretamente.
- [ ] Atualizar os arquivos do plugin e confirmar que os uniformes personalizados do jogador continuam disponíveis.
- [ ] Confirmar que as opções de saúde são acessadas pelo telefone sem depender de menus ou atalhos de jogador fora do app.

## Critério de conclusão

Todos os itens de implementação e validação que podem ser realizados no repositório devem estar concluídos com evidência. O app, suas configurações duráveis e os contratos de leitura devem passar nas verificações locais. A milestone só fica concluída após a confirmação ingame da interface, da prévia dos uniformes, da persistência e da integração disponível dos consumidores. Não marcar efeitos de pacientes ou callouts enquanto esses sistemas não existirem.
