# Los Santos Health Program (LSHP)

**Status:** concluída em 21/12/2026 após confirmação dos 12 testes ingame pelo usuário. Esta milestone introduz um app de configurações de hospital e saúde no celular próprio.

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

## Uso e decisões de 20/12/2026

Abra o celular com um médico ativo e selecione **LSHP** na Home. Cada médico tem preferências e uniformes próprios. Os botões de limite e frequência salvam cada alteração imediatamente.

- **Pacientes simultâneos** controla as reservas de pacientes da população visual do Eclipse, de 0 a 40, inicialmente 20. Inclui chegada, ocupação e saída. A redução bloqueia novas entradas e permite que os pacientes presentes terminem seu ciclo. O número observado depende dos lugares disponíveis. A fila clínica futura tem regras próprias.
- **Frequência de callouts** oferece Nenhuma (desativada), Baixa (60 minutos de jogo), Média (30, padrão) e Alta (15). O futuro despachante poderá consultar o intervalo por meio de IHealthSettings.CalloutIntervalMinutes, com valor nulo para Nenhuma.
- Em **Uniformes da equipe**, selecione Masculino ou Feminino ao lado da função. O telefone fecha e a prévia em mugshot mostra o modelo escolhido. Escolha Roupas ou Acessórios, use as setas para ajustar e volte com Esc. **Copia do sexo oposto** usa os índices de roupas, acessórios, paletas e texturas da outra variante da mesma função no rascunho. Uma peça indisponível mantém a atual e uma textura ausente usa a textura zero. O mesmo índice pode ter aparência diferente entre modelos. Restaurar padrão atualiza o rascunho. Salvar uniforme grava as peças. Cancelar permite descartar. O editor usa um ped separado e uma cópia das peças da equipe.
- Em **Roupas**, o seletor **Braços / luvas** edita o componente de braços do freemode (slot 3), que inclui variações de luvas. O valor e a textura são persistidos e entram na cópia entre modelos.
- Cada função tem dois conjuntos iniciais independentes, um para mp_f_freemode_01 e outro para mp_m_freemode_01. Os quatro padrões de médicos e enfermagem vêm de `lspdfr-lumensante/lumen-sante/Data/StaffUniformDefaults.json`. Para os dois cirurgiões, seguimos a regra de `StaffRoster.DefaultUniform` e usamos os conjuntos de plantão de `DoctorProfiles.Create` do projeto anterior. O editor consulta os limites de peças e texturas do modelo carregado. Na reserva de cada médico do Eclipse, o plugin sorteia o modelo masculino ou feminino com chances iguais e aplica o uniforme correspondente. Enfermeiros e cirurgiões ainda aguardam seus sistemas de população.

## Ajuste de uniforme de Enfermeiro — 21/12/2026

Por decisão do usuário, os presets do plugin para as seis variantes — Enfermeiro, Médico e Cirurgião, cada um Masculino/Feminino — agora copiam os uniformes atualmente salvos no perfil ingame. São cópias independentes; editar uma função não altera as outras. O save ativo não é sincronizado dinamicamente pelo pacote. Os valores Nurse anteriores do perfil foram preservados em backups timestampados. Os seis hashes dos arquivos em `Assets/lshp` coincidem com os seis arquivos da fonte ingame. Build Enhanced aprovado; a nova visualização ainda aguarda confirmação ingame.

## Armazenamento e integração

O pacote instala as logos em `LumenSante/assets/phone` e os padrões em `LumenSante/assets/lshp/{Nurse,Doctor,Surgeon}.{Male,Female}.json`. Atualize a DLL e a pasta assets juntas. As personalizações usam os mesmos seis nomes e ficam em `LumenSante/lshp/<id do médico>/`, separadas dos perfis, carteiras e dados acadêmicos.

Cada JSON tem Version 1. patients.json contém Value inteiro e callouts.json usa None, Low, Medium ou High. Os uniformes usam Female como indicador do modelo, Clothing, Textures e Palettes com 12 posições cada e Props e PropTextures com 8 posições cada. Arquivos anteriores sem Palettes usam a paleta zero. O valor -1 indica acessório ausente. A gravação substitui cada arquivo individualmente com backup. Arquivos pessoais ausentes usam os padrões iniciais. Dados corrompidos exibem aviso e podem ser substituídos pela interface. Versões futuras ficam protegidas contra escrita.

