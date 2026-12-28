# Doenças e atendimento autônomo de pacientes NPC

**Data:** 28/12/2026. **Status:** escopo, dez doenças, mapeamentos genéricos, diagnóstico determinístico e forma de representação confirmados pelo usuário.

## Decisão

O próximo piloto clínico acrescenta ao ciclo de visita dos NPCs uma doença verdadeira, queixa e background procedural por paciente. Médicos NPCs de plantão conduzem exames, diagnosticam e aplicam tratamentos autonomamente durante a consulta, sem participação clínica do jogador.

O fluxo clínico do jogador continua separado. Os exames do jogador serão executados pelo próprio jogador. Em etapa futura, seus resultados removerão doenças das opções de tratamento oferecidas ao jogador; essa regra não integra o piloto NPC→NPC.

O catálogo inicial contém dez doenças simples: resfriado comum, gripe leve, rinite alérgica sazonal, sinusite aguda leve, otite média aguda, conjuntivite, refluxo gastroesofágico, gastroenterite leve, enxaqueca e dermatite de contato. Queixas, exames simulados e ações genéricas de tratamento são os mapeamentos registrados na [milestone](../milestones/em-andamento/patients-diseases.md).

O diagnóstico NPC será sempre correto após evidência suficiente. O background procedural combina faixa etária, rotina/profissão e uma informação breve de histórico. A consulta mantém a cena sentada existente; exames e tratamento são etapas internas registradas no `startup.log`, sem props, animações ou interface novos.

## Consequências

- A consulta NPC existente passa a avançar por exame, resultado, diagnóstico e tratamento antes de liberar a saída.
- O caso e o progresso clínico pertencem à visita e precisam sobreviver a Reload do plugin sem sortear novamente a doença ou repetir ações concluídas.
- Esta decisão não autoriza interface, exames, diagnóstico ou tratamento do jogador, nem define falhas de diagnóstico, medicamentos específicos ou continuidade entre processos do GTA.
