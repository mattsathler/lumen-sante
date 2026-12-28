# Padronização das interfaces do Lumen Santé

**Data:** 27/12/2026. **Origem:** decisão do usuário ao criar e refinar a milestone `ui-rework`.

## Decisão

As interfaces 2D próprias do Lumen Santé passam a usar LemonUI e os componentes nativos de GTA V quando adequados. Menus interativos usam os menus e itens Rockstar-like da LemonUI. HUDs contínuas usam os elementos escaláveis de texto, retângulo e textura da LemonUI, com composição enxuta e coerente com a HUD de GTA V. Textos das interfaces e diagnósticos do plugin ficam em inglês. Prompts e notificações já apresentados pelo frontend nativo do jogo permanecem nesse frontend.

A migração cobre Character Selection, criador e edição de médicos, F6, painéis de exames e menus auxiliares fora do celular. O editor de uniformes continua incluído porque abre como um menu separado, embora seja acessado pela página do LSHP. O app, a moldura e as páginas do celular mantêm a implementação própria atual. Por decisão posterior, o shell e as janelas do [AstraOS](astra-os.md) são uma exceção adicional e específica; outros menus seguem LemonUI.

## Revisão após uso no jogo

O criador segue a referência visual do EUP Menu fornecida pelo usuário. O menu principal agrupa aparência em **Character** e roupas em **Wardrobe**, com descrição da opção selecionada e retorno ao item anterior.

A pedido do usuário, o painel de plantão sai da tela de jogo. O LSHP abre em **Current shift** com o cargo, os pontos, a contagem de tempo ou indicação de hora extra e o progresso das tarefas. **Settings** reúne todos os controles anteriores do app. O restante do celular conserva a apresentação própria.

## Alternativa substituída

O tratamento visual próprio definido anteriormente para o criador e outros menus do Lumen Santé, descrito em `Docs/produto/interface-e-ia.md` e `Docs/decisoes/carteira-e-interfaces-proprias.md`, passa a valer somente onde esta decisão não exige apresentação com LemonUI. A tela própria por mouse do celular continua autorizada pela decisão de `player-cellphone`.

## Impacto

- Os sistemas preservam suas ações, regras, estado e persistência durante a troca de apresentação.
- Menus compartilham um único ciclo de processamento e arbitragem de input no plugin.
- Controles LemonUI, como lista, seleção, checkbox, slider e painel nativo, substituem os controles equivalentes feitos pelo plugin.
- Elementos escaláveis LemonUI preservam informações sempre visíveis sem desenhar uma segunda biblioteca visual.
- Atalhos, confirmação, retorno, cancelamento, acessibilidade de texto e limpeza precisam passar pela validação local e no Enhanced.
- Novos menus e HUDs devem seguir a mesma decisão. O celular continua como exceção explícita.