O inventário encontrou o teto fixo de pacientes e o modelo fixo de médico em HospitalPopulation. Ambos passam a consumir IHealthSettings. Os limites de acompanhantes, recepcionistas e equipe são parâmetros internos de população. Os controles de teste do menu de desenvolvimento continuam separados. Não havia opções equivalentes em outro menu do jogador.

## Dependências

- [player-cellphone](player-cellphone.md) fornece o shell, a Home, renderização, navegação e catálogo modular do telefone.
- [Personalização de roupas dos médicos](../../decisoes/personalizacao-de-roupas.md) fornece a decisão existente sobre roupas e uniformes, sem exigir copiar código do protótipo antigo.
- CharacterEditorScene e NativeCharacterAppearance fornecem câmera, streaming e aplicação das variações disponíveis em cada edição.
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
8. As preferências persistem após reiniciar o jogo e os contratos retornam o valor salvo aos sistemas consumidores. Alternar entre médicos recupera as preferências de cada um.
9. Salvar uma opção não altera as demais. Reduzir o limite de pacientes não remove pacientes existentes como efeito colateral da tela de configuração.
10. Falha, ausência ou corrupção de arquivos resulta em padrões válidos, aviso legível e possibilidade de recuperação pelo app.
11. Fechar LSHP, trocar de médico, encerrar o telefone ou descarregar o plugin libera foco, controles e qualquer recurso temporário da prévia.
12. As configurações de saúde incluídas no app não precisam de menus ou comandos externos para serem encontradas e alteradas.

## Checklist de implementação

- [x] Inventariar configurações atuais de hospital e saúde no código e mapear cada uma para o app ou justificar sua exclusão.
- [x] Definir o padrão, o intervalo permitido e o significado do limite de pacientes.
- [x] Definir os valores de cadência para Baixa, Média e Alta junto às regras futuras de callout.
- [x] Confirmar se as configurações são globais por instalação ou se algum dado deve variar por médico.
- [x] Inspecionar modelos, componentes, texturas e limites da API Enhanced para as três categorias de uniforme.
- [x] Preparar pelo menos um arquivo de uniforme padrão por categoria e incluí-los nos arquivos distribuídos com o plugin.
- [x] Definir a quantidade de presets padrão/adicionais de cada categoria depois da inspeção dos modelos.
- [x] Registrar LSHP no catálogo de apps com nome, ID, ícone e fábrica únicos.
- [x] Integrar o fluxo LSHP à mesma página de roupas e acessórios usada na edição de personagem.
- [x] Implementar o editor para um rascunho de uniforme de equipe, sem alterar o perfil ou a aparência do médico ativo.
- [x] Implementar prévia dos uniformes, restauração da aparência anterior e limpeza em todos os caminhos de saída.
- [x] Definir locais e esquemas versionados distintos para padrões distribuídos e uniformes editáveis pelo jogador.
- [x] Criar persistência durável das configurações, preservando os arquivos do jogador durante atualização do plugin.
- [x] Validar limites, valores desconhecidos, campos ausentes, corrupção, versões futuras e recuperação segura dos padrões.
- [x] Expor contratos tipados para leitura da capacidade, frequência de callouts e uniformes sem dar acesso direto ao JSON pelo app consumidor.
- [x] Integrar qualquer consumidor de configuração que exista no escopo aprovado e documentar os sistemas futuros dependentes.
- [x] Remover opções de saúde duplicadas em menus externos de jogador, mantendo ferramentas developer separadas.
- [x] Atualizar documentação de uso, esquema, padrões, dependências e limites das opções.

## Validação pelo agente, sem GTA

