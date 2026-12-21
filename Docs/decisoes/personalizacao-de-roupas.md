# Personalização de roupas dos médicos

**Data:** 12/12/2026. **Status:** decisão de produto informada pelo usuário.

## Decisão

O Lumen Santé terá um menu próprio de personalização de roupas, com experiência semelhante à do EUP. O jogador poderá montar e gerenciar roupas dos médicos criados no plugin. A interface deve seguir a identidade visual do Lumen Santé e permitir prévia antes de salvar.

Em 20/12/2026, o usuário incluiu no app [Los Santos Health Program (LSHP)](../milestones/concluidas/lshp.md) a configuração dos uniformes de Enfermeiros, Médicos e Cirurgiões. O app reutiliza o mesmo menu de roupas da edição de personagem. Os padrões vêm nos arquivos do plugin, e as alterações do jogador são persistidas em arquivos próprios e permanentes. A edição do uniforme da equipe não altera a roupa do médico jogável.

## Referência no projeto anterior

O repositório `lspdfr-lumensante` já contém uma base a avaliar:

- `Interface/DoctorMenu.cs`: criação, edição, seleção e exclusão de outfits por perfil, além da distinção entre roupa de plantão e casual.
- `Gameplay/DoctorProfiles.cs`: roupas vinculadas ao médico, com nome, ID, peças, texturas, paletas e acessórios; limite antigo de 20 outfits por perfil.
- `Interface/UniformMenu.cs`: editor de uniformes padrão da equipe com personagem de prévia e câmera separada.
- `Gameplay/DoctorAppearance.cs`: captura e aplicação da aparência e das peças.

Esses arquivos dependem de RAGE Plugin Hook e RAGENativeUI. São referência de comportamento e dados, não código aprovado para cópia direta. O limite de 20 roupas também não é automaticamente requisito da nova versão.

## Implementação da equipe

Cada médico salva dois uniformes independentes por categoria, um masculino e um feminino. O editor usa os modelos freemode, as páginas de roupas e acessórios e a cena de prévia do criador. Os padrões, arquivos por médico e limites estão documentados na [milestone LSHP](../milestones/concluidas/lshp.md).

O componente de braços freemode (slot 3) é editável junto das demais peças, inclusive para escolher variações que incluem luvas. Ele é salvo e copiado junto com as outras peças do uniforme.

Em 21/12/2026, o usuário pediu uma cópia independente dos uniformes Masculino e Feminino de Cirurgião para servir de ponto de partida ao Enfermeiro, facilitando ajustes próprios. Depois, decidiu usar como presets do plugin os seis uniformes Masculino/Feminino atualmente salvos para Enfermeiro, Médico e Cirurgião. Cada JSON distribuído é uma cópia independente do save; editar uma função no LSHP não altera as demais.
