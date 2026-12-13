# Criador próprio de personagens

**Data:** 13/12/2026. **Status:** confirmado pelo usuário: “Vamos seguir com o criador próprio”. Substitui a [exigência anterior](criador-original-obrigatorio.md).

O Lumen Santé controla seus menus, a prévia, a confirmação e a persistência. A apresentação usa a sala mugshot e os modelos freemode do GTA, com ascendência, mistura de rosto/pele, traços faciais, cabelo, olhos, sobreposições, roupas e acessórios pelas natives disponíveis no Enhanced. Não depende dos menus Online, de sessão Online ou do RAGE Plugin Hook.

Editar usa um rascunho e um ped de prévia separado. Somente salvar grava o perfil. Cancelamento e unload devem liberar câmera, ped, foco e interior, recuperando visibilidade e congelamento anteriores do jogador.

O menu F6 gerencia vários médicos. IDs são estáveis; aparência e ponto inicial ficam em `characters.json`, seleção e última posição por ID em `character-session.json`. Ambos usam gravação temporária e backup. Formatos futuros ficam protegidos contra sobrescrita; arquivos inválidos são preservados na recuperação.

Essa decisão altera o criador. Os requisitos de dinheiro nativo, nome no pause e telefone/contatos da milestone Character Selection permanecem e precisam de implementação e prova próprias. A aparência freemode não comprova integração desses sistemas.