- [x] Verificar que os quatro estados de frequência são serializados e lidos sem conversões ambíguas.
- [x] Verificar que os limites do máximo de pacientes são impostos no contrato, na persistência e na interface.
- [x] Verificar isolamento dos dados de LSHP em relação às carteiras, aparências e dados acadêmicos por médico.
- [x] Verificar que os arquivos padrão são instalados e carregados para cada categoria sem substituir arquivos personalizados existentes.
- [x] Verificar que edição e salvamento de uniforme preservam os valores das roupas e acessórios do médico ativo.
- [x] Verificar que atualizar a versão dos presets mantém os uniformes personalizados e que dados inválidos podem ser recuperados pelos padrões.
- [x] Verificar que consumidores de teste recebem alterações salvas sem manter valores antigos em cache.
- [x] Verificar que um erro de persistência não apaga os demais sistemas nem impede abrir o telefone.
- [x] Verificar que criação, abertura, retorno, erro e descarte do app seguem o ciclo de vida de IPhoneApp.
- [x] Verificar que os contratos permanecem legíveis pelos sistemas consumidores sem dependência do shell ou acesso direto ao armazenamento.
- [x] Executar build Enhanced e scripts/Validate-Startup.ps1 após a implementação.

## Evidências locais

- `scripts/Build-Plugin.ps1 -Edition Legacy` e `scripts/Build-Plugin.ps1 -Edition Enhanced` produziram os pacotes em artifacts. Os hashes das duas logos e dos seis padrões coincidiram com os arquivos de origem em ambas as edições. A DLL de referência ficou fora dos pacotes.
- `scripts/Validate-Startup.ps1` aprovou 523 verificações. HealthChecks cobre cópia entre modelos nos dois sentidos para as três funções, peças e texturas incompatíveis, persistência, isolamento, rascunhos, troca de médico, cadências, limites, entradas, falhas e renderização com as logos. A prévia da tela foi conferida fora do jogo.
- A inspeção do fluxo confirmou que o editor encaminha o rascunho a SaveUniform e usa as páginas Clothing e Props. A aplicação das peças em modelos reais, o retorno da câmera e a população dependem do jogo.

## Validação ingame, dependente do jogo

- [x] Abrir LSHP pela Home e confirmar hierarquia, rótulos, ícones, legibilidade e navegação.
- [x] Abrir a edição de uniforme pelo LSHP e confirmar que o mesmo menu de roupas e acessórios da edição de personagem abre com uma prévia da categoria escolhida.
- [x] Usar Copia do sexo oposto nas duas direções, conferir o resultado na prévia e testar descarte e salvamento.
- [x] Conferir as seis prévias e ajustar os conjuntos iniciais. Salvar um uniforme masculino e restaurar o feminino da mesma função, depois confirmar que o masculino conserva as peças escolhidas.
- [x] Personalizar, salvar, fechar e reabrir cada uniforme; confirmar que permanece salvo após reiniciar o jogo e que a aparência do médico ativo não mudou.
- [x] Testar valores no mínimo, no máximo e fora do intervalo do limite de pacientes; confirmar rejeição ou correção indicada na tela.
- [x] Selecionar cada frequência, fechar e reabrir o app e confirmar que a escolha permanece visível.
- [x] Após recarregar o plugin, confirmar que os valores persistidos aparecem novamente no app sem executar ações do sistema de pacientes ou de callouts.
- [x] Fechar o telefone, trocar de médico, descarregar e recarregar o plugin; confirmar foco, controles, prévia e configurações recuperados corretamente.
- [x] Atualizar os arquivos do plugin e confirmar que os uniformes personalizados do jogador continuam disponíveis.
- [x] Confirmar que as opções de saúde são acessadas pelo telefone sem depender de menus ou atalhos de jogador fora do app.
- [x] No Eclipse 1.6 do Legacy, reduzir para zero, acompanhar as saídas e voltar a aumentar o limite. Verificar o uniforme dos novos médicos e a separação das configurações ao trocar de perfil.

## Critério de conclusão

Todos os itens de implementação e validação que podem ser realizados no repositório devem estar concluídos com evidência. O app, suas configurações duráveis e os contratos de leitura devem passar nas verificações locais. A milestone só fica concluída após a confirmação ingame da interface, da prévia dos uniformes, da persistência e da integração disponível dos consumidores. Não marcar efeitos de pacientes ou callouts enquanto esses sistemas não existirem.
