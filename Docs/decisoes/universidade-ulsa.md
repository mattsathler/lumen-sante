# Decisão: ULSA — University of San Andreas, Los Santos

**Data:** 15/12/2026. **Status:** direção de produto informada pelo usuário; escopo da primeira entrega limitado ao sistema acadêmico da ULSA.

## Decisões

- A ULSA oferece os cinco cursos já definidos: Cardiologia, Oncologia, Neurologia, Pneumologia e Endocrinologia. Hematologia não faz parte do catálogo.
- O médico se matricula e acompanha o curso pelo aplicativo ULSA no celular. Não há prova de ingresso, pré-requisito ou XP acadêmico.
- Cada médico pode ter apenas um curso ativo. O curso é concluído após dez aulas frequentadas; o progresso acadêmico é a contagem dessas aulas.
- O jogador pode trancar a matrícula, cursar outra especialização e retomar a anterior com as presenças preservadas quando não houver outro curso ativo.
- Desistir requer confirmação e apaga o progresso daquele curso. As habilidades adquiridas permanecem disponíveis. A lista exibe apenas aquisições reais, com estado vazio quando necessário.
- As aulas ocorrem de segunda a sexta, das 08h às 12h e das 13h às 17h. A entrada no rabbit hole fica disponível das 07h30 às 08h30 e das 12h30 às 13h30, na porta do prédio.
- Ao participar, a câmera sobe, o relógio do jogo avança até o fim do bloco e a câmera retorna ao local. A tarde é uma reprise da manhã, com uma presença por médico e dia útil. Só há aviso de falta após o fim das duas janelas.
- A porta indicada pelo usuário fica em (-1635, 181, 61), com orientação de 105°. Usar a mochila nativa no mapa principal e no minimapa, sem marcador 3D.
- A conclusão acadêmica e o XP/progresso de carreira são independentes. A ULSA não concede XP de carreira, altera níveis profissionais nem inicia casos médicos.
- A frequência pode tornar habilidades futuras elegíveis antes da conclusão do curso. Cada habilidade futura poderá declarar a especialização e a quantidade mínima de aulas exigida. Esta entrega prepara e verifica essa regra de elegibilidade; não inclui habilidades, efeitos, árvore navegável ou alocação de pontos.

## Referência de horários

A grade de 08h–12h e 13h–17h usa como referência a semana-modelo publicada pela University of Michigan Medical School. A Univates publica blocos próximos, de 08h–12h15 e 13h15–17h30. A ULSA arredonda esses períodos para horários inteiros no relógio do jogo:

- [University of Michigan Medical School — MD Curriculum Diagrams](https://medschool.umich.edu/programs-admissions/md-program/md-curriculum/md-curriculum-diagrams)
- [Univates — Horários do curso de Medicina](https://univates.edu.br/graduacao/medicina/horarios)

## Limites desta decisão

Esta decisão não define XP e níveis de carreira, casos, missões, callouts, conteúdo ou efeitos das habilidades. Esses sistemas permanecem para etapas futuras.

Especificação de produto: [ULSA e formação acadêmica](../produto/universidade-ulsa.md). Integração: [arquitetura da ULSA](../arquitetura/universidade-ulsa.md).
