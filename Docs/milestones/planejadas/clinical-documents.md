# clinical-documents

**Status:** planejada. Implementa somente a ordem de entregar documentação clínica.

## Objetivo

Adicionar uma tarefa geral de entrega de documentação durante o plantão hospitalar.

## Escopo

- Implementar a ação “Entregar Documentação” como uma ordem clínica própria.
- Validar que exista documentação pendente elegível e registrar uma entrega única.
- Manter o quadro geral sem paciente-alvo e sem ID técnico; se a interação exibir uma visita associada ao documento, mostrar o nome completo do paciente. Definir o destino físico com o usuário antes da implementação.
- Persistir a entrega e a pontuação sem alterar outras ordens.

## Dependências

- [clinical-working](../concluidas/clinical-working.md): plantão, quadro, HUD e pontuação.
- [medical-duty](../concluidas/medical-duty.md): estado de serviço.
- A definição do destino e da origem dos documentos é um bloqueio de produto antes da implementação.

## Fora do escopo

- Criar documentos ou dados clínicos fictícios, atualizar prontuários ou tratar paciente.
- Enviar conteúdo a sistemas externos ou à Agenda sem contrato aprovado.
- Implementar coleta, análise ou entrega laboratorial.

## Comportamento observável e critérios de aceite

1. A tarefa aparece como ordem geral sem alvo; qualquer interface contextual que mostre a visita associada exibe o nome completo, nunca um ID técnico.
2. Só existe conclusão quando há documentação pendente válida e a ação ocorre no destino aprovado.
3. A entrega e os pontos persistem sem duplicação após reload ou interação repetida.
4. Sem documento válido, a tarefa não pode ser concluída.
5. Cancelar ou falhar libera controles e mantém a documentação pendente.

## Checklist de implementação

- [ ] Definir com o usuário tipo/origem de documento, destino e ação de entrega.
- [ ] Adicionar somente a ordem de documentação ao contrato do quadro.
- [ ] Validar documento pendente, destino e estado da interação.
- [ ] Exibir nome completo quando uma interação identificar a visita associada ao documento.
- [ ] Persistir entrega e crédito idempotente por perfil e plantão.
- [ ] Tratar erro e cancelamento sem perder documento nem travar controles.
- [ ] Atualizar documentação, build e verificações locais aplicáveis.

## Validação pelo agente, sem GTA

- [ ] Verificar ausência, validade, repetição e entrega duplicada.
- [ ] Verificar persistência/recovery e idempotência dos pontos.
- [ ] Verificar falha do destino, da escrita e limpeza de interação.
- [ ] Executar build e verificações locais aplicáveis.

## Validação ingame, dependente do GTA do usuário

- [ ] Confirmar aparência da tarefa e seu destino aprovado durante um plantão.
- [ ] Se uma visita estiver associada ao documento, confirmar que a UI contextual mostra o nome completo.
- [ ] Entregar um documento válido e conferir conclusão persistida e pontos.
- [ ] Tentar entregar sem documento e repetir uma entrega concluída.
- [ ] Cancelar a ação e confirmar que documento, controles e HUD permanecem utilizáveis.

## Critério de conclusão

Destino e origem dos documentos precisam ser definidos antes da implementação. Critérios locais passam antes de validar a apresentação e a interação no GTA V.

## Evidências

Milestone planejada, ainda sem implementação. Build, regressões e cenários ingame serão registrados após a execução.
