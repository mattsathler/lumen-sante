# clinical-records

**Status:** planejada. Implementa somente a ordem de atualização de prontuário na recepção.

## Objetivo

Adicionar “Atualizar Prontuário na Recepção” como uma tarefa clínica independente no plantão.

## Escopo

- Permitir atualizar um prontuário clínico elegível na recepção do hospital.
- Resolver o registro elegível no contexto da interação. A tarefa geral não precisa indicar um alvo; qualquer referência contextual ao paciente mostra seu nome completo.
- Definir com o usuário os campos editáveis e a origem dos dados; não fabricar diagnósticos ou histórico.
- Concluir e pontuar uma única vez, preservando o registro antes e depois da atualização.

## Dependências

- [clinical-working](../concluidas/clinical-working.md): plantão, quadro, HUD e pontos.
- [medical-duty](../concluidas/medical-duty.md): estado de serviço.
- [Hospital Anchors](../concluidas/hospital-anchors.md): anchor e acesso à recepção.
- [clinical-patient-assessment](clinical-patient-assessment.md): dependência proposta para registros de avaliação, se o contrato de prontuário usar esse estado.

## Fora do escopo

- Entregar formulários separados, diagnosticar, colher ou processar amostras e tratar pacientes.
- Editar dados pessoais do médico ou fabricar estado clínico.
- Atualizar vários prontuários com uma única interação sem regra aprovada.

## Comportamento observável e critérios de aceite

1. A tarefa geral não fixa paciente-alvo; quando a interação identifica o registro de uma visita, mostra o nome completo e não exibe ID técnico ou distância.
2. A atualização só é concluída na recepção e com registro elegível.
3. Campos aceitos são persistidos exatamente uma vez; falha não publica tarefa concluída.
4. Repetição não duplica pontos nem sobrescreve dados já salvos de forma inválida.
5. A interação deixa recepção, jogador e HUD utilizáveis em cancelamento e erro.

## Checklist de implementação

- [ ] Definir com o usuário os campos, a fonte dos dados e o resultado esperado no prontuário.
- [ ] Integrar um único tipo de tarefa e selecionar registro elegível no momento da ação.
- [ ] Validar presença no anchor da recepção, dados e estado anterior do registro.
- [ ] Exibir o nome completo do paciente em prompts e estados contextuais ligados ao registro selecionado.
- [ ] Gravar atualização e recompensa com idempotência por médico e plantão.
- [ ] Tratar erro de escrita sem apagar ou publicar parcialmente o prontuário.
- [ ] Limpar controles/HUD e atualizar documentação.
- [ ] Executar build e verificações locais aplicáveis.

## Validação pelo agente, sem GTA

- [ ] Verificar registro elegível, inexistente, incompleto, já atualizado e duplicado.
- [ ] Verificar gravação atômica, recuperação, isolamento de perfil e pontos sem duplicação.
- [ ] Verificar falha de escrita, cancelamento e cleanup.
- [ ] Executar build e verificações locais aplicáveis.

## Validação ingame, dependente do GTA do usuário

- [ ] Abrir a tarefa durante plantão e conferir texto e ícone da HUD.
- [ ] Atualizar um prontuário na recepção e conferir persistência dos campos aprovados.
- [ ] Conferir que a interface contextual do prontuário identifica o paciente pelo nome completo.
- [ ] Repetir a ação e confirmar que não duplica atualização nem pontuação.
- [ ] Sair ou cancelar durante a interação e conferir que jogador e HUD continuam utilizáveis.

## Critério de conclusão

Os campos aprovados e a atualização persistente precisam passar nas verificações locais. O acesso à recepção e a experiência visual aguardam confirmação ingame.

## Evidências

Milestone planejada, ainda sem implementação. Build, regressões e cenários ingame serão registrados após a execução.
